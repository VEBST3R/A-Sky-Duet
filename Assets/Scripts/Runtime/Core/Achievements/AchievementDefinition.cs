using UnityEngine;
using Beebyte.Obfuscator;

namespace SkyDuet.Core.Achievements
{
    public enum AchievementMetric
    {
        TotalScore,    // сума очок за весь час
        TotalDeaths,   // загальна кількість смертей
        PlanesOwned    // кількість куплених літаків
    }

    [CreateAssetMenu(fileName = "Achievement", menuName = "SkyDuet/Achievement", order = 10)]
    [DoNotObfuscate]
    public class AchievementDefinition : ScriptableObject
    {
        public string Id;
        public string Title;
        [TextArea] public string Description;
        public Sprite Icon;
        public AchievementMetric Metric = AchievementMetric.TotalScore;
        public int Threshold = 1;
    }
}
