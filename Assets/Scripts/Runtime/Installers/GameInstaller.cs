using SkyDuet.Config;
using SkyDuet.Core.Input;
using SkyDuet.Core.Game;
using SkyDuet.Plane;
using SkyDuet.Shop;
using UnityEngine;
using Zenject;
using Beebyte.Obfuscator;
using SkyDuet.Audio;
using SkyDuet.Core.Achievements;

namespace SkyDuet.Installers
{
    [DoNotObfuscate]
    public class GameInstaller : MonoInstaller
    {
        [Header("Scene References")]
        [SerializeField]
        private PlaneView _planeView;

        // Enemies are configured via scene component (BotSpawner) for flexibility

        [Header("Configs")]
        [SerializeField]
        private PlaneConfig _planeConfig;

        [Header("Prefabs & Services")] // Змінено заголовок для ясності
        [Tooltip("Prefab з компонентом ActionsInputService. Потрібен для коректного керування життєвим циклом вводу.")]
        [SerializeField] private ActionsInputService _inputServicePrefab; // ДОДАНО: Поле для префабу сервісу вводу

        [Header("Shop Integration")]
        [SerializeField] private PlaneDatabase _planeDatabase; // assign in scene or via ProjectContext
        [SerializeField] private Transform _spawnPoint; // optional spawn point for prefab
        [SerializeField] private bool _instantiateSelectedPrefab = true;

        [Header("Speed/Balancing")]
        [Tooltip("Baseline world speed (units/sec) before multipliers are applied.")]
        [SerializeField] private float _baselineWorldSpeed = 4f;

        [Header("Audio Clips")]
        [SerializeField] private AudioClip _planeHit;
        [SerializeField] private AudioClip _gameOverClip;
        [Header("Audio Control")]
        [Tooltip("Seconds to fade out menu music when this scene loads.")]
        [SerializeField] private float _menuMusicFadeOutSeconds = 0.6f;

        public override void InstallBindings()
        {
            // Fade out any menu music as soon as the game scene starts loading
            if (SkyDuet.Audio.AudioService.Instance != null)
            {
                SkyDuet.Audio.AudioService.Instance.StopMusic(_menuMusicFadeOutSeconds);
            }

            // ЗМІНЕНО: Тепер сервіс вводу створюється з префабу.
            // Це гарантує, що Unity буде викликати OnDestroy для очищення ресурсів.
            Container.Bind<IInputService>().FromComponentInNewPrefab(_inputServicePrefab).AsSingle().NonLazy();

            // Global game speed service
            Container.Bind<IGameSpeedProvider>().To<GameSpeedService>().AsSingle();

            // Resolve selected plane from ShopService if available, otherwise from ProfileService + PlaneDatabase
            PlaneConfig selectedConfig = _planeConfig;
            PlaneView selectedView = _planeView;
            try
            {
                var shop = Container.TryResolve<ShopService>();
                PlaneData selected = null;
                if (shop != null)
                {
                    selected = shop.SelectedPlane;
                }
                else if (_planeDatabase != null)
                {
                    // Fallback: read profile directly
                    var profile = new ProfileService();
                    var id = profile.Profile != null ? profile.Profile.SelectedPlaneID : null;
                    if (!string.IsNullOrEmpty(id) && _planeDatabase.Planes != null)
                    {
                        selected = _planeDatabase.Planes.Find(p => p != null && p.PlaneID == id);
                    }
                }

                if (selected != null)
                {
                    if (selected.PlaneConfig != null)
                        selectedConfig = selected.PlaneConfig;

                    if (_instantiateSelectedPrefab && selected.PlanePrefab != null)
                    {
                        var spawnPos = _spawnPoint != null ? _spawnPoint.position : (selectedView != null ? selectedView.transform.position : Vector3.zero);
                        var spawnRot = _spawnPoint != null ? _spawnPoint.rotation : Quaternion.identity;
                        var go = GameObject.Instantiate(selected.PlanePrefab, spawnPos, spawnRot);
                        selectedView = go.GetComponent<PlaneView>();
                        if (selectedView == null) selectedView = go.AddComponent<PlaneView>();
                    }

                    // Ensure the view holds the selected config
                    if (selectedView != null && selectedConfig != null)
                    {
                        selectedView.Construct(selectedConfig);
                        selectedView.ApplyConfig();
                    }
                }
            }
            catch { /* keep defaults */ }

            // Ensure we have a PlaneView to bind; create a minimal one if needed
            if (selectedView == null)
            {
                Debug.LogWarning("[GameInstaller] PlaneView was not found; creating a fallback PlaneView at origin.");
                var go = new GameObject("PlayerPlane");
                selectedView = go.AddComponent<PlaneView>();
                if (selectedConfig != null)
                {
                    selectedView.Construct(selectedConfig);
                    selectedView.ApplyConfig();
                }
            }

            // Bind the (possibly overridden) instances
            Container.BindInstance(selectedConfig).AsSingle();
            Container.BindInstance(selectedView).AsSingle();

            // Initialize baseline speed and apply plane multiplier
            var speedProvider = Container.Resolve<IGameSpeedProvider>();
            speedProvider.SetBaseSpeed(Mathf.Max(0f, _baselineWorldSpeed));
            if (selectedConfig != null)
                speedProvider.AddOrUpdateMultiplier("Plane", Mathf.Max(0f, selectedConfig.SpeedMultiplier));

            Container.BindInterfacesAndSelfTo<PlaneController>().AsSingle();

            // Game services
            Container.Bind<GameOverService>().AsSingle();
            Container.Bind<ScoreService>().AsSingle();
            Container.Bind<OverheatService>().AsSingle();

            // Achievements
            Container.Bind<IAchievementsStorage>().To<PlayerPrefsAchievementsStorage>().AsSingle();
            Container.BindInterfacesAndSelfTo<AchievementsService>().AsSingle().NonLazy();

            // Persist coins earned during a run when Game Over fires
            Container
                .Bind<MoneyOnGameOverSaver>()
                .FromNewComponentOnNewGameObject()
                .AsSingle()
                .NonLazy();

            // Scoring is bootstrapped via ScoreBootstrap and ScoreTickerMB

            // Detectors/UI can be bound via scene or here if needed
            if (selectedView != null)
            {
                Container.BindInterfacesAndSelfTo<PlaneBoundsFailDetector>().FromNewComponentOn(selectedView.gameObject).AsSingle();
            }

            // Overheat driver
            Container.BindInterfacesAndSelfTo<PlaneEngineHeat>().AsSingle();

            // Haptics feedback for overheat (mobile)
            var existingHaptics = UnityEngine.Object.FindFirstObjectByType<OverheatHaptics>();
            if (existingHaptics != null)
            {
                // Make sure Android/iOS are enabled and pulses aren't gated only by rising heat
                if (!existingHaptics.EnableAndroid) existingHaptics.EnableAndroid = true;
                if (!existingHaptics.EnableIOS) existingHaptics.EnableIOS = true;
                // Prefer always-on above threshold so гравець відчуває пульси навіть при стабільній температурі
                existingHaptics.OnlyWhenHeatIncreasing = false;
                Container.Bind<OverheatHaptics>().FromInstance(existingHaptics).AsSingle();
            }
            else
            {
                Container
                    .Bind<OverheatHaptics>()
                    .FromNewComponentOnNewGameObject()
                    .AsSingle()
                    .OnInstantiated<OverheatHaptics>((ctx, h) =>
                    {
                        if (h == null) return;
                        h.gameObject.name = "OverheatHaptics";
                        // Robust defaults for mobile
                        h.EnableAndroid = true;
                        h.EnableIOS = true;
                        // Make pulses run whenever heat >= threshold
                        h.OnlyWhenHeatIncreasing = false;
                    })
                    .NonLazy();
            }

            // Universal camera shake on collisions for the plane
            if (selectedView != null && selectedView.gameObject.GetComponent<SkyDuet.Effects.CameraShakeOnCollision>() == null)
            {
                var shake = selectedView.gameObject.AddComponent<SkyDuet.Effects.CameraShakeOnCollision>();
                // Уникаємо дублювання: грозова хмара вже тригерить shake; вимикаємо реакцію на тригери тут
                shake.ReactOnTrigger2D = false;
            }

            // Ensure plane has VFX trails
            if (selectedView != null)
            {
                // Add PlaneSmokeTrail if absent (normal flight puffs)
                var smoke = selectedView.GetComponentInChildren<SkyDuet.Plane.PlaneSmokeTrail>(true);
                if (smoke == null)
                {
                    selectedView.gameObject.AddComponent<SkyDuet.Plane.PlaneSmokeTrail>();
                }

                // Add PlaneFireTrail if absent (falling/disabled fire/dark smoke)
                var fire = selectedView.GetComponentInChildren<SkyDuet.Plane.PlaneFireTrail>(true);
                if (fire == null)
                {
                    selectedView.gameObject.AddComponent<SkyDuet.Plane.PlaneFireTrail>();
                }

                // Ensure plane has GameAudio for engine/hit/game over
                var gameAudio = selectedView.gameObject.GetComponent<GameAudio>();
                if (gameAudio == null)
                {
                    gameAudio = selectedView.gameObject.AddComponent<GameAudio>();
                }
                // Manually inject dependencies since AddComponent might not be picked up by Zenject in time
                Container.Inject(gameAudio);

                // Assign only non-engine clips if provided in installer (engine loop set elsewhere)
                if (gameAudio != null)
                {
                    if (_planeHit != null) gameAudio.PlaneHit = _planeHit;
                    if (_gameOverClip != null) gameAudio.GameOverClip = _gameOverClip;
                }
            }

            // Ensure main camera follows the selected plane with bounds
            var mainCam = UnityEngine.Camera.main;
            if (mainCam != null && selectedView != null)
            {
                var bounded = mainCam.GetComponent<SkyDuet.Core.BoundedCameraFollow>()
                              ?? mainCam.gameObject.AddComponent<SkyDuet.Core.BoundedCameraFollow>();
                bounded.SetTarget(selectedView.transform);

                // If a simple follower exists, disable it to avoid conflicting motion
                var simple = mainCam.GetComponent<SkyDuet.Camera.CameraFollow2D>();
                if (simple != null) simple.enabled = false;

                // Ensure we have a global shake on Game Over
                if (mainCam.GetComponent<SkyDuet.Effects.CameraShakeOnGameOver>() == null)
                {
                    var goShake = mainCam.gameObject.AddComponent<SkyDuet.Effects.CameraShakeOnGameOver>();
                    // Slightly stronger by default than collision shake
                    goShake.Duration = 0.2f;
                    goShake.Amplitude = 0.4f;
                    // Inject in case DI is needed
                    Container.Inject(goShake);
                }

                // Add fall-damage vignette overlay controller (sprite can be assigned in inspector later)
                if (mainCam.GetComponent<SkyDuet.Effects.FallDamageVignette>() == null)
                {
                    var vign = mainCam.gameObject.AddComponent<SkyDuet.Effects.FallDamageVignette>();
                    // Defaults tuned to be visible but not blocking; sprite assignable later
                    vign.TargetAlpha = 0.88f;
                    vign.FadeInSeconds = 0.25f;
                    Container.Inject(vign);
                }
            }

            // Bot spawner is added as a separate scene component to avoid hard dependency here
        }
    }
}