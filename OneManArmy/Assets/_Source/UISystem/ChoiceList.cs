using System;
using System.Collections.Generic;
using UnityEngine;

namespace UISystem
{
    // The artist edits a single card and its layout in the containing screen prefab.
    public sealed class ChoiceList : MonoBehaviour
    {
        [SerializeField] private ChoiceCard _template;
        private readonly List<ChoiceCard> _cards = new();

        public void Bind(int count, Action<int> select)
        {
            if (_cards.Count == 0) _cards.Add(_template);
            while (_cards.Count < count)
                _cards.Add(Instantiate(_template, _template.transform.parent));

            for (int i = 0; i < _cards.Count; i++)
            {
                _cards[i].Bind(i, select);
                _cards[i].gameObject.SetActive(i < count);
            }
        }

        public void Set(int index, string title, string details, string status, bool selected,
            ChoiceState state = ChoiceState.Ready) =>
            _cards[index].Display(title, details, status, selected, state);
    }
}
