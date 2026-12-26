using System.Collections.Generic;
using UnityEngine;

namespace Lostshard.UnityGame
{
    public sealed class TownServicePoint : MonoBehaviour
    {
        [SerializeField] private string displayName;
        [SerializeField, Range(1, 5)] private int inventoryPage = 4;
        [SerializeField, Min(.5f)] private float reach = 2.8f;
        private static readonly List<TownServicePoint> active = new();
        public string DisplayName => displayName;
        public int InventoryPage => inventoryPage;
        private void OnEnable() { if (!active.Contains(this)) active.Add(this); }
        private void OnDisable() => active.Remove(this);
        public static TownServicePoint Near(Vector3 point)
        {
            TownServicePoint closest = null; var distance = float.PositiveInfinity;
            foreach (var service in active)
            {
                if (service == null || Mathf.Abs(point.y - service.transform.position.y) > 3) continue;
                var delta = point - service.transform.position; delta.y = 0;
                if (delta.sqrMagnitude > service.reach * service.reach || delta.sqrMagnitude >= distance) continue;
                closest = service; distance = delta.sqrMagnitude;
            }
            return closest;
        }
    }
}
