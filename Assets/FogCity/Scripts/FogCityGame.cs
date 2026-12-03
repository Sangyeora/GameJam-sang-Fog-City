using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace FogCity
{
    internal enum View
    {
        Title,
        Walking,
        Paused,
        Settings,
        Dialogue,
        ConfirmNewRun
    }

    [Serializable]
    internal sealed class RunSave
    {
        public int version;
        public Vector3 position;
        public float yaw;
        public string[] visited;
    }

    internal sealed class FogCityGame : MonoBehaviour
    {
        private const string SaveKey = "FogCity.Run.v1";
        private const string VolumeKey = "FogCity.Volume";
        private const string QualityKey = "FogCity.Quality";
        private const string MotionKey = "FogCity.ReduceMotion";

        private PaperCity city;
        private FogCityTuning tuning;
        private PatrickMotor patrick;
        private PaperAudio sound;
        private Camera followCamera;
        private Vector3 safePosition;
        private float safeYaw;
        private float safeTimer;
        private float saveTimer;
        private bool playing;
        private RunSave savedRun;
        private readonly HashSet<string> visited = new();
        private View settingsReturn;
        private readonly List<FogCityInteraction> sceneInteractions = new();

        internal View CurrentView { get; private set; } = View.Title;
        internal CityPoint Nearby { get; private set; }
        internal bool CanContinue => savedRun != null;
        internal string Place { get; private set; } = "哨站货柜";
        internal float SaveNotice { get; private set; }
        internal float Volume { get; private set; }
        internal int Quality { get; private set; }
        internal bool ReduceMotion { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartFogCity()
        {
            if (SceneManager.GetActiveScene().name == "FogCity")
                new GameObject("Fog City").AddComponent<FogCityGame>();
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            tuning = Resources.Load<FogCityTuning>("FogCity/CityTuning");
            if (tuning == null)
                tuning = ScriptableObject.CreateInstance<FogCityTuning>();
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
                sceneInteractions.AddRange(root.GetComponentsInChildren<FogCityInteraction>(true));

            Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, .72f));
            Quality = Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, 1), 0, 1);
            ReduceMotion = PlayerPrefs.GetInt(MotionKey, 0) == 1;
            ApplySettings();

            SetLighting();
            city = PaperCity.Build(transform);
            patrick = new GameObject("Patrick").AddComponent<PatrickMotor>();
            patrick.transform.SetParent(transform, false);
            patrick.Build(tuning);
            safePosition = city.Spawn;
            patrick.Place(safePosition, 155f);
            Physics.SyncTransforms();

            var cameraObject = new GameObject("Third-person camera");
            cameraObject.transform.SetParent(transform, false);
            followCamera = cameraObject.AddComponent<Camera>();
            followCamera.nearClipPlane = .15f;
            followCamera.farClipPlane = 165f;
            followCamera.clearFlags = CameraClearFlags.SolidColor;
            cameraObject.AddComponent<AudioListener>();
            ApplyFog();
            AimCamera(true);

            sound = new PaperAudio(gameObject);
            savedRun = ReadSave();
            gameObject.AddComponent<FogCityMenu>().Bind(this);
        }

        private static void SetLighting()
        {
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.56f, .64f, .69f);
            RenderSettings.ambientEquatorColor = new Color(.48f, .51f, .55f);
            RenderSettings.ambientGroundColor = new Color(.34f, .38f, .44f);
            var key = new GameObject("Warm paper light").AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, .89f, .73f);
            key.intensity = 1.12f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = .78f;
            key.transform.rotation = Quaternion.Euler(48f, -42f, 0f);
        }

        private void Update()
        {
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, .0001f, .04f);
            SaveNotice = Mathf.Max(0f, SaveNotice - dt);
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Back();
                return;
            }

            if (CurrentView == View.Dialogue)
            {
                if (Input.GetKeyDown(KeyCode.E))
                    Back();
                return;
            }
            if (CurrentView != View.Walking)
                return;

            float horizontal = Axis(KeyCode.D, KeyCode.A);
            float depth = Axis(KeyCode.W, KeyCode.S);
            patrick.Tick(new Vector3(horizontal, 0f, depth), Input.GetKeyDown(KeyCode.Space),
                         dt, ReduceMotion ? .35f : 1f, followCamera);
            if (patrick.Stepped)
                sound.Step(false);
            if (patrick.Landed)
                sound.Step(true);

            safeTimer += dt;
            if (patrick.transform.position.y < -4f)
            {
                patrick.Place(safePosition, safeYaw);
                AimCamera(true);
            }
            else if (patrick.Grounded && safeTimer > .2f)
            {
                safeTimer = 0f;
                if (city.IsSafePosition(patrick.transform.position))
                {
                    safePosition = patrick.transform.position;
                    safeYaw = patrick.Yaw;
                }
            }
            CheckNearby();

            if (Nearby != null && Input.GetKeyDown(KeyCode.E))
            {
                CurrentView = View.Dialogue;
                SaveRun(false);
                sound.Page();
            }

            saveTimer += dt;
            if (saveTimer >= tuning.autoSaveSeconds)
                SaveRun(true);
        }

        private void LateUpdate()
        {
            ApplyFog();
            AimCamera(false);
        }

        private void ApplyFog()
        {
            float end = Mathf.Max(tuning.fogStart + 1f, tuning.fogEnd);
            if (RenderSettings.fog != tuning.fogEnabled)
                RenderSettings.fog = tuning.fogEnabled;
            if (RenderSettings.fogStartDistance != tuning.fogStart)
                RenderSettings.fogStartDistance = tuning.fogStart;
            if (RenderSettings.fogEndDistance != end)
                RenderSettings.fogEndDistance = end;
            if (RenderSettings.fogColor != tuning.fogColor)
                RenderSettings.fogColor = tuning.fogColor;
            if (followCamera.backgroundColor != tuning.fogColor)
                followCamera.backgroundColor = tuning.fogColor;
        }

        private void AimCamera(bool snap)
        {
            Vector3 focus = patrick.transform.position;
            focus.y = Mathf.Lerp(safePosition.y, focus.y, ReduceMotion ? 0f : .28f) + .9f;
            Quaternion orientation = Quaternion.Euler(tuning.cameraPitch, 0f, 0f);
            Vector3 cameraPosition = focus + orientation * (Vector3.back * tuning.cameraDistance);
            float blend = snap ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * tuning.cameraResponse);
            followCamera.transform.position = Vector3.Lerp(followCamera.transform.position, cameraPosition, blend);
            followCamera.transform.rotation = orientation;
            followCamera.fieldOfView = tuning.cameraFov;
        }

        private static float Axis(KeyCode positive, KeyCode negative) =>
            (Input.GetKey(positive) ? 1f : 0f) - (Input.GetKey(negative) ? 1f : 0f);

        private void CheckNearby()
        {
            Vector3 position = patrick.transform.position;
            CityPoint nearest = null;
            float closestLandmark = 49f;
            float closestAction = float.PositiveInfinity;
            Nearby = null;
            foreach (CityPoint point in city.Points)
                Consider(point, tuning.interactionDistance);
            foreach (FogCityInteraction interaction in sceneInteractions)
            {
                if (interaction != null && interaction.isActiveAndEnabled)
                    Consider(interaction.CreatePoint(), interaction.Radius);
            }

            if (nearest != null)
            {
                Place = nearest.Place;
                if (!string.IsNullOrEmpty(nearest.Id))
                    visited.Add(nearest.Id);
            }

            void Consider(CityPoint point, float radius)
            {
                Vector3 offset = point.Position - position;
                if (Mathf.Abs(offset.y) > 2f)
                    return;
                float distance = offset.x * offset.x + offset.z * offset.z;
                if (distance < closestLandmark)
                {
                    closestLandmark = distance;
                    nearest = point;
                }
                if (point.Interactable && distance < radius * radius && distance < closestAction)
                {
                    closestAction = distance;
                    Nearby = point;
                }
            }
        }

        internal void BeginNewRun()
        {
            if (CanContinue)
                CurrentView = View.ConfirmNewRun;
            else
                StartRun(null);
        }

        internal void ConfirmNewRun() => StartRun(null);
        internal void ContinueRun()
        {
            if (savedRun != null)
                StartRun(savedRun);
        }

        private void StartRun(RunSave run)
        {
            visited.Clear();
            safePosition = run?.position ?? city.Spawn;
            safeYaw = run?.yaw ?? 0f;
            if (run?.visited != null)
                visited.UnionWith(run.visited);
            patrick.Place(safePosition, safeYaw);
            AimCamera(true);
            Place = "哨站货柜";
            CheckNearby();
            CurrentView = View.Walking;
            playing = true;
            SaveRun(false);
            sound.Page();
        }

        internal void Settings()
        {
            settingsReturn = CurrentView;
            CurrentView = View.Settings;
            sound.Page();
        }

        internal void Back()
        {
            switch (CurrentView)
            {
                case View.Walking:
                    SaveRun(true);
                    CurrentView = View.Paused;
                    break;
                case View.Dialogue:
                case View.Paused:
                    CurrentView = View.Walking;
                    break;
                case View.Settings:
                    CurrentView = settingsReturn;
                    break;
                case View.ConfirmNewRun:
                    CurrentView = View.Title;
                    break;
                default:
                    return;
            }
            sound.Page();
        }

        internal void ReturnToTitle()
        {
            SaveRun(false);
            playing = false;
            CurrentView = View.Title;
            sound.Page();
        }

        internal void SaveNow() => SaveRun(true);

        internal void SetVolume(float value)
        {
            Volume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, Volume);
            PlayerPrefs.Save();
            AudioListener.volume = Volume;
        }

        internal void SetQuality(int value)
        {
            if (Quality == value)
                return;
            Quality = value;
            PlayerPrefs.SetInt(QualityKey, Quality);
            PlayerPrefs.Save();
            ApplySettings();
        }

        internal void SetReducedMotion()
        {
            ReduceMotion = !ReduceMotion;
            PlayerPrefs.SetInt(MotionKey, ReduceMotion ? 1 : 0);
            PlayerPrefs.Save();
            sound.Page();
        }

        private void ApplySettings()
        {
            QualitySettings.SetQualityLevel(Quality, true);
            QualitySettings.vSyncCount = 0;
            AudioListener.volume = Volume;
        }

        private RunSave ReadSave()
        {
            if (!PlayerPrefs.HasKey(SaveKey))
                return null;
            try
            {
                var data = JsonUtility.FromJson<RunSave>(PlayerPrefs.GetString(SaveKey));
                if (data != null && data.version == 1 &&
                    float.IsFinite(data.yaw) &&
                    float.IsFinite(data.position.x) && float.IsFinite(data.position.y) &&
                    float.IsFinite(data.position.z) && city.IsSafePosition(data.position))
                    return data;
            }
            catch (ArgumentException)
            {
                // An unreadable test save must never prevent starting a new run.
            }
            return null;
        }

        private void SaveRun(bool notify)
        {
            if (!playing)
                return;
            string[] places = new string[visited.Count];
            visited.CopyTo(places);
            Array.Sort(places, StringComparer.Ordinal);
            savedRun = new RunSave { version = 1, position = safePosition, yaw = safeYaw, visited = places };
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(savedRun));
            PlayerPrefs.Save();
            saveTimer = 0f;
            if (notify)
                SaveNotice = 1.75f;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                SaveRun(false);
        }

        private void OnApplicationQuit() => SaveRun(false);
    }
}
