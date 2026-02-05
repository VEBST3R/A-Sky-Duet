using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SkyDuet.Shop
{
    // Represents one plane entry/card matching the provided hierarchy:
    // ShopPosition/
    //   - Background (unused here)
    //   - Plane (Image)
    //   - Info/
    //       - PriceText
    //   - BuyButton
    public class ShopPlaneCell : MonoBehaviour
    {
        [Header("UI Refs")]
        public Image PlaneImage;
        public TMP_Text PriceText;
        public Button BuyButton;
        public Button SelectButton; // optional dedicated Select button
        [Header("Selected Visual")]
        [Tooltip("Pre-placed object (e.g., badge) shown instead of the button when this plane is selected")] public GameObject SelectedMarker;

        [Header("Styling")]
        public Color SelectedOutlineColor = Color.yellow;
        public Outline SelectedOutline; // optional highlight outline

        [Header("Formatting")]
        public bool UseThousandsSeparator = true;
        public Color PriceAffordableColor = new Color(0.2f, 0.8f, 0.2f);
        public Color PriceUnaffordableColor = new Color(0.9f, 0.3f, 0.3f);
        public Color PriceOwnedColor = new Color(0.7f, 0.7f, 0.7f);

        private PlaneData _plane;
        private ShopService _shop;

        public void Init(PlaneData plane, ShopService shop, PlaneStatsConfig statsConfig)
        {
            _plane = plane;
            _shop = shop;
            AutoBindIfMissing();
            Hook();
            Refresh();
        }

        // Backward-compatible overload (statsConfig optional)
        public void Init(PlaneData plane, ShopService shop)
        {
            Init(plane, shop, null);
        }

        private void OnDestroy()
        {
            Unhook();
        }

        private void AutoBindIfMissing()
        {
            // Try to find UI refs by name if not assigned
            if (!PlaneImage)
            {
                PlaneImage = transform.Find("Plane")?.GetComponent<UnityEngine.UI.Image>();
                if (!PlaneImage)
                {
                    // Fallback: search any Image named like plane/icon/art
                    var imgs = GetComponentsInChildren<Image>(true);
                    foreach (var img in imgs)
                    {
                        var n = img.gameObject.name.ToLowerInvariant();
                        if (n.Contains("plane") || n.Contains("icon") || n.Contains("art") || n.Contains("sprite"))
                        {
                            PlaneImage = img;
                            break;
                        }
                    }
                }
            }

            // Find an "Info" container by name (deep)
            Transform info = transform.Find("Info");
            if (!info)
            {
                var all = GetComponentsInChildren<Transform>(true);
                foreach (var tr in all)
                {
                    if (tr == transform) continue;
                    var n = tr.name.ToLowerInvariant();
                    if (n == "info" || n.Contains("info") || n.Contains("stats"))
                    {
                        info = tr;
                        break;
                    }
                }
            }
            if (info)
            {
                if (!PriceText) PriceText = info.Find("PriceText")?.GetComponent<TMPro.TMP_Text>();
            }
            if (!BuyButton)
            {
                var btnTr = transform.Find("BuyButton");
                if (btnTr) BuyButton = btnTr.GetComponent<UnityEngine.UI.Button>();
            }
            if (!SelectButton)
            {
                var sTr = transform.Find("SelectButton");
                if (sTr) SelectButton = sTr.GetComponent<UnityEngine.UI.Button>();
                if (!SelectButton)
                {
                    // Fallback: find any button whose name contains 'select'
                    var allBtns = GetComponentsInChildren<Button>(true);
                    foreach (var b in allBtns)
                    {
                        var n = b.gameObject.name.ToLowerInvariant();
                        if (n.Contains("select")) { SelectButton = b; break; }
                    }
                }
            }
            // No explicit BuyButtonLabel field; we'll fetch the label directly when needed
            if (!SelectedMarker)
            {
                // Common names for selected badge overlay
                var tr = transform.Find("Selected") ?? transform.Find("SelectedBadge") ?? transform.Find("SelectedOverlay");
                if (tr) SelectedMarker = tr.gameObject;
            }

            // Fallback: global name scan for common patterns (case-insensitive)
            if (!PriceText)
            {
                var texts = GetComponentsInChildren<TMP_Text>(true);
                foreach (var t in texts)
                {
                    var n = t.gameObject.name.ToLowerInvariant();
                    if (!PriceText && (n.Contains("price") || n.Contains("cost") || n.Contains("coin") || n.Contains("money") || n.Contains("amount"))) PriceText = t;
                }
            }
            if (!BuyButton)
            {
                BuyButton = GetComponentInChildren<Button>(true);
            }

            if (!PriceText)
            {
                Debug.LogWarning($"[ShopPlaneCell] PriceText not found under '{name}'. Ensure a TMP_Text named 'PriceText' or containing 'price/cost/coin/money/amount' exists.", this);
            }
        }

        private void Hook()
        {
            if (BuyButton) BuyButton.onClick.AddListener(OnAction);
            if (SelectButton) SelectButton.onClick.AddListener(OnSelect);
            if (_shop != null)
            {
                _shop.OnMoneyChanged += Refresh;
                _shop.OnPlaneUnlocked += OnPlaneChanged;
                _shop.OnPlaneSelected += OnPlaneChanged;
            }
        }

        private void Unhook()
        {
            if (BuyButton) BuyButton.onClick.RemoveListener(OnAction);
            if (SelectButton) SelectButton.onClick.RemoveListener(OnSelect);
            if (_shop != null)
            {
                _shop.OnMoneyChanged -= Refresh;
                _shop.OnPlaneUnlocked -= OnPlaneChanged;
                _shop.OnPlaneSelected -= OnPlaneChanged;
            }
        }

        private void OnPlaneChanged(string planeId)
        {
            if (_plane != null && planeId == _plane.PlaneID) Refresh();
            else if (_plane != null && planeId == _shop.SelectedPlaneID) Refresh();
        }

        private void OnAction()
        {
            if (_plane == null || _shop == null) return;
            bool unlocked = _shop.IsUnlocked(_plane.PlaneID);
            bool selected = _shop.SelectedPlaneID == _plane.PlaneID;
            if (!unlocked)
            {
                if (_shop.Buy(_plane)) Refresh();
            }
            else if (!selected)
            {
                if (_shop.Select(_plane)) Refresh();
            }
        }

        private void OnSelect()
        {
            if (_plane == null || _shop == null) return;
            bool unlocked = _shop.IsUnlocked(_plane.PlaneID);
            bool selected = _shop.SelectedPlaneID == _plane.PlaneID;
            if (unlocked && !selected)
            {
                if (_shop.Select(_plane)) Refresh();
            }
        }

        public void Refresh()
        {
            if (_plane == null || _shop == null) return;
            if (PlaneImage) PlaneImage.sprite = _plane.ShopSprite;
            // Stats UI removed
            bool unlocked = _shop.IsUnlocked(_plane.PlaneID);
            bool selected = _shop.SelectedPlaneID == _plane.PlaneID;

            if (PriceText)
            {
                if (!unlocked)
                {
                    string p = FormatMoney(_plane.Price) + "$";
                    PriceText.text = _plane.Price > 0 ? p : "FREE";
                    PriceText.color = _shop.CanAfford(_plane) ? PriceAffordableColor : PriceUnaffordableColor;
                }
                else
                {
                    PriceText.text = selected ? "SELECTED" : "OWNED";
                    PriceText.color = PriceOwnedColor;
                }
            }
            // Do not display player's global balance on the card; it's shown in a separate UI widget

            // Selected marker
            if (SelectedMarker) SelectedMarker.SetActive(selected);

            // Prefer dedicated Select button if present; otherwise keep single-button fallback
            if (SelectButton)
            {
                // Buy button only relevant while locked
                if (BuyButton)
                {
                    BuyButton.gameObject.SetActive(!unlocked);
                    if (!unlocked)
                    {
                        var buyTxt = BuyButton.GetComponentInChildren<TMP_Text>();
                        if (buyTxt) buyTxt.text = "Buy";
                        BuyButton.interactable = _shop.CanAfford(_plane);
                    }
                }

                // Select button visible only when unlocked and not already selected
                SelectButton.gameObject.SetActive(unlocked && !selected);
                var selTxt = SelectButton.GetComponentInChildren<TMP_Text>();
                if (selTxt) selTxt.text = "Select";
                SelectButton.interactable = unlocked && !selected;
            }
            else if (BuyButton)
            {
                // Fallback: single button with dynamic role (Buy or Select)
                BuyButton.gameObject.SetActive(!selected); // hide button when selected
                if (!selected)
                {
                    var txt = BuyButton.GetComponentInChildren<TMP_Text>();
                    if (!unlocked)
                    {
                        if (txt) txt.text = "Buy";
                        BuyButton.interactable = _shop.CanAfford(_plane);
                    }
                    else
                    {
                        if (txt) txt.text = "Select";
                        BuyButton.interactable = true;
                    }
                }
            }
            if (SelectedOutline)
            {
                SelectedOutline.enabled = selected;
                if (selected) SelectedOutline.effectColor = SelectedOutlineColor;
            }
        }

        private string FormatMoney(int amount)
        {
            return UseThousandsSeparator ? amount.ToString("N0") : amount.ToString();
        }

        // Removed legacy local stats calculation; using PlaneStatsCalculator with PlaneStatsConfig
    }
}
