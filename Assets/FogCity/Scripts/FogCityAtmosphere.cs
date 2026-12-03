using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FogCity
{
    internal sealed class FogCityAtmosphere : MonoBehaviour
    {
        private const int PoolWidth = 5;
        private const float CellSize = 10f;
        private static readonly int FogTint = Shader.PropertyToID("_FogTint");
        private static readonly int FogFocus = Shader.PropertyToID("_FogFocus");
        private static readonly int FogDrift = Shader.PropertyToID("_FogDrift");
        private static readonly int FogData = Shader.PropertyToID("_FogData");

        private readonly List<Sheet> banks = new();
        private readonly Sheet[] wisps = new Sheet[PoolWidth * PoolWidth];

        private Camera view;
        private MaterialPropertyBlock properties;
        private Material material;
        private Mesh sheetMesh;
        private float drift;
        private bool wantsExtraDepth;
        private bool fullQuality;

        private sealed class Sheet
        {
            internal readonly MeshRenderer Renderer;
            internal readonly bool Detail;

            internal Sheet(MeshRenderer renderer, bool detail)
            {
                Renderer = renderer;
                Detail = detail;
            }
        }

        internal static FogCityAtmosphere Build(Transform parent, Camera camera)
        {
            var root = new GameObject("Drifting mist");
            root.transform.SetParent(parent, false);
            var weather = root.AddComponent<FogCityAtmosphere>();
            weather.Initialize(camera);
            return weather;
        }

        private void Initialize(Camera camera)
        {
            view = camera;
            wantsExtraDepth = (view.depthTextureMode & DepthTextureMode.Depth) == 0;
            Shader shader = Resources.Load<Shader>("FogCity/DriftingMist");
            if (shader == null || !shader.isSupported)
            {
                Debug.LogWarning("The layered mist shader is unavailable. Distance fog still renders.");
                gameObject.SetActive(false);
                return;
            }

            material = new Material(shader) { name = "Mist paper" };
            properties = new MaterialPropertyBlock();
            sheetMesh = new Mesh
            {
                name = "Mist sheet",
                vertices = new[]
                {
                    new Vector3(-.5f, -.5f, 0f),
                    new Vector3(.5f, -.5f, 0f),
                    new Vector3(.5f, .5f, 0f),
                    new Vector3(-.5f, .5f, 0f)
                },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            sheetMesh.UploadMeshData(true);

            // Each layer sits below the walkable surface. The cliff faces and bridge decks
            // occlude the mist naturally, leaving the tops of the open routes clear.
            AddValley("Clock bridge ravine", 0f, 0f, 58f, 11f, 0f);
            AddValley("West ravine", -31f, 1f, 151f, 12f, 90f);
            AddValley("East ravine", 31f, 1f, 151f, 12f, 90f);
            AddValley("South ravine", 0f, -30.5f, 162f, 11f, 0f);
            AddValley("North ravine", 0f, 31.5f, 162f, 11f, 0f);
            AddValley("West shore ravine", -57f, -1.5f, 50f, 11f, 0f);
            AddValley("East shore ravine", 58f, -1.5f, 51f, 11f, 0f);

            for (int i = 0; i < wisps.Length; i++)
                wisps[i] = CreateSheet("Street wisp");
            SetQuality(1);
        }

        private void AddValley(string label, float x, float z, float length, float width, float yaw)
        {
            for (int depth = 0; depth < 2; depth++)
            {
                var layer = CreateSheet(label, depth == 1);
                Transform plane = layer.Renderer.transform;
                float height = depth == 0 ? -2.8f : -.72f;
                plane.localPosition = new Vector3(x, height - banks.Count * .003f, z);
                plane.localRotation = Quaternion.Euler(90f, yaw, 0f);
                plane.localScale = new Vector3(length, width, 1f);
                SetSheet(layer, depth == 0 ? .82f : .69f, banks.Count * .224f, 0f,
                    Mathf.Max(3.4f, length / width * 2.2f));
                banks.Add(layer);
            }
        }

        private Sheet CreateSheet(string label, bool detail = false)
        {
            var fog = new GameObject(label) { layer = 2 };
            fog.transform.SetParent(transform, false);
            fog.AddComponent<MeshFilter>().sharedMesh = sheetMesh;
            var renderer = fog.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return new Sheet(renderer, detail);
        }

        internal void SetQuality(int quality)
        {
            fullQuality = quality > 0;
            if (material == null)
                return;

            if (fullQuality)
                material.EnableKeyword("FOG_SOFT");
            else
                material.DisableKeyword("FOG_SOFT");

            foreach (Sheet bank in banks)
                bank.Renderer.enabled = !bank.Detail || fullQuality;

            UpdateDepth();
        }

        internal void Tick(Vector3 focus, float dt, bool enabled, bool reducedMotion, Color tint)
        {
            if (material == null)
                return;

            if (gameObject.activeSelf != enabled)
            {
                gameObject.SetActive(enabled);
                UpdateDepth();
            }
            if (!enabled)
                return;

            if (!reducedMotion)
                drift += Mathf.Clamp(dt, 0f, .05f);

            Color ink = Color.Lerp(tint, new Color(.81f, .85f, .93f), .52f);
            material.SetColor(FogTint, ink);
            material.SetVector(FogFocus, focus);
            material.SetFloat(FogDrift, drift);
            PlaceStreetWisps(focus);
        }

        private void PlaceStreetWisps(Vector3 focus)
        {
            int middleX = Mathf.FloorToInt(focus.x / CellSize);
            int middleZ = Mathf.FloorToInt(focus.z / CellSize);
            Vector3 viewDirection = view.transform.forward;
            Quaternion billboard = Quaternion.Euler(0f, Mathf.Atan2(viewDirection.x, viewDirection.z) * Mathf.Rad2Deg, 0f);
            for (int i = 0; i < wisps.Length; i++)
            {
                int x = middleX + i % PoolWidth - PoolWidth / 2;
                int z = middleZ + i / PoolWidth - PoolWidth / 2;
                Sheet wisp = wisps[i];
                float size = Random01(x, z, 11);
                wisp.Renderer.enabled = fullQuality || size > .37f;
                if (!wisp.Renderer.enabled)
                    continue;

                float seed = Random01(x, z, 42);
                float phase = drift * (.24f + size * .16f) + seed * (Mathf.PI * 2f);
                Vector3 position = new(
                    (x + .2f + .65f * seed) * CellSize + Mathf.Sin(phase) * 1.45f,
                    1.08f + size * 1.72f,
                    (z + .18f + .69f * Random01(x, z, 8)) * CellSize + Mathf.Cos(phase * .63f) * .85f
                );
                Transform sheet = wisp.Renderer.transform;
                sheet.SetPositionAndRotation(position + transform.position, billboard);
                sheet.localScale = new Vector3(11f + size * 8f, 4.6f + size * 2.5f, 1f);
                SetSheet(wisp, fullQuality ? .50f + seed * .18f : .43f, seed, 1f, 4.3f);
            }
        }

        private void UpdateDepth()
        {
            if (!wantsExtraDepth || view == null)
                return;
            if (fullQuality && gameObject.activeSelf)
                view.depthTextureMode |= DepthTextureMode.Depth;
            else
                view.depthTextureMode &= ~DepthTextureMode.Depth;
        }

        private void SetSheet(Sheet layer, float density, float seed, float local, float stretch)
        {
            properties.SetVector(FogData, new Vector4(density, seed, local, stretch));
            layer.Renderer.SetPropertyBlock(properties);
        }

        private static float Random01(int x, int z, int salt)
        {
            unchecked
            {
                uint hash = (uint)(x * 73856093 ^ z * 19349663 ^ salt * 83492791);
                hash ^= hash >> 16;
                hash *= 0x7feb352d;
                hash ^= hash >> 15;
                hash *= 0x846ca68b;
                hash ^= hash >> 16;
                return (hash & 0xffff) / 65535f;
            }
        }

        private void OnDestroy()
        {
            if (view != null && wantsExtraDepth && fullQuality)
                view.depthTextureMode &= ~DepthTextureMode.Depth;
            if (sheetMesh != null)
                Destroy(sheetMesh);
            if (material != null)
                Destroy(material);
        }
    }
}
