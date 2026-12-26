using System;
using Lostshard.UnityGame;
using UnityEngine;
using UnityEngine.UI;

public class WorldStatusView : MonoBehaviour
{
    [SerializeField] private LostshardGameplay gameplay;
    [SerializeField] private Text worldStatus;

public async void Refresh()
{
    Debug.Log("Refresh World button clicked!");

    try
        {
            worldStatus.text = "Reading world data...";

            var state = await gameplay.ReadPlotsAsync();

            if (this == null)
                return;

            worldStatus.text =
                $"World Seed: {state.Seed}\n" +
                $"Generator Version: {state.GeneratorVersion}\n" +
                $"Revision: {state.Revision}";

            Debug.Log(worldStatus.text);
        }
        catch (Exception error)
        {
            if (this != null)
                worldStatus.text = $"World error: {error.Message}";

            Debug.LogException(error);
        }
    }
}