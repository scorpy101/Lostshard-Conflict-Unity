using Lostshard.Protocol;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly Model3D woodenSword = SwordModel(wooden: true);
    private readonly Model3D woodenAxe = ToolModel(axe: true, "#B78B61");
    private readonly Model3D woodenPick = ToolModel(axe: false, "#B78B61");

    private Model3D? bareHand;

    private readonly Model3D heldStick = SmallBlock(0.065, 0.58, "#94684A", -0.28);
    private readonly Model3D heldTimber = SmallBlock(0.36, 0.36, "#B28A63", -0.22);
    private readonly Model3D heldStone = SmallBlock(0.36, 0.36, "#98A3B4", -0.22);
    private readonly Model3D heldClay = SmallBlock(0.36, 0.36, "#BC6959", -0.22);
    private readonly Model3D heldGlass = SmallBlock(0.36, 0.36, "#7A9DC7D1", -0.22);
    private readonly Model3D placedCampfire = CampfireModel(BlockSize);
    private readonly Model3D heldCampfire = CampfireModel(0.35);
    private readonly Model3D heldChest = HeldChest();
    private readonly Model3D heldDoor = SmallBlock(0.24, 0.50, "#B28A63", -0.16);
    private readonly Model3D heldBerries = SmallBlock(0.15, 0.19, "#A95C73", -0.14);

    private readonly Model3D stewBowl = MushroomsInBowl();

    private Model3D? HeldItemModel() => quickSlots[activeSlot].Item == Item.Stew && ItemCount(Item.Stew) > 0
        ? stewBowl : ModelForEquipment(HeldAppearance());

    private static Model3D MushroomsInBowl()
    {
        var food = new Shapes(12);
        food.Rounded(0.02, -0.05, 0.09, 0.145, 0.12, 0.137, "#815B43", 12);
        food.Form(0.02, 0.041, 0.09, 0.127, 0.026, 0.118, "#C98D56", 12);
        food.Rounded(-0.014, 0.065, 0.074, 0.043, 0.042, 0.038, "#DAB389", 7);
        food.Rounded(0.074, 0.061, 0.120, 0.034, 0.039, 0.034, "#A6795B", 7);
        return food.Build();
    }

    private EquipmentLook HeldAppearance()
    {
        var item = quickSlots[activeSlot].Item;
        if (ItemCount(item) == 0)
            return EquipmentLook.Empty;
        return item switch
        {
            Item.Sword when !buildMode => EquipmentLook.StoneSword,
            Item.WoodenSword when !buildMode => EquipmentLook.WoodenSword,
            Item.Bow => EquipmentLook.Bow,
            Item.FishingRod => EquipmentLook.FishingRod,
            Item.Pick => EquipmentLook.StonePick,
            Item.CopperPick => EquipmentLook.CopperPick,
            Item.Axe => EquipmentLook.StoneAxe,
            Item.WoodenAxe => EquipmentLook.WoodenAxe,
            Item.WoodenPick => EquipmentLook.WoodenPick,
            Item.Stick => EquipmentLook.Stick,
            Item.TimberBlock => EquipmentLook.Planks,
            Item.StoneBlock => EquipmentLook.StoneBlock,
            Item.Terracotta => EquipmentLook.Terracotta,
            Item.GlassBlock => EquipmentLook.GlassBlock,
            Item.Berries or Item.CookedMeat or Item.Stew or Item.CookedFish => EquipmentLook.Berries,
            Item.Campfire => EquipmentLook.Campfire,
            Item.Door => EquipmentLook.Door,
            Item.Chest => EquipmentLook.Chest,
            _ => EquipmentLook.Empty
        };
    }

    private Model3D? ModelForEquipment(EquipmentLook appearance) => appearance switch
    {
        EquipmentLook.WoodenSword => woodenSword,
        EquipmentLook.StoneSword => sword,
        EquipmentLook.Bow => heldBow,
        EquipmentLook.FishingRod => heldRod,
        EquipmentLook.WoodenAxe => woodenAxe,
        EquipmentLook.StoneAxe => stoneAxe,
        EquipmentLook.WoodenPick => woodenPick,
        EquipmentLook.StonePick => stonePick,
        EquipmentLook.CopperPick => copperPick,
        EquipmentLook.Stick => heldStick,
        EquipmentLook.Planks => heldTimber,
        EquipmentLook.StoneBlock => heldStone,
        EquipmentLook.Terracotta => heldClay,
        EquipmentLook.GlassBlock => heldGlass,
        EquipmentLook.Berries => heldBerries,
        EquipmentLook.Campfire => heldCampfire,
        EquipmentLook.Door => heldDoor,
        EquipmentLook.Chest => heldChest,
        _ => null
    };

    private const double MeleeSwingDuration = 0.46;
    private readonly GripTransform encounterGrip = new();
    private readonly GripTransform worldGrip = new();

    private static bool IsSword(EquipmentLook held) => held is EquipmentLook.WoodenSword or EquipmentLook.StoneSword;

    private static double SwordStroke(double remaining)
    {
        var phase = Math.Clamp(1 - remaining / MeleeSwingDuration, 0, 1);
        if (phase < 0.26)
            return -0.55 * Ease(phase / 0.26);
        if (phase < 0.59)
            return -0.55 + 1.55 * Ease((phase - 0.26) / 0.33);
        return 1 - Ease((phase - 0.59) / 0.41);

        static double Ease(double t) => t * t * (3 - 2 * t);
    }

    private static double PunchStroke(double remaining)
    {
        var phase = Math.Clamp(1 - remaining / MeleeSwingDuration, 0, 1);
        if (phase < 0.18)
            return -0.55 * Math.Sin(phase / 0.18 * Math.PI / 2);
        if (phase < 0.45)
            return -0.55 + 1.55 * Math.Sin((phase - 0.18) / 0.27 * Math.PI / 2);
        return Math.Cos((phase - 0.45) / 0.55 * Math.PI / 2);
    }

    private Transform3D FirstPersonGrip(Model3D mesh, double swing, double attackRemaining = 0, GripTransform? reusable = null)
    {
        var right = new Vector3D(-Math.Cos(yaw), 0, Math.Sin(yaw));
        var swordInHand = mesh == sword || mesh == woodenSword;
        if (swordInHand)
        {
            var cut = SwordStroke(attackRemaining);
            var grip = CombatEye() + LookDirection() * (1.16 + 0.20 * cut)
                + right * (0.48 - 0.79 * cut) + new Vector3D(0, -0.44 - 0.32 * cut, 0);
            return (reusable ?? new GripTransform()).Set(grip, -22 - cut * 57,
                18 + cut * 63, yaw * 180 / Math.PI - 8 - cut * 39);
        }
        if (mesh == bareHand)
        {
            var stroke = PunchStroke(attackRemaining);
            var look = LookDirection();
            var up = Vector3D.CrossProduct(right, look);
            var phase = Math.Clamp(1 - attackRemaining / MeleeSwingDuration, 0, 1);
            double across, height;
            if (phase < 0.18)
            {
                var lift = Math.Sin(phase / 0.18 * Math.PI / 2);
                across = 0.45 + 0.06 * lift;
                height = -0.43 + 0.18 * lift;
            }
            else if (phase < 0.45)
            {
                var arc = (phase - 0.18) / 0.27 * Math.PI / 2;
                across = 0.51 - 0.46 * Math.Sin(arc);
                height = -0.25 - 0.28 * (1 - Math.Cos(arc));
            }
            else
            {
                var settle = (phase - 0.45) / 0.55;
                across = 0.05 + 0.40 * settle;
                height = -0.53 + 0.10 * settle - 0.36 * Math.Sin(Math.PI * settle);
            }
            var grip = CombatEye() + look * (0.98 + 0.25 * stroke)
                + right * across + up * height;
            return (reusable ?? new GripTransform()).Set(grip, -18 - 20 * stroke,
                48 - 16 * stroke, yaw * 180 / Math.PI - 12 * stroke);
        }
        if (mesh == heldBow)
        {
            var grip = CombatEye() + LookDirection() * (1.05 - 0.09 * swing)
                + right * 0.45 + new Vector3D(0, -0.36, 0);
            return (reusable ?? new GripTransform()).Set(grip, -12 - swing * 4, 7 + swing * 6, yaw * 180 / Math.PI - 5);
        }
        var hand = CombatEye() + LookDirection() * 0.96 + right * (0.48 - swing * 0.38)
            + new Vector3D(0, -0.48 - swing * 0.10, 0);
        var isAxe = mesh == stoneAxe || mesh == woodenAxe;
        return (reusable ?? new GripTransform()).Set(hand, (isAxe ? -13 : -22) + swing * 15,
            23 + swing * 52, yaw * 180 / Math.PI + (isAxe ? 55 : -8) - swing * 36);
    }

    private sealed class GripTransform
    {
        private readonly AxisAngleRotation3D roll = new(new Vector3D(0, 0, 1), 0);
        private readonly AxisAngleRotation3D tilt = new(new Vector3D(1, 0, 0), 0);
        private readonly AxisAngleRotation3D turn = new(new Vector3D(0, 1, 0), 0);
        private readonly TranslateTransform3D hand = new();
        private readonly Transform3DGroup transform;

        public GripTransform()
        {
            transform = new Transform3DGroup
            {
                Children = { new ScaleTransform3D(0.67, 0.67, 0.67),
                    new RotateTransform3D(roll), new RotateTransform3D(tilt), new RotateTransform3D(turn), hand }
            };
        }

        public Transform3D Set(Point3D at, double rollAngle, double tiltAngle, double yawAngle)
        {
            if (roll.Angle != rollAngle) roll.Angle = rollAngle;
            if (tilt.Angle != tiltAngle) tilt.Angle = tiltAngle;
            if (turn.Angle != yawAngle) turn.Angle = yawAngle;
            if (hand.OffsetX != at.X) hand.OffsetX = at.X;
            if (hand.OffsetY != at.Y) hand.OffsetY = at.Y;
            if (hand.OffsetZ != at.Z) hand.OffsetZ = at.Z;
            return transform;
        }
    }

    private static Model3D HandMesh(AdventurerSpecies species)
    {
        var shapes = new Shapes();
        shapes.Ellipsoid(0, -0.06, 0, 0.09, 0.17, 0.087, SpeciesColor(species), 12);
        return shapes.Build();
    }

    private static Model3D SmallBlock(double width, double height, string color, double y)
    {
        var model = new Blocks();
        model.Box(-width / 2, y, -width / 2, width, height, width, color);
        return model.Build();
    }
}
