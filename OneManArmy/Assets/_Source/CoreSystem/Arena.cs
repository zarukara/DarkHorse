using UnityEngine;

namespace CoreSystem
{
    public sealed class Arena : MonoBehaviour
    {
        [SerializeField, Min(8f)] private float _size = 40f;
        [SerializeField] private Transform _floor;
        [SerializeField] private Transform _north;
        [SerializeField] private Transform _south;
        [SerializeField] private Transform _east;
        [SerializeField] private Transform _west;

        public float HalfSize => _size * 0.5f;

        public void ApplySize()
        {
            _floor.localScale = new Vector3(_size, 0.4f, _size);
            SetWall(_north, Vector3.forward);
            SetWall(_south, Vector3.back);
            SetWall(_east, Vector3.right);
            SetWall(_west, Vector3.left);
        }

        private void SetWall(Transform wall, Vector3 direction)
        {
            wall.localPosition = direction * (HalfSize + 0.25f) + Vector3.up * 0.55f;
            wall.localRotation = Quaternion.LookRotation(direction);
            wall.localScale = new Vector3(_size + 1f, 1.1f, 0.5f);
        }
    }
}
