using TMPro;
using UnityEngine;
using Zenject;

namespace SkyDuet.Shop
{
    // Attach to a GameObject with TMP_Text to display player's money.
    public class MoneyDisplay : MonoBehaviour
    {
        [Header("UI")] public TMP_Text Text;
        [Header("Format")] public string Prefix = "MONEY"; // label on the left
        public string Suffix = "$"; // currency symbol on the right
        public bool UseThousandsSeparator = true;

        private ShopService _shop;

        [Inject]
        public void Construct(ShopService shop)
        {
            _shop = shop;
        }

        private void Awake()
        {
            if (Text == null) Text = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            Hook();
            Refresh();
        }

        private void OnDisable()
        {
            Unhook();
        }

        private void Hook()
        {
            if (_shop != null) _shop.OnMoneyChanged += Refresh;
        }

        private void Unhook()
        {
            if (_shop != null) _shop.OnMoneyChanged -= Refresh;
        }

        private void Refresh()
        {
            if (Text == null || _shop == null) return;
            int money = _shop.Money;
            string num = UseThousandsSeparator ? money.ToString("N0") : money.ToString();
            if (!string.IsNullOrEmpty(Prefix))
                Text.text = $"{Prefix} {num}{Suffix}";
            else
                Text.text = $"{num}{Suffix}";
        }
    }
}
