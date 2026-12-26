using UnityEngine;

namespace Lostshard.UnityGame
{
    public static class EnvironmentCollision
    {
        public static void MakeSolid(GameObject root)
        {
            foreach (var collider in root.GetComponentsInChildren<Collider>(true))
            { collider.enabled = true; collider.isTrigger = false; }
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || filter.sharedMesh.vertexCount < 3 || filter.GetComponent<Collider>() != null) continue;
                var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
            }
        }
    }
}
