using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Lostshard.UnityGame
{
    [RequireComponent(typeof(LostshardGameplay))]
    public sealed class GameplaySession : MonoBehaviour
    {
        [SerializeField] private PlayerMotor player;
        [SerializeField, Min(0.1f)] private float snapshotInterval = 0.25f;

        private LostshardGameplay gameplay;
        private double nextSnapshot;
        private bool polling;
        private EquipmentLook held;
        private int outfit;

        public event Action<Exception> ConnectionFailed;
        public PresenceState State { get; private set; }
        public bool Connected { get; private set; }
        public int Outfit => outfit;
        public PlayerMotor Player => player;
        public EquipmentLook HeldItem => held;

        private void Awake()
        {
            gameplay = GetComponent<LostshardGameplay>();
            gameplay.ReadPlayerPose = () => player.ReadPose(outfit, held);
            gameplay.PresenceReceived += Present;
        }

        // Call from the profile menu after placing the player at the intended spawn.
        public async Task<PresenceState> ConnectAsync(Guid profile, string name, int speciesOutfit = 0)
        {
            if (player == null)
                throw new InvalidOperationException("Assign the Player Motor before joining a world.");
            if (!Connected && gameplay.IsRegistered) gameplay.ClearRegistration();
            if (Connected || gameplay.IsRegistered)
                throw new InvalidOperationException("Close this session before connecting a different character.");
            outfit = speciesOutfit;
            var reply = await gameplay.RegisterAsync(profile, name);
            Connected = reply.Notice == CombatNotice.NameRegistered;
            nextSnapshot = Time.unscaledTimeAsDouble + snapshotInterval;
            return reply;
        }

        public void SetHeldItem(EquipmentLook item) => held = item;

        private async void Update()
        {
            if (!Connected || polling || Time.unscaledTimeAsDouble < nextSnapshot)
                return;
            polling = true;
            try
            {
                await gameplay.RefreshAsync();
            }
            catch (Exception error)
            {
                if (this == null)
                    return;
                Connected = false;
                ConnectionFailed?.Invoke(error);
            }
            finally
            {
                if (this != null)
                {
                    polling = false;
                    nextSnapshot = Time.unscaledTimeAsDouble + snapshotInterval;
                }
            }
        }

        private void Present(PresenceState state)
        {
            State = state;
            if (player != null)
                player.ApplyPresence(state);
        }

        private void OnDestroy()
        {
            Connected = false;
            if (gameplay != null)
                gameplay.PresenceReceived -= Present;
        }
    }
}
