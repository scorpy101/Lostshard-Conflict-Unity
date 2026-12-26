using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Lostshard.UnityGame.Editor
{
    internal static class TownSpiralPrefab
    {
        private const string Folder = "Assets/Lostshard/Generated/TownSpiral";
        private const string PrefabPath = Folder + "/Order_DoubleSpiral_v4.prefab";
        private const float Tau = Mathf.PI * 2f;

        private sealed class Builder
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<int> triangles = new List<int>();

            private static Vector3 P(float r, float a, float y)
                => new Vector3(r*Mathf.Cos(a), y, r*Mathf.Sin(a));

            private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int n = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                var normal = Vector3.Cross(b-a, c-a).normalized;
                bool flat = Mathf.Abs(normal.y) > 0.65f;
                var axis = d-a; axis.y = 0; axis.Normalize();
                foreach (var p in new[] { a, b, c, d })
                    uv.Add(flat ? new Vector2(p.x, p.z)/2.4f :
                        new Vector2(Vector3.Dot(p, axis), p.y)/2.4f);
                triangles.AddRange(new[] { n,n+1,n+2,n,n+2,n+3 });
            }

            internal void Band(float inner, float outer, float a, float b,
                float bottomA, float bottomB, float topA, float topB)
            {
                var ia=P(inner,a,bottomA); var ib=P(inner,b,bottomB);
                var oa=P(outer,a,bottomA); var ob=P(outer,b,bottomB);
                var IA=P(inner,a,topA); var IB=P(inner,b,topB);
                var OA=P(outer,a,topA); var OB=P(outer,b,topB);
                Face(IA,IB,OB,OA); Face(ia,oa,ob,ib);
                Face(oa,OA,OB,ob); Face(ib,IB,IA,ia);
                Face(ia,IA,OA,oa); Face(ob,OB,IB,ib);
            }

            internal Mesh Finish(string name)
            {
                var mesh = new Mesh { name = name };
                if (vertices.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents();
                return mesh;
            }
        }

        private static Mesh SaveMesh(string name, System.Action<Builder> build)
        {
            string path = Folder + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            var b = new Builder(); build(b); mesh = b.Finish(name);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static GameObject Part(Transform parent, string name, Mesh mesh, Material material, bool collider)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        private static Material Purple()
        {
            string path = Folder + "/AmethystStone_v4.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(TownLayoutArt.BasaltBlock) { name = "Amethyst stair stone" };
            mat.SetColor("_BaseColor", new Color(0.76f, 0.53f, 1f));
            mat.SetFloat("_Smoothness", 0.28f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static GameObject Build(float height, float inner, float outer)
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                System.IO.Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
            }
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null) return existing;
            const int steps = 48;
            var treadMesh = SaveMesh("ContinuousTreads_v4", b =>
            {
                for (int i=0; i<steps; i++)
                {
                    float a=Tau*i/steps, c=Tau*(i+1)/steps;
                    float top=height*(i+1)/steps;
                    b.Band(inner, outer, a, c, Mathf.Max(0,top-0.50f),
                        Mathf.Max(0,top-0.30f), top, top);
                }
            });
            var stringer = SaveMesh("HelicalStringer_v4", b =>
            {
                for (int i=0; i<96; i++)
                {
                    float a=Tau*i/96, c=Tau*(i+1)/96;
                    float ya=height*i/96, yc=height*(i+1)/96;
                    b.Band(outer-0.14f, outer+0.055f, a,c,
                        Mathf.Max(0,ya-0.48f),Mathf.Max(0,yc-0.48f),
                        Mathf.Max(0.04f,ya-0.17f),Mathf.Max(0.04f,yc-0.17f));
                }
            });
            var rail = SaveMesh("ContinuousHandrail_v4", b =>
            {
                for (int i=3; i<87; i++)
                {
                    float a=Tau*i/96, c=Tau*(i+1)/96;
                    float ya=height*i/96, yc=height*(i+1)/96;
                    b.Band(outer-0.15f,outer+0.07f,a,c,ya+0.64f,yc+0.64f,ya+0.76f,yc+0.76f);
                }
                for (int i=4; i<=86; i+=4)
                {
                    float a=Tau*i/96, y=height*i/96;
                    b.Band(outer-0.13f,outer+0.04f,a-0.018f,a+0.018f,
                        y-0.04f,y-0.04f,y+0.66f,y+0.66f);
                }
            });
            var trim = SaveMesh("SpiralTrim_v4", b =>
            {
                for (int i=0; i<96; i++)
                {
                    float a=Tau*i/96, c=Tau*(i+1)/96;
                    float ya=height*i/96, yc=height*(i+1)/96;
                    b.Band(outer+0.045f,outer+0.085f,a,c,
                        Mathf.Max(0,ya-0.30f),Mathf.Max(0,yc-0.30f),
                        Mathf.Max(0.025f,ya-0.23f),Mathf.Max(0.025f,yc-0.23f));
                }
            });
            var landing = SaveMesh("SpiralTopLanding_v4", b =>
            {
                for (int i=0; i<8; i++)
                {
                    float a=-Tau/48 + (Tau/48+Tau/24)*i/8;
                    float c=-Tau/48 + (Tau/48+Tau/24)*(i+1)/8;
                    b.Band(outer-0.20f,outer+2.25f,a,c,height-0.32f,height-0.32f,height+0.035f,height+0.035f);
                }
            });
            var root = new GameObject("Order Double Spiral");
            for (int i=0; i<2; i++)
            {
                var flight = new GameObject(i==0 ? "Golden flight" : "Purple flight").transform;
                flight.SetParent(root.transform, false);
                flight.localRotation = Quaternion.Euler(0, 90+i*180, 0);
                var stone = i==0 ? TownLayoutArt.LimestoneBlock : Purple();
                Part(flight, "Continuous walkable stairs", treadMesh, stone, true);
                Part(flight, "Stone stringer", stringer, stone, false);
                Part(flight, "Continuous balustrade", rail, stone, true);
                Part(flight, "Gilt edge", trim, TownLayoutArt.Gold, false);
                Part(flight, "Walk-off landing", landing, stone, true);
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        internal static void Place(Transform parent, float height, float inner, float outer)
        {
            var prefab = Build(height, inner, outer);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(parent, false);
        }
    }
}
