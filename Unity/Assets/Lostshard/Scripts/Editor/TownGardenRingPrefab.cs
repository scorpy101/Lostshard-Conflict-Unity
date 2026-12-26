using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Lostshard.UnityGame.Editor
{
    internal static class TownGardenRingPrefab
    {
        private const string Folder = "Assets/Lostshard/Generated/TownSpiral";
        private const string Path = Folder + "/Order_GardenTerrace_Ring_v4.prefab";
        private const string ArtPath = Folder + "/GardenRingCombined_v4.asset";
        private const string JointPath = Folder + "/GardenRingJoints_v4.asset";

        private static GameObject Part(Transform parent, string name, Mesh mesh, Material[] mats, bool collider)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterials = mats;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        private static GameObject Build(float deckY, float inner, float outer, Mesh collision, Mesh support, Mesh joint)
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                System.IO.Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
            }
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            if (existing != null) return existing;
            var root = new GameObject("Order Garden Terrace Ring");
            var temp = new GameObject("Temporary fitted ring pieces").transform;
            temp.SetParent(root.transform, false);
            var combines = new List<CombineInstance>();
            var materials = new List<Material>();
            for (int q=0; q<4; q++)
            {
                if (!TownPrefabMonument.FittedArt(temp, "Garden_RingSegment", true, inner, outer, 0,
                    new Vector3(0,0.53f,0), -90*q))
                    throw new System.InvalidOperationException("Garden ring art is missing.");
            }
            var filters = temp.GetComponentsInChildren<MeshFilter>();
            foreach (var filter in filters)
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                for (int sub=0; sub<filter.sharedMesh.subMeshCount; sub++)
                {
                    combines.Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = sub,
                        transform = root.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix });
                    materials.Add(renderer.sharedMaterials[Mathf.Min(sub, renderer.sharedMaterials.Length-1)]);
                }
            }
            var art = AssetDatabase.LoadAssetAtPath<Mesh>(ArtPath);
            if (art == null)
            {
                art = new Mesh { name = "Continuous garden ring art", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                art.CombineMeshes(combines.ToArray(), false, true);
                art.RecalculateBounds();
                AssetDatabase.CreateAsset(art, ArtPath);
            }
            Object.DestroyImmediate(temp.gameObject);
            Part(root.transform, "Continuous garden terrace art", art, materials.ToArray(), false);
            var slab = Part(root.transform, "Structural deck", support, new[] {TownLayoutArt.LimestoneBlock}, false);
            slab.transform.localPosition = Vector3.down*deckY;
            var walk = new GameObject("Walkable deck collision", typeof(MeshCollider));
            walk.transform.SetParent(root.transform, false);
            walk.transform.localPosition = Vector3.down*deckY;
            walk.GetComponent<MeshCollider>().sharedMesh = collision;
            var jointCombines = new CombineInstance[4];
            for (int q=0; q<4; q++)
                jointCombines[q] = new CombineInstance {mesh=joint, subMeshIndex=0,
                    transform=Matrix4x4.TRS(Vector3.down*deckY, Quaternion.Euler(0,-90*q,0), Vector3.one)};
            var joints = AssetDatabase.LoadAssetAtPath<Mesh>(JointPath);
            if (joints == null)
            {
                joints = new Mesh {name="Terrace joint caps"};
                joints.CombineMeshes(jointCombines, true, true);
                AssetDatabase.CreateAsset(joints, JointPath);
            }
            Part(root.transform, "Terrace joint caps", joints, new[] {TownLayoutArt.LimestoneBlock}, false);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Path);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        internal static void Place(Transform parent, float deckY, float inner, float outer,
            Mesh collision, Mesh support, Mesh joint)
        {
            var prefab = Build(deckY, inner, outer, collision, support, joint);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = Vector3.up*deckY;
        }
    }
}
