using System.IO;
using UnityEngine;

namespace SkyDuet.Shop
{
    // Handles load/save of player profile (persistent progress)
    public class ProfileService
    {
        public PlayerProfile Profile { get; private set; }
        private readonly string _path;

        public ProfileService()
        {
            _path = Path.Combine(Application.persistentDataPath, "player_profile.json");
            LoadOrCreate();
        }

        private void LoadOrCreate()
        {
            if (File.Exists(_path))
            {
                try
                {
                    var json = File.ReadAllText(_path);
                    Profile = JsonUtility.FromJson<PlayerProfile>(json);
                }
                catch
                {
                    Profile = new PlayerProfile();
                }
            }
            else
            {
                Profile = new PlayerProfile();
            }

            if (Profile == null) Profile = new PlayerProfile();
        }

        public void Save()
        {
            try
            {
                var json = JsonUtility.ToJson(Profile, true);
                File.WriteAllText(_path, json);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ProfileService] Save failed: {ex.Message}");
            }
        }

        // Developer utility: clear save file and reset profile in memory
        public void DeleteSave()
        {
            try
            {
                if (File.Exists(_path)) File.Delete(_path);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ProfileService] DeleteSave failed: {ex.Message}");
            }

            Profile = new PlayerProfile();
            // Do not save immediately; let services apply defaults then save
        }
    }
}
