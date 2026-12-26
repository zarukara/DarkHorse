using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    [DisallowMultipleComponent]
    public class RunPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text[] _values;
        [SerializeField] private Button _primary;
        [SerializeField] private Button _menu;

        private Action _onPrimary;
        private Action _onMenu;
        private int _openedFrame;

        public void Show(Action primary, string[] values, Action menu = null)
        {
            SetValues(values);

            _openedFrame = Time.frameCount;
            _onPrimary = primary;
            _onMenu = menu;
            gameObject.SetActive(true);
            _primary.Select();
        }

        public void SetValues(params string[] values)
        {
            for (int i = 0; i < values.Length; i++)
                _values[i].text = values[i];
        }

        protected void OnEnable()
        {
            _primary.onClick.AddListener(Continue);
            if (_menu) _menu.onClick.AddListener(Leave);
        }

        protected void OnDisable()
        {
            _primary.onClick.RemoveListener(Continue);
            if (_menu) _menu.onClick.RemoveListener(Leave);
            _onPrimary = null;
            _onMenu = null;
        }

        private void Continue()
        {
            if (Time.frameCount != _openedFrame)
                _onPrimary?.Invoke();
        }

        private void Leave()
        {
            if (Time.frameCount != _openedFrame)
                _onMenu?.Invoke();
        }
    }
}
