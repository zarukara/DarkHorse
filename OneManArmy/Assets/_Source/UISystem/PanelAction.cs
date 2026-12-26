using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    public sealed class PanelAction : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _label;
        private Action _action;
        private int _pressedFrame = -1;

        public void Set(string label, bool available, Action action)
        {
            _label.text = label;
            _button.interactable = available;
            _action = action;
        }

        private void OnEnable() => _button.onClick.AddListener(Execute);

        private void OnDisable()
        {
            _button.onClick.RemoveListener(Execute);
            _action = null;
        }

        private void Execute()
        {
            if (!_button.interactable || Time.frameCount == _pressedFrame) return;
            _pressedFrame = Time.frameCount;
            _action?.Invoke();
        }
    }
}
