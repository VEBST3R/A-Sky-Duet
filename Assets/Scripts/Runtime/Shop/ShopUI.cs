using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SkyDuet.Shop
{
    // Simple cycling shop UI; attach to a root panel in menu scene.
    public class ShopUI : MonoBehaviour
    {
        [Header("Refs")] public Image PlaneImage;
        public TMP_Text NameText;
        public TMP_Text StatsText;
        public TMP_Text PriceText;
        public TMP_Text MoneyText;
        public Button BuyButton;
        public Button SelectButton;
        public Button PrevButton;
        public Button NextButton;
        [Header("Formatting")]
        public bool UseThousandsSeparator = true;
        public Color PriceAffordableColor = new Color(0.2f, 0.8f, 0.2f);
        public Color PriceUnaffordableColor = new Color(0.9f, 0.3f, 0.3f);
        public Color PriceOwnedColor = new Color(0.7f, 0.7f, 0.7f);

        private ShopService _shop;
        private PlaneStatsConfig _statsConfig;
        private int _index;

        public void Construct(ShopService shop, PlaneStatsConfig statsConfig)
        {
            _shop = shop;
            _statsConfig = statsConfig;
        }

        private void Awake()
        {
            // Try naive scene lookup if not injected
            if (_shop == null)
            {
                var ctx = FindFirstObjectByType<Zenject.SceneContext>();
                if (ctx != null) ctx.Container.InjectGameObject(gameObject);
            }
        }

        private void OnEnable()
        {
            Hook();
            RefreshAll();
        }

        private void OnDisable()
        {
            Unhook();
        }

        private void Hook()
        {
            if (PrevButton) PrevButton.onClick.AddListener(Prev);
            if (NextButton) NextButton.onClick.AddListener(Next);
            if (BuyButton) BuyButton.onClick.AddListener(Buy);
            if (SelectButton) SelectButton.onClick.AddListener(Select);
            if (_shop != null)
            {
                _shop.OnMoneyChanged += RefreshMoney;
                _shop.OnPlaneUnlocked += OnPlaneChanged;
                _shop.OnPlaneSelected += OnPlaneChanged;
            }
        }

        private void Unhook()
        {
            if (PrevButton) PrevButton.onClick.RemoveListener(Prev);
            if (NextButton) NextButton.onClick.RemoveListener(Next);
            if (BuyButton) BuyButton.onClick.RemoveListener(Buy);
            if (SelectButton) SelectButton.onClick.RemoveListener(Select);
            if (_shop != null)
            {
                _shop.OnMoneyChanged -= RefreshMoney;
                _shop.OnPlaneUnlocked -= OnPlaneChanged;
                _shop.OnPlaneSelected -= OnPlaneChanged;
            }
        }

        private void OnPlaneChanged(string _)
        {
            RefreshCurrent();
        }

        private void Prev() { Cycle(-1); }
        private void Next() { Cycle(+1); }
        private void Cycle(int dir)
        {
            if (_shop == null || _shop.AllPlanes.Count == 0) return;
            _index = (_index + dir + _shop.AllPlanes.Count) % _shop.AllPlanes.Count;
            RefreshCurrent();
        }

        private void Buy()
        {
            var p = CurrentPlane();
            if (p == null) return;
            if (_shop.Buy(p)) RefreshCurrent();
        }

        private void Select()
        {
            var p = CurrentPlane();
            if (p == null) return;
            if (_shop.Select(p)) RefreshCurrent();
        }

        private Shop.PlaneData CurrentPlane()
        {
            if (_shop == null || _shop.AllPlanes.Count == 0) return null;
            _index = Mathf.Clamp(_index, 0, _shop.AllPlanes.Count - 1);
            return _shop.AllPlanes[_index];
        }

        private void RefreshAll()
        {
            RefreshMoney();
            RefreshCurrent();
        }

        private void RefreshMoney()
        {
            if (MoneyText != null && _shop != null)
            {
                var num = UseThousandsSeparator ? _shop.Money.ToString("N0") : _shop.Money.ToString();
                MoneyText.text = num + "$";
            }
        }

        private void RefreshCurrent()
        {
            var p = CurrentPlane();
            if (p == null) return;

            if (PlaneImage) PlaneImage.sprite = p.ShopSprite;
            if (NameText) NameText.text = p.DisplayName;
            bool unlocked = _shop.IsUnlocked(p.PlaneID);
            bool selected = _shop.SelectedPlaneID == p.PlaneID;

            if (PriceText)
            {
                if (!unlocked)
                {
                    string priceStr = p.Price > 0 ? (UseThousandsSeparator ? p.Price.ToString("N0") : p.Price.ToString()) + "$" : "FREE";
                    PriceText.text = priceStr;
                    PriceText.color = _shop.CanAfford(p) ? PriceAffordableColor : PriceUnaffordableColor;
                }
                else
                {
                    PriceText.text = selected ? "SELECTED" : "OWNED";
                    PriceText.color = PriceOwnedColor;
                }
            }

            if (StatsText)
            {
                var stats = PlaneStatsCalculator.GetStats(p, _statsConfig);
                StatsText.text = $"SPEED: {stats.Speed}\n" +
                                 $"OVERHEAT: {stats.Overheat}\n" +
                                 $"DURABILITY: {stats.Durability}";
            }

            // Mutual exclusivity: only one button visible at a time
            if (BuyButton) BuyButton.gameObject.SetActive(!unlocked);
            if (BuyButton) BuyButton.interactable = !unlocked && _shop.CanAfford(p);
            if (SelectButton)
            {
                SelectButton.gameObject.SetActive(unlocked && !selected);
                SelectButton.interactable = unlocked && !selected;
                var label = SelectButton.GetComponentInChildren<TMPro.TMP_Text>();
                if (label) label.text = "Select";
            }
        }

        private string FormatMoney(int amount)
        {
            return UseThousandsSeparator ? amount.ToString("N0") : amount.ToString();
        }
    }
}
