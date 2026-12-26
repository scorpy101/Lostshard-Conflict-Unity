using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Lostshard.UnityGame.Editor
{
    internal static class TownMonumentArt
    {
        private const string Folder = "Assets/Lostshard/Generated/TownMonumentArt";
        private const float Tau = Mathf.PI * 2f;
        private const float DeckY = 9.5f;
        private const float StairInner = 2.3f, StairOuter = 4.35f, DeckOuter = 8.7f;

        private sealed class Surface
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<int> triangles = new List<int>();

            private static Vector3 P(float r, float a, float y)
                => new Vector3(r * Mathf.Cos(a), y, r * Mathf.Sin(a));

            private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool planar = false)
            {
                int n = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                if (planar)
                    foreach (var p in new[] { a, b, c, d }) uv.Add(new Vector2(p.x, p.z) / 3f);
                else
                {
                    float w = Vector3.Distance(a, d) / 3f, h = Vector3.Distance(a, b) / 3f;
                    uv.Add(Vector2.zero); uv.Add(new Vector2(0, h));
                    uv.Add(new Vector2(w, h)); uv.Add(new Vector2(w, 0));
                }
                triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }

            internal void Wedge(float inner, float outer, float a, float b, float bottom, float top)
            {
                var ia = P(inner, a, bottom); var ib = P(inner, b, bottom);
                var oa = P(outer, a, bottom); var ob = P(outer, b, bottom);
                var IA = P(inner, a, top); var IB = P(inner, b, top);
                var OA = P(outer, a, top); var OB = P(outer, b, top);
                Quad(IA, IB, OB, OA, true);
                Quad(ia, oa, ob, ib, true);
                Quad(oa, OA, OB, ob);
                Quad(ib, IB, IA, ia);
                Quad(ia, IA, OA, oa);
                Quad(ob, OB, IB, ib);
            }

            internal Mesh Finish(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static Mesh MeshAsset(string name, System.Action<Surface> build)
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                System.IO.Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
            }
            string path = Folder + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;
            var surface = new Surface();
            build(surface);
            var mesh = surface.Finish(name);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static GameObject MeshPart(Transform parent, string name, Mesh mesh, Material material, bool collision)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (collision) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        private static GameObject Detail(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = TownLayoutArt.Part(parent, name, type, pos, scale, mat);
            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
            return go;
        }

        private static Vector3 At(float radius, float angle, float y)
            => new Vector3(radius * Mathf.Cos(angle), y, radius * Mathf.Sin(angle));

        private static Material Accent(string name, Color color, Color emission)
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                System.IO.Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
            }
            string path = Folder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", 0.45f);
            if (emission.maxColorComponent > 0)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        internal static Material WarmGlass => Accent("LanternAmber", new Color(1f, 0.58f, 0.16f), new Color(1.6f, 0.65f, 0.12f));
        private static Material Purple
        {
            get
            {
                var mat = Accent("AmethystStone", new Color(0.40f, 0.25f, 0.55f), Color.black);
                mat.SetTexture("_BaseMap", TownLayoutArt.Terrace(false).GetTexture("_BaseMap"));
                mat.SetFloat("_Smoothness", 0.3f);
                EditorUtility.SetDirty(mat);
                return mat;
            }
        }

        private static Material Water
        {
            get
            {
                var mat = Accent("FountainWater", new Color(0.22f, 0.72f, 0.95f), new Color(0.015f, 0.10f, 0.15f));
                string path = Folder + "/WaterFlow.png";
                if (!System.IO.File.Exists(path))
                {
                    const int size = 128;
                    var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
                    var pixels = new Color[size*size];
                    for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float u = Tau*x/size, v = Tau*y/size;
                        float streak = Mathf.Sin(12*u + 1.3f*Mathf.Sin(2*v + 3*u));
                        float ripple = Mathf.Sin(7*u - 3*v);
                        float value = Mathf.Clamp01(0.78f + 0.13f*streak + 0.07f*ripple);
                        pixels[y*size+x] = new Color(value, value, value);
                    }
                    tex.SetPixels(pixels); tex.Apply();
                    System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                }
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
                mat.SetFloat("_Smoothness", 0.75f);
                EditorUtility.SetDirty(mat);
                return mat;
            }
        }

        internal static void OrderCenter(Transform parent)
        {
            var foundation = MeshAsset("MonumentFooting_v2", s =>
            {
                for (int i = 0; i < 64; i++)
                {
                    float a = Tau*i/64, b = Tau*(i+1)/64;
                    s.Wedge(0.01f, DeckOuter+1.0f, a, b, -0.02f, 0.16f);
                    s.Wedge(DeckOuter-0.5f, DeckOuter+0.65f, a, b, 0.16f, 0.32f);
                }
            });
            MeshPart(parent, "Stepped foundation", foundation, TownLayoutArt.LimestoneBlock, true);

            if (TownLandmarkPreview.PlaceArt(parent))
            {
                var deck = MeshAsset("WalkableRing_v2", s =>
                {
                    for (int i = 0; i < 64; i++)
                        s.Wedge(StairOuter, DeckOuter, Tau*i/64, Tau*(i+1)/64, DeckY-0.32f, DeckY);
                });
                var collision = MeshPart(parent, "Walkable terrace collision", deck, TownLayoutArt.LimestoneBlock, true);
                collision.GetComponent<MeshRenderer>().enabled = false;
                var support = MeshAsset("GardenStructuralDeck_v3", s =>
                {
                    for (int i = 0; i < 64; i++)
                        s.Wedge(StairOuter+0.015f, DeckOuter-0.015f, Tau*i/64, Tau*(i+1)/64,
                            DeckY-0.64f, DeckY-0.035f);
                });
                MeshPart(parent, "Continuous terrace support deck", support, TownLayoutArt.LimestoneBlock, false);
            }
            else
            {
                var deck = MeshAsset("WalkableRing_v2", s =>
                {
                    for (int i = 0; i < 64; i++)
                        s.Wedge(StairOuter, DeckOuter, Tau*i/64, Tau*(i+1)/64, DeckY-0.32f, DeckY);
                });
                var deckCollision = MeshPart(parent, "Walkable terrace collision", deck, TownLayoutArt.LimestoneBlock, true);
                bool ringArt = false;
                for (int q = 0; q < 4; q++)
                    ringArt |= TownPrefabMonument.FittedArt(parent, "Garden_RingSegment", true,
                        StairOuter, DeckOuter, 0, new Vector3(0, DeckY+0.53f, 0), -90*q);
                if (ringArt) deckCollision.GetComponent<MeshRenderer>().enabled = false;
                if (ringArt)
                {
                    var supportDeck = MeshAsset("GardenStructuralDeck_v3", surface =>
                    {
                        for (int i = 0; i < 64; i++)
                            surface.Wedge(StairOuter+0.015f, DeckOuter-0.015f, Tau*i/64, Tau*(i+1)/64,
                                DeckY-0.64f, DeckY-0.035f);
                    });
                    MeshPart(parent, "Continuous terrace support deck", supportDeck, TownLayoutArt.LimestoneBlock, false);
                    var joints = MeshAsset("GardenTerraceJoint_v3", surface =>
                    {
                        surface.Wedge(StairOuter, DeckOuter, -0.055f, 0.055f, DeckY-0.06f, DeckY+0.025f);
                    });
                    for (int q = 0; q < 4; q++)
                    {
                        var jointCap = MeshPart(parent, "Terrace seam cap", joints, TownLayoutArt.LimestoneBlock, false);
                        jointCap.transform.localRotation = Quaternion.Euler(0, -90*q, 0);
                    }
                }


                TownSpiralPrefab.Place(parent, DeckY, StairInner, StairOuter);

            }

            for (int i = 0; i < 8; i++)
            {
                float a = Tau*(i+0.5f)/8;
                TownPrefabMonument.PlaceColumn(parent, At(6.5f, a, 0.30f), DeckY-0.60f, 1.65f,
                    -a*Mathf.Rad2Deg);
            }
            var basin = new GameObject("Central fountain").transform;
            basin.SetParent(parent, false);
            TownLayoutArt.Part(basin, "Basin", PrimitiveType.Cylinder, new Vector3(0, 0.20f, 0),
                new Vector3(3.5f, 0.20f, 3.5f), TownLayoutArt.LimestoneBlock);
            Detail(basin, "Pool surface", PrimitiveType.Cylinder, new Vector3(0, 0.41f, 0),
                new Vector3(3.1f, 0.025f, 3.1f), Water);
            var stream = Detail(basin, "Water column", PrimitiveType.Cylinder, new Vector3(0, 4.85f, 0),
                new Vector3(1.1f, 4.4f, 1.1f), Water);
            stream.AddComponent<TownWaterFlow>();
            Detail(basin, "Water outlet", PrimitiveType.Cylinder, new Vector3(0, 9.23f, 0),
                new Vector3(1.4f, 0.09f, 1.4f), TownLayoutArt.Gold);
        }

        // The origin is the wall face. Local +Z points out into the street.
        internal static void WallLantern(Transform parent, Vector3 pos, float yaw)
        {
            var mount = new GameObject("Wall lantern").transform;
            mount.SetParent(parent, false); mount.localPosition = pos;
            mount.localRotation = Quaternion.Euler(0, yaw, 0);
            Detail(mount, "Backplate", PrimitiveType.Cube, new Vector3(0, 0, 0.025f), new Vector3(0.28f, 0.64f, 0.09f), TownLayoutArt.Dark);
            Detail(mount, "Bracket", PrimitiveType.Cube, new Vector3(0, -0.20f, 0.27f), new Vector3(0.10f, 0.10f, 0.52f), TownLayoutArt.Gold);
            Detail(mount, "Glass", PrimitiveType.Cube, new Vector3(0, 0.04f, 0.48f), new Vector3(0.28f, 0.36f, 0.28f), WarmGlass);
            Detail(mount, "Base", PrimitiveType.Cube, new Vector3(0, -0.16f, 0.48f), new Vector3(0.37f, 0.07f, 0.37f), TownLayoutArt.Dark);
            Detail(mount, "Cap", PrimitiveType.Cube, new Vector3(0, 0.25f, 0.48f), new Vector3(0.39f, 0.09f, 0.39f), TownLayoutArt.Dark);
            foreach (float x in new[] {-0.15f, 0.15f})
            foreach (float z in new[] {0.33f, 0.63f})
                Detail(mount, "Frame", PrimitiveType.Cube, new Vector3(x, 0.04f, z), new Vector3(0.035f, 0.37f, 0.035f), TownLayoutArt.Gold);
        }

        internal static void ChaosWallBacking(Transform parent, Quaternion rotation)
        {
            var side = new GameObject("Connected basalt masonry").transform;
            side.SetParent(parent, false); side.localRotation = rotation;
            foreach (float sign in new[] {-1f, 1f})
            {
                TownLayoutArt.Part(side, "Continuous wall", PrimitiveType.Cube,
                    new Vector3(sign*18.05f, 2.75f, 32), new Vector3(27.9f, 5.5f, 2.3f), TownLayoutArt.BasaltBlock);
                TownLayoutArt.Part(side, "Wall coping", PrimitiveType.Cube,
                    new Vector3(sign*18.05f, 5.51f, 32), new Vector3(27.9f, 0.22f, 2.5f), TownLayoutArt.Dark);
                WallLantern(side, new Vector3(sign*12, 2.7f, 30.82f), 180);
                WallLantern(side, new Vector3(sign*24, 2.7f, 30.82f), 180);
            }
        }

        private static Mesh RockMesh(int variant)
        {
            // Accent ensures the generated asset folder exists.
            var rockMaterial = TownLayoutArt.BasaltBlock;
            Accent("CavernStone", new Color(0.39f, 0.33f, 0.32f), Color.black);
            string path = Folder + "/CavernRock_" + variant + "_v1.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;
            const int sides = 11, levels = 5;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            Vector3 Point(int level, int side)
            {
                float a = Tau*(side % sides)/sides;
                float t = level/(float)(levels-1);
                float radius = (0.52f - 0.32f*t*t) *
                    (1 + 0.17f*Mathf.Sin(a*3 + variant*1.9f) + 0.11f*Mathf.Cos(a*5 + level*1.3f));
                return new Vector3(radius*Mathf.Cos(a) + t*0.07f*Mathf.Sin(variant+1),
                    t + (level == 0 ? 0 : 0.035f*Mathf.Sin(a*3 + variant)),
                    radius*Mathf.Sin(a));
            }
            for (int level = 0; level < levels-1; level++)
            for (int side = 0; side < sides; side++)
            {
                int n = vertices.Count;
                vertices.AddRange(new[] { Point(level, side), Point(level+1, side),
                    Point(level+1, side+1), Point(level, side+1) });
                uv.AddRange(new[] { new Vector2(side/(float)sides, level/4f),
                    new Vector2(side/(float)sides, (level+1)/4f),
                    new Vector2((side+1)/(float)sides, (level+1)/4f),
                    new Vector2((side+1)/(float)sides, level/4f) });
                triangles.AddRange(new[] { n, n+1, n+2, n, n+2, n+3 });
            }
            for (int side = 0; side < sides; side++)
            {
                int n = vertices.Count;
                vertices.AddRange(new[] { new Vector3(0, 1, 0), Point(levels-1, side+1), Point(levels-1, side) });
                uv.AddRange(new[] { new Vector2(.5f,.5f), new Vector2(1,0), new Vector2(0,0) });
                triangles.AddRange(new[] { n, n+1, n+2 });
            }
            var mesh = new Mesh { name = "Cavern rock " + variant };
            mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        internal static void ChaosCavern(Transform parent)
        {
            var spawn = new GameObject("Soul sand arrival").transform;
            spawn.SetParent(parent, false);
            var sand = Accent("SoulSand", new Color(0.47f, 0.34f, 0.25f), Color.black);
            sand.SetTexture("_BaseMap", TownLayoutArt.Terrace(false).GetTexture("_BaseMap"));
            EditorUtility.SetDirty(sand);
            TownLayoutArt.Part(spawn, "Arrival shelf", PrimitiveType.Cube,
                new Vector3(0, -0.40f, -39), new Vector3(9, 0.65f, 10), sand);

            LavaPools(parent);
        }

        private static void LavaPools(Transform parent)
        {
            var lava = Accent("MoltenLava_v2", Color.white, Color.white);
            const string texturePath = Folder + "/MoltenCrust_v2.png";
            if (!System.IO.File.Exists(texturePath))
            {
                const int size = 256;
                var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
                var pixels = new Color[size*size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = Tau*x/size, v = Tau*y/size;
                    float warp = Mathf.Sin(3*u+2*v) + 0.45f*Mathf.Sin(7*v-4*u);
                    float crack = Mathf.Abs(Mathf.Sin(5*u + 2*Mathf.Sin(3*v) + warp)
                        + Mathf.Cos(4*v - 2*u + 0.8f*warp));
                    float grain = (Mathf.Sin(31*u+23*v)*Mathf.Cos(27*v-19*u)+1)*0.5f;
                    Color color = crack < 0.075f ? new Color(1f,0.83f,0.24f) :
                        crack < 0.19f ? new Color(1f,0.39f,0.035f) :
                        crack < 0.35f ? new Color(0.72f,0.12f,0.015f) :
                        Color.Lerp(new Color(0.10f,0.025f,0.025f), new Color(0.30f,0.055f,0.025f), grain);
                    pixels[y*size+x] = color;
                }
                tex.SetPixels(pixels); tex.Apply();
                System.IO.File.WriteAllBytes(texturePath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            lava.SetTexture("_BaseMap", texture);
            lava.SetTexture("_EmissionMap", texture);
            lava.SetColor("_EmissionColor", new Color(1.3f, 1.1f, 0.8f));
            lava.SetFloat("_Smoothness", 0.3f);
            EditorUtility.SetDirty(lava);

            const string meshPath = Folder + "/LavaPool_v2.asset";
            var disk = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (disk == null)
            {
                const int count = 48;
                var vertices = new System.Collections.Generic.List<Vector3> { Vector3.zero };
                var uv = new System.Collections.Generic.List<Vector2> { new Vector2(.5f,.5f) };
                var triangles = new System.Collections.Generic.List<int>();
                for (int i = 0; i < count; i++)
                {
                    float a = Tau*i/count;
                    float r = 0.88f + 0.08f*Mathf.Sin(3*a+0.5f) + 0.04f*Mathf.Cos(7*a);
                    float x = r*Mathf.Cos(a), z = r*Mathf.Sin(a);
                    vertices.Add(new Vector3(x,0,z));
                    uv.Add(new Vector2(0.5f+x*0.5f,0.5f+z*0.5f));
                    triangles.Add(0); triangles.Add((i+1)%count+1); triangles.Add(i+1);
                }
                disk = new Mesh { name = "Irregular lava surface" };
                disk.SetVertices(vertices); disk.SetUVs(0,uv); disk.SetTriangles(triangles,0);
                disk.RecalculateNormals(); disk.RecalculateBounds();
                AssetDatabase.CreateAsset(disk, meshPath);
            }

            var locations = new[] { new Vector3(10,0,-23), new Vector3(-23,0,8),
                new Vector3(23,0,-8), new Vector3(8,0,21) };
            for (int p = 0; p < locations.Length; p++)
            {
                var pool = new GameObject("Lava pool " + (p+1)).transform;
                pool.SetParent(parent, false); pool.localPosition = locations[p];
                pool.localRotation = Quaternion.Euler(0, p*37, 0);
                float radius = 3.0f + (p%2)*0.45f;
                var surface = MeshPart(pool, "Molten surface", disk, lava, false);
                surface.transform.localPosition = new Vector3(0,0.12f,0);
                surface.transform.localScale = new Vector3(radius,1,radius*0.76f);
                for (int i = 0; i < 14; i++)
                {
                    float a = Tau*i/14;
                    float r = 0.88f + 0.08f*Mathf.Sin(3*a+0.5f) + 0.04f*Mathf.Cos(7*a);
                    var rock = MeshPart(pool, "Basalt rim", RockMesh((i+p)%3), TownLayoutArt.BasaltBlock, false);
                    rock.transform.localPosition = new Vector3(radius*r*Mathf.Cos(a), -0.08f, radius*0.76f*r*Mathf.Sin(a));
                    rock.transform.localRotation = Quaternion.Euler(0, i*47, 0);
                    rock.transform.localScale = new Vector3(0.48f + (i%3)*0.12f, 0.29f + (i%2)*0.13f, 0.48f);
                }
            }
        }
    }
}

