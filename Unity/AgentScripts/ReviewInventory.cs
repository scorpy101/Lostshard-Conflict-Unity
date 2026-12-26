using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Lostshard.UnityGame;
var session = UnityEngine.Object.FindFirstObjectByType<GameplaySession>();
if (!session.Connected)
    await session.ConnectAsync(new Guid("3207785c-1219-4fd5-bc5e-e54df9631f02"), "UIReview", 6328125);
if (!session.Connected) throw new Exception("Review profile did not connect.");
var login = UnityEngine.Object.FindFirstObjectByType<LocalLoginView>();
var data = new UnityEditor.SerializedObject(login);
((GameObject)data.FindProperty("loginPanel").objectReferenceValue).SetActive(false);
var rig = UnityEngine.Object.FindFirstObjectByType<PlayerCameraRig>();
rig.enabled = true;
UnityEngine.Object.FindFirstObjectByType<PlayerMotor>().enabled = true;
var ui = UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();
ui.Open(1);
Canvas.ForceUpdateCanvases();
var workspace = UnityEngine.Object.FindFirstObjectByType<InventoryWorkspace>();
var slots = workspace.GetComponentsInChildren<InventoryWorkspaceSlot>(true);
if (slots.Length != 36) throw new Exception("Expected 36 authored inventory slots.");
if (slots.Any(s => ((RectTransform)s.transform).rect.width < 1)) throw new Exception("A slot has zero width.");
return new { connected = session.Connected, scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
    slots = slots.Length, rectangles = slots.Take(1).Select(x => ((RectTransform)x.transform).rect.size).ToArray(),
    eventSystems = UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None).Length,
    serverPlanks = session.State.Planks, gameSize = UnityEditor.Handles.GetMainGameViewSize() };
