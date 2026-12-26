using System.Collections.Generic;
using UnityEngine;

namespace Lostshard.UnityGame
{
    [DisallowMultipleComponent]
    public sealed class PlacedBlockPresenter : MonoBehaviour
    {
        [SerializeField] private LostshardGameplay gameplay;
        [SerializeField] private GameObject planksBlock;
        [SerializeField] private GameObject stoneBlock;
        [SerializeField] private ConstructionPalette palette;

        private readonly Dictionary<Vector3Int, (int material, GameObject instance)> blocks = new();

        private void OnEnable()
        {
            if (gameplay != null)
                gameplay.PlotStateReceived += ApplySnapshot;
        }

        private void OnDisable()
        {
            if (gameplay != null)
                gameplay.PlotStateReceived -= ApplySnapshot;
        }

        private void ApplySnapshot(PlotState state)
        {
            if (!state.HasChanges)
                return;

            var visibleCells = new HashSet<Vector3Int>();
            foreach (var block in state.Blocks)
            {
                var cell = new Vector3Int(block.X, block.Y, block.Z);
                if(palette!=null)
                {
                    visibleCells.Add(cell);
                    if(blocks.TryGetValue(cell,out var saved)){if(saved.material==block.Material)continue;Destroy(saved.instance);}
                    blocks[cell]=(block.Material,ConstructionModels.Create(block,transform,palette));continue;
                }
                var prefab = block.Material switch
                {
                    0 => planksBlock,
                    1 => stoneBlock,
                    _ => null
                };
                if (prefab == null)
                    continue;

                visibleCells.Add(cell);
                if (blocks.TryGetValue(cell, out var existing))
                {
                    if (existing.material == block.Material)
                        continue;
                    Destroy(existing.instance);
                }

                var position = ((Vector3)cell + Vector3.one * 0.5f) * WorldBlock.CellSize;
                var instance = Instantiate(prefab, position, Quaternion.identity, transform);
                blocks[cell] = (block.Material, instance);
            }

            var removed = new List<Vector3Int>();
            foreach (var entry in blocks)
            {
                if (!visibleCells.Contains(entry.Key))
                {
                    Destroy(entry.Value.instance);
                    removed.Add(entry.Key);
                }
            }
            foreach (var cell in removed)
                blocks.Remove(cell);
        }
    }
}
