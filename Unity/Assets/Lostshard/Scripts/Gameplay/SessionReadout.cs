using System;
using Lostshard.UnityGame;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class SessionReadout : MonoBehaviour
{
    [SerializeField] private GameplaySession session;
    [SerializeField] private LostshardGameplay gameplay;
    [SerializeField] private Text label;

    private string result = "B to check the world seed. J to try Moon Jump.";
    private bool busy;

    private async void Update()
    {
        if (!session.Connected)
        {
            label.text = "Waiting for login.";
            return;
        }

        var state = session.State;
        label.text = $"Health {state.Health}   Mana {state.Mana}   Stamina {state.Stamina}\n{result}";

        var keyboard = Keyboard.current;
        if (busy || keyboard == null)
            return;

        var readWorld = keyboard.bKey.wasPressedThisFrame&&BuildingPlanController.Instance==null;
        var cast = keyboard.jKey.wasPressedThisFrame;
        if (!readWorld && !cast)
            return;

        busy = true;
        try
        {
            if (readWorld)
            {
                var world = await gameplay.ReadPlotsAsync();
                result = $"World seed {world.Seed}   Revision {world.Revision}";
            }
            else
            {
                var reply = await gameplay.CastAsync("Moon Jump");
                result = $"Moon Jump: {reply.Notice}";
            }
        }
        catch (Exception error)
        {
            result = error.Message;
        }
        finally
        {
            busy = false;
        }
    }
}
