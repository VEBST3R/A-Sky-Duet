using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using SkyDuet.Shop;

namespace SkyDuet.Editor
{
    [CustomEditor(typeof(PlaneData))]
    public class PlaneDataEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            EditorGUILayout.Space();
            using (new EditorGUILayout.VerticalScope("box"))
            {
                EditorGUILayout.LabelField("Shop Stats", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Recalculate UI stats from Plane Config");

                if (GUILayout.Button("Recalculate From Config (Relative)"))
                {
                    RecalcRelative((PlaneData)target);
                }

                if (GUILayout.Button("Recalculate ALL PlaneData (Relative)"))
                {
                    RecalcAllRelative();
                }
            }
        }

        private struct Raw { public float s, o, d; }

        private static Raw GetRaw(PlaneData pd)
        {
            if (pd == null || pd.PlaneConfig == null)
            {
                return new Raw { s = pd != null ? pd.SpeedStat : 50f, o = pd != null ? pd.OverheatStat : 50f, d = pd != null ? pd.DurabilityStat : 50f };
            }
            var c = pd.PlaneConfig;
            float s = ((c.HoldThrust * 0.7f) + (c.PitchAccel * 0.3f)) / Mathf.Max(0.1f, c.Mass);
            float o = (c.CoolPerSecond * 0.6f)
                      + (1f / Mathf.Max(0.01f, c.HeatGainPerSecond)) * 0.6f
                      + (c.HeatThrustMinMultiplier * 0.5f)
                      + (c.OverheatSeizeHoldSeconds * 0.2f)
                      - (c.OverheatLockSeconds * 0.3f);
            float d = (c.Mass * 0.6f) + (c.AngularDrag * 0.3f) + (c.LinearDrag * 0.2f);
            return new Raw { s = s, o = o, d = d };
        }

        private static int Norm(float v, float min, float max)
        {
            if (!float.IsFinite(v) || !float.IsFinite(min) || !float.IsFinite(max) || max - min < 1e-5f) return 50;
            return Mathf.Clamp(Mathf.RoundToInt(Mathf.InverseLerp(min, max, v) * 100f), 0, 100);
        }

        private static List<PlaneData> LoadAllPlaneData()
        {
            // Prefer Resources as used at runtime
            var list = Resources.LoadAll<PlaneData>("Planes").ToList();
#if UNITY_EDITOR
            if (list.Count == 0)
            {
                // Fallback to AssetDatabase search
                var guids = AssetDatabase.FindAssets("t:PlaneData");
                foreach (var g in guids)
                {
                    var path = AssetDatabase.GUIDToAssetPath(g);
                    var pd = AssetDatabase.LoadAssetAtPath<PlaneData>(path);
                    if (pd != null && !list.Contains(pd)) list.Add(pd);
                }
            }
#endif
            return list;
        }

        private static void RecalcRelative(PlaneData target)
        {
            if (target == null) return;
            var all = LoadAllPlaneData();
            if (all.Count == 0) all.Add(target);

            float spMin = float.PositiveInfinity, spMax = float.NegativeInfinity;
            float ohMin = float.PositiveInfinity, ohMax = float.NegativeInfinity;
            float duMin = float.PositiveInfinity, duMax = float.NegativeInfinity;

            foreach (var p in all)
            {
                var r = GetRaw(p);
                if (r.s < spMin) spMin = r.s; if (r.s > spMax) spMax = r.s;
                if (r.o < ohMin) ohMin = r.o; if (r.o > ohMax) ohMax = r.o;
                if (r.d < duMin) duMin = r.d; if (r.d > duMax) duMax = r.d;
            }

            var tr = GetRaw(target);
            Undo.RecordObject(target, "Recalculate Plane Stats");
            target.SpeedStat = Norm(tr.s, spMin, spMax);
            target.OverheatStat = Norm(tr.o, ohMin, ohMax);
            target.DurabilityStat = Norm(tr.d, duMin, duMax);
            EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssets();
        }

        private static void RecalcAllRelative()
        {
            var all = LoadAllPlaneData();
            if (all.Count == 0) return;

            float spMin = float.PositiveInfinity, spMax = float.NegativeInfinity;
            float ohMin = float.PositiveInfinity, ohMax = float.NegativeInfinity;
            float duMin = float.PositiveInfinity, duMax = float.NegativeInfinity;
            var rawMap = new Dictionary<PlaneData, Raw>();

            foreach (var p in all)
            {
                var r = GetRaw(p);
                rawMap[p] = r;
                if (r.s < spMin) spMin = r.s; if (r.s > spMax) spMax = r.s;
                if (r.o < ohMin) ohMin = r.o; if (r.o > ohMax) ohMax = r.o;
                if (r.d < duMin) duMin = r.d; if (r.d > duMax) duMax = r.d;
            }

            Undo.RecordObjects(all.ToArray(), "Recalculate All Plane Stats");
            foreach (var p in all)
            {
                var r = rawMap[p];
                p.SpeedStat = Norm(r.s, spMin, spMax);
                p.OverheatStat = Norm(r.o, ohMin, ohMax);
                p.DurabilityStat = Norm(r.d, duMin, duMax);
                EditorUtility.SetDirty(p);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
