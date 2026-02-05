using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SkyDuet.Shop
{
    public class ShopService
    {
        public event Action OnMoneyChanged;
        public event Action<string> OnPlaneUnlocked; // planeID
        public event Action<string> OnPlaneSelected; // planeID

        private readonly ProfileService _profile;
        private readonly PlaneDatabase _planeDatabase;
        private readonly List<PlaneData> _planes = new();
        public IReadOnlyList<PlaneData> AllPlanes => _planes;

        public ShopService(ProfileService profile, PlaneDatabase planeDatabase)
        {
            _profile = profile;
            _planeDatabase = planeDatabase;
            LoadPlanes();
            EnsureDefaults();
        }

        private void LoadPlanes()
        {
            _planes.Clear();
            _planes.AddRange(_planeDatabase.Planes.OrderBy(p => p.Price));
        }

        private void EnsureDefaults()
        {
            // Unlock all defaults
            foreach (var p in _planes)
            {
                if (p.IsDefault && !_profile.Profile.IsUnlocked(p.PlaneID))
                {
                    _profile.Profile.UnlockedPlaneIDs.Add(p.PlaneID);
                    if (string.IsNullOrEmpty(_profile.Profile.SelectedPlaneID))
                        _profile.Profile.SelectedPlaneID = p.PlaneID;
                }
            }
            _profile.Save();
        }

        public int Money => _profile.Profile.Money;
        public string SelectedPlaneID => _profile.Profile.SelectedPlaneID;
        public PlaneData SelectedPlane => _planes.FirstOrDefault(p => p.PlaneID == SelectedPlaneID);

        public bool IsUnlocked(string planeId) => _profile.Profile.IsUnlocked(planeId);
        public bool CanAfford(PlaneData p) => p != null && Money >= p.Price;

        public bool Buy(PlaneData p)
        {
            if (p == null) return false;
            if (IsUnlocked(p.PlaneID)) return false;
            if (!CanAfford(p)) return false;
            _profile.Profile.Money -= p.Price;
            _profile.Profile.UnlockedPlaneIDs.Add(p.PlaneID);
            _profile.Save();
            OnMoneyChanged?.Invoke();
            OnPlaneUnlocked?.Invoke(p.PlaneID);
            return true;
        }

        public bool Select(PlaneData p)
        {
            if (p == null) return false;
            if (!IsUnlocked(p.PlaneID)) return false;
            if (_profile.Profile.SelectedPlaneID == p.PlaneID) return false;
            _profile.Profile.SelectedPlaneID = p.PlaneID;
            _profile.Save();
            OnPlaneSelected?.Invoke(p.PlaneID);
            return true;
        }

        public void AddMoney(int amount)
        {
            if (amount == 0) return;
            _profile.Profile.Money = Math.Max(0, _profile.Profile.Money + amount);
            _profile.Save();
            OnMoneyChanged?.Invoke();
        }
    }
}
