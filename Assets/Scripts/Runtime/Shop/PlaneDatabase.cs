using System.Collections.Generic;
using UnityEngine;

namespace SkyDuet.Shop
{
    [CreateAssetMenu(fileName = "PlaneDatabase", menuName = "SkyDuet/Shop/Plane Database")]
    public class PlaneDatabase : ScriptableObject
    {
        public List<PlaneData> Planes;
    }
}
