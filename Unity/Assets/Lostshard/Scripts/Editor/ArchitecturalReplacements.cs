using System.IO;
using UnityEditor;
using UnityEngine;

namespace Lostshard.UnityGame.Editor
{
    public static class ArchitecturalReplacements
    {
        public const string Folder = "Assets/Lostshard/Prefabs/Environment/Architecture";
        public const string BankPath = Folder + "/Order_OpenBank.prefab";
        public const string TorchPath = Folder + "/Chaos_FireTorch.prefab";

        [MenuItem("Lostshard/Architecture/Create bank and fire torch")]
        public static void Create()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var stone = MaterialAsset("Limestone", new Color(0.76f, 0.65f, 0.48f));
            var gold = MaterialAsset("GoldTrim", new Color(0.72f, 0.43f, 0.12f));
            var roof = MaterialAsset("BlueRoof", new Color(0.08f, 0.19f, 0.38f));
            var iron = MaterialAsset("DarkIron", new Color(0.12f, 0.10f, 0.09f));
            var fire = MaterialAsset("FireAmber", new Color(1, 0.23f, 0.025f), true);
            var core = MaterialAsset("FireCore", new Color(1, 0.72f, 0.18f), true);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(BankPath) == null)
                Save(BankPath, Bank(stone, gold, roof));
            if (AssetDatabase.LoadAssetAtPath<GameObject>(TorchPath) == null)
                Save(TorchPath, Torch(iron, gold, fire, core));
            AssetDatabase.SaveAssets();
        }

        private static Material MaterialAsset(string name, Color color, bool emission = false)
        {
            var path = Folder + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.25f);
            if (emission)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 2.5f);
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static GameObject Part(Transform parent, string name, PrimitiveType type,
            Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part;
        }

        private static GameObject Bank(Material stone, Material gold, Material roof)
        {
            var root = new GameObject("Order_OpenBank");
            var p = root.transform;
            Part(p, "Foundation", PrimitiveType.Cube, new Vector3(0, 0.15f, 0), new Vector3(12, 0.3f, 9), stone);
            Part(p, "Entrance step", PrimitiveType.Cube, new Vector3(0, 0.08f, 4.7f), new Vector3(8, 0.16f, 1.2f), stone);
            foreach (float x in new[] { -5f, -2.5f, 2.5f, 5f })
            foreach (float z in new[] { -3.5f, 3.5f })
            {
                Part(p, "Column base", PrimitiveType.Cube, new Vector3(x, 0.5f, z), new Vector3(0.95f, 0.4f, 0.95f), stone);
                Part(p, "Column", PrimitiveType.Cylinder, new Vector3(x, 2.45f, z), new Vector3(0.7f, 1.75f, 0.7f), stone);
                Part(p, "Capital", PrimitiveType.Cube, new Vector3(x, 4.2f, z), new Vector3(1, 0.35f, 1), stone);
            }
            Part(p, "Entablature", PrimitiveType.Cube, new Vector3(0, 4.55f, 0), new Vector3(12, 0.45f, 9), stone);
            Part(p, "Gold cornice", PrimitiveType.Cube, new Vector3(0, 4.82f, 0), new Vector3(12.2f, 0.12f, 9.2f), gold);
            foreach (float side in new[] { -1f, 1f })
            {
                var panel = Part(p, "Roof slope", PrimitiveType.Cube, new Vector3(side * 3, 5.8f, 0),
                    new Vector3(6.5f, 0.3f, 9.5f), roof);
                panel.transform.localRotation = Quaternion.Euler(0, 0, -side * 18);
            }
            Part(p, "Ridge", PrimitiveType.Cube, new Vector3(0, 6.85f, 0), new Vector3(0.25f, 0.2f, 9.6f), gold);
            Part(p, "Teller counter", PrimitiveType.Cube, new Vector3(0, 0.9f, -2.7f), new Vector3(6, 1.2f, 0.8f), stone);
            return root;
        }

        private static GameObject Torch(Material iron, Material gold, Material fire, Material core)
        {
            var root = new GameObject("Chaos_FireTorch");
            var p = root.transform;
            Part(p, "Foot", PrimitiveType.Cylinder, new Vector3(0, 0.1f, 0), new Vector3(0.65f, 0.1f, 0.65f), iron);
            Part(p, "Shaft", PrimitiveType.Cylinder, new Vector3(0, 0.75f, 0), new Vector3(0.16f, 0.65f, 0.16f), iron);
            Part(p, "Bowl", PrimitiveType.Cylinder, new Vector3(0, 1.4f, 0), new Vector3(0.55f, 0.12f, 0.55f), iron);
            Part(p, "Rim", PrimitiveType.Cylinder, new Vector3(0, 1.52f, 0), new Vector3(0.6f, 0.035f, 0.6f), gold);
            var flame = FlameMesh();
            var meshPath = Folder + "/FlameShape.asset";
            var savedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (savedMesh == null) { AssetDatabase.CreateAsset(flame, meshPath); savedMesh = flame; }
            else Object.DestroyImmediate(flame);
            var flameRoot = new GameObject("Animated 3D flame");
            flameRoot.transform.SetParent(p, false);
            flameRoot.transform.localPosition = new Vector3(0, 1.53f, 0);
            flameRoot.AddComponent<MeshFilter>().sharedMesh = savedMesh;
            flameRoot.AddComponent<MeshRenderer>().sharedMaterial = fire;
            flameRoot.AddComponent<AnimatedFlame>();
            var inner = new GameObject("Hot core");
            inner.transform.SetParent(flameRoot.transform, false);
            inner.transform.localScale = new Vector3(0.55f, 0.65f, 0.55f);
            inner.AddComponent<MeshFilter>().sharedMesh = savedMesh;
            inner.AddComponent<MeshRenderer>().sharedMaterial = core;
            var light = new GameObject("Fire light").AddComponent<Light>();
            light.transform.SetParent(flameRoot.transform, false);
            light.transform.localPosition = new Vector3(0, 0.3f, 0);
            light.type = LightType.Point;
            light.color = new Color(1, 0.32f, 0.06f);
            light.intensity = 2.5f;
            light.range = 5;
            return root;
        }

        private static Mesh FlameMesh()
        {
            const int sides = 10, rings = 7;
            var vertices = new Vector3[sides * rings];
            var triangles = new int[(rings - 1) * sides * 6];
            for (int r = 0; r < rings; r++)
            for (int s = 0; s < sides; s++)
            {
                float h = r / (float)(rings - 1);
                float a = s * Mathf.PI * 2 / sides + h * 0.8f;
                float radius = 0.23f * Mathf.Pow(1 - h, 0.7f) * (0.7f + Mathf.Sin(h * Mathf.PI));
                vertices[r * sides + s] = new Vector3(Mathf.Cos(a) * radius + h * h * 0.15f,
                    h * 0.8f, Mathf.Sin(a) * radius);
                if (r == rings - 1) continue;
                int i = (r * sides + s) * 6, v = r * sides + s, next = r * sides + (s + 1) % sides;
                triangles[i] = v; triangles[i + 1] = v + sides; triangles[i + 2] = next;
                triangles[i + 3] = next; triangles[i + 4] = v + sides; triangles[i + 5] = next + sides;
            }
            var mesh = new Mesh { name = "Sculpted flame", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void Save(string path, GameObject root)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
    }
}
