using System.Collections.Concurrent;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static readonly ConcurrentDictionary<(int X, int Z), Lazy<Model3DGroup?>> districtMeshes = new();

    private static Model3DGroup? BuildDistricts(int chunkX, int chunkZ) =>
        districtMeshes.GetOrAdd((chunkX, chunkZ),
            static key => new Lazy<Model3DGroup?>(() => MakeDistrict(key.X, key.Z))).Value;

    private static Model3DGroup? MakeDistrict(int chunkX, int chunkZ)
    {
        var district = new Model3DGroup();
        if (chunkX == 0 && chunkZ == 0)
            district.Children.Add(BlueGate());
        if (chunkX == 1 && chunkZ == -1)
        {
            district.Children.Add(Ashwatch());
        }

        foreach (var building in TownLayout.Buildings)
            if (WithinChunk(building.X, building.Z, chunkX, chunkZ))
                district.Children.Add(TownHouse(building));
        foreach (var building in OrderOuterWard.Buildings)
            if (WithinChunk(building.X, building.Z, chunkX, chunkZ))
                district.Children.Add(TownHouse(building));
        if (WithinChunk(OrderOuterWard.ForgeX, OrderOuterWard.ForgeZ, chunkX, chunkZ))
        {
            district.Children.Add(AtTownPoint(WorkbenchModel(), OrderOuterWard.ForgeX, OrderOuterWard.ForgeZ));
            district.Children.Add(TownServiceSign("WEST WARD FORGE", OrderOuterWard.ForgeX, OrderPlan.Z(29.75), 2.78));
        }

        if (WithinChunk(TownLayout.BlueBankX, TownLayout.BlueBankZ, chunkX, chunkZ))
        {
            AddBank(TownBanks.Order);

        }
        if (WithinChunk(OrderWelcomeHall.X, OrderWelcomeHall.Z, chunkX, chunkZ))
            district.Children.Add(DrawWelcomeHall());
        if (WithinChunk(OrderSpiralWalk.CenterX, OrderSpiralWalk.CenterZ, chunkX, chunkZ))
        {
            district.Children.Add(DrawImportedLandmark(TownLandmarks.Order));
            district.Children.Add(DrawOrderSpiralWalk());
            district.Children.Add(DrawCrownTrees());
        }
        AddOrderSector(TownLandmarks.OrderPerimeter);
        AddOrderSector(TownLandmarks.OrderDistrict);
        AddOrderWayfinding(district, chunkX, chunkZ);
        foreach (var vendor in OrderVendors.All)
            if (WithinChunk(vendor.X, vendor.Z, chunkX, chunkZ))
                district.Children.Add(DrawOrderMerchant(vendor));
        if (WithinChunk(ChaosRelics.SkullX, ChaosRelics.SkullZ, chunkX, chunkZ))
            district.Children.Add(DrawChaosSkull());
        if (WithinChunk(TownLayout.AshBankX, TownLayout.AshBankZ, chunkX, chunkZ))
        {
            AddBank(TownBanks.Chaos);
            district.Children.Add(DrawChaosHall());
            district.Children.Add(DrawChaosRelics());
            district.Children.Add(MarkChaosStair(ChaosHall.Entry));
            district.Children.Add(MarkChaosStair(ChaosHall.Landing));
            district.Children.Add(HallMerchant(ChaosHall.Smith, smith: true));
            district.Children.Add(HallMerchant(ChaosHall.MagicShop, smith: false));
            district.Children.Add(AtTownPoint(VendorModel("#824A52"), TownLayout.AshShopX, TownLayout.AshShopZ, floor: ChaosCavern.Floor));
            district.Children.Add(AtTownPoint(Character(NpcWardrobe("Ashwatch outfitter"), detail: 12).Model,
                TownLayout.AshShopX, TownLayout.AshShopZ - 0.76, playerScale: true, floor: ChaosCavern.Floor));
            district.Children.Add(AtTownPoint(WorkbenchModel(), TownLayout.AshBenchX, TownLayout.AshBenchZ, floor: ChaosCavern.Floor));
        }
        foreach (var tree in OrderGarden.Trees)
        {
            if (!WithinChunk(tree.X, tree.Z, chunkX, chunkZ))
                continue;
            district.Children.Add(DrawOrderGarden(chunkX, chunkZ));
            break;
        }
        foreach (var gate in TownGates.Order)
            if (WithinChunk(gate.X, gate.Z, chunkX, chunkZ))
                district.Children.Add(DrawTownGate(gate));
        if (WithinChunk(ClanRules.HillX, ClanRules.HillZ, chunkX, chunkZ))
            district.Children.Add(HillLandmark());
        if (district.Children.Count == 0)
            return null;
        district.Freeze();
        return district;

        void AddBank(TownBank bank)
        {
            for (var i = 0; i < bank.Counters.Length; i++)
            {
                var clothes = NpcWardrobe(bank.TellerNames[i]);
                clothes.Shirt.Selected = bank.Chaos ? i * 3 + 1 : i + 1;
                if (clothes.Species.Selected == 3)
                    clothes.Hair.Selected = i;
                clothes.Beard.Selected = i == 0 && clothes.Species.Selected == 0 ? 1 : 0;
                clothes.Pack.Selected = clothes.Scarf.Selected = 1;
                district.Children.Add(AtTownPoint(Character(clothes, detail: 12).Model,
                    bank.X + bank.Counters[i], bank.Z - 0.84, playerScale: true, floor: bank.Floor + TownBank.TellerPlatform));
            }
            district.Children.Add(DrawTownBank(bank));
        }

        void AddOrderSector(TownLandmark landmark)
        {
            var left = chunkX * ChunkSize;
            var near = chunkZ * ChunkSize;
            if (landmark.IntersectsFootprint(left, left + ChunkSize, near, near + ChunkSize))
                district.Children.Add(DrawImportedLandmark(landmark, (chunkX, chunkZ)));
        }
    }

    private static bool WithinChunk(double x, double z, int chunkX, int chunkZ) =>
        (int)Math.Floor(x / ChunkSize) == chunkX && (int)Math.Floor(z / ChunkSize) == chunkZ;

    private static Model3DGroup BlueGate()
    {
        var blocks = new Blocks();
        var benchX = SurvivalRules.WorkbenchX;
        var benchZ = SurvivalRules.WorkbenchZ;
        var benchY = GroundAt(benchX, benchZ);
        foreach (var side in new[] { -1, 1 })
            blocks.Box(benchX + side * 0.38, benchY - 0.10, benchZ - 0.30, 0.14, 0.94, 0.60, "#745441");
        blocks.Box(benchX - 0.61, benchY + 0.79, benchZ - 0.42, 1.22, 0.19, 0.84, "#C69A68");
        blocks.Box(benchX - 0.16, benchY + 0.98, benchZ - 0.12, 0.32, 0.11, 0.24, "#74818B");

        var group = new Model3DGroup { Children = { blocks.Build() } };
        var shop = new Model3DGroup();
        shop.Children.Add(VendorModel("#41688D"));
        shop.Transform = Located(new Point3D(MarketStatus.ShopX,
            GroundAt(MarketStatus.ShopX, MarketStatus.ShopZ), MarketStatus.ShopZ), 0);
        group.Children.Add(shop);
        group.Children.Add(AtTownPoint(Character(NpcWardrobe("Willowbank outfitter"), detail: 12).Model,
            MarketStatus.ShopX, MarketStatus.ShopZ - 0.78, playerScale: true));
        group.Freeze();
        return group;
    }

    private static Model3DGroup Ashwatch()
    {
        var forms = new Shapes();
        var shrineX = WorldSites.OutlawX + 0.35;
        var shrineZ = WorldSites.OutlawZ - 2.65;
        var y = ChaosCavern.Floor;
        forms.Form(shrineX, y - 0.16, shrineZ, 1.27, 0.61, 1.02, "#5C545F", 8);
        forms.Form(shrineX, y + 0.26, shrineZ, 0.67, 1.95, 0.47, "#6C606E", 6);
        forms.Form(shrineX, y + 1.79, shrineZ, 0.41, 0.79, 0.42, "#E29F64", 6);
        for (var i = -2; i <= 2; i++)
        {
            var x = shrineX + i * 0.76;
            var z = shrineZ - 2 + Math.Abs(i) * 0.26;
            forms.Form(x, y - 0.21, z, 0.53, 2.8 + Math.Abs(i) * 0.28,
                0.55, i % 2 == 0 ? "#615963" : "#776777", 6);
        }
        return forms.Build();
    }

    private void CaptureLawFrame(int frame)
    {
        if (frame == 7)
        {
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            position = SpawnPoint(RespawnSite.Blue);
            yaw = 0;
            pitch = -0.11;
        }
        if (!playing)
        {
            View(frame / 8.0);
            return;
        }

        var rivalX = WorldSites.BlueX - 0.20f;
        var rivalZ = WorldSites.BlueZ + 1.38f;
        var rival = new PlayerPose(capturePlayerId, rivalX, (float)GroundAt(rivalX, rivalZ),
            rivalZ, (float)Math.PI, 0, 361, -0.1f);
        var intent = frame == 27 ? CombatIntent.Sword : frame == 65 ? CombatIntent.Atone : CombatIntent.None;
        if (intent == CombatIntent.Sword)
            sparringSwing = 0.46;
        var local = LocalPose();
        var update = Task.Run(async () =>
        {
            await PresenceWire.ExchangeAsync(rival);
            if (frame == 62)
            {
                await Task.Delay(1350);
                await PresenceWire.ExchangeAsync(local);
                await Task.Delay(1350);
            }
            return await PresenceWire.ExchangeAsync(local, intent);
        }).GetAwaiter().GetResult();

        if (frame == 27 && (update.Combat.Alignment != Alignment.Criminal ||
            update.Combat.Respawn != RespawnSite.Outlaw || update.Combat.Notice != CombatNotice.Guarded))
            throw new InvalidOperationException("The guard did not send the criminal attacker to Ashwatch.");
        if (frame == 62 && (update.Combat.Health != 100 || update.Combat.Respawn != RespawnSite.None ||
            update.Combat.Swordsmanship != 1))
            throw new InvalidOperationException("Respawn did not preserve the fighter's skills.");
        if (frame == 65 && update.Combat.Notice != CombatNotice.AtonementWait)
            throw new InvalidOperationException("The shrine did not require a cooling-off period.");

        SetRemotePlayers(update.Players);
        PresentSparring(update.Combat);
        if (frame == 52)
            ToggleCamera();
        AnimateRemotePlayers(0.125);
        DrawSparring(0.125);
        ViewPlayer();
    }
}
