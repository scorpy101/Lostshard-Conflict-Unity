using System.Net;

using System.Net.Sockets;
using System.Security.Authentication;

using Lostshard.Protocol;



var defaultSave = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),

    "LostshardStandalone", "server-construction.json");

var savePath = defaultSave;

var hillSeconds = ClanRules.ClaimSeconds;
var enableLan = false;
var managedHost = false;
var generateWorld = false;
var worldSeed = 0;
Guid? soloOwner = null;
var operators = new HashSet<Guid>();
var ownerPublicIds = new HashSet<Guid>();
var bind = IPAddress.Loopback;

for (var i = 0; i < args.Length; i++)

{

    if (args[i] == "--save" && i + 1 < args.Length)

        savePath = Path.GetFullPath(args[++i]);

    else if (args[i] == "--generate-world")
        generateWorld = true;
    else if (args[i] == "--world-seed" && i + 1 < args.Length && int.TryParse(args[++i], out worldSeed) && worldSeed != 0)
        generateWorld = true;

    else if (args[i] == "--solo-host" && i + 1 < args.Length &&
        Guid.TryParse(args[++i], out var owner) && owner != Guid.Empty)
        soloOwner = owner;
    else if (args[i] == "--owner-public-id" && i + 1 < args.Length && Guid.TryParse(args[++i],out var ownerPublicId) && ownerPublicId!=Guid.Empty)
        ownerPublicIds.Add(ownerPublicId);
    else if (args[i] == "--operator" && i + 1 < args.Length)
    {
        var profile = args[++i];
        if (profile.Length is < 1 or > 32 || profile.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            throw new ArgumentException("Invalid operator profile name.");
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "LostshardStandalone", "profiles", profile + ".id");
        if (!File.Exists(path))
            throw new ArgumentException("Start the named preview profile once before enabling it as an operator.");
        var key = File.ReadAllBytes(path);
        if (key.Length != 16 || new Guid(key) == Guid.Empty)
            throw new ArgumentException("The operator profile identity is invalid.");
        operators.Add(new Guid(key));
    }
    else if (args[i] == "--managed-host")
        managedHost = true;
    else if (args[i] == "--lan")
    {
        enableLan = true;
        bind = IPAddress.Any;
    }
    else if (args[i] == "--lan-address" && i + 1 < args.Length &&
        IPAddress.TryParse(args[++i], out var requested) && ServerTarget.IsPrivateAddress(requested))
    {
        enableLan = true;
        bind = requested;
    }
    else if (args[i] == "--hill-seconds" && i + 1 < args.Length &&

        int.TryParse(args[++i], out var interval) && interval is >= 1 and <= ClanRules.ClaimSeconds)

        hillSeconds = interval;

    else

        throw new ArgumentException("Use --lan, --lan-address <private IPv4>, --save <path>, --generate-world, --world-seed <nonzero integer>, --operator <profile>, or --hill-seconds <1-200>.");

}

if (soloOwner.HasValue && (enableLan || savePath == defaultSave || operators.Count > 0 || !Console.IsInputRedirected))
    throw new ArgumentException("A solo host requires its own save, redirected input, and loopback only.");

if (managedHost && (!enableLan || soloOwner.HasValue || !Console.IsInputRedirected))
    throw new ArgumentException("A menu-hosted server requires private LAN mode and redirected input.");

using var worldLock = LockWorldSave(savePath);
using var lifetime = new CancellationTokenSource();
if (soloOwner.HasValue || managedHost)
    _ = WatchClientInput();

var generation = generateWorld ? new WorldGeneration(worldSeed == 0
    ? System.Security.Cryptography.RandomNumberGenerator.GetInt32(1, int.MaxValue) : worldSeed, WorldGeneration.CurrentVersion) : default;
var construction = new ConstructionStore(savePath, generation);

var roster = new PresenceRoster(construction, hillSeconds: hillSeconds, operators: operators, soloOperator: soloOwner);
roster.ConfigureOwners(ownerPublicIds);

using var lan = enableLan ? new LanHost() : null;
var listener = new TcpListener(bind, soloOwner.HasValue ? 0 : Handshake.Port);

const int requestCapacity = 16;
var concurrency = new SemaphoreSlim(requestCapacity);
var presenceChannels = new SemaphoreSlim(PresenceWire.MaxPlayers);

listener.Start();

if (soloOwner.HasValue)
    Console.WriteLine(((IPEndPoint)listener.LocalEndpoint).Port);
else
    Console.WriteLine($"Lostshard server listening on {listener.LocalEndpoint}.");
if (lan is not null)
{
    var choices = bind.Equals(IPAddress.Any) ? LanHost.PrivateAddresses() : new[] { bind };
    if (managedHost)
    {
        Console.WriteLine(string.Join(", ", choices));
        Console.WriteLine(lan.Invitation);
    }
    else
    {
        Console.WriteLine($"Private host addresses: {string.Join(", ", choices)}");
        Console.WriteLine("Send the host address and this invitation only to your playtesters.");
        Console.WriteLine($"Invitation: {lan.Invitation}");
    }
}



try

{

    while (true)

    {

        await concurrency.WaitAsync(lifetime.Token);

        TcpClient client;

        try

        {

            client = await listener.AcceptTcpClientAsync(lifetime.Token);

        }

        catch

        {

            concurrency.Release();

            throw;

        }

        _ = ServeClient(client);

    }

}

catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
{
    listener.Stop();
    for (var i = 0; i < requestCapacity; i++)
        await concurrency.WaitAsync();
    for (var i = 0; i < PresenceWire.MaxPlayers; i++)
        await presenceChannels.WaitAsync();
}
finally
{
    listener.Stop();
}

async Task WatchClientInput()
{
    try
    {
        using var input = new StreamReader(Console.OpenStandardInput());
        while (await input.ReadLineAsync() is not null) { }
    }
    catch (IOException) { }
    finally
    {
        lifetime.Cancel();
    }
}

static FileStream LockWorldSave(string path)
{
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    return new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
}



async Task ServeClient(TcpClient client)

{

    using (client)

    using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token))

    {

        var ownsRequestSlot = true;
        timeout.CancelAfter(Handshake.Timeout);
        try
        {
            client.NoDelay = true;
            if (lan is not null && (client.Client.RemoteEndPoint is not IPEndPoint peer ||
                !ServerTarget.IsPrivateAddress(peer.Address)))
                return;
            using var socketStream = client.GetStream();
            using var encrypted = lan is null ? null : await lan.AcceptAsync(socketStream, timeout.Token);
            if (lan is not null && encrypted is null)
                return;
            Stream stream = encrypted is null ? socketStream : encrypted;

            var request = new byte[1];

            await stream.ReadExactlyAsync(request, timeout.Token);

            var accepted = request[0] == Handshake.Version;

            await stream.WriteAsync(new byte[] { accepted ? Handshake.Accepted : Handshake.Incompatible }, timeout.Token);

            if (!accepted || await stream.ReadAsync(request, timeout.Token) == 0)

                return;

            if (request[0] == PresenceWire.Command)

                await PresenceWire.ServeAsync(stream, (pose, intent, text) =>
                    !soloOwner.HasValue || PlayerIdentity.PublicId(pose.Id) == soloOwner.Value
                        ? roster.Exchange(pose, intent, text) : null, timeout.Token);

            else if (request[0] == PresenceWire.StreamCommand)
            {
                if (!presenceChannels.Wait(0))
                    return;
                ownsRequestSlot = false;
                concurrency.Release();
                try
                {
                    await ServePresenceChannel(stream, lifetime.Token);
                }
                finally
                {
                    presenceChannels.Release();
                }
            }
            else if (request[0] == ChestWire.Command)
                await ChestWire.ServeAsync(stream, roster.Chest, timeout.Token);

            else if (request[0] == InventoryWire.Command)
                await InventoryWire.ServeAsync(stream, roster.Inventory, timeout.Token);

            else if (request[0] == ClanSocialWire.Command)

                await ClanSocialWire.ServeAsync(stream, roster.Social, timeout.Token);

            else

                await ConstructionWire.ServeAsync(stream, (BuildAction)request[0], roster.Construct, timeout.Token);

        }

        catch (Exception error) when (error is IOException or OperationCanceledException or SocketException or AuthenticationException)

        {

            if (error is not OperationCanceledException && !lifetime.IsCancellationRequested)
                Console.Error.WriteLine($"Client request ended: {error.Message}");

        }

        finally
        {
            if (ownsRequestSlot)
                concurrency.Release();
        }

    }

}


async Task ServePresenceChannel(Stream stream, CancellationToken token)
{
    var identity = Guid.Empty;
    while (!token.IsCancellationRequested)
    {
        using var requestTimeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        requestTimeout.CancelAfter(Handshake.Timeout);
        if (!await PresenceWire.ServeAsync(stream, Exchange, requestTimeout.Token))
            break;
    }

    PresenceUpdate? Exchange(PlayerPose pose, CombatIntent intent, string text)
    {
        if (!pose.IsValid || (identity != Guid.Empty && identity != pose.Id) ||
            (soloOwner.HasValue && PlayerIdentity.PublicId(pose.Id) != soloOwner.Value))
            return null;
        identity = pose.Id;
        return roster.Exchange(pose, intent, text);
    }
}
