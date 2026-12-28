using System.Collections.Generic;
using UnityEngine;

namespace HimalayanRoadDrive
{
    public enum TimePreset { Dusk, Night, Dawn, Day, Auto }
    public enum WeatherPreset { Clear, Cloudy, Fog, Rain }

    /// <summary>
    /// Controls Day/Night lighting cycle, weather presets (Clear/Cloudy/Fog/Rain),
    /// wet asphalt smoothness, fog density, street lamps, and ParticleSystem rain streaks.
    /// </summary>
    public class DayNightWeatherController : MonoBehaviour
    {
        public Light sunLight;
        public Camera mainCam;
        public Transform followTarget;
        public Material roadMaterial;
        public VehicleVisuals vehicleVisuals;
        public SimpleAudioFeedback audioFeedback;
        public List<Light> nightLights = new List<Light>();
        public List<Material> lampMaterials = new List<Material>();

        public TimePreset CurrentTimePreset { get; private set; } = TimePreset.Dusk;
        public WeatherPreset CurrentWeather { get; private set; } = WeatherPreset.Clear;
        public float HourOfDay { get; private set; } = 17.6f;

        private ParticleSystem _rainParticles;

        public void Initialize(
            Light sun,
            Camera cam,
            Transform target,
            WorldBuildResult world,
            VehicleVisuals vVisuals,
            VehicleInput input,
            SimpleAudioFeedback audio)
        {
            sunLight = sun;
            mainCam = cam;
            followTarget = target;
            if (world != null)
            {
                roadMaterial = world.roadMaterial;
                nightLights = world.nightLights;
                lampMaterials = world.lampMaterials;
            }
            vehicleVisuals = vVisuals;
            audioFeedback = audio;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            CreateRainSystem();

            if (input != null)
            {
                input.OnCycleTimeOfDay += CycleTimeOfDay;
                input.OnCycleWeather += CycleWeather;
            }
            ApplyAtmosphere();
        }

        private void CreateRainSystem()
        {
            var go = new GameObject("RainParticleSystem");
            go.transform.SetParent(transform, false);
            _rainParticles = go.AddComponent<ParticleSystem>();

            var main = _rainParticles.main;
            main.loop = true;
            main.startLifetime = 0.9f;
            main.startSpeed = 24f;
            main.startSize = 0.08f;
            main.maxParticles = 900;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.80f, 0.88f, 0.96f, 0.45f);

            var emission = _rainParticles.emission;
            emission.rateOverTime = 0f;

            var shape = _rainParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(44f, 1f, 44f);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 6.5f;
            renderer.sharedMaterial = MaterialFactory.CreateLit("RainStreak", new Color(0.82f, 0.9f, 1f), 0.1f);
        }

        public void CycleTimeOfDay()
        {
            CurrentTimePreset = (TimePreset)(((int)CurrentTimePreset + 1) % 5);
            if (CurrentTimePreset == TimePreset.Dawn) HourOfDay = 6.2f;
            else if (CurrentTimePreset == TimePreset.Day) HourOfDay = 13.0f;
            else if (CurrentTimePreset == TimePreset.Dusk) HourOfDay = 17.6f;
            else if (CurrentTimePreset == TimePreset.Night) HourOfDay = 22.0f;
            ApplyAtmosphere();
        }

        public void CycleWeather()
        {
            CurrentWeather = (WeatherPreset)(((int)CurrentWeather + 1) % 4);
            ApplyAtmosphere();
        }

        private void Update()
        {
            if (CurrentTimePreset == TimePreset.Auto)
            {
                HourOfDay = (HourOfDay + Time.deltaTime * 0.25f) % 24f;
                ApplyAtmosphere();
            }

            if (_rainParticles != null && followTarget != null)
            {
                _rainParticles.transform.position = followTarget.position + Vector3.up * 16f;
            }
        }

        public void ApplyAtmosphere()
        {
            float nightFactor = (HourOfDay < 5.5f || HourOfDay > 19.5f) ? 1f :
                                (HourOfDay < 7.5f) ? Mathf.InverseLerp(7.5f, 5.5f, HourOfDay) :
                                (HourOfDay > 16.5f) ? Mathf.InverseLerp(16.5f, 19.5f, HourOfDay) : 0f;

            float weatherDim = CurrentWeather == WeatherPreset.Rain ? 0.45f :
                               CurrentWeather == WeatherPreset.Fog ? 0.58f :
                               CurrentWeather == WeatherPreset.Cloudy ? 0.72f : 1.0f;

            Color skyColor;
            Color sunCol;
            float sunIntensity;
            float sunPitch;

            if (nightFactor > 0.75f)
            {
                skyColor = new Color(0.03f, 0.05f, 0.11f);
                sunCol = new Color(0.55f, 0.68f, 0.96f);
                sunIntensity = 0.35f;
                sunPitch = 38f;
            }
            else if (HourOfDay > 15.5f || HourOfDay < 7.8f)
            {
                skyColor = new Color(0.32f, 0.24f, 0.30f);
                sunCol = new Color(1.0f, 0.60f, 0.28f);
                sunIntensity = 1.25f;
                sunPitch = 14f;
            }
            else
            {
                skyColor = new Color(0.46f, 0.66f, 0.88f);
                sunCol = new Color(1.0f, 0.96f, 0.88f);
                sunIntensity = 1.45f;
                sunPitch = 52f;
            }

            if (CurrentWeather == WeatherPreset.Cloudy || CurrentWeather == WeatherPreset.Rain)
                skyColor = Color.Lerp(skyColor, new Color(0.28f, 0.32f, 0.38f), 0.55f);
            else if (CurrentWeather == WeatherPreset.Fog)
                skyColor = Color.Lerp(skyColor, new Color(0.62f, 0.66f, 0.70f), 0.65f);

            if (sunLight != null)
            {
                sunLight.color = sunCol;
                sunLight.intensity = sunIntensity * weatherDim;
                sunLight.transform.rotation = Quaternion.Euler(sunPitch, -38f, 0f);
            }

            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = skyColor;
            }

            RenderSettings.ambientLight = Color.Lerp(new Color(0.35f, 0.40f, 0.48f), new Color(0.08f, 0.11f, 0.18f), nightFactor);
            RenderSettings.fogColor = skyColor;
            RenderSettings.fogDensity = CurrentWeather == WeatherPreset.Fog ? 0.012f :
                                        CurrentWeather == WeatherPreset.Rain ? 0.0068f :
                                        CurrentWeather == WeatherPreset.Cloudy ? 0.0036f : 0.0022f;

            // Rain makes asphalt visibly glossy & wet
            if (roadMaterial != null)
                MaterialFactory.SetSmoothness(roadMaterial, CurrentWeather == WeatherPreset.Rain ? 0.82f : 0.22f);

            if (_rainParticles != null)
            {
                var em = _rainParticles.emission;
                em.rateOverTime = CurrentWeather == WeatherPreset.Rain ? 650f : 0f;
            }

            float lampStrength = Mathf.Max(
                Mathf.Max(nightFactor * 1.4f, CurrentWeather == WeatherPreset.Fog ? 0.9f : 0f),
                HourOfDay > 16.5f ? 0.85f : 0f);
            foreach (var l in nightLights)
                if (l != null) l.intensity = lampStrength * 2.8f;
            foreach (var m in lampMaterials)
                MaterialFactory.SetEmission(m, new Color(1f, 0.78f, 0.42f), lampStrength > 0.1f ? 2.4f : 0.15f);

            if (vehicleVisuals != null)
            {
                if (vehicleVisuals.headlightSpot != null)
                    vehicleVisuals.headlightSpot.intensity = lampStrength > 0.15f ? 4.2f : 0.3f;
                foreach (var hm in vehicleVisuals.headlightMaterials)
                    MaterialFactory.SetEmission(hm, new Color(1f, 0.90f, 0.65f), lampStrength > 0.15f ? 3.0f : 0.4f);
                if (vehicleVisuals.glassMaterial != null)
                    MaterialFactory.SetEmission(vehicleVisuals.glassMaterial, new Color(1f, 0.65f, 0.25f), nightFactor * 0.45f);
            }

            audioFeedback?.SetRainActive(CurrentWeather == WeatherPreset.Rain);
        }
    }
}
