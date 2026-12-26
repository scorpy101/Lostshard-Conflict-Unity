using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Lostshard.UnityGame
{
    public sealed class GameplayUIController : MonoBehaviour
    {
        [Header("Gameplay")]
        [SerializeField] private GameplaySession session;
        [SerializeField] private PlayerCameraRig cameraRig;

        [Header("Chat")]
        [SerializeField] private GameObject chatPanel;
        [SerializeField] private InputField chatInput;
        [SerializeField] private LostshardGameplay gameplay;
        [SerializeField] private Text chatHistory;
        [SerializeField] private CanvasGroup historyGroup;
        [SerializeField, Range(5, 30)] private float visibleSeconds = 12;

        private bool chatOpen;
        private bool requesting;
        private float nextPoll, lastMessageTime = -100;
        private long lastSequence;
        private readonly Queue<string> lines = new();
        private readonly List<string> sentHistory = new();
        private readonly Queue<string> pendingMessages = new();
        private int historyIndex;

        public bool IsChatOpen => chatOpen;

        private void Start()
        {
            chatPanel.SetActive(false);
            chatInput.characterLimit = 120;
            chatInput.lineType = InputField.LineType.SingleLine;
            if (historyGroup != null) historyGroup.alpha = 0;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;

            if (keyboard == null || session == null || !session.Connected)
                return;

            if (!requesting)
            {
                if (pendingMessages.Count > 0) Exchange(pendingMessages.Dequeue());
                else if (Time.unscaledTime >= nextPoll) Exchange(null);
            }
            if (historyGroup != null)
                historyGroup.alpha = chatOpen ? 1 : Mathf.Clamp01((visibleSeconds - (Time.unscaledTime - lastMessageTime)) / 2);

            if (!chatOpen)
            {
                if (Cursor.lockState != CursorLockMode.Locked)
                    return;
                if (keyboard.tKey.wasPressedThisFrame)
                    OpenChat();
                else if (keyboard.slashKey.wasPressedThisFrame)
                    OpenChat("/");
                
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                CloseChat();
            }
            else if (keyboard.enterKey.wasPressedThisFrame ||
                     keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                SubmitChat();
            }
            else if (keyboard.upArrowKey.wasPressedThisFrame && sentHistory.Count > 0)
            {
                historyIndex = Mathf.Max(0, historyIndex - 1);
                chatInput.text = sentHistory[historyIndex]; chatInput.MoveTextEnd(false);
            }
            else if (keyboard.downArrowKey.wasPressedThisFrame)
            {
                historyIndex = Mathf.Min(sentHistory.Count, historyIndex + 1);
                chatInput.text = historyIndex < sentHistory.Count ? sentHistory[historyIndex] : "";
                chatInput.MoveTextEnd(false);
            }
        }

        public void OpenChat(string initialText = "")
        {
            if (chatOpen)
                return;

            chatOpen = true;

            cameraRig.SetUiMode(true);

            chatPanel.SetActive(true);
            chatInput.text = initialText;
            historyIndex = sentHistory.Count;

            StartCoroutine(FocusChat());
        }

        private IEnumerator FocusChat()
        {
            // Avoid inserting the opening T key into the message.
            yield return null;

            if (!chatOpen)
                yield break;

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(
                    chatInput.gameObject);

            chatInput.ActivateInputField();
            chatInput.MoveTextEnd(false);
        }

        public void CloseChat()
        {
            chatOpen = false;

            chatInput.DeactivateInputField();
            chatInput.text = "";

            chatPanel.SetActive(false);

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);

            cameraRig.SetUiMode(false);
        }

        public void SubmitChat()
        {
            string message = chatInput.text.Trim();

            if (!string.IsNullOrEmpty(message))
            {
                if (sentHistory.Count == 32) sentHistory.RemoveAt(0);
                sentHistory.Add(message);
                if (message.StartsWith("/"))
                    AddLine("Commands: I inventory · C crafting · K skills · E interact. Public chat: type a message without /.");
                else if (pendingMessages.Count < 8) pendingMessages.Enqueue(message);
            }

            CloseChat();
        }

        private async void Exchange(string message)
        {
            if (gameplay == null || !gameplay.IsRegistered) return;
            requesting = true;
            try
            {
                var result = await gameplay.ExchangeClanAsync(message == null ? ClanSocialAction.ReadPublic : ClanSocialAction.SpeakPublic, message ?? "");
                if (this == null) return;
                foreach (var line in (result.Messages ?? System.Array.Empty<ClanLine>()).OrderBy(x => x.Sequence))
                {
                    if (line.Sequence <= lastSequence) continue;
                    lastSequence = line.Sequence;
                    AddLine($"{line.Speaker}: {line.Text}");
                }
                if (message != null && result.Result != ClanSocialResult.Sent)
                    AddLine(result.Result == ClanSocialResult.TooFast ? "Please wait a moment before sending again." : "Chat could not send: " + result.Result);
            }
            catch (System.Exception)
            {
                if (this != null && message != null) AddLine("Chat connection interrupted. Try sending again.");
            }
            finally { requesting = false; nextPoll = Time.unscaledTime + 1; }
        }

        private void AddLine(string text)
        {
            if (lines.Count == 8) lines.Dequeue();
            lines.Enqueue(text);
            if (chatHistory != null) chatHistory.text = string.Join("\n", lines);
            lastMessageTime = Time.unscaledTime;
        }
    }
}
