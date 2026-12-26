using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lostshard.UnityGame.Editor
{
    public static class EditableUiMigration
    {
        private const string ScenePath = "Assets/Lostshard/Scenes/Lostshard Playtest.unity";

        [MenuItem("Lostshard/UI/Make playtest UI editable")]
        public static void MakeEditable()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var ui = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PlaytestInterface>(true))
                .FirstOrDefault();
            if (ui == null) throw new InvalidOperationException("PlaytestInterface was not found in the playtest scene.");
            ui.CreateEditableCanvas();
            EditorUtility.SetDirty(ui);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
