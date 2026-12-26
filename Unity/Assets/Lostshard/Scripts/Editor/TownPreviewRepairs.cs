using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lostshard.UnityGame.Editor
{
    public static class TownPreviewRepairs
    {
        [MenuItem("Lostshard/Town Previews/Connect monument and skull gates in a copy")]
        public static void CreateCopy()
        {
            var original = SceneManager.GetActiveScene();
            if (!original.path.StartsWith("Assets/Lostshard/TownPreview"))
                throw new System.InvalidOperationException("Activate a TownPreview scene first.");
            GameObject order = null, chaos = null;
            foreach (var root in original.GetRootGameObjects())
            {
                if (root.name == "Order_Town") order = root;
                if (root.name == "Chaos_Town") chaos = root;
            }
            if (order == null || chaos == null || order.transform.Find("CentralSpiral") == null ||
                chaos.transform.Find("Gates") == null)
                throw new System.InvalidOperationException("The active preview needs both towns and their generated groups.");

            int version = 15;
            while (File.Exists("Assets/Lostshard/TownPreview " + version + ".unity")) version++;
            string path = "Assets/Lostshard/TownPreview " + version + ".unity";
            if (!EditorSceneManager.SaveScene(original, path, true))
                throw new System.InvalidOperationException("Could not save the preview copy.");
            var copy = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(copy);
            GameObject newOrder = null, newChaos = null;
            foreach (var root in copy.GetRootGameObjects())
            {
                if (root.name == "Order_Town") newOrder = root;
                if (root.name == "Chaos_Town") newChaos = root;
            }
            var center = newOrder.transform.Find("CentralSpiral");
            for (int i = center.childCount-1; i >= 0; i--)
                Object.DestroyImmediate(center.GetChild(i).gameObject);
            TownMonumentArt.OrderCenter(center);

            var gates = newChaos.transform.Find("Gates");
            for (int i = gates.childCount-1; i >= 0; i--)
            {
                var child = gates.GetChild(i);
                if (child.name.StartsWith("Skull_Entrance") || child.name.StartsWith("Skull gate buttress") ||
                    child.name.StartsWith("Open basalt gate"))
                    Object.DestroyImmediate(child.gameObject);
            }
            var place = typeof(TownPreviewBuilder).GetMethod("PlaceSized", BindingFlags.Static | BindingFlags.NonPublic);
            for (int side = 0; side < 4; side++)
            {
                var rotation = Quaternion.Euler(0, side*90, 0);
                place.Invoke(null, new object[] { gates, "Chaos", "Skull_Entrance",
                    rotation * new Vector3(0, 0, 32), 10f, 8.5f, side*90f, false });
            }
            EditorSceneManager.MarkSceneDirty(copy);
            if (!EditorSceneManager.SaveScene(copy)) throw new System.InvalidOperationException("Could not save repaired preview.");
            Selection.activeGameObject = newOrder;
            var view = SceneView.lastActiveSceneView;
            if (view != null)
            {
                view.pivot = newOrder.transform.position + Vector3.up*5;
                view.rotation = Quaternion.Euler(25, -35, 0);
                view.size = 18;
                view.Repaint();
            }
            Debug.Log("Saved repaired preview at " + path + ". Original scene retained.");
        }
    }
}
