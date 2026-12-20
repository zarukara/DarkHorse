using CombatSystem;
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

        [Header("Equipped knight")]
        [SerializeField] private CombatPose _pose;
        [SerializeField] private GameObject _sword;
        [SerializeField] private GameObject _crossbow;
        [SerializeField] private RuntimeAnimatorController _swordController;
        [SerializeField] private AnimationClip _slash;
        [SerializeField] private RuntimeAnimatorController _bowController;
        [SerializeField] private AnimationClip _shoot;
        [SerializeField] private Material _edge;

        private Slot[] _slots;

        public void Bind(WeaponInventory inventory)
        {
            if (_slots != null)
                foreach (Slot slot in _slots)
                    slot.Unbind();

            if (_pose)
            {
                bool equipped = inventory.Weapons.Count != 0;
                bool ranged = equipped && inventory.Weapons[0].Config.Type == AttackType.Ranged;
                _sword.SetActive(equipped && !ranged);
                _crossbow.SetActive(ranged);
                _pose.Equip(ranged ? _bowController : _swordController, ranged ? _shoot : _slash);
            }

            _slots = new Slot[inventory.Weapons.Count];
            for (int i = 0; i < _slots.Length; i++)
                _slots[i] = new Slot(this, inventory.Weapons[i], i);
        }

        public void AimPrimary(Vector3 direction, bool manual, float deltaTime)
        {
            if (_slots.Length > 0)
                _slots[0].Aim(direction, manual, deltaTime);
        }

        public void ResetView()
        {
            foreach (Slot slot in _slots)
                slot.Reset();
        }

        public void ClearAttackEffects()
        {
            foreach (Slot slot in _slots)
                slot.ClearAttackEffects();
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
            private Vector3 _strikeDirection;

            public Slot(ArsenalView view, Weapon weapon, int index)
            {
                _view = view;
                _weapon = weapon;
                _index = index;
                if (index != 0 || !view._pose)
                {
                    var source = view._pose
                        ? (weapon.Config.Type == AttackType.Melee ? view._sword : view._crossbow)
                        : weapon.Config.Model;
                    _model = Instantiate(source, view.transform).transform;
                }
                // Composite models can keep their own materials on child renderers.
                if (index > 0 && view._ghost && _model.TryGetComponent(out Renderer modelRenderer))
                    modelRenderer.sharedMaterial = view._ghost;

                if (weapon.Config.Type == AttackType.Melee)
                {
                    _mesh = CreateSector(weapon.Config, view._edge);
                    _sector = new GameObject("Strike sector", typeof(MeshFilter), typeof(MeshRenderer));
                    _sector.GetComponent<MeshFilter>().sharedMesh = _mesh;
                    var renderer = _sector.GetComponent<MeshRenderer>();
                    if (view._edge)
                        renderer.sharedMaterials = new[] { view._sector, view._edge };
                    else
                        renderer.sharedMaterial = view._sector;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }

                _weapon.AttackPerformed += OnAttack;
                Reset();
            }

            public void Aim(Vector3 direction, bool manual, float deltaTime)
            {
                Quaternion target = Quaternion.LookRotation(direction);
                _rotation = manual
                    ? target
                    : Quaternion.RotateTowards(_rotation, target, _view._primaryTurnSpeed * deltaTime);
            }

            public void Reset()
            {
                _rotation = _view.transform.rotation;
                ClearAttackEffects();
            }

            public void ClearAttackEffects()
            {
                _until = 0f;
                if (_model) _model.gameObject.SetActive(_index == 0);
                if (_sector)
                    _sector.SetActive(false);
                Refresh();
            }

            private void OnAttack(Vector3 origin, Vector3 direction)
            {
                _until = Time.time + _view._duration;
                _originOffset = origin - _view.transform.position;
                Quaternion strikeRotation = Quaternion.LookRotation(direction);
                if (_model)
                {
                    if (_index > 0)
                        _rotation = strikeRotation;
                    _model.gameObject.SetActive(true);
                }
                else
                {
                    _rotation = strikeRotation;
                    _strikeDirection = direction;
                    bool sword = _weapon.Config.Type == AttackType.Melee;
                    _view._pose.Strike(sword ? 0.46f : 0.42f, sword ? 1.75f : 1.45f);
                }
                if (_sector)
                {
                    _sector.transform.SetPositionAndRotation(origin + Vector3.up * 0.035f, strikeRotation);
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

                if (_index == 0 && _view._pose)
                {
                    // Hold the strike pose while tracking the next aim independently.
                    _view._pose.Face(attacking ? _strikeDirection : _rotation * Vector3.forward);
                    return;
                }

                if (!_model || (_index > 0 && !attacking))
                    return;

                if (_index > 0 && _weapon.Config.Type == AttackType.Ranged)
                {
                    // Follow the player while keeping the direction captured at launch.
                    Vector3 origin = _view.transform.position + _originOffset;
                    _model.SetPositionAndRotation(origin + _rotation * Vector3.forward, _rotation);
                    return;
                }

                Vector3 offset = _index == 0
                    ? new Vector3(0.48f, 0.85f, 0.75f)
                    : new Vector3(-0.7f, 1.15f + 0.3f * _index, 0.48f);
                Quaternion rotation = _view._pose && _weapon.Config.Type == AttackType.Melee
                    ? _rotation * Quaternion.Euler(90f, 0f, 0f)
                    : _rotation;
                _model.SetPositionAndRotation(_view.transform.position + _rotation * offset, rotation);
            }

            public void Unbind()
            {
                _weapon.AttackPerformed -= OnAttack;
                if (_model)
                    Destroy(_model.gameObject);
                if (_mesh)
                    Destroy(_mesh);
                if (_sector)
                    Destroy(_sector);
            }

            private static Mesh CreateSector(WeaponConfig config, bool highlight)
            {
                const int segments = 36;
                var vertices = new Vector3[segments + 2 + (highlight ? segments + 1 : 0)];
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
                var mesh = new Mesh { name = "Strike sector", vertices = vertices, triangles = triangles };
                if (!highlight)
                    return mesh;

                // A tapered bright edge follows the exact damage sector.
                var strip = new int[segments * 6];
                var uv = new Vector2[vertices.Length];
                for (int i = 0; i <= segments; i++)
                {
                    int outer = i + 1;
                    int inner = outer + segments + 1;
                    float u = i / (float)segments;
                    float width = 0.19f * Mathf.Sin(u * Mathf.PI);
                    uv[outer] = new Vector2(u, 1f);
                    uv[inner] = new Vector2(u, 0f);
                    vertices[inner] = vertices[outer] * (1f - width) + Vector3.up * 0.012f;
                    if (i == segments)
                        break;
                    int t = i * 6;
                    strip[t] = inner;
                    strip[t + 1] = outer;
                    strip[t + 2] = outer + 1;
                    strip[t + 3] = inner;
                    strip[t + 4] = outer + 1;
                    strip[t + 5] = inner + 1;
                }
                mesh.vertices = vertices;
                mesh.uv = uv;
                mesh.subMeshCount = 2;
                mesh.SetTriangles(strip, 1);
                return mesh;
            }
        }
    }
}
