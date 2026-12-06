using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly ModelVisual3D guardsVisual = new();
    private readonly Dictionary<int, TownGuardVisual> townGuards = [];
    private double nextGuardUpdate;

    private void DrawGuards()
    {
        if (animationTime < nextGuardUpdate && guardsVisual.Children.Count != 0)
            return;
        nextGuardUpdate = animationTime + 0.045;
        var guardPosts = OrderGuardPosts.All;
        for (var i = 0; i < guardPosts.Length; i++)
        {
            var post = guardPosts[i];
            var dx = position.X - post.X;
            var dz = position.Z - post.Z;
            var distance = dx * dx + dz * dz;
            if (distance > 31 * 31 || renderingUnderworld)
            {
                if (townGuards.TryGetValue(i, out var distant))
                    guardsVisual.Children.Remove(distant.Model);
                continue;
            }

            if (!townGuards.TryGetValue(i, out var guard))
            {
                guard = MakeGuard(i, post);
                townGuards.Add(i, guard);
            }
            if (!guardsVisual.Children.Contains(guard.Model))
                guardsVisual.Children.Add(guard.Model);
            if (distance > 19 * 19)
                continue;

            var facing = distance < 8 * 8 ? Math.Atan2(dx, dz) * 180 / Math.PI : guard.RestAngle;
            guard.Facing.Angle += Math.IEEERemainder(facing - guard.Facing.Angle, 360) * 0.10;
            guard.Rig.Pose(animationTime + i * 1.71, 0, false);
        }
    }

    private static TownGuardVisual MakeGuard(int index, GuardPost post)
    {
        var clothes = NpcWardrobe(post.Name);
        clothes.Pack.Selected = clothes.Scarf.Selected = 1;
        clothes.Shirt.Selected = index % 2 == 0 ? 2 : 4;
        if (clothes.Species.Selected == 0)
            clothes.Hair.Selected = index % 3;
        clothes.Beard.Selected = clothes.Species.Selected == 0 ? index % 2 : 0;
        var rig = Character(clothes, armored: true, ironHelmet: index % 3 != 1, detail: 8);
        var restAngle = post.Facing;
        var facing = new AxisAngleRotation3D(new Vector3D(0, 1, 0), restAngle);
        var model = new ModelVisual3D
        {
            Content = rig.Model,
            Transform = new Transform3DGroup
            {
                Children =
                {
                    new ScaleTransform3D(PlayerPose.AvatarScale, PlayerPose.AvatarScale, PlayerPose.AvatarScale), new RotateTransform3D(facing),
                    new TranslateTransform3D(post.X, post.Y, post.Z)
                }
            }
        };
        return new TownGuardVisual(rig, model, facing, restAngle);
    }

    private sealed record TownGuardVisual(CharacterRig Rig, ModelVisual3D Model, AxisAngleRotation3D Facing, double RestAngle);
}
