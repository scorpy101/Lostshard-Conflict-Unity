using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lostshard.UnityGame.Editor
{
    public static class TownLandmarkPreview
    {
        const string Folder = "Assets/Lostshard/Generated/OrderLandmarks";
        const float DeckY = 9.5f, StairOuter = 4.35f, DeckOuter = 8.7f;
        const string PairPath = Folder + "/Order_DoubleSpiral_Art.prefab";
        const string DarkPath = Folder + "/PurpleSpiral.mat";

        static GameObject StagePrefab(string name)
        {
            string folder = Folder + "/" + name;
            string path = folder + "/" + name + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) return prefab;
            if (!File.Exists(folder + "/assetinfo.json"))
                throw new InvalidOperationException(name + " has not finished staging.");
            var importer = AssetImporter.GetAtPath(folder + "/Model.fbx") as ModelImporter;
            if (importer != null && !importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
            TownPrefabBuilder.BuildOne(folder, path);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        static List<Vector3> Points(GameObject root)
        {
            var points = new List<Vector3>();
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                var vertices = filter.sharedMesh.vertices;
                int stride = Mathf.Max(1, vertices.Length/12000);
                for (int i=0; i<vertices.Length; i+=stride)
                    points.Add(root.transform.InverseTransformPoint(filter.transform.TransformPoint(vertices[i])));
            }
            if (points.Count == 0) throw new InvalidOperationException("Model has no readable vertices.");
            return points;
        }

        static Bounds BoundsOf(List<Vector3> points)
        {
            var b = new Bounds(points[0], Vector3.zero);
            foreach (var p in points) b.Encapsulate(p);
            return b;
        }

        static float Radius(Vector3 p, Vector3 center)
            => new Vector2(p.x-center.x, p.z-center.z).magnitude;

        static void ColorDark(GameObject go)
        {
            foreach (var renderer in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = renderer.sharedMaterials;
                for (int i=0; i<mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string path = Folder + "/PurpleSpiral_" + mats[i].name.Replace("/", "_") + ".mat";
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (mat == null)
                    {
                        mat = new Material(mats[i]);
                        if (mat.HasProperty("_BaseColor"))
                            mat.SetColor("_BaseColor", new Color(0.40f,0.22f,0.65f,1));
                        if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.40f,0.22f,0.65f,1));
                        AssetDatabase.CreateAsset(mat, path);
                    }
                    mats[i] = mat;
                }
                renderer.sharedMaterials = mats;
            }
        }

        static GameObject MakePair(GameObject source)
        {
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(PairPath);
            if (saved != null) return saved;
            var probe = (GameObject)PrefabUtility.InstantiatePrefab(source);
            List<Vector3> points;
            try { points = Points(probe); }
            finally { UnityEngine.Object.DestroyImmediate(probe); }
            var bounds = BoundsOf(points);
            var center = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            float radius = points.Max(p => Radius(p, center));
            if (radius < 0.01f || bounds.size.y < 0.01f) throw new InvalidOperationException("Invalid spiral bounds.");
            float sx = StairOuter/radius, sy = DeckY/bounds.size.y;
            var top = points.Where(p => p.y > bounds.max.y - bounds.size.y*0.06f).ToList();
            var topCenter = top.Aggregate(Vector3.zero, (sum,p) => sum+p)/top.Count;
            float yaw = Mathf.Atan2(topCenter.z-center.z, topCenter.x-center.x)*Mathf.Rad2Deg;
            float topRadius = Radius(topCenter, center)*sx;
            var root = new GameObject("Order Double Spiral");
            try
            {
                for (int i=0; i<2; i++)
                {
                    var pivot = new GameObject(i == 0 ? "Ivory spiral" : "Purple spiral").transform;
                    pivot.SetParent(root.transform, false);
                    pivot.localRotation = Quaternion.Euler(0, yaw+180*i, 0);
                    var fit = new GameObject("Model fit").transform;
                    fit.SetParent(pivot, false);
                    fit.localScale = new Vector3(sx,sy,sx);
                    var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
                    model.transform.SetParent(fit, false);
                    model.transform.localPosition = -center;
                    if (i == 1) ColorDark(model);
                }
                // Separate level landing bridges the last tread to the terrace.
                // The first flight's top is aligned to local +X.
                for (int i=0; i<2; i++)
                {
                    var pivot = new GameObject(i == 0 ? "Ivory exit" : "Purple exit").transform;
                    pivot.SetParent(root.transform, false);
                    pivot.localRotation = Quaternion.Euler(0,180*i,0);
                    var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    slab.name = "Walk-off landing";
                    slab.transform.SetParent(pivot, false);
                    float start = Mathf.Clamp(topRadius-0.4f, 1.5f, StairOuter-0.2f);
                    float end = StairOuter+0.45f;
                    slab.transform.localPosition = new Vector3((start+end)*0.5f, DeckY-0.13f, 0);
                    slab.transform.localScale = new Vector3(end-start,0.25f,1.35f);
                    slab.GetComponent<Renderer>().sharedMaterial = TownLayoutArt.LimestoneBlock;
                    if (i == 1) ColorDark(slab);
                }
                saved = PrefabUtility.SaveAsPrefabAsset(root, PairPath);
                AssetDatabase.SaveAssets();
                return saved;
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static void PlaceRing(Transform center, GameObject prefab)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var points = Points(model);
            var b = BoundsOf(points);
            var axis = new Vector3(b.center.x,0,b.center.z);
            float radius = points.Max(p => Radius(p, axis));
            float scale = DeckOuter/radius;
            var heights = points.Where(p => Radius(p,axis)/radius > 0.57f &&
                Radius(p,axis)/radius < 0.80f).Select(p=>p.y).OrderBy(y=>y).ToList();
            if (heights.Count == 0) throw new InvalidOperationException("No terrace surface found.");
            float floor = heights[(int)(0.65f*(heights.Count-1))];
            var holder = new GameObject("Order Garden Terrace Ring").transform;
            holder.SetParent(center, false);
            holder.localPosition = new Vector3(0,DeckY+0.035f-floor*scale,0);
            holder.localScale = Vector3.one*scale;
            model.transform.SetParent(holder, false);
            model.transform.localPosition = new Vector3(-axis.x,0,-axis.z);
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            TownRingFinishing.Apply(holder, center);
        }

        internal static bool PlaceArt(Transform center)
        {
            var pair = AssetDatabase.LoadAssetAtPath<GameObject>(PairPath);
            var ring = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/GardenRing/GardenRing.prefab");
            if (pair == null || ring == null) return false;
            var stairs = (GameObject)PrefabUtility.InstantiatePrefab(pair);
            stairs.transform.SetParent(center, false);
            PlaceRing(center, ring);
            return true;
        }

        [MenuItem("Lostshard/Town Previews/Build Trellis Order center preview")]
        public static void Create()
        {
            var original = SceneManager.GetActiveScene();
            if (!original.path.StartsWith("Assets/Lostshard/TownPreview"))
                throw new InvalidOperationException("Open a town preview first.");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var source = StagePrefab("LightSpiral");
            var ring = StagePrefab("GardenRing");
            var pair = MakePair(source);
            int version=16;
            while (File.Exists("Assets/Lostshard/TownPreview "+version+".unity")) version++;
            string path = "Assets/Lostshard/TownPreview "+version+".unity";
            if (!EditorSceneManager.SaveScene(original,path,true))
                throw new InvalidOperationException("Could not copy the original scene.");
            var copy = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(copy);
            var roots = copy.GetRootGameObjects();
            var order = roots.First(x=>x.name=="Order_Town");
            var center = order.transform.Find("CentralSpiral");
            for (int i=center.childCount-1; i>=0; i--)
            {
                var t = center.GetChild(i);
                if (t.name == "Gold stair flight" || t.name == "Purple stair flight" ||
                    t.name.StartsWith("Order Double Spiral") || t.name.StartsWith("Order_DoubleSpiral_Art") || t.name.StartsWith("Garden_RingSegment textured art") ||
                    t.name == "Terrace seam cap" || t.name.StartsWith("Order Garden Terrace Ring"))
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
            }
            var stairs = (GameObject)PrefabUtility.InstantiatePrefab(pair);
            stairs.transform.SetParent(center,false);
            PlaceRing(center,ring);
            var buildings = order.transform.Find("Buildings");
            if (buildings != null)
            {
                var bank = buildings.Find("Bank plot");
                var hall = buildings.Find("WelcomeHall plot");
                if (bank != null) bank.localRotation = Quaternion.Euler(0,-90,0);
                if (hall != null) hall.localRotation = Quaternion.Euler(0,90,0);
            }
            var chaos = roots.FirstOrDefault(x=>x.name=="Chaos_Town");
            if (chaos != null)
                foreach (var t in chaos.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Skull_Entrance placement")
                        t.localRotation = Quaternion.Euler(0, Mathf.Atan2(t.localPosition.x,t.localPosition.z)*Mathf.Rad2Deg+180, 0);
            // Keep preview towns separated from the still-open source scene.
            float start=order.transform.position.z, target=start;
            bool occupied;
            do
            {
                target+=200; occupied=false;
                for (int i=0;i<SceneManager.sceneCount;i++)
                {
                    var other=SceneManager.GetSceneAt(i);
                    if (other==copy) continue;
                    foreach (var r in other.GetRootGameObjects())
                        if ((r.name=="Order_Town" || r.name=="Chaos_Town") &&
                            Mathf.Abs(r.transform.position.z-target)<120) occupied=true;
                }
            } while (occupied);
            foreach (var root in roots) root.transform.position += Vector3.forward*(target-start);
            EditorSceneManager.MarkSceneDirty(copy);
            if (!EditorSceneManager.SaveScene(copy)) throw new InvalidOperationException("Could not save preview.");
            Selection.activeGameObject=order;
            var view=SceneView.lastActiveSceneView;
            if (view != null)
            {
                view.pivot=order.transform.position+Vector3.up*5;
                view.rotation=Quaternion.Euler(25,-35,0); view.size=17; view.Repaint();
            }
            Debug.Log("Saved Trellis Order center preview: "+path);
        }
    }
}


