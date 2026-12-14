using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;

namespace PlayerSystem
{
    public sealed class FollowCamera : MonoBehaviour
    {
        [SerializeField] private Camera _output;
        [SerializeField] private CinemachineCamera _camera;
        [SerializeField] private CinemachineFollow _follow;
        [SerializeField, Range(25f, 80f)] private float _pitch = 52f;
        [SerializeField] private float _yaw = 45f;
        [SerializeField, Min(10f)] private float _distance = 32f;
        [SerializeField, Min(1f)] private float _orthoSize = 10.5f;
        [SerializeField, Min(0f)] private float _damping = 0.14f;

        public void ResetView()
        {
            var rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            _camera.transform.rotation = rotation;
            _camera.Lens.OrthographicSize = _orthoSize;
            _follow.TrackerSettings.BindingMode = BindingMode.WorldSpace;
            _follow.TrackerSettings.PositionDamping = Vector3.one * _damping;
            _follow.FollowOffset = rotation * Vector3.back * _distance;
            _camera.PreviousStateIsValid = false;
            _output.transform.SetPositionAndRotation(_camera.Follow.position + _follow.FollowOffset, rotation);
            _output.orthographicSize = _orthoSize;
        }

        public Vector3 GetMovement(Vector2 input)
        {
            return Quaternion.Euler(0f, _yaw, 0f) * Vector3.ClampMagnitude(new Vector3(input.x, 0f, input.y), 1f);
        }

        public Vector3 GetAim(Vector2 cursor, Vector3 origin, Vector3 fallback)
        {
            Ray ray = _output.ScreenPointToRay(cursor);
            var ground = new Plane(Vector3.up, origin);
            if (!ground.Raycast(ray, out float distance))
                return fallback;

            Vector3 direction = ray.GetPoint(distance) - origin;
            direction.y = 0f;
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : fallback;
        }
    }
}
