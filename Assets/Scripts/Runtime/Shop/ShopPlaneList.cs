using System.Collections.Generic;
using UnityEngine;
using Zenject;

namespace SkyDuet.Shop
{
    // Populates a ScrollView content with plane cells.
    public class ShopPlaneList : MonoBehaviour
    {
        [Header("UI")] public RectTransform Content; // Assign ScrollView Content
        public ShopPlaneCell CellPrefab;
        public bool ClearOnBuild = true;
        [Tooltip("Automatically build the list on enable (after ensuring DI)")] public bool AutoBuildOnEnable = true;
        [Tooltip("Delay frames before building to ensure installers ran")] public int BuildDelayFrames = 0;
        [Tooltip("If true and CellPrefab is null, use the first child of Content as a template")] public bool UseFirstChildAsTemplate = true;

        private ShopService _shop;
        private PlaneStatsConfig _statsConfig;
        private readonly List<ShopPlaneCell> _cells = new();

        [Inject]
        public void Construct(ShopService shop, PlaneStatsConfig statsConfig)
        {
            _shop = shop;
            _statsConfig = statsConfig;
        }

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
            if (_shop == null)
            {
                Debug.LogWarning("[ShopPlaneList] ShopService not injected. Ensure there is a SceneContext with ShopInstaller in this scene.", this);
                return;
            }
            if (Content == null)
            {
                Debug.LogWarning("[ShopPlaneList] Content is not assigned (ScrollView->Viewport->Content)", this);
                return;
            }
            if (CellPrefab == null)
            {
                if (!(UseFirstChildAsTemplate && Content.childCount > 0))
                {
                    Debug.LogWarning("[ShopPlaneList] CellPrefab is not assigned and no template child found", this);
                    return;
                }
            }
            if (_shop.AllPlanes == null || _shop.AllPlanes.Count == 0)
            {
                Debug.LogWarning("[ShopPlaneList] No planes found. Ensure PlaneDatabase contains PlaneData assets and is bound in ShopInstaller.", this);
                return;
            }
            Build();
        }

        public void Build()
        {
            if (_shop == null || Content == null) return;
            if (ClearOnBuild)
            {
                for (int i = Content.childCount - 1; i >= 0; i--)
                {
                    Destroy(Content.GetChild(i).gameObject);
                }
                _cells.Clear();
            }
            foreach (var plane in _shop.AllPlanes)
            {
                ShopPlaneCell cell;
                if (CellPrefab != null)
                {
                    cell = Instantiate(CellPrefab, Content);
                }
                else
                {
                    // Clone first child as template and ensure ShopPlaneCell component exists
                    var template = Content.GetChild(0).gameObject;
                    var go = Instantiate(template, Content);
                    go.SetActive(true);
                    cell = go.GetComponent<ShopPlaneCell>();
                    if (cell == null) cell = go.AddComponent<ShopPlaneCell>();
                }
                cell.Init(plane, _shop, _statsConfig);
                _cells.Add(cell);
            }
        }
    }
}
