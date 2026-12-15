using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    [DisallowMultipleComponent]
    public sealed class MenuScreen : MonoBehaviour
    {
        [SerializeField] private Selectable _firstSelection;

        public void SwitchTo(MenuScreen next)
        {
            gameObject.SetActive(false);
            next.gameObject.SetActive(true);
            if (next._firstSelection)
                next._firstSelection.Select();
        }
    }
}
