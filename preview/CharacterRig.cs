using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal readonly record struct FootPose(Vector3D Offset, double Pitch);
internal readonly record struct ArmPose(double Pitch, double Sweep = 0, double Bend = 0)
{
    internal Matrix3D AtShoulder(Point3D pivot)
    {
        var matrix = Matrix3D.Identity;
        matrix.RotateAt(new Quaternion(new Vector3D(1, 0, 0), Pitch), pivot);
        matrix.RotateAt(new Quaternion(new Vector3D(0, 1, 0), Sweep), pivot);
        return matrix;
    }

    internal Matrix3D AtForearm(Point3D shoulder, Point3D elbow)
    {
        var matrix = Matrix3D.Identity;
        matrix.RotateAt(new Quaternion(new Vector3D(1, 0, 0), Bend), elbow);
        matrix.Append(AtShoulder(shoulder));
        return matrix;
    }
}

internal readonly record struct StrikePose(ArmPose Arm, double Turn, double Lean)
{
    internal static StrikePose Sample(double phase, bool sword)
    {
        var windup = new StrikePose(new ArmPose(sword ? -122 : -112, -26, -21), -16, -6);
        var impact = new StrikePose(new ArmPose(sword ? -65 : -76, 29, -4), 17, 12);
        var finish = new StrikePose(new ArmPose(sword ? -28 : -37, 39, -12), 20, 15);
        return phase switch
        {
            < 0.20 => Between(default, windup, phase / 0.20),
            < 0.43 => Between(windup, impact, (phase - 0.20) / 0.23),
            < 0.56 => Between(impact, finish, (phase - 0.43) / 0.13),
            _ => Between(finish, default, (phase - 0.56) / 0.44)
        };

        static StrikePose Between(StrikePose a, StrikePose b, double progress)
        {
            var t = Math.Clamp(progress, 0, 1);
            t = t * t * (3 - 2 * t);
            return new StrikePose(new ArmPose(Mix(a.Arm.Pitch, b.Arm.Pitch), Mix(a.Arm.Sweep, b.Arm.Sweep),
                Mix(a.Arm.Bend, b.Arm.Bend)), Mix(a.Turn, b.Turn), Mix(a.Lean, b.Lean));
            double Mix(double start, double end) => start + (end - start) * t;
        }
    }
}

internal sealed class CharacterRig
{
    internal const double StrideRadiansPerMeter = 7.2;
    internal static double StrideRate(bool crouching) => StrideRadiansPerMeter / (crouching ? 0.75 : 1);
    private readonly Model3DGroup body = new();
    private readonly List<(MatrixTransform3D Transform, Point3D Pivot, int Side)> hands = [];
    private readonly List<(TranslateTransform3D Offset, int Side)> feet = [];
    private readonly TranslateTransform3D bob = new();
    private readonly ScaleTransform3D landing = new(1, 1, 1);
    private readonly AxisAngleRotation3D swimTilt = new(new Vector3D(1, 0, 0), 0);
    private readonly AxisAngleRotation3D headTilt = new(new Vector3D(0, 0, 1), 0);
    private readonly AxisAngleRotation3D headNod = new(new Vector3D(1, 0, 0), 0);
    private readonly AxisAngleRotation3D strikeTurn = new(new Vector3D(0, 1, 0), 0);
    private readonly AxisAngleRotation3D strikeLean = new(new Vector3D(1, 0, 0), 0);
    private readonly MatrixTransform3D gripJoint = new();
    private readonly ScaleTransform3D flameMotion = new(0.88, 0.75, 0.86, 0, 1.75, 0);
    private readonly bool floating, flaming;
    private readonly ImportedMotion? importedMotion;
    private readonly ConflictSpeciesEffects? effects;
    public Model3DGroup Model { get; } = new();
    private readonly Model3DGroup rightHand = new()
    {
        Transform = new Transform3DGroup
        {
            Children = { new ScaleTransform3D(0.58, 0.58, 0.58),
                new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), 65)),
                new TranslateTransform3D(-0.51, 0.50, 0.135) }
        }
    };
    private Model3D? heldMesh;
    private bool previouslyAirborne;
    private double landedAt = double.NegativeInfinity;

    public void Hold(Model3D? mesh)
    {
        if (heldMesh == mesh)
            return;
        heldMesh = mesh;
        rightHand.Children.Clear();
        if (mesh is not null)
            rightHand.Children.Add(mesh);
    }

    public CharacterRig(Model3D torso, Model3D head, Model3D? flame, bool floating, bool preserveProportions = false,
        ImportedMotion? importedMotion = null, ConflictSpeciesEffects? effects = null)
    {
        this.floating = floating;
        this.importedMotion = importedMotion;
        this.effects = effects;
        flaming = flame is not null;
        if (floating)
            bob.OffsetY = 0.22;
        Model.Children.Add(body);
        body.Transform = new Transform3DGroup
        {
            Children = { landing, new RotateTransform3D(strikeTurn, new Point3D(0, 0.85, 0)),
                new RotateTransform3D(strikeLean, new Point3D(0, 0.72, 0)),
                new RotateTransform3D(swimTilt, new Point3D(0, 0.72, 0)),
                preserveProportions ? Transform3D.Identity : new ScaleTransform3D(1.12, 0.86, 1.10), bob }
        };
        var headPivot = new Point3D(0, 1.03, 0);
        body.Children.Add(torso);
        var face = new Model3DGroup
        {
            Transform = new Transform3DGroup
            {
                Children = { new RotateTransform3D(headTilt, headPivot), new RotateTransform3D(headNod, headPivot) }
            },
            Children = { head }
        };
        if (flame is not null)
            face.Children.Add(new Model3DGroup { Transform = flameMotion, Children = { flame } });
        body.Children.Add(face);
        if (effects is not null)
            body.Children.Add(effects.Model);
    }

    public void AttachHand(Model3D? model, Point3D pivot, int side, Point3D? grip = null)
    {
        var rotation = new MatrixTransform3D();
        var joint = new Model3DGroup
        {
            Transform = rotation
        };
        if (model is not null)
            joint.Children.Add(model);
        if (side == -1)
        {
            if (grip is { } point && rightHand.Transform is Transform3DGroup mount)
                mount.Children[2] = new TranslateTransform3D(point.X, point.Y, point.Z);
            if (importedMotion is not null)
                body.Children.Add(new Model3DGroup { Transform = gripJoint, Children = { rightHand } });
            else
                joint.Children.Add(rightHand);
        }
        body.Children.Add(joint);
        hands.Add((rotation, pivot, side));
    }

    public void AttachFoot(Model3D mesh, int side)
    {
        var offset = new TranslateTransform3D();
        body.Children.Add(new Model3DGroup { Transform = offset, Children = { mesh } });
        feet.Add((offset, side));
    }

    public void Pose(double time, double gait, bool airborne, double stridePhase = 0, double swing = 0,
        bool swimming = false, StrikePose? strike = null, Vector3D? travel = null, bool crouching = false,
        Func<Vector3D, double>? footSupport = null, double hurt = 0)
    {
        var stride = Math.Sin(stridePhase);
        effects?.Update(time, gait);
        swimTilt.Angle = swimming ? 30 + Math.Sin(time * 6) * 5 : 0;
        if (previouslyAirborne && !airborne && !swimming && !floating)
            landedAt = time;
        previouslyAirborne = airborne && !swimming;
        var settle = time - landedAt;
        var rebound = settle is >= 0 and < 0.22 ? Math.Sin(Math.PI * settle / 0.22) : 0;
        landing.ScaleY = 1 - rebound * 0.075;
        landing.ScaleX = landing.ScaleZ = 1 + rebound * 0.027;
        bob.OffsetY = floating ? 0.22 + Math.Sin(time * 2.6) * 0.045 :
            airborne || swimming ? 0 : Math.Abs(stride) * (crouching ? 0.021 : 0.039) * Math.Min(gait, 1.4);
        if (flaming)
        {
            flameMotion.ScaleY = 0.75 + Math.Sin(time * 11) * 0.045 + Math.Sin(time * 6.3) * 0.030;
            flameMotion.ScaleX = 0.88 + Math.Sin(time * 8) * 0.028;
        }
        headTilt.Angle = stride * gait * 3.2 + Math.Sin(time * 1.41) * 2.4;
        headNod.Angle = swimming ? -12 : airborne ? -5 : Math.Sin(time * 2.6 + stride) * 2.2;
        strikeTurn.Angle = strike?.Turn ?? 0;
        strikeLean.Angle = (strike?.Lean ?? 0) - hurt * 26;
        var rightArm = strike?.Arm ?? new ArmPose(ArmAngle(-1) - swing * 94);
        var leftArm = new ArmPose(ArmAngle(1) + strikeLean.Angle * 1.55, -strikeTurn.Angle * 0.42);
        foreach (var (transform, pivot, side) in hands)
            transform.Matrix = (side == -1 ? rightArm : leftArm).AtShoulder(pivot);
        if (importedMotion is not null)
            gripJoint.Matrix = rightArm.AtForearm(importedMotion.RightShoulder, importedMotion.RightElbow);
        var rightFoot = Foot(-1);
        var leftFoot = Foot(1);
        importedMotion?.Pose(time, headNod.Angle, headTilt.Angle, rightArm, leftArm, rightFoot, leftFoot);
        foreach (var (offset, side) in feet)
        {
            var foot = (side < 0 ? rightFoot : leftFoot).Offset;
            offset.OffsetX = foot.X;
            offset.OffsetY = foot.Y;
            offset.OffsetZ = foot.Z;
        }

        FootPose Foot(int side)
        {
            if (floating)
                return default;
            if (swimming)
            {
                var kick = Math.Sin(time * 9.5 + (side < 0 ? 0 : Math.PI));
                return new(new Vector3D(0, kick * 0.09, -0.11 + kick * 0.13), kick * 27);
            }
            if (airborne)
                return new(new Vector3D(0, side < 0 ? 0.12 : 0.21, -side * 0.10), side < 0 ? -17 : 20);
            var grounded = GroundedFoot(stridePhase + (side < 0 ? 0 : Math.PI), gait, crouching,
                travel ?? new Vector3D(0, 0, 1), bob.OffsetY);
            if (footSupport is null)
                return grounded;
            var ankle = grounded.Offset + new Vector3D(side * 0.20, 0, 0.066);
            return grounded with { Offset = grounded.Offset + new Vector3D(0, footSupport(ankle), 0) };
        }

        double ArmAngle(int side)
        {
            var angle = airborne ? -28 - side * 10
                : -side * stride * gait * 28 + Math.Sin(time * 2.2 + side) * (1 - Math.Min(gait, 1)) * 3;
            if (swimming)
                angle = -25 + Math.Sin(time * 8 + side * Math.PI / 2) * 54;
            return angle;
        }
    }

    internal static FootPose GroundedFoot(double phase, double gait, bool crouching, Vector3D travel, double bob)
    {
        var stance = 0.57 - Math.Clamp(gait - 1, 0, 0.6) * 0.14;
        var cycle = phase / Math.Tau - Math.Floor(phase / Math.Tau);
        var motion = Math.Clamp(gait * 2, 0, 1);
        var stride = Math.Tau * stance / (2 * StrideRate(crouching) * PlayerPose.AvatarScale) * motion;
        double forward, lift, pitch;
        if (cycle < stance)
        {
            forward = stride * (1 - 2 * cycle / stance);
            lift = 0;
            pitch = 0;
        }
        else
        {
            var swing = (cycle - stance) / (1 - stance);
            forward = stride * (2 * swing * swing * (3 - 2 * swing) - 1);
            lift = Math.Sin(swing * Math.PI) * motion * (crouching ? 0.064 : 0.12 + 0.045 * Math.Max(0, gait - 1));
            pitch = 15 * Math.Sin(Math.Tau * swing) * motion * travel.Z;
        }
        return new(new Vector3D(forward * travel.X, lift - bob, forward * travel.Z), pitch);
    }
}
