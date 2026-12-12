namespace Lostshard.Protocol;

public enum VendorItem : byte
{
    None, Timber, TimberBlock, Stone, Copper, Iron, Coal, Feathers, Embers, Petal,
    Arrows, CookedFish, CookedMeat, MendScroll, LightScroll, ScreechScroll, GateScroll, StoneBlock, GlassBlock
}

public readonly record struct VendorOffer(VendorItem Item, byte Stock, byte UnitPrice)
{
    public const byte MaxStock = 32;
    public const byte MaxPrice = 100;

    public bool IsListed => Item != VendorItem.None && Enum.IsDefined(Item) &&
        Stock is > 0 and <= MaxStock && UnitPrice is > 0 and <= MaxPrice;
}

public readonly record struct VendorShelf(VendorOffer First, VendorOffer Second, VendorOffer Third, VendorOffer Fourth)
{
    internal const int WireSize = 12;
    public bool HasStock => First.IsListed || Second.IsListed || Third.IsListed || Fourth.IsListed;

    public VendorOffer Find(VendorItem item)
    {
        if (First.Item == item) return First;
        if (Second.Item == item) return Second;
        if (Third.Item == item) return Third;
        return Fourth.Item == item ? Fourth : default;
    }

    public IEnumerable<VendorOffer> Listings()
    {
        if (First.IsListed) yield return First;
        if (Second.IsListed) yield return Second;
        if (Third.IsListed) yield return Third;
        if (Fourth.IsListed) yield return Fourth;
    }

    public VendorShelf? Set(VendorOffer offer)
    {
        var replacement = offer.Stock > 0 ? offer : default;
        if (First.Item == offer.Item) return this with { First = replacement };
        if (Second.Item == offer.Item) return this with { Second = replacement };
        if (Third.Item == offer.Item) return this with { Third = replacement };
        if (Fourth.Item == offer.Item) return this with { Fourth = replacement };
        if (!First.IsListed) return this with { First = replacement };
        if (!Second.IsListed) return this with { Second = replacement };
        if (!Third.IsListed) return this with { Third = replacement };
        if (!Fourth.IsListed) return this with { Fourth = replacement };
        return null;
    }

    internal static VendorShelf Read(ReadOnlySpan<byte> wire) => new(Offer(wire), Offer(wire[3..]), Offer(wire[6..]), Offer(wire[9..]));

    internal void Write(Span<byte> wire)
    {
        WriteOffer(wire, First);
        WriteOffer(wire[3..], Second);
        WriteOffer(wire[6..], Third);
        WriteOffer(wire[9..], Fourth);
    }

    private static VendorOffer Offer(ReadOnlySpan<byte> wire) => new((VendorItem)wire[0], wire[1], wire[2]);

    private static void WriteOffer(Span<byte> wire, VendorOffer offer)
    {
        wire[0] = (byte)offer.Item;
        wire[1] = offer.Stock;
        wire[2] = offer.UnitPrice;
    }
}
