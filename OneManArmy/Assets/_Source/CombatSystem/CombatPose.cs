using UnityEngine;

namespace CombatSystem
{
    // A pooled actor owns its colliders. Only the art may outlive a lethal hit.
    [RequireComponent(typeof(Animator))]
    public sealed class CombatPose : MonoBehaviour
    {
        [SerializeField] private Animator _animator;
        [SerializeField] private AnimationClip _attack;
        [SerializeField, Min(0.1f)] private float _fallDuration = 1.13f;

        private static readonly int Moving = Animator.StringToHash("Moving");
        private static readonly int Hit = Animator.StringToHash("Hit");
        private static readonly int Death = Animator.StringToHash("Death");
        private static readonly int Idle = Animator.StringToHash("Idle");
        private Transform _owner;
        private Vector3 _previous;
        private float _returnTime;
        private float _attackUntil;
        private bool _falling;
        private int _attackId;

        private void Awake()
        {
            _owner = transform.parent;
            _attackId = Animator.StringToHash(_attack.name);
        }

        private bool CanAnimate => isActiveAndEnabled && _animator.isActiveAndEnabled &&
                                   _animator.gameObject.activeInHierarchy;

        private void OnEnable() => ResetAnimation();

        private void ResetAnimation()
        {
            _previous = transform.position;
            _attackUntil = 0f;
            // Reattaching a falling model can put it under an inactive pooled actor.
            if (!CanAnimate) return;

            _animator.speed = 1f;
            _animator.SetBool(Moving, false);
            _animator.Play(Idle, 0, 0f);
        }

        public void Equip(RuntimeAnimatorController controller, AnimationClip attack)
        {
            _animator.runtimeAnimatorController = controller;
            _attack = attack;
            _attackId = Animator.StringToHash(attack.name);
        }

        public void ResetPose()
        {
            if (_falling)
                Reattach();

            transform.localRotation = Quaternion.identity;
            ResetAnimation();
        }

        public void Face(Vector3 direction)
        {
            if (!_falling && direction.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(direction);
        }

        // The simulation decides when the impact or shot happens.
        public void Strike(float start, float speed)
        {
            if (_falling || !CanAnimate) return;
            _animator.speed = speed;
            _attackUntil = Time.time + _attack.length * (1f - start) / speed;
            _animator.CrossFadeInFixedTime(_attackId, 0.035f, 0, _attack.length * start);
        }

        public void Damaged(bool lethal)
        {
            if (!CanAnimate) return;
            if (lethal)
            {
                _falling = true;
                _returnTime = Time.time + _fallDuration;
                transform.SetParent(null, true);
                _animator.speed = 1f;
                _animator.CrossFadeInFixedTime(Death, 0.055f, 0, 0f);
            }
            else if (Time.time >= _attackUntil)
                _animator.CrossFadeInFixedTime(Hit, 0.035f, 0, 0f);
        }

        private void LateUpdate()
        {
            if (_falling)
            {
                if (!_owner)
                    Destroy(gameObject);
                else if (Time.time >= _returnTime)
                    Reattach();
                return;
            }

            if (!CanAnimate) return;
            if (_attackUntil > 0f && Time.time >= _attackUntil)
            {
                _animator.speed = 1f;
                _attackUntil = 0f;
            }

            Vector3 position = transform.position;
            _animator.SetBool(Moving, (position - _previous).sqrMagnitude > 0.000001f);
            _previous = position;
        }

        private void Reattach()
        {
            _falling = false;
            transform.SetParent(_owner, false);
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }
    }
}
