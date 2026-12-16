using UnityEngine;
using UnityEngine.Rendering;

namespace WeaponSystem
{
    public sealed class ArsenalView : MonoBehaviour
    {
        [SerializeField] private Material _ghost;
        [SerializeField] private Material _sector;
        [SerializeField, Min(0.01f)] private float _duration = 0.16f;
        [Tooltip("Скорость поворота основного оружия при автонаведении, градусов в секунду.")]
        [SerializeField, Min(1f)] private float _primaryTurnSpeed = 1080f;

        private Slot[] _slots;
        private Quaternion _primaryRotation;

        public void Bind(WeaponInventory inventory)
        {
            _primaryRotation = transform.rotation;
            _slots = new Slot[inventory.Weapons.Count];
            for (int i = 0; i < _slots.Length; i++)
                _slots[i] = new Slot(this, inventory.Weapons[i], i);
        }

        public void AimPrimary(Vector3 direction, bool manual, float deltaTime)
        {
            Quaternion target = Quaternion.LookRotation(direction);
            _primaryRotation = manual
                ? target
                : Quaternion.RotateTowards(_primaryRotation, target, _primaryTurnSpeed * deltaTime);
        }

        public void ResetView()
        {
            _primaryRotation = transform.rotation;
            ClearAttackEffects();
        }

        public void ClearAttackEffects()
        {
            foreach (Slot slot in _slots)
                slot.Reset();
        }

        private void LateUpdate()
        {
            if (_slots == null)
                return;
            foreach (Slot slot in _slots)
                slot.Refresh();
        }

        private void OnDestroy()
        {
            if (_slots == null)
                return;
            foreach (Slot slot in _slots)
                slot.Unbind();
        }

        private sealed class Slot
        {
            private readonly ArsenalView _view;
            private readonly Weapon _weapon;
            private readonly Transform _model;
            private readonly int _index;
            private readonly GameObject _sector;
            private readonly Mesh _mesh;
            private float _until;
            private Vector3 _originOffset;
            private Quaternion _rotation;

            public Slot(ArsenalView view, Weapon weapon, int index)
            {
                _view = view;
                _weapon = weapon;
                _index = index;
                _model = Instantiate(weapon.Config.Model, view.transform).transform;
                // Composite models can keep their own materials on child renderers.
                if (index > 0 && view._ghost && _model.TryGetComponent(out Renderer modelRenderer))
                    modelRenderer.sharedMaterial = view._ghost;

                if (weapon.Config.Type == AttackType.Melee)
                {
                    _mesh = CreateSector(weapon.Config);
                    _sector = new GameObject("Strike sector", typeof(MeshFilter), typeof(MeshRenderer));
                    _sector.GetComponent<MeshFilter>().sharedMesh = _mesh;
                    var renderer = _sector.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = view._sector;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }

                _weapon.AttackPerformed += OnAttack;
                Reset();
            }

            public void Reset()
            {
                _until = 0f;
                _model.gameObject.SetActive(_index == 0);
                if (_sector)
                    _sector.SetActive(false);
                Refresh();
            }

            private void OnAttack(Vector3 origin, Vector3 direction)
            {
                _until = Time.time + _view._duration;
                _originOffset = origin - _view.transform.position;
                _rotation = Quaternion.LookRotation(direction);
                _model.gameObject.SetActive(true);
                if (_sector)
                {
                    _sector.transform.SetPositionAndRotation(origin + Vector3.up * 0.035f, _rotation);
                    _sector.SetActive(true);
                }
                Refresh();
            }

            public void Refresh()
            {
                bool attacking = Time.time < _until;
                if (!attacking && _until > 0f)
                {
                    _until = 0f;
                    if (_sector)
                        _sector.SetActive(false);
                    if (_index > 0)
                        _model.gameObject.SetActive(false);
                }

                if (_index > 0 && !attacking)
                    return;

                if (_index > 0 && _weapon.Config.Type == AttackType.Ranged)
                {
                    // Follow the player while keeping the direction captured at launch.
                    Vector3 origin = _view.transform.position + _originOffset;
                    _model.SetPositionAndRotation(origin + _rotation * Vector3.forward, _rotation);
                    return;
                }

                Quaternion facing = _index == 0 ? _view._primaryRotation : _rotation;
                Vector3 offset = _index == 0
                    ? new Vector3(0.48f, 0.85f, 0.75f)
                    : new Vector3(-0.7f, 1.15f + 0.3f * _index, 0.48f);
                _model.SetPositionAndRotation(_view.transform.position + facing * offset, facing);
            }

            public void Unbind()
            {
                _weapon.AttackPerformed -= OnAttack;
                if (_mesh)
                    Destroy(_mesh);
                if (_sector)
                    Destroy(_sector);
            }

            private static Mesh CreateSector(WeaponConfig config)
            {
                const int segments = 36;
                var vertices = new Vector3[segments + 2];
                var triangles = new int[segments * 3];
                for (int i = 0; i <= segments; i++)
                {
                    float angle = config.Arc * (i / (float)segments - 0.5f);
                    vertices[i + 1] = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * config.Range;
                    if (i == segments)
                        break;
                    triangles[3 * i] = 0;
                    triangles[3 * i + 1] = i + 1;
                    triangles[3 * i + 2] = i + 2;
                }
                return new Mesh { name = "Strike sector", vertices = vertices, triangles = triangles };
            }
        }
    }
}
