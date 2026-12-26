using UnityEngine;

namespace UISystem
{
    // Menu-only offsets applied after Idle has sampled the original cape pose.
    public sealed class MenuCape : MonoBehaviour
    {
        [SerializeField] private Animator _knight;
        [SerializeField] private Transform _anchor;
        [SerializeField] private Transform _middle;
        [SerializeField] private Transform _tail;
        [SerializeField] private Transform _hem;
        [SerializeField, Range(0f, 1.5f)] private float _strength = 1f;

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f || !_knight.isActiveAndEnabled || _knight.speed == 0f)
                return;

            float phase = Time.time * 1.65f;
            Bend(_anchor, phase, 10f, 1.5f);
            Bend(_middle, phase - 0.6f, 25f, 3.5f);
            Bend(_tail, phase - 1.3f, 12f, 5.5f);
            Bend(_hem, phase - 2f, -11f, 7f);
        }

        private void Bend(Transform bone, float phase, float lean, float flutter)
        {
            float wave = Mathf.Sin(phase) + 0.3f * Mathf.Sin(2.4f * phase);
            float lift = lean * 0.22f + flutter * Mathf.Cos(phase);
            bone.localRotation *= Quaternion.Euler(lift * _strength, 0f, (lean + flutter * wave) * _strength);
        }
    }
}
