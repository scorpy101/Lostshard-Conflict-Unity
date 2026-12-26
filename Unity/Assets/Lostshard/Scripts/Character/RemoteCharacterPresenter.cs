using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lostshard.UnityGame
{
    public sealed class RemoteCharacterPresenter : MonoBehaviour
    {
        [SerializeField] private LostshardGameplay gameplay;
        [SerializeField] private GameObject skeletonPrefab;
        [SerializeField] private GameObject nameplatePrefab;
        private readonly Dictionary<Guid, string> names = new();
        private float nextNameRead;
        private bool readingNames;
        private readonly Dictionary<Guid, Transform> actors = new();
        private readonly Dictionary<Guid, Vector3> targets = new();
        private readonly Dictionary<Guid, float> yaw = new();

        private void OnEnable() { if (gameplay != null) gameplay.PresenceReceived += Present; }
        private void OnDisable() { if (gameplay != null) gameplay.PresenceReceived -= Present; }

        private void Present(PresenceState state)
        {
            if (state.Players == null) return;
            var seen = new HashSet<Guid>();
            foreach (var remote in state.Players)
            {
                seen.Add(remote.Identity);
                var pose = remote.Pose;
                var point = new Vector3(pose.X, pose.Y, pose.Z);
                if (!actors.TryGetValue(remote.Identity, out var actor))
                {
                    var go = new GameObject("Adventurer " + remote.Identity.ToString("N").Substring(0, 6));
                    actor = go.transform; actor.SetParent(transform, false); actor.position = point;
                    if (skeletonPrefab != null)
                        Instantiate(skeletonPrefab, actor).GetComponent<SkeletonCharacterVisual>().PresentRemote(remote);
                    if (nameplatePrefab != null) Instantiate(nameplatePrefab, actor);
                    actors[remote.Identity] = actor;
                }
                targets[remote.Identity] = point;
                actor.GetComponentInChildren<SkeletonCharacterVisual>()?.PresentRemote(remote);
                var plate = actor.GetComponentInChildren<PlayerNameplate>();
                if (plate != null)
                {
                    plate.Present(names.TryGetValue(remote.Identity,out var label) ? label : "Adventurer",remote.Alignment);
                    plate.transform.localPosition = Vector3.up * (remote.Down ? .7f : (pose.Flags & 8) != 0 ? 1.6f : 2.05f);
                }
                yaw[remote.Identity] = pose.Yaw * Mathf.Rad2Deg;
            }
            var removed = new List<Guid>();
            foreach (var id in actors.Keys) if (!seen.Contains(id)) removed.Add(id);
            foreach (var id in removed) { Destroy(actors[id].gameObject); actors.Remove(id); targets.Remove(id); yaw.Remove(id); }
        }

        private async void ReadNames()
        {
            readingNames = true;
            try
            {
                var result = await gameplay.ExchangeClanAsync(ClanSocialAction.ReadNames);
                if (this == null) return;
                foreach (var player in result.Mates ?? Array.Empty<ClanMate>())
                    if (Guid.TryParse(player.Id,out var id)) names[id] = player.Name;
            }
            catch (Exception) { }
            finally { readingNames = false; nextNameRead = Time.unscaledTime + 2; }
        }

        private void Update()
        {
            if (actors.Count > 0 && gameplay != null && gameplay.IsRegistered && !readingNames && Time.unscaledTime >= nextNameRead) ReadNames();
            foreach (var pair in actors)
            {
                var actor = pair.Value;
                actor.position = Vector3.Lerp(actor.position, targets[pair.Key], 1 - Mathf.Exp(-12 * Time.deltaTime));
                actor.rotation = Quaternion.Slerp(actor.rotation, Quaternion.Euler(0, yaw[pair.Key], 0), 1 - Mathf.Exp(-12 * Time.deltaTime));
            }
        }
    }
}
