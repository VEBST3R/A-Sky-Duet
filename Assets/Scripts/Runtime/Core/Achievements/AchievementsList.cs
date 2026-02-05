using System.Collections.Generic;
using UnityEngine;
using Zenject;
using Beebyte.Obfuscator;
using UnityEngine.Scripting;

namespace SkyDuet.Core.Achievements
{
    // Populates a container with AchievementItemView for each provided definition
    [DoNotObfuscate]
    [Preserve]
    public class AchievementsList : MonoBehaviour
    {
        [Header("UI")] public RectTransform Content; // Assign ScrollView Content or any layout group container
        public AchievementItemView ItemPrefab;
        public bool ClearOnBuild = true;
        [Tooltip("Automatically build the list on enable (after ensuring DI)")] public bool AutoBuildOnEnable = true;
        [Tooltip("Delay frames before building to ensure installers ran")] public int BuildDelayFrames = 0;
        [Tooltip("If true and ItemPrefab is null, use the first child of Content as a template")] public bool UseFirstChildAsTemplate = true;

        [Header("Data")]
        [Tooltip("If empty, will try to use AchievementsService.All (only those with a Definition)")] public List<AchievementDefinition> Definitions = new();

        [Inject(Optional = true)] private AchievementsService _service;
        private readonly List<AchievementItemView> _items = new();

        private void Awake()
        {
            // Ensure DI for scene objects if not auto-injected
            var ctx = FindFirstObjectByType<Zenject.SceneContext>();
            if (ctx != null) ctx.Container.InjectGameObject(gameObject);
        }

        private void OnEnable()
        {
            if (!AutoBuildOnEnable) return;
            if (BuildDelayFrames <= 0)
            {
                TryBuildWithDiagnostics();
            }
            else
            {
                StartCoroutine(BuildDelayed());
            }
        }

        private System.Collections.IEnumerator BuildDelayed()
        {
            int frames = Mathf.Max(0, BuildDelayFrames);
            while (frames-- > 0) yield return null;
            TryBuildWithDiagnostics();
        }

        private void TryBuildWithDiagnostics()
        {
            if (Content == null)
            {
                Debug.LogWarning("[AchievementsList] Content is not assigned (ScrollView->Viewport->Content)", this);
                return;
            }
            if (ItemPrefab == null)
            {
                if (!(UseFirstChildAsTemplate && Content.childCount > 0))
                {
                    Debug.LogWarning("[AchievementsList] ItemPrefab is not assigned and no template child found", this);
                    return;
                }
            }

            // Get source of definitions
            var source = new List<AchievementDefinition>();
            if (Definitions != null && Definitions.Count > 0)
            {
                source.AddRange(Definitions);
            }
            else if (_service != null && _service.All != null)
            {
                foreach (var ra in _service.All)
                {
                    if (ra.Def != null) source.Add(ra.Def);
                }
            }
            if (source.Count == 0)
            {
                Debug.LogWarning("[AchievementsList] No definitions provided and no registered achievements found.", this);
                return;
            }

            Build(source);
        }

        public void Build(List<AchievementDefinition> defs)
        {
            if (Content == null) return;
            if (ClearOnBuild)
            {
                for (int i = Content.childCount - 1; i >= 0; i--)
                {
                    Destroy(Content.GetChild(i).gameObject);
                }
                _items.Clear();
            }

            foreach (var def in defs)
            {
                AchievementItemView item;
                if (ItemPrefab != null)
                {
                    var go = Instantiate(ItemPrefab.gameObject, Content);
                    go.name = $"AchievementItem_{def.Id}";
                    item = go.GetComponent<AchievementItemView>();
                    if (item == null) item = go.AddComponent<AchievementItemView>();
                }
                else
                {
                    // Clone first child as template and ensure AchievementItemView component exists
                    var template = Content.GetChild(0).gameObject;
                    var go = Instantiate(template, Content);
                    go.SetActive(true);
                    item = go.GetComponent<AchievementItemView>();
                    if (item == null) item = go.AddComponent<AchievementItemView>();
                }
                // Assign definition via public API and refresh visuals
                item.SetDefinition(def);
                _items.Add(item);
            }
        }
    }
}
