using System.IO;
using UnityEditor;
using UnityEngine;

namespace Lostshard.UnityGame.Editor
{
    internal static class TownLayoutArt
    {
        private const string Folder = "Assets/Lostshard/Generated/TownLayoutArt";

        internal static Material Stone => MaterialAsset("PaleStone", new Color(0.67f, 0.57f, 0.43f));
        internal static Material Gold => MaterialAsset("Gold", new Color(0.85f, 0.58f, 0.16f));
        internal static Material Light => MaterialAsset("BlueStone", new Color(0.20f, 0.39f, 0.67f));
        internal static Material Dark => MaterialAsset("DarkStone", new Color(0.15f, 0.13f, 0.19f));
        internal static Material Timber => MaterialAsset("DarkTimber", new Color(0.29f, 0.14f, 0.12f));
        internal static Material Roof
        {
            get
            {
                EnsureFolder();
                const string path = Folder + "/CinderTiles.png";
                if (!File.Exists(path))
                {
                    const int size = 256;
                    var texture = new Texture2D(size, size, TextureFormat.RGB24, false);
                    var pixels = new Color[size * size];
                    for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        int row = y / 32, shifted = (x + (row % 2) * 16) % size;
                        int tile = shifted / 32, u = shifted % 32, v = y % 32;
                        float shade = ((row * 13 + tile * 7) % 8) * 0.008f;
                        float edge = u < 2 || v < 2 ? -0.12f : v < 5 ? 0.09f : 0;
                        pixels[y * size + x] = new Color(0.38f + shade + edge, 0.13f + shade * 0.6f + edge * 0.6f,
                            0.15f + shade * 0.6f + edge * 0.6f);
                    }
                    texture.SetPixels(pixels); texture.Apply();
                    File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                }
                var material = MaterialAsset("CinderTiles", Color.white);
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
                EditorUtility.SetDirty(material);
                return material;
            }
        }
        internal static Material Meadow => MaterialAsset("Meadow", new Color(0.27f, 0.40f, 0.20f));
        internal static Material Ash => MaterialAsset("AshGround", new Color(0.24f, 0.21f, 0.23f));

        internal static Material Terrace(bool chaos)
        {
            if (chaos)
            {
                var paving = StreetMaterial();
                var material = MaterialAsset("BasaltTerrace", Color.white);
                material.SetColor("_BaseColor", new Color(0.65f, 0.61f, 0.67f));
                material.SetFloat("_Smoothness", 0.12f);
                material.SetTexture("_BaseMap", paving.GetTexture("_BaseMap"));
                material.SetTextureScale("_BaseMap", new Vector2(11, 11));
                EditorUtility.SetDirty(material);
                return material;
            }
            EnsureFolder();
            const string path = Folder + "/LimestonePaving.png";
            if (!File.Exists(path))
            {
                const int size = 256;
                var texture = new Texture2D(size, size, TextureFormat.RGB24, false);
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int row = y / 64, shifted = (x + (row % 2) * 32) % size;
                    int col = shifted / 64, u = shifted % 64, v = y % 64;
                    float variation = ((row * 7 + col * 11) % 9) * 0.008f;
                    float grain = (unchecked((uint)(x * 73856093 ^ y * 19349663)) & 255) / 255f * 0.025f;
                    float edge = u < 2 || v < 2 ? -0.16f : u < 5 || v < 5 ? 0.06f : 0;
                    pixels[y * size + x] = new Color(0.66f + variation + grain + edge,
                        0.56f + variation + grain + edge, 0.43f + variation + grain + edge);
                }
                texture.SetPixels(pixels); texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            var stone = MaterialAsset("LimestoneTerrace", Color.white);
            stone.SetColor("_BaseColor", new Color(0.91f, 0.86f, 0.77f));
            stone.SetFloat("_Smoothness", 0.15f);
            stone.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            stone.SetTextureScale("_BaseMap", new Vector2(11, 11));
            EditorUtility.SetDirty(stone);
            return stone;
        }

        internal static Material BasaltBlock
        {
            get
            {
                var material = MaterialAsset("BasaltBlocks", Color.white);
                material.SetTexture("_BaseMap", StreetMaterial().GetTexture("_BaseMap"));
                EditorUtility.SetDirty(material);
                return material;
            }
        }

        internal static Material LimestoneBlock
        {
            get
            {
                var material = MaterialAsset("LimestoneBlocks", Color.white);
                material.SetTexture("_BaseMap", Terrace(false).GetTexture("_BaseMap"));
                EditorUtility.SetDirty(material);
                return material;
            }
        }

        internal static void OrderWall(Transform parent, Vector3 position, float length, float yaw)
        {
            var wall = new GameObject("Stone rampart footing").transform;
            wall.SetParent(parent, false); wall.localPosition = position; wall.localRotation = Quaternion.Euler(0, yaw, 0);
            Part(wall, "Masonry", PrimitiveType.Cube, new Vector3(0, 2.65f, 0),
                new Vector3(length + 0.06f, 5.3f, 2.3f), LimestoneBlock);
            Part(wall, "Plinth", PrimitiveType.Cube, new Vector3(0, 0.25f, 0),
                new Vector3(length + 0.08f, 0.5f, 2.7f), Stone);
            Part(wall, "String course", PrimitiveType.Cube, new Vector3(0, 5.22f, 0),
                new Vector3(length + 0.06f, 0.22f, 2.55f), Stone);
            Part(wall, "Buttress", PrimitiveType.Cube, new Vector3(length / 2, 2.6f, 0),
                new Vector3(0.8f, 5.2f, 2.85f), LimestoneBlock);
            foreach (float face in new[] { -1f, 1f })
            {
                Part(wall, "Panel surround", PrimitiveType.Cube, new Vector3(0, 3.15f, face * 1.17f),
                    new Vector3(2.1f, 1.5f, 0.12f), Stone);
                Part(wall, "Blue inset", PrimitiveType.Cube, new Vector3(0, 3.15f, face * 1.24f),
                    new Vector3(1.8f, 1.22f, 0.08f), Light);
                var emblem = Part(wall, "Gilt ornament", PrimitiveType.Cube, new Vector3(0, 3.15f, face * 1.30f),
                    new Vector3(0.47f, 0.47f, 0.08f), Gold);
                emblem.transform.localRotation = Quaternion.Euler(0, 0, 45);
            }
        }

        internal static void OrderLantern(Transform parent, Vector3 position, float yaw)
        {
            var post = new GameObject("Lantern post").transform;
            post.SetParent(parent, false); post.localPosition = position; post.localRotation = Quaternion.Euler(0, yaw, 0);
            Part(post, "Foot", PrimitiveType.Cube, new Vector3(0, 0.12f, 0), new Vector3(0.7f, 0.24f, 0.7f), Stone);
            Part(post, "Shaft", PrimitiveType.Cube, new Vector3(0, 1.15f, 0), new Vector3(0.32f, 1.9f, 0.32f), LimestoneBlock);
            Part(post, "Capital", PrimitiveType.Cube, new Vector3(0, 2.1f, 0), new Vector3(0.60f, 0.22f, 0.60f), Gold);
        }

        internal static void ChaosCorner(Transform parent, Vector3 position)
        {
            var tower = new GameObject("Basalt corner tower").transform;
            tower.SetParent(parent, false); tower.localPosition = position;
            Part(tower, "Footing", PrimitiveType.Cube, new Vector3(0, 0.3f, 0), new Vector3(5.5f, 0.6f, 5.5f), BasaltBlock);
            Part(tower, "Tower", PrimitiveType.Cube, new Vector3(0, 3.5f, 0), new Vector3(4.7f, 6.4f, 4.7f), BasaltBlock);
            Part(tower, "Cornice", PrimitiveType.Cube, new Vector3(0, 6.65f, 0), new Vector3(5.3f, 0.4f, 5.3f), Timber);
            Part(tower, "Battlement deck", PrimitiveType.Cube, new Vector3(0, 6.95f, 0), new Vector3(5.6f, 0.3f, 5.6f), BasaltBlock);
            foreach (float x in new[] { -1.85f, 1.85f })
            foreach (float z in new[] { -1.85f, 1.85f })
                Part(tower, "Corner pier", PrimitiveType.Cube, new Vector3(x, 3.5f, z),
                    new Vector3(1.15f, 6.5f, 1.15f), BasaltBlock);
            foreach (float x in new[] { -2.2f, 0f, 2.2f })
            foreach (float z in new[] { -2.2f, 2.2f })
                Part(tower, "Merlon", PrimitiveType.Cube, new Vector3(x, 7.5f, z), new Vector3(0.95f, 0.9f, 0.95f), BasaltBlock);
            foreach (float x in new[] { -2.2f, 2.2f })
                Part(tower, "Merlon", PrimitiveType.Cube, new Vector3(x, 7.5f, 0), new Vector3(0.95f, 0.9f, 0.95f), BasaltBlock);
        }

        internal static void ChaosGate(Transform parent, Vector3 position, float yaw)
        {
            var gate = new GameObject("Open basalt gate").transform;
            gate.SetParent(parent, false); gate.localPosition = position; gate.localRotation = Quaternion.Euler(0, yaw, 0);
            foreach (float side in new[] { -1f, 1f })
            {
                Part(gate, "Jamb footing", PrimitiveType.Cube, new Vector3(side * 3.5f, 0.22f, 0), new Vector3(2, 0.44f, 3), BasaltBlock);
                Part(gate, "Jamb", PrimitiveType.Cube, new Vector3(side * 3.5f, 2.9f, 0), new Vector3(1.65f, 5.6f, 2.5f), BasaltBlock);
                Part(gate, "Impost", PrimitiveType.Cube, new Vector3(side * 3.5f, 2.5f, 0), new Vector3(1.95f, 0.25f, 2.8f), Timber);
                foreach (float face in new[] { -1f, 1f })
                    Part(gate, "Jamb moulding", PrimitiveType.Cube, new Vector3(side * 3.85f, 3.15f, face * 1.30f),
                        new Vector3(0.24f, 5.3f, 0.22f), Timber);
            }
            for (int i = 0; i <= 12; i++)
            {
                float angle = i * Mathf.PI / 12;
                var block = Part(gate, "Arch stone", PrimitiveType.Cube,
                    new Vector3(2.95f * Mathf.Cos(angle), 2.55f + 2.95f * Mathf.Sin(angle), 0),
                    new Vector3(0.87f, 0.82f, 2.5f), BasaltBlock);
                block.transform.localRotation = Quaternion.Euler(0, 0, i * 15 + 90);
                foreach (float face in new[] { -1f, 1f })
                {
                    var trim = Part(gate, "Arch moulding", PrimitiveType.Cube,
                        new Vector3(3.34f * Mathf.Cos(angle), 2.55f + 3.34f * Mathf.Sin(angle), face * 1.29f),
                        new Vector3(0.88f, 0.18f, 0.18f), Timber);
                    trim.transform.localRotation = Quaternion.Euler(0, 0, i * 15 + 90);
                }
            }
            Part(gate, "Lintel", PrimitiveType.Cube, new Vector3(0, 6.05f, 0), new Vector3(9, 0.8f, 2.7f), BasaltBlock);
            Part(gate, "Coping", PrimitiveType.Cube, new Vector3(0, 6.5f, 0), new Vector3(9.4f, 0.24f, 2.95f), Timber);
            for (int x = -4; x <= 4; x += 2)
                Part(gate, "Gate battlement", PrimitiveType.Cube, new Vector3(x, 6.9f, 0),
                    new Vector3(0.85f, 0.65f, 2.3f), BasaltBlock);
        }

        internal static void ChaosApproach(Transform parent, float yaw)
        {
            var approach = new GameObject("Gate approach").transform;
            approach.SetParent(parent, false); approach.localRotation = Quaternion.Euler(0, yaw, 0);
            Part(approach, "Paved approach", PrimitiveType.Cube, new Vector3(0, -0.13f, 36.5f),
                new Vector3(5, 0.25f, 9), StreetMaterial());
        }

        internal static void OrderApproach(Transform parent, float yaw)
        {
            var approach = new GameObject("Gate approach").transform;
            approach.SetParent(parent, false); approach.localRotation = Quaternion.Euler(0, yaw, 0);
            Part(approach, "Stone approach", PrimitiveType.Cube, new Vector3(0, -0.13f, 36.5f),
                new Vector3(5, 0.25f, 9), LimestoneBlock);
        }

        private static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(Folder)) return;
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
        }

        private static Material MaterialAsset(string name, Color color)
        {
            EnsureFolder();
            var path = Folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        internal static GameObject Part(Transform parent, string name, PrimitiveType type,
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

        internal static Mesh StepMesh()
        {
            EnsureFolder();
            const string path = Folder + "/SpiralStep.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;
            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int n = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            Vector3 Point(float radius, float angle, float y) =>
                new(radius * Mathf.Cos(angle), y, radius * Mathf.Sin(angle));
            float half = Mathf.PI / 32;
            var a = Point(2.75f, -half, 0); var b = Point(2.75f, half, 0);
            var c = Point(4.8f, half, 0); var d = Point(4.8f, -half, 0);
            var down = Vector3.down * 0.16f;
            Quad(a, b, c, d); Quad(d + down, c + down, b + down, a + down);
            Quad(d, c, c + down, d + down); Quad(b, a, a + down, b + down);
            Quad(a, d, d + down, a + down); Quad(c, b, b + down, c + down);
            var mesh = new Mesh { name = "Spiral step", vertices = vertices.ToArray(), triangles = triangles.ToArray() };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        internal static void SpiralPlatform(Transform parent)
        {
            Part(parent, "Circular foundation", PrimitiveType.Cylinder, new Vector3(0, -0.14f, 0),
                new Vector3(10.7f, 0.18f, 10.7f), LimestoneBlock);
            for (int face = 0; face < 4; face++)
            {
                var arch = new GameObject("Carved platform arch").transform;
                arch.SetParent(parent, false); arch.localRotation = Quaternion.Euler(0, face * 90, 0);
                for (int i = 0; i <= 10; i++)
                {
                    float angle = i * Mathf.PI / 10;
                    var stone = Part(arch, "Arch voussoir", PrimitiveType.Cube,
                        new Vector3(1.58f * Mathf.Cos(angle), 2.05f + 1.58f * Mathf.Sin(angle), 1.59f),
                        new Vector3(0.52f, 0.38f, 0.46f), Stone);
                    stone.transform.localRotation = Quaternion.Euler(0, 0, i * 18 + 90);
                }
            }
            Part(parent, "Platform trim", PrimitiveType.Cylinder, new Vector3(0, 3.70f, 0),
                new Vector3(5.8f, 0.12f, 5.8f), Gold);
            Part(parent, "Tree platform", PrimitiveType.Cylinder, new Vector3(0, 3.90f, 0),
                new Vector3(5.7f, 0.10f, 5.7f), Stone);
            Part(parent, "Inlaid border", PrimitiveType.Cylinder, new Vector3(0, 4.005f, 0),
                new Vector3(5.35f, 0.008f, 5.35f), Gold);
            Part(parent, "Inlaid stone", PrimitiveType.Cylinder, new Vector3(0, 4.02f, 0),
                new Vector3(5.10f, 0.008f, 5.10f), Stone);
        }

        internal static void BankDetails(Transform parent, Bounds bounds)
        {
            var center = parent.InverseTransformPoint(bounds.center);
            float floor = parent.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z)).y;
            Part(parent, "Rectangular bank floor", PrimitiveType.Cube,
                new Vector3(center.x, floor - 0.09f, center.z),
                new Vector3(bounds.size.x + 0.6f, 0.27f, bounds.size.z + 0.6f), Stone);
        }

        internal static void CinderRoof(Transform parent, float width, float depth, float y)
        {
            EnsureFolder();
            const string gablePath = Folder + "/CinderGable.asset";
            var gable = AssetDatabase.LoadAssetAtPath<Mesh>(gablePath);
            if (gable == null)
            {
                gable = new Mesh { name = "Cinder gable" };
                gable.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f),
                    new Vector3(0, 1, -0.5f), new Vector3(-0.5f, 0, 0.5f),
                    new Vector3(0.5f, 0, 0.5f), new Vector3(0, 1, 0.5f) };
                gable.triangles = new[] { 0, 2, 1, 3, 4, 5, 0, 3, 5, 0, 5, 2,
                    1, 2, 5, 1, 5, 4, 0, 1, 4, 0, 4, 3 };
                gable.RecalculateNormals(); gable.RecalculateBounds();
                AssetDatabase.CreateAsset(gable, gablePath);
            }
            foreach (float end in new[] { -1f, 1f })
            {
                var wall = new GameObject("Closed gable", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
                wall.transform.SetParent(parent, false);
                wall.transform.localPosition = new Vector3(0, y - 0.06f, end * (depth / 2 - 0.22f));
                wall.transform.localScale = new Vector3(width, width * 0.20f, 0.25f);
                wall.GetComponent<MeshFilter>().sharedMesh = gable;
                wall.GetComponent<MeshRenderer>().sharedMaterial = Timber;
                wall.GetComponent<MeshCollider>().sharedMesh = gable;
            }
            foreach (float side in new[] { -1f, 1f })
            {
                var roof = Part(parent, "Cinder roof", PrimitiveType.Cube,
                    new Vector3(side * width / 4, y + width * 0.10f, 0),
                    new Vector3(width * 0.58f, 0.30f, depth + 0.7f), Roof);
                roof.transform.localRotation = Quaternion.Euler(0, 0, -side * 22);
            }
            Part(parent, "Ridge beam", PrimitiveType.Cube, new Vector3(0, y + width * 0.20f, 0),
                new Vector3(0.23f, 0.25f, depth + 0.8f), Timber);
            foreach (float side in new[] { -1f, 1f })
            for (int i = 0; i < 5; i++)
            {
                var rib = Part(parent, "Roof seam", PrimitiveType.Cube,
                    new Vector3(side * width / 4, y + width * 0.10f + 0.17f, (i - 2) * depth / 5),
                    new Vector3(width * 0.58f, 0.035f, 0.055f), Timber);
                rib.transform.localRotation = Quaternion.Euler(0, 0, -side * 22);
            }
        }

        private static Material StreetMaterial()
        {
            EnsureFolder();
            const string texturePath = Folder + "/CinderPaving.png";
            if (!File.Exists(texturePath))
            {
                const int size = 256;
                var texture = new Texture2D(size, size, TextureFormat.RGB24, false);
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int row = y / 64, shifted = (x + (row % 2) * 32) % size;
                    int col = shifted / 64, u = shifted % 64, v = y % 64;
                    uint hash = unchecked((uint)(x * 73856093 ^ y * 19349663));
                    float noise = (hash & 255) / 255f * 0.025f;
                    float tile = ((row * 7 + col * 11) % 9) * 0.006f;
                    float bevel = u < 2 || v < 2 ? -0.11f : u < 5 || v < 5 ? 0.055f : 0;
                    pixels[y * size + x] = new Color(0.23f + tile + noise + bevel,
                        0.20f + tile + noise + bevel, 0.24f + tile + noise + bevel);
                }
                texture.SetPixels(pixels); texture.Apply();
                File.WriteAllBytes(texturePath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
            }
            var material = MaterialAsset("CinderPaving", Color.white);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static void ChaosStreet(Transform parent, Quaternion rotation)
        {
            EnsureFolder();
            const string path = Folder + "/CinderStreet.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "Cinder street" };
                mesh.vertices = new[] { new Vector3(-2.5f, 0, 0), new Vector3(2.5f, 0, 0),
                    new Vector3(2.5f, 0, 27), new Vector3(-2.5f, 0, 27) };
                mesh.uv = new[] { Vector2.zero, new Vector2(5f / 6, 0), new Vector2(5f / 6, 27f / 6), new Vector2(0, 27f / 6) };
                mesh.triangles = new[] { 0, 3, 2, 0, 2, 1 };
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, path);
            }
            var arm = new GameObject("Paved street").transform;
            arm.SetParent(parent, false);
            arm.localRotation = rotation;
            arm.localPosition = rotation * new Vector3(0, 0.03f, 5);
            var surface = new GameObject("Cinder paving", typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
            surface.transform.SetParent(arm, false);
            surface.GetComponent<MeshFilter>().sharedMesh = mesh;
            surface.GetComponent<MeshRenderer>().sharedMaterial = StreetMaterial();
            var collider = surface.GetComponent<BoxCollider>();
            collider.center = new Vector3(0, -0.06f, 13.5f); collider.size = new Vector3(5, 0.12f, 27);
            foreach (float side in new[] { -1f, 1f })
                Part(arm, "Street edging", PrimitiveType.Cube, new Vector3(side * 2.55f, -0.04f, 13.5f),
                    new Vector3(0.13f, 0.12f, 27), Timber);
        }
    }
}
