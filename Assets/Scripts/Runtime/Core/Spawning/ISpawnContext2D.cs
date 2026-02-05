using UnityEngine;

namespace SkyDuet.Core
{
    public interface ISpawnContext2D
    {
        float SampleY();
        float LeftEdgeX();
        float RightEdgeX();
        UnityEngine.Camera Camera { get; }
    }
}
