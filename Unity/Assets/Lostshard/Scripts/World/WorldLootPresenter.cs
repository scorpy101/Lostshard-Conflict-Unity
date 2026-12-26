using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lostshard.UnityGame
{
    // Displays the recoverable bags already persisted by the server.
    public sealed class WorldLootPresenter : MonoBehaviour
    {
        private readonly Dictionary<Guid, GameObject> visible = new();
        private Transform player;
        private LostshardGameplay gameplay;
        private Material sack, coin;

        public void Configure(Transform target, LostshardGameplay source)
        {
            player = target;
            gameplay = source;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            sack = new Material(shader) { color = new Color(.34f,.20f,.11f) };
            coin = new Material(shader) { color = new Color(.89f,.64f,.22f) };
            gameplay.PresenceReceived += OnPresence;
        }

        private void OnPresence(PresenceState state)
        {
            var nearby = new HashSet<Guid>();
            foreach (var pile in state.LootPiles ?? Array.Empty<LootPile>())
            {
                if (player != null && Vector3.Distance(player.position, pile.Position) > 22f) continue;
                nearby.Add(pile.Id);
                if (!visible.TryGetValue(pile.Id, out var bag))
                {
                    bag = MakeBag(pile);
                    visible.Add(pile.Id, bag);
                }
                bag.transform.position = pile.Position + Vector3.up * .24f;
            }
            var removed = new List<Guid>();
            foreach (var entry in visible)
                if (!nearby.Contains(entry.Key))
                {
                    Destroy(entry.Value);
                    removed.Add(entry.Key);
                }
            foreach (var id in removed) visible.Remove(id);
        }

        private GameObject MakeBag(LootPile pile)
        {
            var root = new GameObject(pile.Gold > 0 ? "Dropped gold" : "Dropped items");
            root.transform.SetParent(transform, false);
            var pouch = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pouch.name = "Cloth pouch";
            pouch.transform.SetParent(root.transform, false);
            pouch.transform.localScale = new Vector3(.58f,.42f,.46f);
            pouch.GetComponent<Renderer>().sharedMaterial = sack;
            Destroy(pouch.GetComponent<Collider>());
            var clasp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            clasp.name = "Bronze clasp";
            clasp.transform.SetParent(root.transform, false);
            clasp.transform.localPosition = Vector3.up * .22f;
            clasp.transform.localScale = new Vector3(.18f,.05f,.18f);
            clasp.GetComponent<Renderer>().sharedMaterial = coin;
            Destroy(clasp.GetComponent<Collider>());
            return root;
        }

        private void OnDestroy()
        {
            if (gameplay != null) gameplay.PresenceReceived -= OnPresence;
            foreach (var bag in visible.Values) if (bag != null) Destroy(bag);
            if (sack != null) Destroy(sack);
            if (coin != null) Destroy(coin);
        }
    }
}
