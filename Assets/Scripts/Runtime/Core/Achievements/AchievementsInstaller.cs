using UnityEngine;
using Zenject;
using Beebyte.Obfuscator;
using UnityEngine.Scripting;

namespace SkyDuet.Core.Achievements
{
    // Use this installer in scenes where you show achievements UI but don't include the main GameInstaller
    [DoNotObfuscate]
    [Preserve]
    public class AchievementsInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            Container.Bind<IAchievementsStorage>().To<PlayerPrefsAchievementsStorage>().AsSingle();
            Container.BindInterfacesAndSelfTo<AchievementsService>().AsSingle().NonLazy();
        }
    }
}
