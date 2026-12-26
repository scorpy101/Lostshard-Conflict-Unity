using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lostshard.UnityGame.Editor
{
    public static class LostshardPlaytestSetup
    {
        public const string Source = "Assets/Lostshard/Scenes/Gameplay Prototype 1.unity";
        public const string Destination = "Assets/Lostshard/Scenes/Lostshard Playtest.unity";

        [MenuItem("Lostshard/Play Lostshard")]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Create();
            EditorSceneManager.OpenScene(Destination, OpenSceneMode.Single);
        }

        public static string Create()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination) != null) return Destination;
            if (!AssetDatabase.CopyAsset(Source, Destination)) throw new InvalidOperationException("Could not copy playtest base.");
            var scene = EditorSceneManager.OpenScene(Destination, OpenSceneMode.Additive);
            try
            {
                T Find<T>() where T : Component => scene.GetRootGameObjects()
                    .SelectMany(g => g.GetComponentsInChildren<T>(true)).FirstOrDefault();
                var world = Find<ChunkWorld>();
                var motor = Find<PlayerMotor>();
                var session = Find<GameplaySession>();
                var gameplay = Find<LostshardGameplay>();
                var rig = Find<PlayerCameraRig>();
                var login = Find<LocalLoginView>();
                if (world == null || motor == null || session == null || gameplay == null || rig == null || login == null)
                    throw new InvalidOperationException("Playtest base is missing a required component.");
                var worldSettings = new SerializedObject(world);
                worldSettings.FindProperty("prototypeInventory").boolValue = false;
                worldSettings.FindProperty("authoredTerrain").boolValue = true;
                worldSettings.ApplyModifiedPropertiesWithoutUndo();

                void Disable<T>() where T : Behaviour
                {
                    foreach (var item in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)))
                        item.enabled = false;
                }
                Disable<BuildingPlaytest>();
                Disable<PrototypeWorkbench>();
                Disable<PrototypeAvatarMotion>();
                Disable<SessionReadout>();
                Disable<global::WorldStatusView>();
                var oldReadout = Find<SessionReadout>();
                if (oldReadout != null)
                {
                    var label = new SerializedObject(oldReadout).FindProperty("label").objectReferenceValue as UnityEngine.UI.Text;
                    if (label != null) label.gameObject.SetActive(false);
                }
                foreach (var go in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)))
                    if (go.name == "RefreshWorldButton" || go.name == "WorldStatus" || go.name == "Replaceable Avatar")
                        go.gameObject.SetActive(false);
                var rigSettings = new SerializedObject(rig);
                rigSettings.FindProperty("worldAvatar").objectReferenceValue = null;
                rigSettings.ApplyModifiedPropertiesWithoutUndo();

                var visual = motor.gameObject.AddComponent<LostshardCharacterVisual>();
                var visualSettings = new SerializedObject(visual);
                visualSettings.FindProperty("cameraRig").objectReferenceValue = rig;
                visualSettings.FindProperty("controller").objectReferenceValue = motor.GetComponent<CharacterController>();
                visualSettings.FindProperty("localSession").objectReferenceValue = session;
                visualSettings.ApplyModifiedPropertiesWithoutUndo();

                var districts = new GameObject("Authored Lostshard districts");
                SceneManager.MoveGameObjectToScene(districts, scene);
                var presenter = districts.AddComponent<AuthoredDistricts>();
                var districtSettings = new SerializedObject(presenter);
                districtSettings.FindProperty("player").objectReferenceValue = motor.transform;
                districtSettings.FindProperty("districtShader").objectReferenceValue = Shader.Find("Lostshard/Authored District");
                districtSettings.ApplyModifiedPropertiesWithoutUndo();
                var plants = districts.AddComponent<TownPlants>();
                var plantSettings = new SerializedObject(plants);
                plantSettings.FindProperty("player").objectReferenceValue = motor.transform;
                plantSettings.FindProperty("environment").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnvironmentProfile>(
                    "Assets/Lostshard/Environment/Lostshard Environment Profile.asset");
                plantSettings.ApplyModifiedPropertiesWithoutUndo();
                var remote = districts.AddComponent<RemoteCharacterPresenter>();
                var remoteSettings = new SerializedObject(remote);
                remoteSettings.FindProperty("gameplay").objectReferenceValue = gameplay;
                remoteSettings.ApplyModifiedPropertiesWithoutUndo();

                session.gameObject.AddComponent<PlaytestInterface>().Configure(session, gameplay, rig, rig.GetComponent<Camera>(), login);
                // Match the standalone Order welcome hall spawn.
                var x = 17.7592f;
                var z = 44.3f + (29.65f - 44.3f) * 1.58f;
                motor.transform.position = new Vector3(x, (float)WorldTerrain.Height(x, z) + 2.33f, z + 1.88f);
                motor.transform.rotation = Quaternion.identity;
                EditorUtility.SetDirty(motor);

                var sun = Find<Light>();
                if (sun != null)
                {
                    sun.type = LightType.Directional;
                    sun.color = new Color(1f, 0.91f, 0.78f);
                    sun.intensity = 1.15f;
                    sun.transform.rotation = Quaternion.Euler(47, -32, 0);
                    sun.shadows = LightShadows.Soft;
                }
                // Render settings belong to the active scene.
                var previous = SceneManager.GetActiveScene();
                SceneManager.SetActiveScene(scene);
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.55f,.69f,.80f);
                RenderSettings.ambientEquatorColor = new Color(.41f,.47f,.49f);
                RenderSettings.ambientGroundColor = new Color(.24f,.24f,.27f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(.65f,.77f,.81f);
                RenderSettings.fogDensity = .009f;
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the new playtest.");
                SceneManager.SetActiveScene(previous);
                AssetDatabase.SaveAssets();
                return Destination;
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
