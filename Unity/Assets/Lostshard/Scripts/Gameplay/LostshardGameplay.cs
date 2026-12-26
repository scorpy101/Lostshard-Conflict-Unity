using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Lostshard.UnityGame
{
    [DisallowMultipleComponent]
    public sealed class LostshardGameplay : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private string serverHost = "127.0.0.1";
        [SerializeField] private int serverPort = LostshardWire.DefaultPort;
        private readonly CancellationTokenSource lifetime = new();
        private readonly SemaphoreSlim presenceQueue = new(1, 1);
        private Guid identity;
        private string playerName = "";
        private bool disposed;

        public event Action<PresenceState> PresenceReceived;
        public event Action<PlotState> PlotStateReceived;
        public bool IsRegistered => identity != Guid.Empty;
        public Guid ProfileIdentity => identity;
        public string RegisteredName => playerName;
        public Func<PlayerPose> ReadPlayerPose { get; set; }

        public void Configure(Transform playerRoot, string host = "127.0.0.1", int port = LostshardWire.DefaultPort)
        {
            if (string.IsNullOrWhiteSpace(host) || port is < 1 or > 65535)
                throw new ArgumentException("Enter a valid Lostshard server and port.");
            player = playerRoot;
            serverHost = host;
            serverPort = port;
        }

        public async Task<PresenceState> RegisterAsync(Guid profileIdentity, string name)
        {
            using var request = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
            await presenceQueue.WaitAsync(request.Token);
            try
            {
                if (IsRegistered)
                    throw new InvalidOperationException("A profile is already registered in this session.");
                if (profileIdentity == Guid.Empty || string.IsNullOrWhiteSpace(name))
                    throw new ArgumentException("A saved profile identity and a character name are required.");
                var state = await PresenceClient.ExchangeAsync(serverHost, serverPort, profileIdentity, CurrentPose(),
                    CombatIntent.RegisterName, name.Trim(), request.Token);
                // Recover this profile's existing server name without renaming it or changing identity.
                if(state.Notice==CombatNotice.NameRejected)
                {
                    var own=await ClanClient.ExchangeAsync(serverHost,serverPort,profileIdentity,ClanSocialAction.ReadNames,name.Trim(),"",Guid.Empty,request.Token);
                    if(!string.IsNullOrWhiteSpace(own.CharacterName))
                    {
                        name=own.CharacterName;
                        state=await PresenceClient.ExchangeAsync(serverHost,serverPort,profileIdentity,CurrentPose(),CombatIntent.RegisterName,name,request.Token);
                    }
                }
                if (state.Notice == CombatNotice.NameRegistered)
                {
                    identity = profileIdentity;
                    playerName = name.Trim();
                }
                PresenceReceived?.Invoke(state);
                return state;
            }
            finally { presenceQueue.Release(); }
        }

        public async Task<PresenceState> ActAsync(CombatIntent intent, string argument = "")
        {
            using var request = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
            await presenceQueue.WaitAsync(request.Token);
            try
            {
                var state = await PresenceClient.ExchangeAsync(serverHost, serverPort, RegisteredIdentity(), CurrentPose(),
                    intent, argument, request.Token);
                PresenceReceived?.Invoke(state);
                return state;
            }
            finally { presenceQueue.Release(); }
        }

        internal void ClearRegistration()
        {
            identity = Guid.Empty;
            playerName = "";
        }

        public Task<PresenceState> RefreshAsync() => ActAsync(CombatIntent.None);

        public Task<InventoryState> InventoryAsync(InventoryAction action = InventoryAction.Read, int slot = 0) =>
            InventoryClient.ExchangeAsync(serverHost, serverPort, RegisteredIdentity(), action, slot, lifetime.Token);

        public Task<PresenceState> CastAsync(string spell)
        {
            if (!Enum.TryParse<CombatIntent>(SpellNames.Resolve(spell), out var intent))
                throw new ArgumentException($"Unknown Lostshard spell '{spell}'.", nameof(spell));
            return ActAsync(intent);
        }

        public Task<PresenceState> FoundClanAsync(string name) => ActAsync(CombatIntent.ClanFound, name);

        public Task<PlotState> ModulesAsync(BuildAction action,WorldBlock request=default,long revision=0)=>
            PlotClient.ExchangeAsync(serverHost,serverPort,action,request,revision,RegisteredIdentity(),lifetime.Token);

        public Task<PlotState> ReadPlotsAsync(long revision = 0) => SendPlotAsync(BuildAction.Read, default, revision);
        public Task<PlotState> LevelTerrainAsync(WorldBlock location)=>SendPlotAsync(BuildAction.LevelTerrain,location);
        public Task<PlotState> ClaimPlotAsync() => SendPlotAsync(BuildAction.Claim, default);
        public Task<PlotState> PlaceBlockAsync(WorldBlock block) => SendPlotAsync(BuildAction.Place, block);
        public Task<PlotState> PlacePlanAsync(WorldBlock origin)=>SendPlotAsync(BuildAction.PlacePlan,origin);
        public Task<PlotState> ToggleDoorAsync(WorldBlock door)=>SendPlotAsync(BuildAction.ToggleDoor,door);
        public Task<PlotState> RemoveBlockAsync(WorldBlock block) => SendPlotAsync(BuildAction.Remove, block);

        public Task<ClanState> ReadClanAsync() => ExchangeClanAsync(ClanSocialAction.Read);

        public Task<ClanState> ExchangeClanAsync(ClanSocialAction action, string text = "", Guid target = default) =>
            ClanClient.ExchangeAsync(serverHost, serverPort, RegisteredIdentity(), action, playerName, text, target, lifetime.Token);

        public Task<ChestState> ChestAsync(WorldBlock block, ChestAction action = ChestAction.Read,
            ChestItem item = ChestItem.Timber, byte quantity = 1) =>
            ChestClient.ExchangeAsync(serverHost, serverPort, RegisteredIdentity(), block, action, item, quantity, lifetime.Token);

        private async Task<PlotState> SendPlotAsync(BuildAction action, WorldBlock block, long revision = 0)
        {
            var state = await PlotClient.ExchangeAsync(serverHost, serverPort, action, block, revision,
                action == BuildAction.Read ? identity : RegisteredIdentity(), lifetime.Token);
            PlotStateReceived?.Invoke(state);
            return state;
        }

        private Guid RegisteredIdentity() => IsRegistered ? identity :
            throw new InvalidOperationException("Register a character before sending actions.");

        private PlayerPose CurrentPose() => ReadPlayerPose != null ? ReadPlayerPose() : PlayerPose.FromTransform(
            player != null ? player : throw new InvalidOperationException("Assign the Unity player root before connecting."));

        private void OnDestroy()
        {
            if (disposed)
                return;
            disposed = true;
            lifetime.Cancel();
            lifetime.Dispose();
        }
    }
}
