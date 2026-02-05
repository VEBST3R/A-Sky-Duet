using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;
using Beebyte.Obfuscator;
using SkyDuet.Core.Game;
using SkyDuet.Shop;

namespace SkyDuet.Core.Achievements
{
    [Serializable]
    public class RuntimeAchievement
    {
        public AchievementDefinition Def;
        public int Progress; // обчислений прогрес за метрикою
        public bool Unlocked;
    }

    public interface IAchievementsStorage
    {
        void Save(string key, int value);
        int Load(string key, int defaultValue = 0);
        void SaveFlag(string key, bool value);
        bool LoadFlag(string key, bool defaultValue = false);
    }

    public class PlayerPrefsAchievementsStorage : IAchievementsStorage
    {
        public void Save(string key, int value) => PlayerPrefs.SetInt(key, value);
        public int Load(string key, int defaultValue = 0) => PlayerPrefs.GetInt(key, defaultValue);
        public void SaveFlag(string key, bool value) => PlayerPrefs.SetInt(key, value ? 1 : 0);
        public bool LoadFlag(string key, bool defaultValue = false) => PlayerPrefs.GetInt(key, defaultValue ? 1 : 0) == 1;
    }

    [DoNotObfuscate]
    public class AchievementsService : IInitializable, IDisposable
    {
        private readonly ScoreService _score;
        private readonly IAchievementsStorage _storage;

        public event Action<RuntimeAchievement> OnUnlocked;
        public IReadOnlyList<RuntimeAchievement> All => _achievements;

        private readonly List<RuntimeAchievement> _achievements = new();
        private int _totalDeaths;
        private int _totalScore; // збережена сума всіх попередніх забігів

        [Inject]
        public AchievementsService([InjectOptional] ScoreService score, IAchievementsStorage storage = null)
        {
            _score = score;
            _storage = storage ?? new PlayerPrefsAchievementsStorage();
        }

        public void Initialize()
        {
            LoadState();
            // Subscribe
            if (_score != null) _score.OnScoreChanged += HandleScoreChanged;
            GameOverService.OnGlobalGameOver += HandleDeath;
            // Початкова переоцінка прогресу
            ReevaluateAll();
        }

        public void Dispose()
        {
            if (_score != null) _score.OnScoreChanged -= HandleScoreChanged;
            GameOverService.OnGlobalGameOver -= HandleDeath;
        }

        private void HandleScoreChanged(int score)
        {
            // Переоцінка прогресу по всіх ачивках, які базуються на TotalScore (рахуємо тотал + поточний забіг)
            foreach (var a in _achievements)
            {
                if (a.Unlocked) continue;
                if (a.Def == null) continue;
                if (a.Def.Metric != AchievementMetric.TotalScore) continue;
                a.Progress = GetProgressFor(a.Def);
                if (a.Progress >= a.Def.Threshold) Unlock(a);
            }
        }

        private void HandleDeath()
        {
            _totalDeaths++;
            _storage.Save("achievements.totalDeaths", _totalDeaths);
            // Додаємо очки поточного забігу до сумарних
            int runScore = _score != null ? Mathf.Max(0, _score.Score) : 0;
            if (runScore > 0)
            {
                _totalScore = Mathf.Max(0, _totalScore) + runScore;
                _storage.Save("achievements.totalScore", _totalScore);
            }
            foreach (var a in _achievements)
            {
                if (a.Unlocked) continue;
                if (a.Def == null) continue;
                if (a.Def.Metric != AchievementMetric.TotalDeaths && a.Def.Metric != AchievementMetric.TotalScore) continue;
                a.Progress = GetProgressFor(a.Def);
                if (a.Progress >= a.Def.Threshold) Unlock(a);
            }
        }

        private void Unlock(RuntimeAchievement a)
        {
            a.Unlocked = true;
            _storage.SaveFlag($"achievements.{a.Def.Id}.unlocked", true);
            OnUnlocked?.Invoke(a);
        }

        public void RegisterDefinition(AchievementDefinition def)
        {
            if (def == null || string.IsNullOrEmpty(def.Id)) return;
            if (_achievements.Exists(x => x.Def != null && x.Def.Id == def.Id)) return;
            var ra = new RuntimeAchievement
            {
                Def = def,
                Unlocked = _storage.LoadFlag($"achievements.{def.Id}.unlocked", false),
                Progress = GetProgressFor(def)
            };
            _achievements.Add(ra);
            // Якщо вже досягли — одразу розблокувати
            if (!ra.Unlocked && ra.Progress >= def.Threshold)
            {
                Unlock(ra);
            }
        }

        public void RegisterDefinitions(IEnumerable<AchievementDefinition> defs)
        {
            if (defs == null) return;
            foreach (var d in defs) RegisterDefinition(d);
        }

        private void LoadState()
        {
            _totalDeaths = _storage.Load("achievements.totalDeaths", 0);
            _totalScore = _storage.Load("achievements.totalScore", 0);
        }

        public int GetProgressFor(AchievementDefinition def)
        {
            switch (def.Metric)
            {
                case AchievementMetric.TotalScore:
                    // Поточний прогрес = збережений тотал + очки поточного забігу (щоб можна було розблокувати під час забігу)
                    int saved = _storage.Load("achievements.totalScore", 0);
                    int currentRun = _score != null ? Mathf.Max(0, _score.Score) : 0;
                    return Mathf.Max(_totalScore, saved) + currentRun;
                case AchievementMetric.TotalDeaths:
                    return Mathf.Max(_totalDeaths, _storage.Load("achievements.totalDeaths", 0));
                case AchievementMetric.PlanesOwned:
                    try
                    {
                        // Прочитати кількість куплених/розблокованих літаків через ProfileService
                        var profile = new ProfileService();
                        return profile?.Profile?.UnlockedPlaneIDs?.Count ?? 0;
                    }
                    catch { return 0; }
                default:
                    return 0;
            }
        }

        private void ReevaluateAll()
        {
            foreach (var a in _achievements)
            {
                if (a.Def == null) continue;
                a.Progress = GetProgressFor(a.Def);
                if (!a.Unlocked && a.Progress >= a.Def.Threshold) Unlock(a);
            }
        }
    }
}
