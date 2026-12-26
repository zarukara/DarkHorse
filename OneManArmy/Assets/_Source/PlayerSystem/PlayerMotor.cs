using CombatSystem;
using UnityEngine;

namespace PlayerSystem
{
    [RequireComponent(typeof(CharacterController), typeof(Combatant))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private CharacterController _controller;
        [SerializeField] private Combatant _actor;
        [SerializeField, Min(1)] private int _health = 100;
        [SerializeField, Min(0f)] private float _speed = 6f;
        [SerializeField, Min(1f)] private float _acceleration = 65f;
        [SerializeField, Min(1f)] private float _turnSpeed = 1080f;

        private Vector3 _velocity;
        public Combatant Actor => _actor;

        public int BaseHealth => _health;
        public float BaseSpeed => _speed;
        public float BaseAcceleration => _acceleration;
        private float _moveSpeed;
        private float _moveAcceleration;

        public void Respawn(Vector3 position, int maximumHealth, float speed, float acceleration)
        {
            _moveSpeed = speed;
            _moveAcceleration = acceleration;
            _velocity = Vector3.zero;
            _controller.enabled = false;
            _actor.Respawn(maximumHealth, position);
            _controller.enabled = true;
        }

        public void Move(Vector3 input, float deltaTime)
        {
            _velocity = Vector3.MoveTowards(_velocity, input * _moveSpeed, _moveAcceleration * deltaTime);
            if (_velocity.sqrMagnitude > 0f)
                _controller.Move(_velocity * deltaTime);
        }

        public void Face(Vector3 direction, float deltaTime)
        {
            if (direction.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(direction), _turnSpeed * deltaTime);
        }
    }
}
