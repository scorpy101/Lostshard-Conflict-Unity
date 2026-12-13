using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Lostshard.UnityGame
{
    [RequireComponent(typeof(LostshardSessionBridge))]
    public sealed class LostshardGameplay : MonoBehaviour
    {
        [SerializeField] private Transform player;
        private LostshardSessionBridge bridge;
        private Guid identity;

        public event Action<string> PresenceReceived;

        public void Configure(Transform playerRoot) => player = playerRoot;

        private void Awake() => bridge = GetComponent<LostshardSessionBridge>();

        // Store and restore the same private identity in the calling profile for persistent progress.
        public async Task<LostshardSessionBridge.PresenceState> RegisterAsync(Guid profileIdentity, string name)
        {
            if (identity != Guid.Empty)
                throw new InvalidOperationException("A profile is already registered in this session.");
            if (profileIdentity == Guid.Empty || string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("A saved profile identity and a character name are required.");

            var payload = await Bridge.ExchangePresenceAsync(profileIdentity, CurrentPose(), "RegisterName", name.Trim());
            var state = ReadPresence(payload);
            if (state.combat.notice == "NameRegistered")
                identity = profileIdentity;
            PresenceReceived?.Invoke(payload);
            return state;
        }

        public async Task<LostshardSessionBridge.PresenceState> ActAsync(string intent, string argument = "")
        {
            var payload = await Bridge.ExchangePresenceAsync(RegisteredIdentity(), CurrentPose(), intent, argument);
            var state = ReadPresence(payload);
            PresenceReceived?.Invoke(payload);
            return state;
        }

        public Task<LostshardSessionBridge.PresenceState> RefreshAsync() => ActAsync("None");

        public Task<LostshardSessionBridge.PresenceState> CastAsync(string spell)
        {
            var intent = SpellNames.Resolve(spell);
            if (intent == null)
                throw new ArgumentException($"Unknown Lostshard spell '{spell}'.", nameof(spell));
            return ActAsync(intent);
        }

        public Task<LostshardSessionBridge.PresenceState> FoundClanAsync(string clanName) =>
            ActAsync("ClanFound", clanName);

        public Task<string> ClaimPlotAsync() =>
            Bridge.ChangeConstructionAsync(RegisteredIdentity(), "Claim");

        public Task<string> PlaceBlockAsync(LostshardSessionBridge.Block block) =>
            Bridge.ChangeConstructionAsync(RegisteredIdentity(), "Place", block);

        public Task<string> ReadClanAsync(string alias) =>
            Bridge.ExchangeClanAsync(RegisteredIdentity(), "Read", alias);

        private LostshardSessionBridge Bridge => bridge != null ? bridge : GetComponent<LostshardSessionBridge>();

        private Guid RegisteredIdentity() => identity != Guid.Empty ? identity :
            throw new InvalidOperationException("Register a character before sending actions.");

        private LostshardSessionBridge.Pose CurrentPose() => LostshardSessionBridge.Pose.FromTransform(
            player != null ? player : throw new InvalidOperationException("Assign the player root before connecting."));

        private static LostshardSessionBridge.PresenceState ReadPresence(string payload)
        {
            var state = JsonUtility.FromJson<LostshardSessionBridge.PresenceState>(payload);
            if (state?.combat == null)
                throw new InvalidOperationException("The server response did not contain a player state.");
            return state;
        }
    }
}
