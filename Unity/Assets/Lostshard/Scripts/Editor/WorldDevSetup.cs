using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lostshard.UnityGame.Editor
{
    public static class WorldDevSetup
    {
        private const string ScenePath = "Assets/Lostshard/Scenes/WorldDev.unity";
        private const string GroundPath = "Assets/Lostshard/Materials/WorldDev Ground.mat";
        private const string RockPath = "Assets/Lostshard/Prefabs/WorldDev Rock.prefab";

        [MenuItem("Lostshard/Open World Dev")]
        public static void OpenWorldDev()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                OpenOrCreate();
        }

        public static void SetupAndCheck()
        {
            OpenOrCreate();
            CheckMeshes();
            Debug.Log("Lostshard World Dev: setup and terrain checks passed.");
        }

        private static void OpenOrCreate()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            foreach (var folder in new[] { "Scenes", "Materials", "Prefabs" })
                if (!AssetDatabase.IsValidFolder($"Assets/Lostshard/{folder}"))
                    AssetDatabase.CreateFolder("Assets/Lostshard", folder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ground = GroundMaterial();
            var world = new GameObject("World").AddComponent<ChunkWorld>();
            var player = new GameObject("Player");
            const float startX = 3.5f, startZ = 4.5f;
            player.transform.position = new Vector3(startX, (float)WorldTerrain.Height(startX, startZ) + 0.04f, startZ);
            var body = player.AddComponent<CharacterController>();
            body.radius = 0.26f;
            body.height = 1.55f;
            body.center = new Vector3(0, body.height / 2, 0);
            body.skinWidth = 0.035f;
            body.stepOffset = 0.37f;
            var avatar = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            avatar.name = "Replaceable Avatar";
            avatar.transform.SetParent(player.transform, false);
            avatar.transform.localPosition = new Vector3(0, 0.77f, 0);
            avatar.transform.localScale = new Vector3(0.45f, 0.75f, 0.45f);
            UnityEngine.Object.DestroyImmediate(avatar.GetComponent<Collider>());
            var camera = new GameObject("Main Camera");
            camera.tag = "MainCamera";
            camera.transform.position = player.transform.position + Vector3.up * 1.4f;
            var lens = camera.AddComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color(0.58f, 0.72f, 0.86f);
            lens.nearClipPlane = 0.07f;
            camera.AddComponent<AudioListener>();
            var view = camera.AddComponent<PlayerCameraRig>();
            view.Configure(player.transform, body, avatar.GetComponent<Renderer>());
            player.AddComponent<PlayerMotor>().SetView(view);
            world.Configure(player.transform, ground, RockPrefab(ground));

            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.35f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(48, -38, 0);
            RenderSettings.ambientLight = new Color(0.58f, 0.63f, 0.70f);
            AddAnchor("Order Anchor", 2.5f, 44.3f);
            AddAnchor("Chaos Surface Anchor", 25.5f, -38.1f);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException($"Could not save {ScenePath}.");
            AssetDatabase.SaveAssets();
        }

        private static void AddAnchor(string name, float x, float z)
        {
            var anchor = new GameObject(name);
            anchor.transform.position = new Vector3(x, (float)WorldTerrain.Height(x, z), z);
        }

        private static Material GroundMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(GroundPath);
            if (existing != null)
                return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("The Universal Render Pipeline shader did not load.");
            var ground = new Material(shader) { color = new Color(0.41f, 0.53f, 0.27f) };
            AssetDatabase.CreateAsset(ground, GroundPath);
            return ground;
        }

        private static GameObject RockPrefab(Material material)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(RockPath);
            if (existing != null)
                return existing;
            var rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rock.name = "WorldDev Rock";
            rock.transform.localScale = new Vector3(0.55f, 0.45f, 0.59f);
            rock.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(rock.GetComponent<Collider>());
            var prefab = PrefabUtility.SaveAsPrefabAsset(rock, RockPath);
            UnityEngine.Object.DestroyImmediate(rock);
            return prefab;
        }

        private static void CheckMeshes()
        {
            var left = ChunkWorld.CreateMesh(new Vector2Int(-1, 0));
            var right = ChunkWorld.CreateMesh(Vector2Int.zero);
            try
            {
                const int stride = (int)(WorldTerrain.ChunkSize / WorldTerrain.CellSize) + 1;
                var leftPositions = left.vertices;
                var rightPositions = right.vertices;
                var leftNormals = left.normals;
                var rightNormals = right.normals;
                for (var row = 0; row < stride; row++)
                {
                    var a = row * stride + stride - 1;
                    var b = row * stride;
                    if (leftPositions[a].y != rightPositions[b].y || leftNormals[a] != rightNormals[b])
                        throw new InvalidOperationException("Terrain disagrees across the zero boundary.");
                }
                var key = new Vector2Int(-2, 0);
                var first = ChunkWorld.PropPosition(key, 317);
                if (first != ChunkWorld.PropPosition(key, 317) || first == ChunkWorld.PropPosition(key, 842) ||
                    ChunkWorld.ChunkAt(new Vector3(-0.1f, 0, 0)) != new Vector2Int(-1, 0))
                    throw new InvalidOperationException("Seed or negative coordinate check failed.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(left);
                UnityEngine.Object.DestroyImmediate(right);
            }
        }
    }
}
