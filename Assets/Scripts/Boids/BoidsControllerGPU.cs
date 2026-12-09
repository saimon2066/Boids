// ReSharper disable Unity.PreferAddressByIdToGraphicsParams

using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace Boids {
    public class BoidsControllerGPU : MonoBehaviour {
        [Header("Algorithm Settings")]
        [SerializeField] private int _boidCount;
        [SerializeField] private float _spawnRange;
        [SerializeField] private float _separation;
        [SerializeField] private float _alingment;
        [SerializeField] private float _cohesion;
        [SerializeField] private float _distanceThreshold;
        [Header("Movement Settings")]
        [SerializeField] private float _turnSpeed;
        [SerializeField] private float _moveSpeed;
        [Header("Visual Settings")]
        [SerializeField] private Sprite _boidSprite;
        [Header("References")]
        [SerializeField] private ComputeShader _boidCompute;

        [StructLayout(LayoutKind.Sequential)]
        private struct BoidData {
            public readonly uint ID;
            public Vector2 Dir;
            public Vector2 Pos;

            public BoidData(uint id) {
                ID = id;
                Dir = Pos = Vector2.zero;
            }

            public void MovePos(float deltaTime, float multiplier) {
                Pos += Dir * (deltaTime * multiplier);
            }
        }

        private struct BoidObject {
            public BoidData Data;
            private readonly GameObject _gameObject;

            public BoidObject(BoidsControllerGPU controller, uint id, float spawnRange) {
                Data = new BoidData(id) {
                    Dir = Random.insideUnitCircle,
                    Pos = Random.insideUnitCircle * spawnRange
                };

                _gameObject = new GameObject($"Boid_ID{Data.ID}") {
                    transform = {
                        position = Data.Pos,
                        rotation = Quaternion.Euler(0f, 0f, GetAngle(Data.Dir)),
                        parent = controller.transform
                    }
                };
                _gameObject.AddComponent<SpriteRenderer>().sprite = controller._boidSprite;
            }

            public void UpdateGameObject() {
                _gameObject.transform.position = Data.Pos;
                _gameObject.transform.rotation = Quaternion.Euler(0f, 0f, GetAngle(Data.Dir));
            }
        }

        private BoidObject[] _boids;
        private BoidData[] _boidData;

        private float _sqrThreshold;

        private float _lastDispatchTime;
        private bool _isReading;

        private ComputeBuffer _inputBoidsBuffer, _outputBoidsBuffer;

        private static float GetAngle(Vector2 dir) {
            return Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        }

        private void Awake() {
            _boids = new BoidObject[_boidCount];
            _boidData = new BoidData[_boidCount];
            for (uint i = 0; i < _boidCount; i++) {
                _boids[i] = new BoidObject(this, i, _spawnRange);
            }

            _sqrThreshold = _distanceThreshold * _distanceThreshold;

            const int dataStride = sizeof(uint) + sizeof(float) * 4;
            _inputBoidsBuffer = new ComputeBuffer(_boidCount, dataStride);
            _outputBoidsBuffer = new ComputeBuffer(_boidCount, dataStride);
        }

        private void Update() {
            if (_isReading || _boidCount <= 0)
                return;

            for (uint i = 0; i < _boidCount; i++) {
                _boidData[i] = _boids[i].Data;
            }

            _inputBoidsBuffer.SetData(_boidData);
            _outputBoidsBuffer.SetData(_boidData);

            int main = _boidCompute.FindKernel("CSMain");

            _boidCompute.SetBuffer(main, "InputBoidsBuffer", _inputBoidsBuffer);
            _boidCompute.SetBuffer(main, "OutputBoidsBuffer", _outputBoidsBuffer);

            _boidCompute.SetInt("BoidCount", _boidCount);
            _boidCompute.SetFloat("SqrThreshold", _sqrThreshold);
            _boidCompute.SetFloat("SeparationWeight", _separation);
            _boidCompute.SetFloat("AlignmentWeight", _alingment);
            _boidCompute.SetFloat("CohesionWeight", _cohesion);

            int mainGroup = Mathf.CeilToInt(_boidCount / 64f);
            _boidCompute.Dispatch(main, mainGroup, 1, 1);

            float dispatchTime = Time.time;
            _isReading = true;

            AsyncGPUReadback.Request(_outputBoidsBuffer, boidsRequest => {
                _isReading = false;
                if (boidsRequest.hasError || _lastDispatchTime < 0f)
                    return;

                NativeArray<BoidData> dataArray = boidsRequest.GetData<BoidData>();

                float deltaTime = dispatchTime - _lastDispatchTime;
                for (int i = 0; i < _boidCount; i++) {
                    _boids[i].Data = dataArray[i];
                    _boids[i].Data.Dir = Vector2.Lerp(_boids[i].Data.Dir, dataArray[i].Dir, deltaTime * _turnSpeed);
                    _boids[i].Data.MovePos(deltaTime, _moveSpeed);
                    _boids[i].UpdateGameObject();
                }

                _lastDispatchTime = dispatchTime;
            });
        }

        private void OnDestroy() {
            _inputBoidsBuffer.Dispose();
            _outputBoidsBuffer.Dispose();
        }
    }
}