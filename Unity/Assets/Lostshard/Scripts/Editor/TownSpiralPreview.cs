using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lostshard.UnityGame.Editor
{
    public static class TownSpiralPreview
    {
        [MenuItem("Lostshard/Town Previews/Replace stairs in a preview copy")]
        public static void Create()
        {
            var original = SceneManager.GetActiveScene();
            if (!original.path.StartsWith("Assets/Lostshard/TownPreview"))
                throw new System.InvalidOperationException("Activate a town preview first.");
            GameObject order = null;
            foreach (var root in original.GetRootGameObjects())
                if (root.name == "Order_Town") order = root;
            if (order == null || order.transform.Find("CentralSpiral") == null)
                throw new System.InvalidOperationException("Order's generated center was not found.");

            int version = 16;
            while (File.Exists("Assets/Lostshard/TownPreview " + version + ".unity")) version++;
            string path = "Assets/Lostshard/TownPreview " + version + ".unity";
            if (!EditorSceneManager.SaveScene(original, path, true))
                throw new System.InvalidOperationException("Could not copy the preview.");
            var copy = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(copy);
            var roots = copy.GetRootGameObjects();
            foreach (var root in roots) if (root.name == "Order_Town") order = root;
            var center = order.transform.Find("CentralSpiral");
            for (int i = center.childCount-1; i >= 0; i--)
            {
                var child = center.GetChild(i);
                if (child.name == "Gold stair flight" || child.name == "Purple stair flight" ||
                    child.name.StartsWith("Order Double Spiral"))
                    Object.DestroyImmediate(child.gameObject);
            }
            TownSpiralPrefab.Place(center, 9.5f, 2.3f, 4.35f);

            float start = order.transform.position.z, target = start;
            bool occupied;
            do
            {
                target += 200; occupied = false;
                for (int i=0; i<SceneManager.sceneCount; i++)
                {
                    var other = SceneManager.GetSceneAt(i);
                    if (other == copy) continue;
                    foreach (var r in other.GetRootGameObjects())
                        if ((r.name == "Order_Town" || r.name == "Chaos_Town") &&
                            Mathf.Abs(r.transform.position.z-target)<120) occupied = true;
                }
            } while (occupied);
            foreach (var root in roots) root.transform.position += Vector3.forward*(target-start);
            EditorSceneManager.MarkSceneDirty(copy);
            if (!EditorSceneManager.SaveScene(copy))
                throw new System.InvalidOperationException("Could not save the spiral preview.");
            Selection.activeGameObject = order;
            var view = SceneView.lastActiveSceneView;
            if (view != null)
            {
                view.pivot = order.transform.position+Vector3.up*5;
                view.rotation = Quaternion.Euler(23,-35,0); view.size = 18; view.Repaint();
            }
            Debug.Log("Saved continuous spiral preview at " + path);
        }
    }
}
