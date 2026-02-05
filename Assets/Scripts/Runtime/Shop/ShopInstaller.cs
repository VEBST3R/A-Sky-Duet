using UnityEngine;
using Zenject;
using Beebyte.Obfuscator;

namespace SkyDuet.Shop
{
    // Attach in menu scene to provide shop/profile services
    [DoNotObfuscate]
    public class ShopInstaller : MonoInstaller
    {
        [SerializeField] private PlaneDatabase _planeDatabase;
        [SerializeField] private PlaneStatsConfig _planeStatsConfig;
        [Header("Debug / Reset")]
        [Tooltip("If enabled, clears player profile on scene load (useful during development)")]
        [SerializeField] private bool _resetProfileOnPlay = false;

        public override void InstallBindings()
        {
            var profile = new ProfileService();
            if (_resetProfileOnPlay)
            {
                profile.DeleteSave();
            }
            Container.Bind<ProfileService>().FromInstance(profile).AsSingle();

            Container.Bind<PlaneDatabase>().FromInstance(_planeDatabase).AsSingle();
            Container.Bind<PlaneStatsConfig>().FromInstance(_planeStatsConfig).AsSingle();
            Container.Bind<ShopService>().AsSingle();
        }
    }
}
