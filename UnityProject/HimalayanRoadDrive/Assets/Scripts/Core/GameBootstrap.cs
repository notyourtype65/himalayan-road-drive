using UnityEngine;

namespace HimalayanRoadDrive
{
    /// <summary>
    /// Auto-bootstraps the playable NH-5 Himalayan Road Drive 3D game on Play in any empty scene,
    /// and skips duplicate world creation if HimalayanSceneBuilder already saved objects in the scene.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Tooltip("Leave false when HimalayanSceneBuilder already baked NH5_HimalayanWorld into the scene.")]
        public bool worldAlreadyBuiltInScene;

        private bool _initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreateIfMissing()
        {
            if (FindAnyObjectByType<GameBootstrap>() != null) return;
            var go = new GameObject("GameBootstrap");
            go.AddComponent<GameBootstrap>();
        }

        private void Start()
        {
            if (_initialized) return;
            _initialized = true;
            BuildAndWireGame(worldAlreadyBuiltInScene);
        }

        public void BuildAndWireGame(bool skipStaticWorld)
        {
            var route = new RouteSpline();

            // 1. Directional Sun Light
            Light sun = FindSunLight();
            if (sun == null)
            {
                var sunGo = new GameObject("DirectionalSunLight");
                sun = sunGo.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.85f;
                sunGo.transform.rotation = Quaternion.Euler(14f, -38f, 0f);
            }

            // 2. Procedural NH-5 world (rebuild if missing or if runtime-only meshes/textures were not persisted across Editor reload)
            WorldBuildResult world;
            var roadCheck = GameObject.Find("NH5_AsphaltRoad");
            var roadMr = roadCheck != null ? roadCheck.GetComponent<Renderer>() : null;
            var roadMf = roadCheck != null ? roadCheck.GetComponent<MeshFilter>() : null;
            bool bakedWorldIntact = skipStaticWorld
                && roadCheck != null
                && roadMf != null && roadMf.sharedMesh != null
                && roadMr != null && roadMr.sharedMaterial != null && roadMr.sharedMaterial.mainTexture != null;

            if (!bakedWorldIntact)
            {
                var stale = GameObject.Find("NH5_HimalayanWorld");
                if (stale != null) Destroy(stale);
                world = ProceduralWorldBuilder.Build(route, transform);
            }
            else
            {
                world = CollectExistingWorldMetadata(route);
            }

            // 3. Audio synthesizer
            var audioFeedback = GetComponent<SimpleAudioFeedback>();
            if (audioFeedback == null) audioFeedback = gameObject.AddComponent<SimpleAudioFeedback>();

            // 4. HRTC Bus hero vehicle + input + visuals + controller
            GameObject busObj = GameObject.Find("HRTC_Bus");
            VehicleInput vehInput;
            VehicleVisuals visuals;
            ArcadeVehicleController vehCtrl;

            if (busObj == null)
            {
                busObj = new GameObject("HRTC_Bus");
                vehInput = busObj.AddComponent<VehicleInput>();
                visuals = VehicleVisualBuilder.BuildHRTCBus(busObj.transform);
                vehCtrl = busObj.AddComponent<ArcadeVehicleController>();
            }
            else
            {
                vehInput = busObj.GetComponent<VehicleInput>() ?? busObj.AddComponent<VehicleInput>();
                vehCtrl = busObj.GetComponent<ArcadeVehicleController>() ?? busObj.AddComponent<ArcadeVehicleController>();
                visuals = vehCtrl.visuals ?? VehicleVisualBuilder.BuildHRTCBus(busObj.transform);
            }

            // 5. Main Camera + Chase/Driver/Top Rig
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            mainCam.nearClipPlane = 0.12f;
            mainCam.farClipPlane = 1200f;

            var camRig = mainCam.GetComponent<CameraRigController>() ?? mainCam.gameObject.AddComponent<CameraRigController>();
            camRig.Initialize(busObj.transform, visuals.driverEyeAnchor, vehInput);

            // 6. Initialize vehicle physics controller
            vehCtrl.Initialize(route, vehInput, visuals, audioFeedback, camRig);

            // 7. Day/Night cycle & Weather system
            var atmosphere = GetComponent<DayNightWeatherController>() ?? gameObject.AddComponent<DayNightWeatherController>();
            atmosphere.Initialize(sun, mainCam, busObj.transform, world, visuals, vehInput, audioFeedback);

            // 8. Roadside Physics Cannon mini-game
            var cannon = GetComponent<PhysicsCannonMiniGame>() ?? gameObject.AddComponent<PhysicsCannonMiniGame>();
            cannon.Initialize(world, vehInput, audioFeedback, camRig);

            // 9. Runtime HUD + Mobile touch controls
            var hud = GetComponent<GameHudController>() ?? gameObject.AddComponent<GameHudController>();
            hud.Initialize(vehCtrl, camRig, atmosphere, route, cannon);

            var mobile = GetComponent<MobileTouchControls>() ?? gameObject.AddComponent<MobileTouchControls>();
            mobile.Initialize(hud.RootCanvas, vehInput);
        }

        private static Light FindSunLight()
        {
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (var l in lights)
            {
                if (l.type == LightType.Directional) return l;
            }
            return null;
        }

        private static WorldBuildResult CollectExistingWorldMetadata(RouteSpline route)
        {
            var result = new WorldBuildResult();
            var existingWorld = GameObject.Find("NH5_HimalayanWorld");
            if (existingWorld != null) result.root = existingWorld.transform;

            var roadObj = GameObject.Find("NH5_AsphaltRoad");
            if (roadObj != null)
            {
                var r = roadObj.GetComponent<Renderer>();
                if (r != null) result.roadMaterial = r.sharedMaterial;
            }

            var pump = GameObject.Find("HP_PetrolStation");
            if (pump != null)
            {
                result.cannonPosition = pump.transform.TransformPoint(new Vector3(-1.0f, 1.4f, 8.0f));
                result.cannonRotation = pump.transform.rotation;
            }
            else
            {
                RouteSample sm = route.SampleAtDistance(115f);
                result.cannonPosition = sm.position + sm.right * (-sm.cliffSide * (RouteSpline.RoadHalfWidth + 10f)) + Vector3.up * 1.4f;
                result.cannonRotation = Quaternion.LookRotation(sm.tangent, Vector3.up);
            }

            if (existingWorld != null)
            {
                foreach (var l in existingWorld.GetComponentsInChildren<Light>(true))
                {
                    if (l.type == LightType.Point) result.nightLights.Add(l);
                }
            }
            return result;
        }
    }
}
