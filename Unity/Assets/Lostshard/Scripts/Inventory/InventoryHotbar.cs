using System;
using UnityEngine;

namespace Lostshard.UnityGame
{
    public sealed class InventoryHotbar : MonoBehaviour
    {
        [SerializeField] private LostshardGameplay gameplay;
        private readonly ChestItem?[] slots = new ChestItem?[9];
        private PresenceState state;

        public event Action Changed;

        private void OnEnable()
        {
            if (gameplay != null)
                gameplay.PresenceReceived += Present;
        }

        private void OnDisable()
        {
            if (gameplay != null)
                gameplay.PresenceReceived -= Present;
        }

        public ChestItem? At(int index) => slots[index];

        public bool Assign(int index, ChestItem item)
        {
            if (Count(item) == 0)
                return false;
            slots[index] = item;
            Changed?.Invoke();
            return true;
        }

        public void Move(int from, int to)
        {
            if (from == to)
                return;
            (slots[from], slots[to]) = (slots[to], slots[from]);
            Changed?.Invoke();
        }

        public int Count(ChestItem item) => state == null ? 0 : item switch
        {
            ChestItem.Timber => state.Timber, ChestItem.Planks => state.Planks, ChestItem.Sticks => state.Sticks,
            ChestItem.Stone => state.Stone, ChestItem.Copper => state.Copper, ChestItem.Iron => state.Iron,
            ChestItem.Coal => state.Coal, ChestItem.RuneDust => state.RuneDust, ChestItem.RawMeat => state.RawMeat,
            ChestItem.CookedMeat => state.CookedMeat, ChestItem.StoneBlock => state.StoneBlocks,
            ChestItem.GlassBlock => state.GlassBlocks, _ => 0
        };

        private void Present(PresenceState snapshot)
        {
            state = snapshot;
            for (var slot = 0; slot < slots.Length; slot++)
                if (slots[slot] is { } item && Count(item) == 0)
                    slots[slot] = null;
            Changed?.Invoke();
        }
    }
}
