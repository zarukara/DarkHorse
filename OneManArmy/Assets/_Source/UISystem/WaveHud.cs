using TMPro;
using UnityEngine;

namespace UISystem
{
    [DisallowMultipleComponent]
    public sealed class WaveHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text _timer;
        [SerializeField] private GameObject _completionMessage;
        [SerializeField, Min(0.1f)] private float _messageDuration = 3f;

        private int _displayedSeconds = -1;

        public void ResetView(int seconds)
        {
            CancelInvoke(nameof(HideCompletion));
            HideCompletion();
            SetTime(seconds);
        }

        public void SetTime(int seconds)
        {
            if (_displayedSeconds == seconds)
                return;

            _displayedSeconds = seconds;
            _timer.SetText("{0:00}:{1:00}", seconds / 60, seconds % 60);
        }

        public void ShowCompletion()
        {
            _completionMessage.SetActive(true);
            Invoke(nameof(HideCompletion), _messageDuration);
        }

        private void HideCompletion() => _completionMessage.SetActive(false);
    }
}
