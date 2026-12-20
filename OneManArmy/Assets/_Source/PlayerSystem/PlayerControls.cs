using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PlayerSystem
{
    public sealed class PlayerControls : IDisposable
    {
        private readonly InputActionMap _map = new("Combat");
        private readonly InputAction _move;
        private readonly InputAction _aim;
        private readonly InputAction _cursor;
        private readonly InputAction _returnToMenu;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private readonly InputAction _restart;
        private readonly InputAction _invulnerability;
#endif

        public PlayerControls()
        {
            _move = _map.AddAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _aim = _map.AddAction("Manual aim", InputActionType.Button, "<Mouse>/leftButton");
            _cursor = _map.AddAction("Cursor", InputActionType.Value, "<Mouse>/position");
            _returnToMenu = _map.AddAction("Return to menu", InputActionType.Button, "<Keyboard>/escape");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _restart = _map.AddAction("Restart", InputActionType.Button, "<Keyboard>/r");
            _invulnerability = _map.AddAction("Invulnerability", InputActionType.Button, "<Keyboard>/f1");
#endif
            _map.Enable();
        }

        public Vector2 Movement => _move.ReadValue<Vector2>();
        public Vector2? Cursor => _aim.IsPressed() ? _cursor.ReadValue<Vector2>() : null;
        public bool ReturnToMenuPressed => _returnToMenu.WasPressedThisFrame();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool RestartPressed => _restart.WasPressedThisFrame();
        public bool InvulnerabilityPressed => _invulnerability.WasPressedThisFrame();
#endif

        public void Dispose() => _map.Dispose();
    }
}
