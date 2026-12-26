using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lostshard.UnityGame
{
    public sealed class TownPlants : MonoBehaviour
    {
        [Serializable] private sealed class Layout { public Plant[] plants; }
        [Serializable] private sealed class Plant { public float x, y, z, scale; public bool crown; }
        [SerializeField] private Transform player;
        [SerializeField] private EnvironmentProfile environment;
        private Plant[] plants;
        private readonly Dictionary<int, GameObject> visible = new();
        private float next;

        private void Start()
        {
            var data = Resources.Load<TextAsset>("StandaloneDistricts/town_plants");
            if (data != null) plants = JsonUtility.FromJson<Layout>(data.text).plants;
        }

        private void Update()
        {
            if (plants == null || player == null || Time.time < next) return;
            next = Time.time + .5f;
            for (var i = 0; i < plants.Length; i++)
            {
                var p = plants[i];
                var delta = new Vector2(player.position.x - p.x, player.position.z - p.z);
                var near = delta.sqrMagnitude < 55 * 55;
                if (!near && visible.TryGetValue(i, out var old)) { Destroy(old); visible.Remove(i); }
                if (near && !visible.ContainsKey(i)) visible.Add(i, Create(p, i));
            }
        }

        private GameObject Create(Plant p, int id)
        {
            var root = new GameObject("Garden planting " + id);
            root.transform.SetParent(transform, false);
            if (environment == null) return root;
            var prefab = EnvironmentProfile.Pick(environment.resourceTreeVisuals, id * 7 + 1);
            if (prefab == null) return root;
            Place(prefab, root.transform, new Vector3(p.x, p.y, p.z), (p.crown ? 5.6f : 7.3f) * p.scale, id * 137);
            if (p.crown && environment.groundCover != null && environment.groundCover.Length > 0)
            {
                for (var j = 0; j < 3; j++)
                {
                    var a = (id * 2.4f + j * 2.1f);
                    var pos = new Vector3(p.x + Mathf.Cos(a) * .64f, p.y + .01f, p.z + Mathf.Sin(a) * .64f);
                    var cover = EnvironmentProfile.Pick(environment.groundCover, id * 3 + j);
                    if (cover != null) Place(cover, root.transform, pos, .30f + .07f * (j % 2), id * 53 + j * 91);
                }
            }
            return root;
        }

        private static void Place(GameObject prefab, Transform parent, Vector3 position, float height, float angle)
        {
            var instance = Instantiate(prefab, Vector3.zero, Quaternion.Euler(0, angle % 360, 0), parent);
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            var scale = height / Mathf.Max(.01f, bounds.size.y);
            instance.transform.localScale *= scale;
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            instance.transform.position += new Vector3(position.x - bounds.center.x, position.y - bounds.min.y - .05f, position.z - bounds.center.z);
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        }
    }
}