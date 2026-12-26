using TMPro;
using UnityEngine;

namespace UISystem
{
    public sealed class CharacterPanel : RunPanel
    {
        [SerializeField] private ChoiceList[] _branches;
        [SerializeField] private TMP_Text[] _headings;
        [SerializeField] private PanelAction _learn;

        public PanelAction Learn => _learn;
        public ChoiceList Branch(int index) => _branches[index];
        public void SetHeading(int index, string title) => _headings[index].text = title;
    }
}
