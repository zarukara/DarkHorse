using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    public enum ChoiceState { Ready, Locked, Owned }

    [DisallowMultipleComponent]
    public sealed class ChoiceCard : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _details;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Image _marker;
        [SerializeField] private Color _ready;
        [SerializeField] private Color _locked;
        [SerializeField] private Color _owned;
        [SerializeField] private Color _selected;

        private Action<int> _select;
        private int _index;

        public void Bind(int index, Action<int> select)
        {
            _index = index;
            _select = select;
        }

        public void Display(string title, string details, string status, bool selected, ChoiceState state)
        {
            _title.text = title;
            _details.text = details;
            _status.text = status;
            _status.color = state == ChoiceState.Owned ? _owned :
                state == ChoiceState.Locked ? _locked : _ready;
            _marker.color = selected ? _selected : _status.color;
            _marker.gameObject.SetActive(selected);
            _title.color = selected ? _selected : state == ChoiceState.Locked ? _locked : Color.white;
        }

        private void OnEnable() => _button.onClick.AddListener(Choose);
        private void OnDisable() => _button.onClick.RemoveListener(Choose);
        private void Choose() => _select?.Invoke(_index);
    }
}
