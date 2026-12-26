using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lostshard.UnityGame.Editor
{
    internal static class TownPreviewLighting
    {
        internal static void Apply(Scene scene)
        {
            var lights = new System.Collections.Generic.List<Light>();
            foreach (var root in scene.GetRootGameObjects())
                lights.AddRange(root.GetComponentsInChildren<Light>(true));
            Light sun = lights.Find(l => l.type == LightType.Directional && l.enabled && l.gameObject.activeInHierarchy);
            if (sun == null)
            {
                sun = new GameObject("Town sunlight").AddComponent<Light>();
                SceneManager.MoveGameObjectToScene(sun.gameObject, scene);
            }
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.90f, 0.78f);
            sun.intensity = 0.95f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48, -35, 0);
            Light fill = lights.Find(l => l.name == "Town sky fill");
            if (fill == null)
            {
                fill = new GameObject("Town sky fill").AddComponent<Light>();
                SceneManager.MoveGameObjectToScene(fill.gameObject, scene);
            }
            fill.type = LightType.Directional;
            fill.color = new Color(0.65f, 0.78f, 1f);
            fill.intensity = 0.35f;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(32, 145, 0);
            var old = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.60f, 0.68f, 0.80f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.49f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.25f, 0.25f);
            if (old.IsValid() && old.isLoaded) SceneManager.SetActiveScene(old);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        [MenuItem("Lostshard/Town Previews/Restore active preview lighting")]
        private static void Restore()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.path.StartsWith("Assets/Lostshard/TownPreview")) return;
            Apply(scene);
        }
    }
}
