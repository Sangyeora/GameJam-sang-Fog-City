using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace FogCity
{
    internal enum View
    {
        Logo,
        Title,
        SelectRun,
        PageTurn,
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
        public bool inChapel;
        public Vector3 outsideReturn;
        public float outsideYaw;
    }

    internal sealed class FogCityGame : MonoBehaviour
    {
        private const string SaveKey = "FogCity.Run.v1";
        private const string VolumeKey = "FogCity.Volume";
        private const string QualityKey = "FogCity.Quality";
        private const string MotionKey = "FogCity.ReduceMotion";

        private PaperCity city;
        private PaperChapel chapel;
        private FogCityFoldouts foldouts;
        private FogCityAtmosphere atmosphere;
        private FogCityTuning tuning;
        private PatrickMotor patrick;
        private PaperAudio sound;
        private Camera followCamera;
        private Light keyLight;
        private Vector3 safePosition;
        private float safeYaw;
        private float safeTimer;
        private float saveTimer;
        private bool playing;
        private bool inChapel;
        private Vector3 outsideReturn;
        private float outsideYaw;
        private RunSave turnDestination;
        private bool turnSwapped;
        private float turnDuration;
        private RunSave savedRun;
        private readonly HashSet<string> visited = new();
        private View settingsReturn;
        private readonly List<FogCityInteraction> sceneInteractions = new();

        internal View CurrentView { get; private set; } = View.Logo;
        internal float LogoElapsed { get; private set; }
        internal float TurnProgress { get; private set; }
        internal bool TurnTargetsChapel => turnDestination?.inChapel == true;
        internal CityPoint Nearby { get; private set; }
        internal bool CanContinue => savedRun != null;
        internal bool InGame => playing;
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
            if (ReduceMotion)
                CurrentView = View.Title;

            SetLighting();
            city = PaperCity.Build(transform);
            chapel = PaperChapel.Build(transform);
            foldouts = FogCityFoldouts.Build(transform, city.FoldoutSpots);
            outsideReturn = city.ChapelReturn;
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
            atmosphere = FogCityAtmosphere.Build(transform, followCamera);
            ApplySettings();
            ApplyFog();
            AimCamera(true);

            sound = new PaperAudio(gameObject);
            savedRun = ReadSave();
            gameObject.AddComponent<FogCityMenu>().Bind(this);
        }

        private void SetLighting()
        {
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.47f, .54f, .69f);
            RenderSettings.ambientEquatorColor = new Color(.36f, .43f, .59f);
            RenderSettings.ambientGroundColor = new Color(.24f, .27f, .40f);
            keyLight = new GameObject("Warm paper light").AddComponent<Light>();
            keyLight.transform.SetParent(transform, false);
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1f, .85f, .68f);
            keyLight.intensity = .88f;
            keyLight.shadowStrength = .84f;
            keyLight.transform.rotation = Quaternion.Euler(47f, -48f, 0f);
        }

        private void Update()
        {
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, .0001f, .04f);
            SaveNotice = Mathf.Max(0f, SaveNotice - dt);
            if (CurrentView == View.Logo)
            {
                LogoElapsed += dt;
                if (LogoElapsed >= 2.25f || Input.GetKeyDown(KeyCode.Escape))
                    CurrentView = View.Title;
                return;
            }
            if (CurrentView == View.PageTurn)
            {
                TickPageTurn(dt);
                return;
            }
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
            Vector3 move = Vector3.ClampMagnitude(new Vector3(horizontal, 0f, depth), 1f);
            if (!inChapel && move.sqrMagnitude > .001f)
                move = KeepOverDeck(move, dt);
            patrick.Tick(move, Input.GetKeyDown(KeyCode.Space),
                         dt, ReduceMotion ? 0f : 1f, followCamera);
            if (patrick.Stepped)
                sound.Step(false);
            if (patrick.Landed)
                sound.Step(true);

            safeTimer += dt;
            if (patrick.Grounded && safeTimer > .2f)
            {
                safeTimer = 0f;
                if (IsSafePosition(patrick.transform.position, inChapel))
                {
                    safePosition = patrick.transform.position;
                    safeYaw = patrick.Yaw;
                }
            }
            CheckNearby();

            if (Nearby != null && Input.GetKeyDown(KeyCode.E))
            {
                if (Nearby.Id == PaperCity.ChapelDoorId || Nearby.Id == "chapel-exit")
                    Travel();
                else
                {
                    CurrentView = View.Dialogue;
                    SaveRun(false);
                    sound.Page();
                }
                return;
            }

            saveTimer += dt;
            if (saveTimer >= tuning.autoSaveSeconds)
                SaveRun(true);
        }

        private void LateUpdate()
        {
            ApplyFog();
            AimCamera(false);
            var position = patrick.transform.position;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            atmosphere.Tick(position, dt, !inChapel && tuning.fogEnabled, ReduceMotion, tuning.fogColor);
            foldouts.Tick(position, dt, ReduceMotion, Quality);
        }

        private void ApplyFog()
        {
            bool enabled = !inChapel && tuning.fogEnabled;
            float start = tuning.fogStart;
            float end = Mathf.Max(start + 1f, tuning.fogEnd);
            Color background = inChapel ? new Color(.065f, .075f, .115f) : tuning.fogColor;
            if (RenderSettings.fog != enabled)
                RenderSettings.fog = enabled;
            if (RenderSettings.fogStartDistance != start)
                RenderSettings.fogStartDistance = start;
            if (RenderSettings.fogEndDistance != end)
                RenderSettings.fogEndDistance = end;
            if (RenderSettings.fogColor != tuning.fogColor)
                RenderSettings.fogColor = tuning.fogColor;
            if (followCamera.backgroundColor != background)
                followCamera.backgroundColor = background;
        }

        private void AimCamera(bool snap)
        {
            Vector3 focus = patrick.transform.position;
            focus.y = Mathf.Lerp(safePosition.y, focus.y, ReduceMotion ? 0f : .28f) + .9f;
            Quaternion orientation = Quaternion.Euler(tuning.cameraPitch, 0f, 0f);
            float distance = inChapel ? Mathf.Min(10.5f, tuning.cameraDistance) : tuning.cameraDistance;
            Vector3 cameraPosition = focus + orientation * (Vector3.back * distance);
            float blend = snap ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * tuning.cameraResponse);
            followCamera.transform.position = Vector3.Lerp(followCamera.transform.position, cameraPosition, blend);
            followCamera.transform.rotation = orientation;
            followCamera.fieldOfView = tuning.cameraFov;
        }

        private static float Axis(KeyCode positive, KeyCode negative) =>
            (Input.GetKey(positive) ? 1f : 0f) - (Input.GetKey(negative) ? 1f : 0f);

        private Vector3 KeepOverDeck(Vector3 move, float dt)
        {
            Vector3 position = patrick.transform.position;
            float distance = Mathf.Max(.1f, tuning.walkSpeed) * dt;
            if (city.HasWalkingSurfaceAt(position + move * distance))
                return move;
            // Slide along the edge when only one axis leads onto a supported surface.
            Vector3 alongX = new(move.x, 0f, 0f);
            Vector3 alongZ = new(0f, 0f, move.z);
            if (move.x != 0f && city.HasWalkingSurfaceAt(position + alongX * distance))
                return alongX;
            if (move.z != 0f && city.HasWalkingSurfaceAt(position + alongZ * distance))
                return alongZ;
            return Vector3.zero;
        }

        private void CheckNearby()
        {
            Vector3 position = patrick.transform.position;
            CityPoint nearest = null;
            float closestLandmark = 49f;
            float closestAction = float.PositiveInfinity;
            Nearby = null;
            foreach (CityPoint point in inChapel ? chapel.Points : city.Points)
                Consider(point, tuning.interactionDistance);
            if (!inChapel)
            {
                foreach (FogCityInteraction interaction in sceneInteractions)
                {
                    if (interaction != null && interaction.isActiveAndEnabled)
                        Consider(interaction.CreatePoint(), interaction.Radius);
                }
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

        internal void EnterGame()
        {
            if (CanContinue)
                CurrentView = View.SelectRun;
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
            if (run?.visited != null)
                visited.UnionWith(run.visited);
            TurnTo(run ?? new RunSave { position = city.Spawn, outsideReturn = city.ChapelReturn });
        }

        private void Travel()
        {
            bool entering = !inChapel;
            Vector3 returnPosition = entering
                ? city.ChapelReturn
                : (IsSafePosition(outsideReturn, false) ? outsideReturn : city.ChapelReturn);
            TurnTo(new RunSave
            {
                position = entering ? chapel.Spawn : returnPosition,
                yaw = entering ? 0f : outsideYaw,
                inChapel = entering,
                outsideReturn = returnPosition,
                outsideYaw = entering ? 180f : outsideYaw
            });
        }

        private void TurnTo(RunSave target)
        {
            turnDestination = target;
            turnSwapped = false;
            turnDuration = ReduceMotion ? 1.05f : 1.62f;
            TurnProgress = 0f;
            CurrentView = View.PageTurn;
            sound.Page();
        }

        private void TickPageTurn(float dt)
        {
            TurnProgress = Mathf.Min(1f, TurnProgress + dt / turnDuration);
            if (!turnSwapped && TurnProgress >= .76f)
            {
                turnSwapped = true;
                inChapel = turnDestination.inChapel;
                outsideReturn = turnDestination.outsideReturn;
                outsideYaw = float.IsFinite(turnDestination.outsideYaw) ? turnDestination.outsideYaw : 180f;
                safePosition = turnDestination.position;
                safeYaw = turnDestination.yaw;
                safeTimer = 0f;
                patrick.Place(safePosition, safeYaw);
                Place = inChapel ? "旧骨礼拜堂" : "骨脊城";
                AimCamera(true);
                CheckNearby();
                playing = true;
                SaveRun(false);
            }
            if (TurnProgress >= 1f)
                CurrentView = View.Walking;
        }

        private bool IsSafePosition(Vector3 position, bool inside) =>
            inside ? chapel.IsSafePosition(position) : city.IsSafePosition(position);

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
                    CurrentView = View.SelectRun;
                    break;
                case View.SelectRun:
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
            bool paper = Quality == 1;
            QualitySettings.shadows = paper ? ShadowQuality.All : ShadowQuality.Disable;
            QualitySettings.shadowDistance = paper ? 68f : 0f;
            QualitySettings.antiAliasing = paper ? 4 : 0;
            QualitySettings.vSyncCount = 0;
            AudioListener.volume = Volume;
            followCamera.allowMSAA = paper;
            keyLight.shadows = paper ? LightShadows.Soft : LightShadows.None;
            atmosphere.SetQuality(Quality);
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
                    float.IsFinite(data.position.z))
                {
                    if (!IsSafePosition(data.position, data.inChapel))
                        data.position = data.inChapel ? chapel.Spawn : city.Spawn;
                    return data;
                }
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
            savedRun = new RunSave
            {
                version = 1, position = safePosition, yaw = safeYaw, visited = places,
                inChapel = inChapel, outsideReturn = outsideReturn, outsideYaw = outsideYaw
            };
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
