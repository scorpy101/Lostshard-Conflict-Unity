using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lostshard.UnityGame
{
    public sealed class BuildingPlaytest : MonoBehaviour
    {
        [SerializeField] private LostshardGameplay gameplay;
        [SerializeField] private Camera aimCamera;

        private bool busy;

        private async void Update()
        {
            var keyboard = Keyboard.current;
            if (busy || gameplay == null || !gameplay.IsRegistered || keyboard == null ||
                Cursor.lockState != CursorLockMode.Locked)
                return;

            if (keyboard.f9Key.wasPressedThisFrame || keyboard.f10Key.wasPressedThisFrame ||
                keyboard.f11Key.wasPressedThisFrame || keyboard.f12Key.wasPressedThisFrame)
            {
                busy = true;
                try
                {
                    var intent = keyboard.f9Key.wasPressedThisFrame ? CombatIntent.CraftTimberBlocks :
                        keyboard.f10Key.wasPressedThisFrame ? CombatIntent.CraftStoneBlocks :
                        keyboard.f11Key.wasPressedThisFrame ? CombatIntent.ChopTree : CombatIntent.LootTree;
                    var result = await gameplay.ActAsync(intent);
                    Debug.Log($"Resources: {result.Notice}, timber: {result.Timber}, planks: {result.Planks}, stone blocks: {result.StoneBlocks}", this);
                }
                catch (Exception error)
                {
                    Debug.LogException(error, this);
                }
                finally
                {
                    busy = false;
                }
                return;
            }

            if (!keyboard.f6Key.wasPressedThisFrame && !keyboard.f7Key.wasPressedThisFrame &&
                !keyboard.f8Key.wasPressedThisFrame)
                return;

            busy = true;
            try
            {
                PlotState result;
                if (keyboard.f6Key.wasPressedThisFrame)
                {
                    result = await gameplay.ClaimPlotAsync();
                }
                else
                {
                    if (aimCamera == null || !Physics.Raycast(aimCamera.transform.position,
                        aimCamera.transform.forward, out var hit, 6f, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore))
                    {
                        Debug.Log("Building: aim at nearby ground or a block.", this);
                        return;
                    }

                    var placing = keyboard.f7Key.wasPressedThisFrame;
                    var point = hit.point + hit.normal * (placing ? 0.01f : -0.01f);
                    var cell = Vector3Int.FloorToInt(point / WorldBlock.CellSize);
                    var block = new WorldBlock { X = cell.x, Y = cell.y, Z = cell.z, Material = 0 };
                    result = placing ? await gameplay.PlaceBlockAsync(block) : await gameplay.RemoveBlockAsync(block);
                }

                Debug.Log($"Building: {result.Notice}", this);
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
            }
            finally
            {
                busy = false;
            }
        }
    }
}
