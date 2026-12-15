using TMPro;
using UnityEngine;

namespace UISystem
{
    [RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class VersionLabel : MonoBehaviour
    {
        private void Awake()
        {
            GetComponent<TextMeshProUGUI>().text = $"v{Application.version}";
        }
    }
}
