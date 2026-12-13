using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lostshard.Protocol;

var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
json.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));

while (await Console.In.ReadLineAsync() is { } line)
{
    try
    {
        var request = JsonSerializer.Deserialize<Request>(line, json)
            ?? throw new InvalidDataException("A bridge request is required.");
        var payload = await Handle(request);
        var serialized = JsonSerializer.Serialize(payload, json);
        Console.WriteLine(JsonSerializer.Serialize(new Reply(true, serialized, ""), json));
    }
    catch (Exception error) when (error is JsonException or ArgumentException or IOException or SocketException
        or InvalidOperationException or OperationCanceledException)
    {
        Console.WriteLine(JsonSerializer.Serialize(new Reply(false, "", error.Message), json));
    }
}

static async Task<object> Handle(Request request)
{
    if (request.Route == "capabilities")
        return new
        {
            Protocol = Handshake.Version,
            Intents = Enum.GetNames<CombatIntent>(),
            BuildActions = Enum.GetNames<BuildAction>(),
            ClanActions = Enum.GetNames<ClanSocialAction>(),
            ChestActions = Enum.GetNames<ChestAction>(),
            ChestItems = Enum.GetNames<ChestItem>()
        };

    var address = request.Port == 0 ? ServerTarget.Local : ServerTarget.Solo(request.Port);
    if (request.Route == "construction")
    {
        var action = Option(request.BuildAction, BuildAction.Read);
        return await ConstructionWire.RequestAsync(action, request.Block, request.KnownRevision,
            action == BuildAction.Read ? request.Identity : Identity(request), address);
    }
    return request.Route switch
    {
        "presence" => await PresenceWire.ExchangeAsync(
            request.Pose with { Id = Identity(request) }, Option(request.Intent, CombatIntent.None), request.Text ?? "", address),
        "clan" => await ClanSocialWire.RequestAsync(new ClanSocialQuery(
            Identity(request), Option(request.ClanAction, ClanSocialAction.Read), request.Alias ?? "", request.Text, request.Target), address),
        "chest" => await ChestWire.ExchangeAsync(
            request.Block, Identity(request), Option(request.ChestAction, ChestAction.Read),
            Option(request.ChestItem, ChestItem.Timber),
            request.Quantity == 0 ? (byte)1 : request.Quantity, address),
        _ => throw new ArgumentException($"Unknown Lostshard bridge route '{request.Route}'.")
    };
}

static T Option<T>(string? name, T fallback) where T : struct, Enum =>
    string.IsNullOrWhiteSpace(name) ? fallback :
    Enum.TryParse<T>(name, ignoreCase: true, out var value) && Enum.IsDefined(value) &&
    !char.IsDigit(name.Trim()[0]) && name.Trim()[0] is not ('+' or '-')
        ? value : throw new ArgumentException($"Unknown {typeof(T).Name} '{name}'.");

static Guid Identity(Request request) => request.Identity != Guid.Empty ? request.Identity :
    throw new ArgumentException("This action requires a player identity.");

internal sealed record Reply(bool Ok, string Payload, string Error);

internal sealed record Request(
    string Route,
    int Port = 0,
    Guid Identity = default,
    PlayerPose Pose = default,
    string? Intent = null,
    string? Text = null,
    WorldBlock Block = default,
    long KnownRevision = 0,
    string? BuildAction = null,
    string? ClanAction = null,
    string? Alias = null,
    Guid Target = default,
    string? ChestAction = null,
    string? ChestItem = null,
    byte Quantity = 1);
