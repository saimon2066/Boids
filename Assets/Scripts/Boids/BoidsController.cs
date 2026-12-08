using System;
using UnityEngine;

namespace Boids {
    public class BoidsController : MonoBehaviour {
        public float DistanceThreshold => _distanceThreshold;
        public float Separation => _separation;
        public float Alingment => _alingment;
        public float Cohesion => _cohesion;
        public float TurnSpeed => _turnSpeed;
        public float BoidSpeed => _boidSpeed;
        public Sprite BoidSprite => _boidSprite;

        [Header("Algorithm Settings")]
        [SerializeField] private int _boidCount;
        [SerializeField] private float _distanceThreshold;
        [SerializeField] private float _separation;
        [SerializeField] private float _alingment;
        [SerializeField] private float _cohesion;
        [SerializeField] private float _turnSpeed;
        [SerializeField] private float _boidSpeed;
        [Header("Visual Settings")]
        [SerializeField] private Sprite _boidSprite;

        [NonSerialized]
        public Boid[] Boids;

        private void Awake() {
            Boids = new Boid[_boidCount];
            for (int i = 0; i < _boidCount; i++) {
                Boids[i] = new Boid(this);
            }
        }

        private void Update() {
            foreach (Boid boid in Boids) {
                boid.Update(Time.deltaTime);
            }
        }
    }
}
