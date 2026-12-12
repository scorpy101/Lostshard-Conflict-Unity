using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private sealed class IsolatedPlaytestHost : IDisposable
    {
        private readonly string save;
        private readonly int? seed;
        private Process? process;
        public ServerTarget Target { get; private set; } = ServerTarget.Local;

        public IsolatedPlaytestHost(string save, int? seed = null)
        {
            this.save = save;
            this.seed = seed;
            Restart();
        }

        public void Restart()
        {
            Dispose();
            using var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            var port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            var start = new ProcessStartInfo(ServerExecutable())
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true
            };
            start.ArgumentList.Add("--save");
            start.ArgumentList.Add(save);
            if (seed is { } generationSeed)
            {
                start.ArgumentList.Add("--world-seed");
                start.ArgumentList.Add(generationSeed.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            start.Environment["LOSTSHARD_PORT"] = port.ToString();
            process = Process.Start(start) ?? throw new InvalidOperationException("The playtest server did not start.");
            try
            {
                if (process.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(8)).GetAwaiter().GetResult()
                    is not { } ready || !ready.StartsWith("Lostshard server listening", StringComparison.Ordinal))
                    throw new InvalidOperationException("The playtest server did not report a listening socket.");
                Target = ServerTarget.Solo(port);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            if (process is not { } started)
                return;
            process = null;
            using (started)
            {
                if (!started.HasExited)
                    started.Kill();
                if (!started.WaitForExit(6000))
                    throw new InvalidOperationException("The playtest server did not release its save.");
            }
        }
    }
}
