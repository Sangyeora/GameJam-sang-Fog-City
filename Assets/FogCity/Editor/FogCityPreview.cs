using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FogCity.Editor
{
    [InitializeOnLoad]
    internal static class FogCityPreview
    {
        const string ScenePath = "Assets/FogCity/Scenes/FogCity.unity";
        const string ShowMenu = "Fog City/Show District Preview";
        const string HideMenu = "Fog City/Hide District Preview";
        static readonly HashSet<Object> assets = new();

        static GameObject root;
        static Scene owner;

        static FogCityPreview()
        {
            AssemblyReloadEvents.beforeAssemblyReload += Hide;
            EditorApplication.quitting += Hide;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode)
                    Hide();
            };
            EditorSceneManager.activeSceneChangedInEditMode += (_, next) =>
            {
                if (next != owner)
                    Hide();
            };
            EditorSceneManager.sceneClosing += (scene, _) =>
            {
                if (scene == owner)
                    Hide();
            };
        }

        [MenuItem(ShowMenu, true)]
        static bool CanShow() =>
            root == null &&
            !EditorApplication.isPlayingOrWillChangePlaymode &&
            PrefabStageUtility.GetCurrentPrefabStage() == null &&
            SceneManager.GetActiveScene().path == ScenePath;

        [MenuItem(ShowMenu)]
        static void Show()
        {
            if (!CanShow())
                return;

            owner = SceneManager.GetActiveScene();
            root = EditorUtility.CreateGameObjectWithHideFlags("Fog City District Preview", HideFlags.HideAndDontSave);
            try
            {
                PaperCity.Build(root.transform);
                CollectAssets();
                SceneView.lastActiveSceneView?.Frame(
                    new Bounds(new Vector3(0f, -2f, 1f), new Vector3(39f, 13f, 41f)), false);
                SceneView.RepaintAll();
            }
            catch
            {
                Hide();
                throw;
            }
        }

        [MenuItem(HideMenu, true)]
        static bool CanHide() => root != null;

        [MenuItem(HideMenu)]
        static void Hide()
        {
            if (root == null && assets.Count == 0)
                return;

            if (root != null)
            {
                CollectAssets();
                Object.DestroyImmediate(root);
            }

            foreach (Object asset in assets)
            {
                if (asset != null)
                    Object.DestroyImmediate(asset);
            }

            assets.Clear();
            root = null;
            owner = default;
            SceneView.RepaintAll();
        }

        static void CollectAssets()
        {
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
                Track(filter.sharedMesh);

            foreach (MeshCollider collider in root.GetComponentsInChildren<MeshCollider>(true))
                Track(collider.sharedMesh);

            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                foreach (Material material in renderer.sharedMaterials)
                    Track(material);
            }
        }

        static void Track(Object asset)
        {
            if (asset == null || EditorUtility.IsPersistent(asset) || !assets.Add(asset))
                return;

            asset.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
        }
    }
}
