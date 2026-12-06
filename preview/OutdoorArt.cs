using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private OutdoorStatus outdoors;
    private readonly Model3D heldBow = DrawBow();
    private readonly Model3D heldRod = DrawRod();
    private readonly ModelVisual3D fishingVisual = new();
    private readonly ModelVisual3D fishingFloat = new() { Content = DrawFloat() };
    private readonly ModelVisual3D fishingLine = new() { Content = DrawLine() };
    private readonly TranslateTransform3D bobberOffset = new();
    private readonly ModelVisual3D arrowVisual = new();
    private readonly Model3D arrowModel = DrawArrow();
    private readonly OrientedSegment lineTransform = new();
    private readonly OrientedSegment arrowTransform = new();
    private Point3D arrowOrigin;
    private Vector3D arrowAim;
    private double arrowAge, arrowDistance;

    private bool CanOfferBerries() => outdoors.Companion is null && crouching &&
        quickSlots[activeSlot].Item == Item.Berries && survivalStatus.Berries > 0 && AimsAtTameableAnimal();

    private bool AimsAtTameableAnimal()
    {
        var pose = LocalPose();
        var eye = CombatAim.Eye(pose);
        var look = CombatAim.Forward(pose);
        foreach (var actor in wildActors.Values)
        {
            var target = actor.State;
            if (target.Health == 0 || !HuntRules.IsPassive(target.Kind) ||
                target.Mode is CreatureMode.Companion or CreatureMode.Following)
                continue;
            var center = new System.Numerics.Vector3(target.X, target.Y + HuntRules.AimHeight(target.Kind), target.Z);
            var along = CombatAim.HitSphere(eye, look, center, 0.49f);
            if (along < 3.2 && GatheringSightClear(new Point3D(eye.X, eye.Y, eye.Z),
                new Vector3D(look.X, look.Y, look.Z), along))
                return true;
        }
        return false;
    }

    private void DrawFishing()
    {
        if (outdoors.Float is not { } bobber || HeldAppearance() != EquipmentLook.FishingRod)
        {
            if (fishingVisual.Children.Count != 0)
                fishingVisual.Children.Clear();
            return;
        }
        if (fishingVisual.Children.Count == 0)
        {
            fishingFloat.Transform = bobberOffset;
            fishingVisual.Children.Add(fishingLine);
            fishingVisual.Children.Add(fishingFloat);
        }
        var bite = outdoors.Fishing == FishingPhase.Bite;
        bobberOffset.OffsetX = bobber.X;
        bobberOffset.OffsetY = bobber.Y + Math.Sin(animationTime * (bite ? 17 : 3.0)) * (bite ? 0.055 : 0.016)
            + (bite ? -0.043 : 0.026);
        bobberOffset.OffsetZ = bobber.Z;
        var start = !thirdPerson && sparringWeapon.Content == heldRod
            ? sparringWeapon.Transform.Transform(new Point3D(0, 1.17, 0.23))
            : CombatEye() + LookDirection() * 0.65 + new Vector3D(-Math.Cos(yaw), 0, Math.Sin(yaw)) * 0.35;
        var end = new Point3D(bobberOffset.OffsetX, bobberOffset.OffsetY, bobberOffset.OffsetZ);
        fishingLine.Transform = lineTransform.Set(start, end - start, (end - start).Length);
    }

    private void BeginArrow()
    {
        arrowOrigin = CombatEye() + LookDirection() * 0.62 +
            new Vector3D(-Math.Cos(yaw) * 0.27, -0.14, Math.Sin(yaw) * 0.27);
        arrowAim = LookDirection();
        arrowAge = 0;
        arrowDistance = 16;
        for (var distance = 0.45; distance < arrowDistance; distance += 0.32)
        {
            var point = arrowOrigin + arrowAim * distance;
            if (NaturalSolid(point.X, point.Y, point.Z) || SolidPlacedBlock(CellAt(point)) ||
                TownLayout.SolidStructure(point.X, point.Y, point.Z))
                arrowDistance = distance;
        }
        arrowVisual.Content = arrowModel;
    }

    private void DrawFlyingArrow(double dt)
    {
        if (arrowVisual.Content is null)
            return;
        arrowAge += dt;
        var travelled = arrowAge * 37;
        if (travelled >= arrowDistance)
        {
            arrowVisual.Content = null;
            return;
        }
        arrowVisual.Transform = arrowTransform.Set(arrowOrigin + arrowAim * travelled, arrowAim, 1);
    }

    private static Model3D DrawBow()
    {
        var art = new Shapes(10);
        var bottom = new Point3D(0.19, -0.59, -0.10);
        var top = new Point3D(0.19, 0.60, -0.10);
        Tube(art, [bottom, new(0.01, -0.40, 0), new(-0.09, -0.17, 0.034),
            new(-0.10, 0, 0.05), new(-0.09, 0.18, 0.032), new(0.01, 0.42, 0), top],
            [0.024, 0.041, 0.055, 0.056, 0.052, 0.039, 0.024], "#9B6748");
        Tube(art, [bottom, top], [0.009, 0.009], "#E8CD9C");
        Tube(art, [new(-0.097, -0.14, 0.041), new(-0.103, 0.14, 0.041)], [0.064, 0.064], "#5D5246");
        return art.Build();
    }

    private static Model3D DrawRod()
    {
        var art = new Shapes(9);
        Tube(art, [new(0, -0.21, -0.05), new(0, 0.28, 0.04), new(0, 0.76, 0.12), new(0, 1.17, 0.23)],
            [0.034, 0.026, 0.017, 0.011], "#C49D6A");
        art.Ellipsoid(0, 0.02, 0.095, 0.075, 0.078, 0.035, "#8B836C", 9);
        return art.Build();
    }

    private static Model3D DrawFloat()
    {
        var art = new Shapes(9);
        art.Ellipsoid(0, -0.015, 0, 0.081, 0.072, 0.081, "#E5DDC6", 9);
        art.Ellipsoid(0, 0.034, 0, 0.065, 0.055, 0.065, "#D16E55", 9);
        return art.Build();
    }

    private static Model3D DrawLine()
    {
        var art = new Shapes(7);
        Tube(art, [new(0, 0, 0), new(0, 1, 0)], [0.004, 0.004], "#D4D5BB");
        return art.Build();
    }

    private static Model3D DrawArrow()
    {
        var art = new Shapes(7);
        Tube(art, [new(0, 0, 0), new(0, 0.70, 0)], [0.022, 0.014], "#D8AD72");
        Tube(art, [new(0, 0.66, 0), new(0, 0.81, 0)], [0.044, 0.006], "#C5C6BA");
        art.Ellipsoid(0, 0.086, 0, 0.060, 0.087, 0.021, "#F7DFAF", 7);
        return art.Build();
    }

    private sealed class OrientedSegment
    {
        private readonly ScaleTransform3D scale = new(1, 1, 1);
        private readonly AxisAngleRotation3D turn = new(new Vector3D(1, 0, 0), 0);
        private readonly TranslateTransform3D offset = new();
        private readonly Transform3DGroup transform;

        public OrientedSegment() => transform = new Transform3DGroup
        {
            Children = { scale, new RotateTransform3D(turn), offset }
        };

        public Transform3D Set(Point3D at, Vector3D direction, double length)
        {
            var up = new Vector3D(0, 1, 0);
            var axis = Vector3D.CrossProduct(up, direction);
            turn.Axis = axis.LengthSquared < 0.000001 ? new Vector3D(1, 0, 0) : axis;
            turn.Angle = length <= 0.001 ? 0 : Vector3D.AngleBetween(up, direction);
            scale.ScaleY = Math.Max(0.001, length);
            offset.OffsetX = at.X;
            offset.OffsetY = at.Y;
            offset.OffsetZ = at.Z;
            return transform;
        }
    }
}
