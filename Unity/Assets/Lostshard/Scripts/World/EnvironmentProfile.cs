using UnityEngine;

namespace Lostshard.UnityGame
{
    [CreateAssetMenu(menuName = "Lostshard/Environment Profile")]
    public sealed class EnvironmentProfile : ScriptableObject
    {
        public Material groundMaterial;
        public GameObject[] resourceTreeVisuals;
        public GameObject[] tropicalTrees;
        public GameObject[] groundCover;
        public GameObject[] tropicalCover;
        public GameObject[] rocks;
        public GameObject[] tropicalRocks;
        public GameObject[] chaosRocks;
        [Range(0, 40)] public int coverPerChunk = 20;
        [Range(0, 8)] public int rocksPerChunk = 2;

        public static GameObject Pick(GameObject[] options, int hash)
        {
            if (options == null || options.Length == 0) return null;
            return options[(hash & int.MaxValue) % options.Length];
        }

        public static bool InChaos(float x, float z) =>
            Vector2.Distance(new Vector2(x, z), new Vector2(30, -42)) < 40;

        public static bool InTropics(float x, float z) =>
            x > 65 && z < -65 && ((x - 108) * (x - 108) / 3600 + (z + 106) * (z + 106) / 3600) < 1;

        public GameObject Tree(float x, float z, int id)
        {
            var choices = InTropics(x, z) && tropicalTrees != null && tropicalTrees.Length > 0
                ? tropicalTrees : resourceTreeVisuals;
            return Pick(choices, id);
        }
    }
}
