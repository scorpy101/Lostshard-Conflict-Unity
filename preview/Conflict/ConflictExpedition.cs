using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private sealed partial class ConflictWalk
    {
        private const int BuilderBundleCost = 4;
        private const int BuilderBundlePieces = 12;
        private const int QuarryStrikes = 4;
        private const int QuarryYield = 4;
        private readonly record struct DroppedPile(string Id, float X, float Z, int Gold, int BuildMaterials, bool IronSword);
        private readonly record struct ExpeditionPack(int Gold, bool IronSword,
            float? LostPouchX = null, float? LostPouchZ = null, int LostPouchGold = 0,
            bool HuntActive = false, bool HuntCompleted = false, int BuildMaterials = 0,
            int MiningProgress = 0, bool QuarryMined = false, DroppedPile[]? DroppedPiles = null);
        private readonly ModelVisual3D hunter = new();
        private readonly ModelVisual3D danger = new() { Content = null };
        private readonly ModelVisual3D lostPouch = new();
        private readonly TranslateTransform3D lostPouchPosition = new();
        private readonly Model3D strikeWarning = WarningRing();
        private readonly AxisAngleRotation3D hunterHeading = new(new Vector3D(0, 1, 0), 0);
        private readonly TranslateTransform3D hunterPosition = new();
        private readonly ScaleTransform3D hunterShape = new();
        private readonly Model3D wolf = CragwolfModel(windup: false);
        private readonly Model3D wolfWarning = CragwolfModel(windup: true);
        private readonly Model3D ironSword = SwordModel();
        private readonly Model3D wolfLoot = ExpeditionLoot();
        private RuinExpedition expedition = null!;
        private ExpeditionPack expeditionPack;
        private string? expeditionSave;
        private bool lootCollected, expeditionReadFailed;
        private double swingStarted = double.NegativeInfinity, hitAt, wolfHit, playerHit;
        private bool swingPending;

        private void OpenExpedition()
        {
            expeditionSave = capturing ? null : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LostshardConflict",
                "expeditions-v1", world.Seed.ToString(CultureInfo.InvariantCulture) + ".json");
            expeditionPack = default;
            expeditionReadFailed = false;
            try
            {
                if (expeditionSave is not null && File.Exists(expeditionSave))
                {
                    expeditionPack = JsonSerializer.Deserialize<ExpeditionPack>(File.ReadAllText(expeditionSave));
                    if (expeditionPack.Gold < 0 || expeditionPack.LostPouchGold < 0 || expeditionPack.BuildMaterials < 0 ||
                        expeditionPack.MiningProgress is < 0 or >= QuarryStrikes)
                        throw new InvalidDataException("Saved gold, supplies, or mining progress is invalid.");
                    var piles = (expeditionPack.DroppedPiles ?? []).Where(p => !string.IsNullOrWhiteSpace(p.Id) &&
                        float.IsFinite(p.X) && float.IsFinite(p.Z) && p.Gold >= 0 && p.BuildMaterials >= 0).Take(64).ToList();
                    if (expeditionPack.LostPouchX is { } oldX && expeditionPack.LostPouchZ is { } oldZ &&
                        expeditionPack.LostPouchGold > 0 && float.IsFinite(oldX) && float.IsFinite(oldZ))
                        piles.Add(new DroppedPile(Guid.NewGuid().ToString("N"), oldX, oldZ, expeditionPack.LostPouchGold, 0, false));
                    expeditionPack = expeditionPack with { DroppedPiles = piles.ToArray(), LostPouchX = null, LostPouchZ = null, LostPouchGold = 0 };
                    mined = expeditionPack.QuarryMined;
                }
            }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
            {
                expeditionPack = default;
                expeditionReadFailed = true;
                notice = "This world's expedition save could not be read.";
            }
            actor.Hold(expeditionPack.IronSword ? ironSword : null);
            RestartExpedition();
        }

        private void RestartExpedition()
        {
            var ruin = world.Sites[2];
            expedition = new RuinExpedition((float)ruin.X, (float)(ruin.Z - 3.4));
            lootCollected = swingPending = false;
            swingStarted = wolfHit = playerHit = double.NegativeInfinity;
            hunter.Content = null;
            danger.Content = null;
            lostPouch.Content = null;
        }

        private bool SaveExpedition(ExpeditionPack next)
        {
            if (expeditionReadFailed)
            {
                notice = "This world's expedition save is unavailable.";
                return false;
            }
            if (expeditionSave is not null)
            {
                var staging = expeditionSave + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(expeditionSave)!);
                    File.WriteAllText(staging, JsonSerializer.Serialize(next));
                    File.Move(staging, expeditionSave, overwrite: true);
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    notice = "Could not save expedition progress.";
                    return false;
                }
                finally
                {
                    try { File.Delete(staging); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            expeditionPack = next;
            return true;
        }

        private void BeginStrike(double now)
        {
            if (now - swingStarted < 0.49)
                return;
            swingStarted = now;
            hitAt = now + 0.16;
            swingPending = true;
        }

        private void UpdateExpedition(double now, double dt)
        {
            if (!expeditionPack.HuntActive)
                return;
            if (swingPending && now >= hitAt)
            {
                swingPending = false;
                if (expedition.Strike((float)x, (float)z, (float)yaw, expeditionPack.IronSword, (float)now))
                    wolfHit = now;
            }
            if (expedition.Tick((float)x, (float)z, (float)dt, (float)now))
                playerHit = now;
            if (expedition.Vitality == 0)
            {
                var order = world.Sites[0];
                var carried = expeditionPack.Gold;
                var hasDrops = carried > 0 || expeditionPack.BuildMaterials > 0 || expeditionPack.IronSword;
                var pile = new DroppedPile(Guid.NewGuid().ToString("N"), (float)x, (float)z,
                    carried, expeditionPack.BuildMaterials, expeditionPack.IronSword);
                var piles = (expeditionPack.DroppedPiles ?? []).ToList();
                if (hasDrops && piles.Count < 64) piles.Add(pile);
                var lost = !hasDrops || piles.Count <= 64 && SaveExpedition(expeditionPack with
                {
                    Gold = 0, BuildMaterials = 0, IronSword = false, DroppedPiles = piles.ToArray()
                });
                if (lost && hasDrops) actor.Hold(null);
                WalkTo(world.Road(order.Z + 7), order.Z + 7);
                RestartExpedition();
                notice = lost && hasDrops ? "You fell. Your belongings are in a pile at Wayside Ruin. Recover them before someone else does." :
                    lost ? "You fell and returned to Order." :
                    "You returned to Order. The game could not save your dropped belongings.";
            }
        }

        private void DrawExpedition(double now)
        {
            var nearbyPile = (expeditionPack.DroppedPiles ?? []).OrderBy(p => (x - p.X) * (x - p.X) + (z - p.Z) * (z - p.Z))
                .FirstOrDefault(p => (x - p.X) * (x - p.X) + (z - p.Z) * (z - p.Z) < 60 * 60);
            if (nearbyPile.Id is not null)
            {
                lostPouchPosition.OffsetX = nearbyPile.X;
                lostPouchPosition.OffsetY = world.WalkSurface(nearbyPile.X, nearbyPile.Z) + 0.05;
                lostPouchPosition.OffsetZ = nearbyPile.Z;
                lostPouch.Content = ExpeditionLoot(nearbyPile.BuildMaterials, nearbyPile.IronSword);
            }
            else
                lostPouch.Content = null;

            var dx = x - expedition.X;
            var dz = z - expedition.Z;
            var model = !expeditionPack.HuntActive || dx * dx + dz * dz > 40 * 40 ? null : expedition.Phase switch
            {
                RuinPhase.Fallen => lootCollected ? null : wolfLoot,
                RuinPhase.Windup => wolfWarning,
                _ => now - wolfHit < 0.15 ? wolfWarning : wolf
            };
            if (!ReferenceEquals(hunter.Content, model))
                hunter.Content = model;
            var warning = model is not null && expedition.Phase == RuinPhase.Windup ? strikeWarning : null;
            if (!ReferenceEquals(danger.Content, warning))
                danger.Content = warning;
            if (model is null)
                return;
            var foot = world.WalkSurface(expedition.X, expedition.Z);
            hunterPosition.OffsetX = expedition.X;
            hunterPosition.OffsetY = foot + (expedition.Phase == RuinPhase.Pursuing ? Math.Abs(Math.Sin(now * 13)) * 0.08 : 0);
            hunterPosition.OffsetZ = expedition.Z;
            hunterHeading.Angle = expedition.Heading * 180 / Math.PI;
            hunterShape.ScaleY = now - wolfHit < 0.15 && expedition.Phase != RuinPhase.Fallen ? 0.85 : 1;
        }

        private string ExpeditionPrompt()
        {
            if (expeditionReadFailed)
                return "";
            var pile = (expeditionPack.DroppedPiles ?? []).OrderBy(p => (x - p.X) * (x - p.X) + (z - p.Z) * (z - p.Z))
                .FirstOrDefault(p => (x - p.X) * (x - p.X) + (z - p.Z) * (z - p.Z) <= 2.1 * 2.1);
            if (pile.Id is not null)
                return $"E · Recover fallen belongings ({pile.Gold} gold, {pile.BuildMaterials} supplies{(pile.IronSword ? ", iron sword" : "")})";
            if (world.Sites[0].Distance(x, z) <= 6 && !expeditionPack.IronSword && expeditionPack.Gold >= RuinExpedition.UpgradePrice)
                return $"E · Buy iron sword for {RuinExpedition.UpgradePrice} gold";
            if (world.Sites[0].Distance(x, z) <= 2 && !expeditionPack.HuntActive)
                return expeditionPack.HuntCompleted ? "E · Accept another Cragwolf hunt" : "E · Accept Cragwolf hunt contract";
            if (!expeditionPack.HuntActive && townLife?.Nearby(x, z) is null && world.Sites[3].Distance(x, z) > 4)
                return "Return to Order to accept a hunt contract";
            if (!lootCollected && expedition.LootInReach((float)x, (float)z))
                return "E · Recover the Cragwolf bounty";
            if (world.Sites[3].Distance(x, z) <= 4 && !mined)
                return $"E · Mine the vein ({expeditionPack.MiningProgress}/{QuarryStrikes})";
            if (world.Sites[2].Distance(x, z) < 14 && expedition.Phase != RuinPhase.Fallen)
                return expedition.Phase == RuinPhase.Windup ? "Cragwolf is about to lunge. Move aside." :
                    $"Cragwolf {expedition.Health} HP · Left click to strike";
            return "";
        }

        private bool InteractExpedition()
        {
            var pile = (expeditionPack.DroppedPiles ?? []).OrderBy(p => (x - p.X) * (x - p.X) + (z - p.Z) * (z - p.Z))
                .FirstOrDefault(p => (x - p.X) * (x - p.X) + (z - p.Z) * (z - p.Z) <= 2.1 * 2.1);
            if (pile.Id is not null)
            {
                if (expeditionPack.Gold > int.MaxValue - pile.Gold || expeditionPack.BuildMaterials > int.MaxValue - pile.BuildMaterials)
                    notice = "Your inventory is full.";
                else if (SaveExpedition(expeditionPack with
                {
                    Gold = expeditionPack.Gold + pile.Gold,
                    BuildMaterials = expeditionPack.BuildMaterials + pile.BuildMaterials,
                    IronSword = expeditionPack.IronSword || pile.IronSword,
                    DroppedPiles = (expeditionPack.DroppedPiles ?? []).Where(p => p.Id != pile.Id).ToArray()
                }))
                {
                    actor.Hold(expeditionPack.IronSword || pile.IronSword ? ironSword : null);
                    notice = $"Recovered belongings: {pile.Gold} gold, {pile.BuildMaterials} supplies{(pile.IronSword ? ", iron sword" : "")}.";
                }
                return true;
            }
            if (world.Sites[0].Distance(x, z) <= 6 && !expeditionPack.IronSword &&
                expeditionPack.Gold >= RuinExpedition.UpgradePrice)
            {
                if (SaveExpedition(expeditionPack with { Gold = expeditionPack.Gold - RuinExpedition.UpgradePrice, IronSword = true }))
                {
                    actor.Hold(ironSword);
                    notice = "Iron sword equipped.";
                }
                return true;
            }
            if (!expeditionPack.HuntActive && world.Sites[0].Distance(x, z) <= 2)
            {
                RestartExpedition();
                if (SaveExpedition(expeditionPack with { HuntActive = true, HuntCompleted = false }))
                    notice = "Hunt accepted. Follow the road past the village to Wayside Ruin.";
                return true;
            }
            if (!lootCollected && expedition.LootInReach((float)x, (float)z))
            {
                var gold = expeditionPack.Gold;
                if (gold > int.MaxValue - RuinExpedition.Bounty)
                    notice = "Your gold pouch is full.";
                else if (SaveExpedition(expeditionPack with
                {
                    Gold = gold + RuinExpedition.Bounty,
                    HuntActive = false,
                    HuntCompleted = true
                }))
                {
                    lootCollected = true;
                    notice = $"Contract complete: recovered {RuinExpedition.Bounty} gold. Return to Order to spend it or accept another hunt.";
                }
                return true;
            }
            return false;
        }

        private void BuyBuilderBundle()
        {
            var atOrder = world.Sites[0].Distance(x, z) <= 6;
            var atChaos = world.Sites[^1].Distance(x, z) <= 6;
            if (!atOrder && !atChaos)
            {
                notice = "Builder supplies are sold in Order and Chaos.";
                return;
            }
            if (expeditionPack.Gold < BuilderBundleCost)
            {
                notice = $"A builder's bundle costs {BuilderBundleCost} gold.";
                return;
            }
            if (expeditionPack.BuildMaterials > int.MaxValue - BuilderBundlePieces)
            {
                notice = "Your construction pack is full.";
                return;
            }
            if (SaveExpedition(expeditionPack with
                {
                    Gold = expeditionPack.Gold - BuilderBundleCost,
                    BuildMaterials = expeditionPack.BuildMaterials + BuilderBundlePieces
                }))
                notice = $"Bought {BuilderBundlePieces} construction pieces. Build at Open Homestead with B.";
        }

        private void MineQuarry()
        {
            if (mined || expeditionPack.QuarryMined)
            {
                mined = true;
                notice = "This vein has already been worked out.";
                return;
            }
            var progress = expeditionPack.MiningProgress + 1;
            if (progress < QuarryStrikes)
            {
                if (SaveExpedition(expeditionPack with { MiningProgress = progress }))
                    notice = $"The stone vein cracks under your pick · {progress}/{QuarryStrikes}.";
                return;
            }
            if (expeditionPack.BuildMaterials > int.MaxValue - QuarryYield)
            {
                notice = "Your construction pack is full.";
                return;
            }
            if (SaveExpedition(expeditionPack with
                {
                    MiningProgress = 0,
                    QuarryMined = true,
                    BuildMaterials = expeditionPack.BuildMaterials + QuarryYield
                }))
            {
                mined = true;
                notice = $"Vein mined · recovered {QuarryYield} building stone.";
            }
        }

        private static Model3DGroup ExpeditionLoot(int supplies = 0, bool sword = false)
        {
            var pile = new Shapes(12);
            pile.Rounded(0, 0.02, 0, 0.31, 0.34, 0.25, "#9C6F4C", 12);
            for (var i = 0; i < 5; i++)
                pile.Ellipsoid(-0.24 + i * 0.11, 0.065 + i % 2 * 0.025,
                    -0.18 - i % 3 * 0.032, 0.087, 0.028, 0.078, "#F2BD62", 10);
            for (var i = 0; i < Math.Min(supplies, 4); i++)
                pile.Rounded(-0.18 + i * 0.12, 0.08, 0.2, 0.12, 0.11, 0.1, "#AFA7A0", 8);
            if (sword)
                pile.Rounded(0.27, 0.18, 0.04, 0.045, 0.28, 0.045, "#C5D4D8", 8);
            return pile.Build();
        }

        private static Model3DGroup WarningRing()
        {
            var shapes = new Shapes();
            for (var step = 0; step < 32; step++)
            {
                var a = step * Math.Tau / 32;
                var b = (step + 0.72) * Math.Tau / 32;
                shapes.Quad(At(a, 1.16), At(b, 1.16), At(b, 1.24), At(a, 1.24), "#E8A258");
            }
            return shapes.Build(emissive: true);
            static Point3D At(double angle, double radius) => new(Math.Cos(angle) * radius, 0.065, Math.Sin(angle) * radius);
        }

        private void CaptureExpedition(string directory)
        {
            ChangeSeed(settings.Seeds[0]);
            var path = Path.Combine(Path.GetTempPath(), "Conflict-expedition-" + Guid.NewGuid().ToString("N") + ".json");
            expeditionSave = path;
            try
            {
                var orderSite = world.Sites[0];
                WalkTo(orderSite.X, orderSite.Z);
                if (!InteractExpedition() || !expeditionPack.HuntActive)
                    throw new InvalidOperationException("The hunt contract could not be accepted at Order.");
                var homeX = expedition.X;
                var homeZ = expedition.Z;
                if (!expeditionPack.HuntActive)
                    throw new InvalidOperationException("The hunt contract was lost before reaching the ruin.");
                WalkTo(homeX, homeZ - 1.8);
                FillChunks(int.MaxValue);
                yaw = 0;
                UpdateExpedition(0, 0.016);
                if (expedition.Phase != RuinPhase.Windup)
                    throw new InvalidOperationException("Cragwolf did not telegraph its lunge.");
                Draw(0.4, 0);
                WriteFrame(directory, "ruin-windup");
                WalkTo(homeX + 1.9, homeZ);
                UpdateExpedition(0.8, 0.016);
                if (expedition.Vitality != RuinExpedition.MaxVitality || expedition.Phase != RuinPhase.Recovery)
                    throw new InvalidOperationException("Moving aside did not avoid the lunge.");
                WalkTo(homeX, homeZ - 1.75);
                BeginStrike(1.0);
                UpdateExpedition(1.08, 0.016);
                if (expedition.Health != HuntRules.MaxHealth(CreatureKind.Cragwolf))
                    throw new InvalidOperationException("The strike landed before its active frame.");
                for (var i = 0; i < 3; i++)
                {
                    var attack = 1.0 + i * 0.56;
                    BeginStrike(attack);
                    UpdateExpedition(attack + 0.18, 0.016);
                }
                if (expedition.Phase != RuinPhase.Fallen || expeditionPack.Gold != 0)
                    throw new InvalidOperationException("The wolf defeat did not leave recoverable loot.");
                Interact();
                Interact();
                if (expeditionPack.Gold != RuinExpedition.Bounty)
                    throw new InvalidOperationException("The bounty could not be collected once.");
                Draw(2.6, 0);
                WriteFrame(directory, "ruin-bounty");
                var pouch = new ExpeditionPack(0, false, HuntCompleted: true, BuildMaterials: 0,
                    DroppedPiles: [new DroppedPile(Guid.NewGuid().ToString("N"), expedition.X, expedition.Z,
                        RuinExpedition.Bounty, 6, false)]);
                if (!SaveExpedition(pouch))
                    throw new InvalidOperationException("A lost expedition pouch could not be saved.");
                WalkTo(expedition.X, expedition.Z + 1.0);
                Draw(2.8, 0);
                if (lostPouch.Content is null || !ExpeditionPrompt().Contains("Recover fallen belongings", StringComparison.Ordinal))
                    throw new InvalidOperationException("The saved belongings pile was not visible and recoverable at its death location.");
                WriteFrame(directory, "ruin-player-dropped-belongings");
                if (!InteractExpedition() || expeditionPack.Gold != RuinExpedition.Bounty || expeditionPack.BuildMaterials != 6 ||
                    expeditionPack.IronSword || (expeditionPack.DroppedPiles?.Length ?? 0) != 0)
                    throw new InvalidOperationException("Recovering the death pile did not restore its gold and supplies exactly once.");
                var order = world.Sites[0];
                WalkTo(order.X, order.Z + 4);
                BuyBuilderBundle();
                if (expeditionPack.Gold != RuinExpedition.Bounty - BuilderBundleCost ||
                    expeditionPack.BuildMaterials != 6 + BuilderBundlePieces)
                    throw new InvalidOperationException("The Order builder's bundle did not convert gold into saved construction supplies.");
                WalkTo(order.X, order.Z);
                if (!InteractExpedition() || !expeditionPack.HuntActive)
                    throw new InvalidOperationException("A completed hunt could not be accepted again.");
                homeX = expedition.X;
                homeZ = expedition.Z;
                WalkTo(homeX, homeZ - 1.8);
                yaw = 0;
                UpdateExpedition(3.1, 0.016);
                WalkTo(homeX + 1.9, homeZ);
                UpdateExpedition(3.9, 0.016);
                WalkTo(homeX, homeZ - 1.75);
                for (var i = 0; i < 3; i++)
                {
                    var attack = 4.1 + i * 0.56;
                    BeginStrike(attack);
                    UpdateExpedition(attack + 0.18, 0.016);
                }
                if (expedition.Phase != RuinPhase.Fallen)
                    throw new InvalidOperationException("The repeatable contract did not produce a second Cragwolf bounty.");
                if (!InteractExpedition() || expeditionPack.Gold != RuinExpedition.Bounty * 2 - BuilderBundleCost)
                    throw new InvalidOperationException("The second hunt reward was not added to carried gold.");
                WalkTo(order.X, order.Z + 4);
                InteractExpedition();
                if (!expeditionPack.IronSword || expeditionPack.Gold != RuinExpedition.Bounty * 2 - BuilderBundleCost - RuinExpedition.UpgradePrice ||
                    expeditionPack.BuildMaterials != 6 + BuilderBundlePieces ||
                    !SameExpeditionPack(JsonSerializer.Deserialize<ExpeditionPack>(File.ReadAllText(path)), expeditionPack))
                    throw new InvalidOperationException("The supply purchase, repeat hunt, or sword upgrade did not persist together.");
                var check = new RuinExpedition(0, 0);
                if (check.Strike(0, -2, MathF.PI, true, 0) || !check.Strike(0, -2, 0, true, 0.6f) ||
                    check.Health > 23)
                    throw new InvalidOperationException("The aim check or the sword damage was inconsistent.");
                var swordDrop = new DroppedPile(Guid.NewGuid().ToString("N"), (float)order.X, (float)order.Z + 1,
                    0, 0, true);
                if (!SaveExpedition(expeditionPack with { IronSword = false, DroppedPiles = [swordDrop] }))
                    throw new InvalidOperationException("The dropped sword could not be saved.");
                actor.Hold(null);
                WalkTo(swordDrop.X, swordDrop.Z + 1);
                if (!InteractExpedition() || !expeditionPack.IronSword || (expeditionPack.DroppedPiles?.Length ?? 0) != 0)
                    throw new InvalidOperationException("The dropped sword was not recoverable from its pile.");
            }
            finally
            {
                expeditionSave = null;
                File.Delete(path);
            }
        }

        private static bool SameExpeditionPack(ExpeditionPack left, ExpeditionPack right) =>
            (left with { DroppedPiles = null }) == (right with { DroppedPiles = null }) &&
            (left.DroppedPiles ?? []).SequenceEqual(right.DroppedPiles ?? []);
    }
}
