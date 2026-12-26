using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lostshard.UnityGame.Editor
{
    public static class GameplayPrototypeSetup
    {
        private const string Source = "Assets/Scenes/NetworkDev.unity";
        private const string ScenePath = "Assets/Lostshard/Scenes/Gameplay Prototype 1.unity";
        private const string ProfilePath = "Assets/Lostshard/Environment/Lostshard Environment Profile.asset";

        [MenuItem("Lostshard/Gameplay Prototype/Create or Open Prototype 1")]
        public static void OpenPrototype()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreatePrototype();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<EnvironmentProfile>(ProfilePath);
        }

        // Safe to call repeatedly. Existing prototype edits are preserved.
        public static void CreatePrototype()
        {
            var profile = AssetDatabase.LoadAssetAtPath<EnvironmentProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<EnvironmentProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null) return;
            if (!AssetDatabase.CopyAsset(Source, ScenePath))
                throw new InvalidOperationException("Could not copy NetworkDev.");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                T Find<T>() where T : Component => scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<T>(true)).FirstOrDefault();
                var world = Find<ChunkWorld>();
                var session = Find<GameplaySession>();
                var gameplay = Find<LostshardGameplay>();
                var rig = Find<PlayerCameraRig>();
                var motor = Find<PlayerMotor>();
                if (world == null || session == null || gameplay == null || rig == null || motor == null)
                    throw new InvalidOperationException("NetworkDev is missing a required component.");
                var worldObject = new SerializedObject(world);
                worldObject.FindProperty("environment").objectReferenceValue = profile;
                worldObject.ApplyModifiedPropertiesWithoutUndo();
                var workbench = session.gameObject.AddComponent<PrototypeWorkbench>();
                workbench.Configure(session, gameplay, rig);
                var workbenchObject = new SerializedObject(workbench);
                workbenchObject.FindProperty("session").objectReferenceValue = session;
                workbenchObject.FindProperty("gameplay").objectReferenceValue = gameplay;
                workbenchObject.FindProperty("cameraRig").objectReferenceValue = rig;
                workbenchObject.ApplyModifiedPropertiesWithoutUndo();
                var avatar = motor.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == "Replaceable Avatar");
                if (avatar != null)
                {
                    var motion = motor.gameObject.AddComponent<PrototypeAvatarMotion>();
                    motion.Configure(avatar);
                    EditorUtility.SetDirty(motion);
                }
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save prototype.");
                AssetDatabase.SaveAssets();
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
