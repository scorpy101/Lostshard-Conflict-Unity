using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Lostshard.UnityGame
{
    public sealed class LostshardSessionBridge : MonoBehaviour
    {
        [SerializeField] private int loopbackPort;
        [SerializeField] private string executableOverride;
        private readonly SemaphoreSlim requestLock = new(1, 1);
        private Process child;
        private bool closing;

        [Serializable]
        public struct Pose
        {
            public float x, y, z, yaw, pitch;
            public int flags, outfit, equipment, dyes;

            public static Pose FromTransform(Transform player, int outfit = 0, int flags = 0, float pitch = 0)
            {
                var point = player.position;
                return new Pose
                {
                    x = point.x, y = point.y, z = point.z,
                    yaw = Mathf.DeltaAngle(0, player.eulerAngles.y) * Mathf.Deg2Rad,
                    pitch = pitch, outfit = outfit, flags = flags
                };
            }
        }

        [Serializable]
        public struct Block
        {
            public int x, y, z, material;
        }

        [Serializable]
        public sealed class Capabilities
        {
            public int protocol;
            public string[] intents, buildActions, clanActions, chestActions, chestItems;
        }

        [Serializable]
        public sealed class PresenceState
        {
            public CombatState combat;
        }

        [Serializable]
        public sealed class CombatState
        {
            public int health, mana, stamina, murders;
            public string notice, alignment;
        }

        [Serializable]
        private sealed class Request
        {
            public string route, identity, intent, text, buildAction, clanAction, alias, target, chestAction, chestItem;
            public int port, quantity;
            public long knownRevision;
            public Pose pose;
            public Block block;
        }

        [Serializable]
        private sealed class Reply
        {
            public bool ok;
            public string payload, error;
        }

        public Task<string> GetCapabilitiesAsync() => SendAsync(new Request { route = "capabilities" });

        public Task<string> ExchangePresenceAsync(Guid identity, Pose pose, string intent = "None", string text = "") =>
            SendAsync(new Request { route = "presence", identity = identity.ToString(), pose = pose, intent = intent, text = text });

        public Task<string> ReadConstructionAsync(long knownRevision = 0) =>
            SendAsync(new Request { route = "construction", buildAction = "Read", knownRevision = knownRevision });

        public Task<string> ChangeConstructionAsync(Guid identity, string action, Block block = default, long knownRevision = 0) =>
            SendAsync(new Request { route = "construction", identity = identity.ToString(), buildAction = action,
                block = block, knownRevision = knownRevision });

        public Task<string> ExchangeClanAsync(Guid identity, string action, string alias, string text = null, Guid target = default) =>
            SendAsync(new Request { route = "clan", identity = identity.ToString(), clanAction = action, alias = alias,
                text = text, target = target.ToString() });

        public Task<string> ExchangeChestAsync(Guid identity, Block block, string action, string item = "Timber", byte quantity = 1) =>
            SendAsync(new Request { route = "chest", identity = identity.ToString(), block = block, chestAction = action,
                chestItem = item, quantity = quantity });

        private async Task<string> SendAsync(Request request)
        {
            await requestLock.WaitAsync();
            try
            {
                if (closing)
                    throw new ObjectDisposedException(nameof(LostshardSessionBridge));
                request.port = loopbackPort;
                request.identity ??= Guid.Empty.ToString();
                request.target ??= Guid.Empty.ToString();
                var process = GetProcess();
                await process.StandardInput.WriteLineAsync(JsonUtility.ToJson(request));
                await process.StandardInput.FlushAsync();
                var read = process.StandardOutput.ReadLineAsync();
                if (await Task.WhenAny(read, Task.Delay(TimeSpan.FromSeconds(9))) != read)
                {
                    StopProcess();
                    try { await read; }
                    catch (IOException) { }
                    catch (ObjectDisposedException) { }
                    throw new TimeoutException("The local Lostshard bridge did not respond.");
                }

                var line = await read;
                if (line == null)
                {
                    StopProcess();
                    throw new IOException("The local Lostshard bridge closed before sending a reply.");
                }
                var reply = JsonUtility.FromJson<Reply>(line);
                if (reply == null || !reply.ok)
                    throw new InvalidOperationException(reply?.error ?? "The local Lostshard bridge returned an invalid reply.");
                return reply.payload;
            }
            finally
            {
                requestLock.Release();
            }
        }

        private Process GetProcess()
        {
            if (child != null && !child.HasExited)
                return child;
            StopProcess();
            var executable = string.IsNullOrWhiteSpace(executableOverride)
                ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".launcher-build",
                    "unity-bridge", "Lostshard.UnityBridge.exe"))
                : Path.GetFullPath(executableOverride);
            if (!File.Exists(executable))
                throw new FileNotFoundException("Publish the Lostshard Unity bridge before running a server session.", executable);

            child = Process.Start(new ProcessStartInfo
            {
                FileName = executable,
                WorkingDirectory = Path.GetDirectoryName(executable),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true
            }) ?? throw new IOException("Could not launch the local Lostshard bridge.");
            return child;
        }

        private void OnDestroy()
        {
            closing = true;
            StopProcess();
        }

        private void StopProcess()
        {
            var process = child;
            child = null;
            if (process == null)
                return;
            using (process)
            {
                try
                {
                    if (!process.HasExited)
                        process.Kill();
                }
                catch (InvalidOperationException)
                {
                    // The bridge may have exited since the status check.
                }
            }
        }
    }
}
