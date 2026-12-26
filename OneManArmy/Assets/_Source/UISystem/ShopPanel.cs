using UnityEngine;
using WeaponSystem;

namespace UISystem
{
    public sealed class ShopPanel : RunPanel
    {
        [SerializeField] private ChoiceList _equipment;
        [SerializeField] private ChoiceList _offers;
        [SerializeField] private PanelAction _buy;
        [SerializeField] private PanelAction _sell;
        [SerializeField] private PanelAction _replace;

        public ChoiceList Equipment => _equipment;
        public ChoiceList Offers => _offers;
        public PanelAction Buy => _buy;
        public PanelAction Sell => _sell;
        public PanelAction Replace => _replace;

        public static string Stats(int damage, float interval, float range) =>
            $"Урон {damage}     Интервал {interval:0.##} с     Дальность {range:0.##} м";

        public void ShowOffer(int index, WeaponConfig config, bool sold, bool selected, bool affordable)
        {
            _offers.Set(index, config.DisplayName, Stats(config.Damage, config.Interval, config.Range),
                sold ? "Продано" : $"{config.Price} зол.", selected,
                sold ? ChoiceState.Owned : affordable ? ChoiceState.Ready : ChoiceState.Locked);
        }
    }
}
