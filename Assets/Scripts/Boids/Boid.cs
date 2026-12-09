using System.Collections.Generic;
using UnityEngine;

namespace Boids {
    public class Boid {
        private readonly BoidsController _controller;

        private readonly GameObject _gameObject;
        private readonly List<Boid> _neighbours = new List<Boid>();

        private Vector2 _direction;

        public Boid(BoidsController controller) {
            _controller = controller;

            _gameObject = new GameObject {
                name = "Boid",
                transform = {
                    parent = controller.transform,
                    position = Random.onUnitCircle * Random.Range(1f, 5f)
                }
            };
            _gameObject.AddComponent<SpriteRenderer>().sprite = _controller.BoidSprite;

            _direction = Random.insideUnitCircle;
        }

        public void Update(float deltaTime) {
            Vector2 target = CalculateDirection();
            _direction = Vector2.Lerp(_direction, target, deltaTime * _controller.TurnSpeed);

            _gameObject.transform.position += (Vector3)_direction * (_controller.BoidSpeed * deltaTime);

            float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
            _gameObject.transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
        }

        private Vector2 CalculateDirection() {
            Vector2 separation = new Vector2(), alingment = new Vector2(), cohesion = new Vector2();

            FindNeighbours();
            if (_neighbours.Count == 0) {
                return _direction;
            }

            foreach (Boid neighbour in _neighbours) {
                Vector2 toNeighbour = (Vector2)_gameObject.transform.position - (Vector2)neighbour._gameObject.transform.position;
                float sqrMagnitude = toNeighbour.sqrMagnitude;

                if (sqrMagnitude > 0f) {
                    separation += toNeighbour / sqrMagnitude;
                }
                alingment += neighbour._direction;
                cohesion += (Vector2)neighbour._gameObject.transform.position;
            }

            // separation = separation;
            alingment = (alingment / _neighbours.Count).normalized;
            cohesion = (cohesion / _neighbours.Count - (Vector2)_gameObject.transform.position).normalized;

            Vector2 dir = separation * _controller.Separation + alingment * _controller.Alingment + cohesion * _controller.Cohesion;
            return dir.normalized;
        }

        private void FindNeighbours() {
            float sqrThreshold = _controller.DistanceThreshold * _controller.DistanceThreshold;

            _neighbours.Clear();
            foreach (Boid boid in _controller.Boids) {
                if (boid == this)
                    continue;

                float sqrDistance = ((Vector2)boid._gameObject.transform.position - (Vector2)_gameObject.transform.position).sqrMagnitude;
                if (sqrDistance < sqrThreshold) {
                    _neighbours.Add(boid);
                }
            }
        }
    }
}
