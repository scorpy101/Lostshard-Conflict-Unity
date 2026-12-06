using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed class WardrobeSlot(string name, params string[] options)
{
    public string Name { get; } = name;
    public string[] Options { get; } = options;
    public int Selected { get; set; }
    public int Dye { get; set; }
}

internal sealed class Wardrobe
{
    public WardrobeSlot Hair { get; } = new("Hair", "Swept", "Spiky", "Braided", "Bun", "None") { Selected = 4 };
    public WardrobeSlot Beard { get; } = new("Beard", "None", "Goatee", "Full beard");
    public WardrobeSlot Shirt { get; } = new("Shirt", "Tunic", "Wrap coat", "Vest", "Quilted", "High collar");
    public WardrobeSlot Pants { get; } = new("Pants", "Plain", "Cuffed", "Split hem", "Travel", "Pleated");
    public WardrobeSlot Shoes { get; } = new("Shoes", "Leather boots", "Trail boots", "Cloth shoes");
    public WardrobeSlot Scarf { get; } = new("Scarf", "Wrapped", "None", "Long", "Knotted", "Short") { Selected = 1 };
    public WardrobeSlot Belt { get; } = new("Belt", "Brass buckle", "None", "Silver buckle") { Selected = 1 };
    public WardrobeSlot Hat { get; } = new("Hat", "None", "Travel cap", "Wide brim", "Crimson cap", "Slate brim");
    public WardrobeSlot Pack { get; } = new("Pack", "Leather satchel", "None", "Field pack") { Selected = 1 };

    public WardrobeSlot Skin { get; } = new("Body tint", "Warm", "Pale", "Ash", "Copper", "Deep");
    public WardrobeSlot Species { get; } = new("Species", "Ragdoll", "Flame Skull", "Lizard", "Ghost");
    public WardrobeSlot HairTint { get; } = new("Hair color", "Dark plum", "Copper", "Chestnut", "Blonde", "Silver");

    public static readonly string[] DyeNames = ["Original", "Coal", "Bone", "Oxblood", "Moss", "Ocean", "Plum", "Honey"];
    private static readonly string[] DyeColors = ["#A88D70", "#292735", "#DBD0BB", "#9D4055", "#55715A", "#47698C", "#6D467D", "#C68B49"];
    public static string Color(WardrobeSlot slot, string original) => slot.Dye == 0 ? original : DyeColors[slot.Dye];
    public static string DyeSwatch(int index) => DyeColors[index];

    public IEnumerable<WardrobeSlot> DyeSlots => [Shirt, Pants, Shoes, Scarf, Belt, Hat, Pack];

    public int Dyes
    {
        get
        {
            var packed = 0;
            var shift = 0;
            foreach (var slot in DyeSlots)
            {
                packed |= slot.Dye << shift;
                shift += 3;
            }
            return packed;
        }
        set
        {
            foreach (var slot in DyeSlots)
            {
                slot.Dye = value & 7;
                value >>= 3;
            }
        }
    }

    public int Encode()
    {
        var value = 0;
        foreach (var slot in Slots.Reverse())
            value = value * slot.Options.Length + slot.Selected;
        return value;
    }

    public static Wardrobe Decode(int value, int dyes = 0)
    {
        var outfit = new Wardrobe { Dyes = dyes };
        foreach (var slot in outfit.Slots)
        {
            slot.Selected = value % slot.Options.Length;
            value /= slot.Options.Length;
        }
        return outfit;
    }

    public IEnumerable<WardrobeSlot> Slots =>
        [Hair, Beard, Shirt, Pants, Shoes, Scarf, Belt, Hat, Pack, Skin, HairTint, Species];
}

internal sealed class CharacterRig
{
    private readonly Model3DGroup body = new();
    private readonly List<(AxisAngleRotation3D Rotation, int Side)> hands = [];
    private readonly List<(TranslateTransform3D Offset, int Side)> feet = [];
    private readonly TranslateTransform3D bob = new();
    private readonly AxisAngleRotation3D swimTilt = new(new Vector3D(1, 0, 0), 0);
    private readonly AxisAngleRotation3D headTilt = new(new Vector3D(0, 0, 1), 0);
    private readonly AxisAngleRotation3D headNod = new(new Vector3D(1, 0, 0), 0);
    private readonly ScaleTransform3D flameMotion = new(1, 1, 1, 0, 1.75, 0);
    private readonly bool floating, flaming;
    public Model3DGroup Model { get; } = new();
    private readonly Model3DGroup rightHand = new()
    {
        Transform = new Transform3DGroup
        {
            Children = { new ScaleTransform3D(0.58, 0.58, 0.58),
                new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), 65)),
                new TranslateTransform3D(-0.49, 0.43, 0.135) }
        }
    };
    private Model3D? heldMesh;

    public void Hold(Model3D? mesh)
    {
        if (heldMesh == mesh)
            return;
        heldMesh = mesh;
        rightHand.Children.Clear();
        if (mesh is not null)
            rightHand.Children.Add(mesh);
    }

    public CharacterRig(Model3D torso, Model3D head, Model3D? flame, bool floating)
    {
        this.floating = floating;
        flaming = flame is not null;
        if (floating)
            bob.OffsetY = 0.22;
        Model.Children.Add(body);
        body.Transform = new Transform3DGroup
        {
            Children = { new RotateTransform3D(swimTilt, new Point3D(0, 0.72, 0)),
                new ScaleTransform3D(1.12, 0.86, 1.10), bob }
        };
        var headPivot = new Point3D(0, 0.83, 0);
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
    }

    public void AttachHand(Model3D model, Point3D pivot, int side)
    {
        var rotation = new AxisAngleRotation3D(new Vector3D(1, 0, 0), 0);
        var joint = new Model3DGroup
        {
            Transform = new RotateTransform3D(rotation, pivot)
        };
        joint.Children.Add(model);
        if (side == -1)
            joint.Children.Add(rightHand);
        body.Children.Add(joint);
        hands.Add((rotation, side));
    }

    public void AttachFoot(Model3D mesh, int side)
    {
        var offset = new TranslateTransform3D();
        body.Children.Add(new Model3DGroup { Transform = offset, Children = { mesh } });
        feet.Add((offset, side));
    }

    public void Pose(double time, double gait, bool airborne, double stridePhase = 0, double swing = 0, bool swimming = false, double? swordStroke = null)
    {
        var stride = Math.Sin(stridePhase);
        swimTilt.Angle = swimming ? 30 + Math.Sin(time * 6) * 5 : 0;
        bob.OffsetY = floating ? 0.22 + Math.Sin(time * 2.6) * 0.045 :
            airborne ? 0 : Math.Abs(stride) * gait * 0.052 + Math.Sin(time * 3) * 0.014;
        if (flaming)
        {
            flameMotion.ScaleY = 1 + Math.Sin(time * 11) * 0.056 + Math.Sin(time * 6.3) * 0.041;
            flameMotion.ScaleX = 1 + Math.Sin(time * 8) * 0.035;
        }
        headTilt.Angle = stride * gait * 3.2 + Math.Sin(time * 1.41) * 2.4;
        headNod.Angle = swimming ? -12 : airborne ? -5 : Math.Sin(time * 2.6 + stride) * 2.2;
        foreach (var (rotation, side) in hands)
        {
            rotation.Angle = airborne ? -28 - side * 10
                : -side * stride * gait * 28 + Math.Sin(time * 2.2 + side) * (1 - Math.Min(gait, 1)) * 3;
            if (swimming)
                rotation.Angle = -25 + Math.Sin(time * 8 + side * Math.PI / 2) * 54;
            if (side == -1)
                rotation.Angle += swordStroke is { } stroke ? stroke * 74 : -swing * 112;
        }
        foreach (var (offset, side) in feet)
        {
            offset.OffsetZ = airborne ? side * 0.12 : side * stride * gait * 0.23;
            offset.OffsetY = airborne ? (side < 0 ? 0.14 : 0.06) : Math.Max(0, side * stride) * gait * 0.13;
            if (swimming)
            {
                offset.OffsetZ = -0.10;
                offset.OffsetY = Math.Sin(time * 12 + side * Math.PI / 2) * 0.09;
            }
        }
    }
}

internal sealed partial class Preview
{
    private static CharacterRig Character(Wardrobe wardrobe, bool armored = false, bool ironHelmet = false, int detail = 32)
    {
        var model = new Shapes(detail);
        var head = new Shapes(detail);
        var jacket = Wardrobe.Color(wardrobe.Shirt, Pick(wardrobe.Shirt, "#38796C", "#A94840", "#375D99", "#D0B991", "#775195"));
        var pants = Wardrobe.Color(wardrobe.Pants, Pick(wardrobe.Pants, "#56415C", "#3E4956", "#A18461", "#3D604F", "#394964"));
        var shoes = Wardrobe.Color(wardrobe.Shoes, Pick(wardrobe.Shoes, "#51363A", "#344755", "#7D5867"));
        var hair = Pick(wardrobe.HairTint, "#483044", "#813F35", "#69463C", "#BC8B52", "#B8B3C1");
        var skin = SkinColor(wardrobe);

        var skeleton = wardrobe.Species.Selected == 1;
        var ghost = wardrobe.Species.Selected == 3;
        var bodyWidth = wardrobe.Shirt.Selected is 1 or 3 ? 0.435 : 0.401;
        model.Ellipsoid(0, 0.75, 0, bodyWidth, 0.54, 0.329, jacket, 16);
        model.Ellipsoid(0, 1.27, -0.015, 0.142, 0.23, 0.141, skin, 14);
        if (!ghost)
            model.Rounded(0, 0.22, 0.005, 0.412, wardrobe.Pants.Selected == 1 ? 0.39 : 0.31, 0.32, pants, 12);
        if (skeleton)
        {
            DrawSkull(head, skin);
            model.Rounded(0, 0.53, 0.298, 0.050, 0.62, 0.043, skin, 6);
            for (var rib = 0; rib < 4; rib++)
            {
                var y = 0.61 + rib * 0.13;
                foreach (var side in new[] { -1, 1 })
                    model.Rounded(side * 0.143, y, 0.311, 0.127 - rib * 0.007, 0.083, 0.050, skin, 8);
            }
        }
        else if (wardrobe.Species.Selected == 2)
            DrawLizard(head, model, skin);
        else if (wardrobe.Species.Selected == 3)
            DrawGhost(head, model, skin, pants);
        else
            DrawRagdoll(head, model, skin);

        if (wardrobe.Hair.Selected != 4)
        {
            DrawHairCap(head, hair, wardrobe.Hair.Selected);
            var hairClearance = wardrobe.Hat.Selected == 0 ? 0.0 : 0.16;
            switch (wardrobe.Hair.Selected)
            {
                case 0:
                    head.Rounded(-0.24, 1.75, 0.25, 0.18, 0.32, 0.18, hair, 6);
                    head.Rounded(0.11, 1.88 - hairClearance, 0.18, 0.27, 0.24, 0.21, hair, 7);
                    break;
                case 1:
                    head.Rounded(-0.25, 1.91 - hairClearance, 0.22, 0.16, 0.31, 0.16, hair, 5);
                    head.Rounded(-0.02, 1.92 - hairClearance, 0.23, 0.19, 0.40 - hairClearance, 0.17, hair, 5);
                    head.Rounded(0.22, 1.91 - hairClearance, 0.17, 0.17, 0.25, 0.17, hair, 5);
                    break;
                case 2:
                    for (var bead = 0; bead < 4; bead++)
                        head.Rounded(0.22, 1.29 + bead * 0.13, -0.37, 0.11, 0.17, 0.11, hair, 6);
                    head.Rounded(0.22, 1.28, -0.37, 0.107, 0.07, 0.107, "#E2B46B", 6);
                    break;
                case 3:
                    head.Rounded(0, 1.96 - hairClearance, -0.30, 0.25, 0.40 - hairClearance, 0.26, hair, 8);
                    head.Rounded(0.20, 1.88, 0.25, 0.23, 0.18, 0.18, hair, 6);
                    break;
            }

        }

        if (wardrobe.Beard.Selected == 1)
            head.Rounded(0, 1.39, 0.28, 0.125, 0.18, 0.09, hair);
        if (wardrobe.Beard.Selected == 2)
        {
            head.Rounded(0, 1.35, 0.24, 0.31, 0.23, 0.14, hair, 9);
            head.Rounded(0, 1.47, 0.31, 0.18, 0.10, 0.06, hair, 7);
        }

        DrawClothingDetails(model, wardrobe, jacket, pants, skeleton, ghost);

        if (wardrobe.Scarf.Selected != 1)
        {
            var style = wardrobe.Scarf.Selected;
            var scarf = Wardrobe.Color(wardrobe.Scarf, Pick(wardrobe.Scarf, "#E1A950", "#E1A950", "#AF4169", "#3EAA96", "#E2D8B7"));
            var tail = style == 2 ? 0.47 : style == 4 ? 0.17 : 0.30;
            model.Rounded(0, 1.27, 0.015, 0.331, 0.145, 0.25, scarf);
            model.Rounded(style == 3 ? -0.10 : 0.18, 1.24 - tail, 0.293, 0.086, tail, 0.050, scarf, 8);
        }

        if (wardrobe.Belt.Selected != 1)
        {
            model.Rounded(0, 0.63, 0, 0.417, 0.12, 0.327, Wardrobe.Color(wardrobe.Belt, "#493641"), 12);
            model.Rounded(0, 0.63, 0.324, 0.064, 0.17, 0.041,
                Pick(wardrobe.Belt, "#E4B25D", "#E4B25D", "#C1D1D5"), 6);
        }

        if (ironHelmet)
        {
            head.Rounded(0, 1.89, -0.03, 0.474, 0.27, 0.414, "#929DA9");
            head.Rounded(0, 1.89, 0.06, 0.475, 0.057, 0.396, "#647386");
            foreach (var side in new[] { -1, 1 })
                head.Rounded(side * 0.392, 1.64, 0.061, 0.081, 0.31, 0.174, "#A5AEB8", 16);
        }
        else if (wardrobe.Hat.Selected != 0)
        {
            var wide = wardrobe.Hat.Selected is 2 or 4;
            var hat = Wardrobe.Color(wardrobe.Hat, Pick(wardrobe.Hat, "#466D54", "#466D54", "#455779", "#AB5050", "#626B7D"));
            head.Rounded(0, 2.00, 0.01, wide ? 0.58 : 0.46, 0.12, wide ? 0.50 : 0.38, hat, 10);
            head.Rounded(0, 2.08, -0.04, 0.36, wide ? 0.35 : 0.27, 0.32, hat, 9);
            head.Rounded(0, 2.08, 0.23, 0.39, 0.075, 0.15, "#C68B57", 9);
        }

        if (wardrobe.Pack.Selected != 1)
        {
            var fieldPack = wardrobe.Pack.Selected == 2;
            model.Rounded(0, 0.83, -0.27, 0.27, fieldPack ? 0.57 : 0.43, 0.15,
                Wardrobe.Color(wardrobe.Pack, fieldPack ? "#596451" : "#956043"), 7);
        }

        if (armored)
            DrawBrigandine(model);

        var headMesh = InHeadSpace(head.Build());
        var flame = skeleton ? InHeadSpace(DrawSkullFire(detail)) : null;
        headMesh.Freeze();
        var torso = new Model3DGroup
        {
            Transform = new ScaleTransform3D(1, 0.5, 1, 0, 0.21, 0),
            Children = { model.Build() }
        };
        torso.Freeze();
        var rig = new CharacterRig(torso, headMesh, flame, ghost);
        foreach (var side in new[] { -1, 1 })
        {
            var foot = new Shapes(detail);
            var boot = wardrobe.Shoes.Selected == 2 ? 0.18 : 0.22;
            foot.Rounded(side * 0.182, 0.025, 0.07, 0.150, boot, 0.214, shoes, 10);
            foot.Rounded(side * 0.182, 0.005, 0.095, 0.153, 0.061, 0.224, "#4F3C35", 10);
            if (wardrobe.Shoes.Selected == 1)
                for (var lace = 0; lace < 2; lace++)
                    foot.Ellipsoid(side * 0.182, 0.160 - lace * 0.023, 0.19 + lace * 0.038,
                        0.071, 0.008, 0.016, ClothShade(shoes, 1.42), 7);
            if (wardrobe.Shoes.Selected == 2)
                foot.Ellipsoid(side * 0.207, 0.124, 0.205, 0.033, 0.023, 0.027, ClothShade(shoes, 1.40), 9);
            if (armored)
                foot.Rounded(side * 0.182, 0.062, 0.20, 0.151, 0.14, 0.14, "#788691", 8);
            if (!ghost)
                rig.AttachFoot(foot.Build(), side);

            var hand = new Shapes(detail);
            hand.Rounded(side * 0.499, 0.345, 0.068, 0.100, 0.164, 0.115,
                armored ? "#8799A2" : skin, 18);
            hand.Rounded(side * 0.476, 0.372, 0.126, 0.052, 0.084, 0.056,
                armored ? "#A5B2B5" : skin, 12);
            rig.AttachHand(hand.Build(), new Point3D(side * 0.49, 0.69, 0.015), side);
        }
        return rig;

        static Model3D InHeadSpace(Model3D mesh)
        {
            var headSpace = new Model3DGroup
            {
                Transform = new Transform3DGroup
                {
                    Children = { new ScaleTransform3D(1.42, 1.93, 1.31, 0, 1.40, 0), new TranslateTransform3D(0, -0.65, 0) }
                },
                Children = { mesh }
            };
            headSpace.Freeze();
            return headSpace;
        }
    }

    private static void DrawBrigandine(Shapes model)
    {
        model.Rounded(0, 0.39, 0.005, 0.505, 0.85, 0.385, "#526174", 12);
        model.Rounded(0, 0.33, 0.011, 0.469, 0.22, 0.385, "#70636D", 10);
        model.Rounded(0, 1.115, 0.036, 0.292, 0.12, 0.285, "#9FADB0", 12);
        foreach (var side in new[] { -1, 1 })
        {
            model.Rounded(side * 0.202, 0.83, 0.338, 0.17, 0.284, 0.10, "#94A4AB", 8);
            model.Rounded(side * 0.205, 0.52, 0.333, 0.176, 0.27, 0.09, "#748996", 8);
            model.Rounded(side * 0.24, 0.63, -0.326, 0.169, 0.44, 0.098, "#6C7E8C", 8);
            foreach (var y in new[] { 0.67, 0.94 })
                model.Rounded(side * 0.11, y, 0.422, 0.032, 0.068, 0.024, "#D3AD70", 6);
        }
        model.Rounded(0, 0.51, 0.415, 0.12, 0.094, 0.034, "#BBA578", 6);
    }

    private void CaptureWardrobeFrame(int frame)
    {
        if (frame % 20 == 0)
        {
            var species = frame / 20;
            wardrobe.Species.Selected = species;
            wardrobe.Shirt.Selected = species;
            wardrobe.Shirt.Dye = species switch { 0 => 7, 1 => 1, 2 => 5, _ => 6 };
            wardrobe.Pants.Dye = species switch { 0 => 4, 1 => 3, 2 => 1, _ => 5 };
            wardrobe.Scarf.Selected = species == 2 ? 3 : 1;
            wardrobe.Scarf.Dye = 7;
            wardrobe.Hat.Selected = 0;
            ShowCreator();
        }
        var phase = frame % 20;
        orbitAngle = (phase - 10) * 0.15;
        View(frame * 0.125);
        creatorRig?.Pose(frame * 0.125, 0.7, false, frame * 0.48);
    }

    private static void DrawHairCap(Shapes model, string color, int style)
    {
        var sides = Math.Min(32, model.RoundedLimit);
        var rings = new Point3D[4, sides];
        var trim = style == 4 ? 0.013 : 0.033;
        for (var side = 0; side < sides; side++)
        {
            var angle = (side + 0.5) * Math.PI * 2 / sides;
            var front = Math.Sin(angle);
            var low = front > 0 ? 1.79 + front * 0.071 : 1.75 + front * 0.105;
            if (style == 0 && front > 0)
                low -= Math.Cos(angle) * 0.037;
            // The lower ring follows the head's widest row, just outside the skin mesh.
            rings[0, side] = HairPoint(angle, low, 1.0, trim);
            rings[1, side] = HairPoint(angle, 1.927, 0.98, trim);
            rings[2, side] = HairPoint(angle, 2.06 + trim, 0.73, trim);
            rings[3, side] = HairPoint(angle, 2.105 + trim, 0.38, trim);
        }
        model.SmoothRings(rings, color, null, new Point3D(0, 2.12 + trim, -0.02));
    }

    private static Point3D HairPoint(double angle, double y, double width, double trim) =>
        new(Math.Cos(angle) * (0.432 * width + trim), y, -0.02 + Math.Sin(angle) * (0.371 * width + trim));

    private static string Pick(WardrobeSlot slot, params string[] colors) => colors[Math.Clamp(slot.Selected, 0, colors.Length - 1)];
}
