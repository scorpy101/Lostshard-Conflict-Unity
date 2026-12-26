using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Lostshard.UnityGame.Editor
{
    public sealed class PrototypeAnimatorSetup : EditorWindow
    {
        private AnimationClip idle, walk, run;

        [MenuItem("Lostshard/Gameplay Prototype/Create locomotion controller")]
        private static void Open() => GetWindow<PrototypeAnimatorSetup>("Locomotion controller");

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Choose clips from the same rig. Speed thresholds match Player Motor walking and sprinting defaults.", MessageType.Info);
            idle = (AnimationClip)EditorGUILayout.ObjectField("Idle", idle, typeof(AnimationClip), false);
            walk = (AnimationClip)EditorGUILayout.ObjectField("Walk", walk, typeof(AnimationClip), false);
            run = (AnimationClip)EditorGUILayout.ObjectField("Run (optional)", run, typeof(AnimationClip), false);
            using (new EditorGUI.DisabledScope(idle == null || walk == null))
                if (GUILayout.Button("Save Animator Controller")) Save();
        }

        private void Save()
        {
            var path = EditorUtility.SaveFilePanelInProject("Save locomotion controller", "Lostshard Locomotion", "controller", "Choose a project folder.");
            if (string.IsNullOrEmpty(path)) return;
            path = AssetDatabase.GenerateUniqueAssetPath(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Moving", AnimatorControllerParameterType.Bool);
            controller.CreateBlendTreeInController("Locomotion", out var tree);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0);
            tree.AddChild(walk, 4);
            if (run != null) tree.AddChild(run, 6);
            var machine = controller.layers[0].stateMachine;
            foreach (var child in machine.states)
                if (child.state.motion == tree) machine.defaultState = child.state;
            EditorUtility.SetDirty(tree);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Selection.activeObject = controller;
        }
    }
}
