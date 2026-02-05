using System;
using System.Collections.Generic;

namespace SkyDuet.Shop
{
    [Serializable]
    public class PlayerProfile
    {
        public int Money = 0;
        public List<string> UnlockedPlaneIDs = new();
        public string SelectedPlaneID = string.Empty;

        public bool IsUnlocked(string planeId) => UnlockedPlaneIDs.Contains(planeId);
    }
}
