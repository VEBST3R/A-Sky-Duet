using SkyDuet.Shop;
using UnityEngine;
using Zenject;
using Beebyte.Obfuscator;

namespace SkyDuet.Audio
{
    [DoNotObfuscate]
    public class ShopAudio : MonoBehaviour
    {
        public AudioClip PurchaseClip;
        public AudioClip SelectClip;
        public float PurchaseVolume = 1f;
        public float SelectVolume = 0.9f;

        private ShopService _shop;

        [Inject]
        public void Construct(ShopService shop)
        {
            _shop = shop;
        }

        private void OnEnable()
        {
            if (_shop != null)
            {
                _shop.OnPlaneUnlocked += HandleUnlocked;
                _shop.OnPlaneSelected += HandleSelected;
            }
        }

        private void OnDisable()
        {
            if (_shop != null)
            {
                _shop.OnPlaneUnlocked -= HandleUnlocked;
                _shop.OnPlaneSelected -= HandleSelected;
            }
        }

        private void HandleUnlocked(string planeId)
        {
            if (AudioService.Instance != null && PurchaseClip != null)
                AudioService.Instance.PlaySfx(PurchaseClip, PurchaseVolume, 1f);
        }

        private void HandleSelected(string planeId)
        {
            if (AudioService.Instance != null && SelectClip != null)
                AudioService.Instance.PlaySfx(SelectClip, SelectVolume, 1f);
        }
    }
}
