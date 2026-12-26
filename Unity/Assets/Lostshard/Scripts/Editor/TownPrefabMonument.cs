using UnityEditor;
using UnityEngine;

namespace Lostshard.UnityGame.Editor
{
    // Retains the generated art's UVs and materials while fitting its silhouette
    // to the measured radius and rise of the monument.
    internal static class TownPrefabMonument
    {
        private const string Folder = "Assets/Lostshard/Generated/TownMonumentArt";
        private const string Source = "Assets/Lostshard/Generated/TownAssets_HQ/Order/";

        internal static GameObject SourcePrefab(string name)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Source + name + "/" + name + ".prefab");
            return p != null ? p : AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Lostshard/Generated/TownAssets/Order/" + name + "/" + name + ".prefab");
        }

        internal static void PlaceColumn(Transform parent, Vector3 position, float height, float width, float yaw)
        {
            var prefab = SourcePrefab("Garden_Column");
            if (prefab == null) return;
            var holder = new GameObject("Textured garden column").transform;
            holder.SetParent(parent, false);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(holder, false);
            Bounds b = BoundsOf(instance);
            if (b.size.y < 0.01f) return;
            float horizontal = width / Mathf.Max(b.size.x, b.size.z);
            holder.localScale = new Vector3(horizontal, height / b.size.y, horizontal);
            holder.localRotation = Quaternion.Euler(0, yaw, 0);
            b = BoundsOf(instance);
            holder.position += parent.TransformPoint(position) - new Vector3(b.center.x, b.min.y, b.center.z);
        }

        private static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds();
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        internal static bool FittedArt(Transform parent, string sourceName, bool ring,
            float inner, float outer, float rise, Vector3 position, float yaw, bool openExit = false)
        {
            var prefab = SourcePrefab(sourceName);
            if (prefab == null) return false;
            var filter = prefab.GetComponentInChildren<MeshFilter>(true);
            var renderer = prefab.GetComponentInChildren<MeshRenderer>(true);
            if (filter == null || renderer == null || filter.sharedMesh == null) return false;
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                System.IO.Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
            }
            string path = Folder + "/" + sourceName + "_Fitted_v2.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                var original = filter.sharedMesh;
                var vertices = original.vertices;
                var points = new Vector3[vertices.Length];
                var bounds = new Bounds(filter.transform.TransformPoint(vertices[0]), Vector3.zero);
                for (int i = 0; i < vertices.Length; i++)
                {
                    points[i] = filter.transform.TransformPoint(vertices[i]);
                    bounds.Encapsulate(points[i]);
                }
                float cx = bounds.min.x, cz = ring ? bounds.min.z : bounds.max.z;
                var angles = new float[points.Length];
                var radii = new float[points.Length];
                float amin = float.PositiveInfinity, amax = float.NegativeInfinity;
                float rmin = float.PositiveInfinity, rmax = float.NegativeInfinity;
                for (int i = 0; i < points.Length; i++)
                {
                    float x = points[i].x-cx, z = ring ? points[i].z-cz : cz-points[i].z;
                    angles[i] = Mathf.Atan2(z, x);
                    radii[i] = Mathf.Sqrt(x*x+z*z);
                    amin = Mathf.Min(amin, angles[i]); amax = Mathf.Max(amax, angles[i]);
                    rmin = Mathf.Min(rmin, radii[i]); rmax = Mathf.Max(rmax, radii[i]);
                }
                float floor = bounds.min.y + bounds.size.y * 0.72f;
                for (int i = 0; i < vertices.Length; i++)
                {
                    float a = (angles[i]-amin)/Mathf.Max(0.001f, amax-amin)*Mathf.PI*0.5f;
                    float r = Mathf.Lerp(inner, outer, (radii[i]-rmin)/Mathf.Max(0.001f, rmax-rmin));
                    float y = ring ? (points[i].y-floor)*0.85f :
                        (points[i].y-bounds.min.y)/Mathf.Max(0.001f, bounds.size.y*0.84f)*rise;
                    vertices[i] = new Vector3(r*Mathf.Cos(a), y, r*Mathf.Sin(a));
                }
                mesh = new Mesh { name = sourceName + " fitted" };
                mesh.indexFormat = original.indexFormat;
                mesh.vertices = vertices;
                mesh.uv = original.uv;
                mesh.subMeshCount = original.subMeshCount;
                for (int sub = 0; sub < original.subMeshCount; sub++)
                {
                    var tris = original.GetTriangles(sub);
                    if (ring)
                    {
                        var kept = new System.Collections.Generic.List<int>();
                        float cutoff = bounds.min.y + bounds.size.y*0.54f;
                        for (int t = 0; t < tris.Length; t += 3)
                            if ((points[tris[t]].y+points[tris[t+1]].y+points[tris[t+2]].y)/3 >= cutoff)
                            { kept.Add(tris[t]); kept.Add(tris[t+1]); kept.Add(tris[t+2]); }
                        tris = kept.ToArray();
                    }
                    mesh.SetTriangles(tris, sub);
                }
                // The fitting changes handedness for the stair assets.
                if (!ring)
                    for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    {
                        var tris = mesh.GetTriangles(sub);
                        for (int i = 0; i < tris.Length; i += 3)
                        { int tmp = tris[i]; tris[i] = tris[i+1]; tris[i+1] = tmp; }
                        mesh.SetTriangles(tris, sub);
                    }
                mesh.RecalculateNormals();
                if (mesh.uv.Length == mesh.vertexCount) mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, path);
            }
            if (openExit && !ring)
            {
                string exitPath = Folder + "/" + sourceName + "_OpenExit_v3.asset";
                var exitMesh = AssetDatabase.LoadAssetAtPath<Mesh>(exitPath);
                if (exitMesh == null)
                {
                    exitMesh = Object.Instantiate(mesh);
                    exitMesh.name = sourceName + " open landing";
                    var v = mesh.vertices;
                    for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    {
                        var tris = mesh.GetTriangles(sub);
                        var kept = new System.Collections.Generic.List<int>();
                        for (int i = 0; i < tris.Length; i += 3)
                        {
                            var c = (v[tris[i]] + v[tris[i+1]] + v[tris[i+2]]) / 3f;
                            float angle = Mathf.Atan2(c.z, c.x);
                            float radius = Mathf.Sqrt(c.x*c.x + c.z*c.z);
                            float tread = Mathf.Clamp01(angle / (Mathf.PI*0.5f)) * rise;
                            bool railAtExit = angle > Mathf.PI*0.40f && radius > outer-0.28f && c.y > tread+0.18f;
                            if (!railAtExit) { kept.Add(tris[i]); kept.Add(tris[i+1]); kept.Add(tris[i+2]); }
                        }
                        exitMesh.SetTriangles(kept, sub);
                    }
                    exitMesh.RecalculateBounds();
                    AssetDatabase.CreateAsset(exitMesh, exitPath);
                }
                mesh = exitMesh;
            }
            var art = new GameObject(sourceName + " textured art", typeof(MeshFilter), typeof(MeshRenderer));
            art.transform.SetParent(parent, false);
            art.transform.localPosition = position;
            art.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            art.GetComponent<MeshFilter>().sharedMesh = mesh;
            art.GetComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
            return true;
        }
    }
}
