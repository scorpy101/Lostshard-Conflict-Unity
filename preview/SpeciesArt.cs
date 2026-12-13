using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal enum AdventurerSpecies { Ragdoll, FlameSkull, Lizard, Ghost }
internal enum TownRole { Adventurer, Guard, Vendor, Banker }

internal sealed partial class Preview
{
    private static readonly string[] SpeciesNames = ["Ragdoll", "Flame Skull", "Lizard", "Ghost"];
    // Retain the species digit of older multiplayer appearance codes.
    private const int SpeciesStride = 6_328_125;
    private static int SpeciesOutfit(AdventurerSpecies species) => (int)species * SpeciesStride;
    private static AdventurerSpecies OutfitSpecies(int outfit) => (AdventurerSpecies)(outfit / SpeciesStride);

    private static AdventurerSpecies NpcSpecies(string name)
    {
        var hash = 2166136261u;
        foreach (var letter in name)
            hash = unchecked((hash ^ letter) * 16777619u);
        return (AdventurerSpecies)(((hash ^ (hash >> 6)) >> 1) & 3);
    }

    private static string SpeciesColor(AdventurerSpecies species) => species switch
    {
        AdventurerSpecies.FlameSkull => "#F5DDB6",
        AdventurerSpecies.Lizard => "#B4CC4B",
        AdventurerSpecies.Ghost => "#DBEAF7",
        _ => "#E9B881"
    };

    private static double NameHeight(AdventurerSpecies species, TownRole role) =>
        species == AdventurerSpecies.FlameSkull ? 1.90 : role is TownRole.Vendor or TownRole.Banker ? 1.66 : 1.54;

    private static CharacterRig Character(AdventurerSpecies species, TownRole role = TownRole.Adventurer, int detail = 30,
        bool animate = true, bool vividEffects = false, bool distantMesh = false, bool speciesParticles = false)
    {
        var mesh = role == TownRole.Adventurer && !distantMesh
            ? CharacterAsset.For(species, animate) : CharacterAsset.ForTown(species);
        if (mesh is { } asset)
        {
            var bodyPart = EffectPart("body") ?? new Model3DGroup();
            var motion = role == TownRole.Adventurer && animate && bodyPart is Model3DGroup group
                ? ImportedMotion.Create(group, species, vividEffects) : null;
            var torso = role == TownRole.Adventurer ? motion?.Model ?? bodyPart :
                new Model3DGroup { Children = { bodyPart, TownOutfit(species, role) } };
            var importedRig = new CharacterRig(torso,
                EffectPart("head") ?? new Model3DGroup(), EffectPart("flame"),
                species == AdventurerSpecies.Ghost, preserveProportions: true, importedMotion: motion,
                effects: speciesParticles && species is AdventurerSpecies.Ghost or AdventurerSpecies.FlameSkull
                    ? new ConflictSpeciesEffects(species, compact: true, emitLocalLight: vividEffects) : null);
            foreach (var (side, label) in new[] { (-1, "right"), (1, "left") })
            {
                var arm = EffectPart(label + "_arm");
                if (arm is not null || side == -1)
                    importedRig.AttachHand(arm, side == -1 && motion is not null ? motion.RightShoulder :
                        new Point3D(side * 0.29, 0.99, 0), side, motion?.RightGrip);
                if (EffectPart(label + "_leg") is { } leg)
                    importedRig.AttachFoot(leg, side);
            }
            return importedRig;

            Model3D? EffectPart(string name) => asset.Part(name) is Model3DGroup part &&
                species is AdventurerSpecies.Ghost or AdventurerSpecies.FlameSkull
                    ? ConflictSpeciesEffects.FinishModel(part, species) : asset.Part(name);
        }

        var head = new Shapes(detail);
        var body = new Shapes(detail);
        var skin = SpeciesColor(species);
        var ghost = species == AdventurerSpecies.Ghost;
        var bone = species == AdventurerSpecies.FlameSkull;
        var lizard = species == AdventurerSpecies.Lizard;
        var ghostSkin = "#E0DBEAF7";
        head.Ellipsoid(0, 1.575, -0.034, 0.514, 0.541, 0.453, ghost ? ghostSkin : skin, 30);
        if (!ghost && !bone)
            body.Ellipsoid(0, 0.676, -0.034, 0.342, 0.405, 0.273, skin, 25);

        switch (species)
        {
            case AdventurerSpecies.Ragdoll: RagdollDetails(head, body); break;
            case AdventurerSpecies.FlameSkull: Bones(head, body, skin); break;
            case AdventurerSpecies.Lizard: LizardDetails(head, body, skin); break;
            case AdventurerSpecies.Ghost: GhostDetails(head, body); break;
        }

        if (role == TownRole.Vendor)
        {
            // A trader's cap is offset on the flame species to keep its crown readable.
            var x = bone ? 0.37 : 0.16;
            var capY = bone ? 1.94 : 2.021;
            head.Ellipsoid(x, capY, 0.01, bone ? 0.24 : 0.34, 0.035, 0.25, "#426A71", 18);
            head.Ellipsoid(x + 0.022, capY + 0.069, -0.032, 0.217, 0.104, 0.175, "#527C7E", 18);
            head.Ellipsoid(x + 0.026, capY + 0.024, 0.128, 0.175, 0.024, 0.025, "#D3A86A", 13);
        }
        else if (role == TownRole.Guard)
        {
            body.Ellipsoid(0, 0.73, 0.205, 0.282, 0.225, 0.116, "#71838F", 18);
            body.Ellipsoid(0, 0.76, 0.308, 0.144, 0.136, 0.029, "#A6B5B8", 14);
            foreach (var side in new[] { -1, 1 })
                body.Ellipsoid(side * 0.29, 0.94, -0.009, 0.13, 0.101, 0.17, "#9BABB1", 14);
        }

        var rig = new CharacterRig(body.Build(), head.Build(), bone ? Flames(detail) : null, ghost);
        foreach (var side in new[] { -1, 1 })
        {
            var arm = new Shapes(detail);
            var armColor = ghost ? ghostSkin : skin;
            arm.Ellipsoid(side * 0.392, 0.748, 0.005, ghost ? 0.144 : 0.126, 0.222, 0.128, armColor, 20);
            arm.Ellipsoid(side * 0.48, 0.589, 0.035, 0.136, 0.171, 0.128, armColor, 20);
            arm.Ellipsoid(side * 0.522, 0.499, 0.079, 0.133, 0.134, 0.124, armColor, 20);
            arm.Ellipsoid(side * 0.438, 0.547, 0.148, 0.058, 0.088, 0.060, armColor, 15);
            if (species == AdventurerSpecies.Ragdoll)
                for (var stitch = 0; stitch < 3; stitch++)
                    Stitch(arm, new Point3D(side * (0.454 + stitch * 0.032), 0.59 + stitch * 0.012, 0.151),
                        new Point3D(side * (0.473 + stitch * 0.032), 0.621 + stitch * 0.012, 0.155), 0.008, "#99604A");
            if (lizard)
                for (var spot = 0; spot < 3; spot++)
                    arm.Ellipsoid(side * (0.368 + spot * 0.046), 0.866 - spot * 0.078, 0.114,
                        0.032, 0.034, 0.015, "#779944", 12);
            rig.AttachHand(arm.Build(), new Point3D(side * 0.29, 0.99, 0), side);
            if (ghost)
                continue;

            var leg = new Shapes(detail);
            leg.Ellipsoid(side * 0.179, 0.267, -0.032, 0.142, 0.234, 0.148, skin, 19);
            leg.Ellipsoid(side * 0.196, 0.122, 0.060, 0.169, 0.120, 0.198, skin, 22);
            if (bone)
                leg.Ellipsoid(side * 0.184, 0.256, 0.033, 0.148, 0.098, 0.13, skin, 15);
            if (lizard)
                for (var toe = -1; toe <= 1; toe++)
                    leg.Ellipsoid(side * 0.196 + toe * 0.070, 0.073, 0.218,
                        0.051, 0.067, 0.076, "#F6CF7F", 16);
            if (species == AdventurerSpecies.Ragdoll)
                for (var stitch = -1; stitch <= 1; stitch++)
                    Stitch(leg, new Point3D(side * 0.184 + stitch * 0.043, 0.21, 0.122),
                        new Point3D(side * 0.184 + stitch * 0.043 + 0.016, 0.25, 0.128), 0.009, "#99604A");
            rig.AttachFoot(leg.Build(), side);
        }

        return rig;
    }

    private static Model3D TownOutfit(AdventurerSpecies species, TownRole role)
    {
        var gear = new Shapes(12);
        var height = species == AdventurerSpecies.Ghost ? 0.71 : 0.62;
        var depth = species == AdventurerSpecies.Lizard ? 0.29 : 0.25;
        if (role == TownRole.Guard)
        {
            gear.Ellipsoid(0, height, depth, 0.205, 0.185, 0.075, "#77878E", 12);
            gear.Ellipsoid(0, height + 0.013, depth + 0.058, 0.096, 0.107, 0.030, "#ACB9BA", 12);
            foreach (var side in new[] { -1, 1 })
                gear.Ellipsoid(side * 0.293, height + 0.17, 0.042, 0.106, 0.074, 0.125, "#95A5AD", 10);
        }
        if (role == TownRole.Vendor)
        {
            gear.Ellipsoid(0.13, height + 0.035, depth, 0.115, 0.133, 0.066, "#427875", 12);
            gear.Ellipsoid(0.13, height + 0.07, depth + 0.045, 0.031, 0.044, 0.028, "#E4BD74", 10);
        }
        return gear.Build();
    }

    private static void RagdollDetails(Shapes head, Shapes body)
    {
        const string ink = "#593327", stitch = "#99604A";
        foreach (var side in new[] { -1, 1 })
        {
            var x = side * 0.220;
            var z = FaceDepth(x, 1.51);
            head.Ellipsoid(x, 1.51, z, 0.132, 0.139, 0.046, ink, 23);
            head.Ellipsoid(x, 1.51, z + 0.039, 0.105, 0.111, 0.021, "#734332", 21);
            Stitch(head, new Point3D(x - 0.041, 1.466, z + 0.062), new Point3D(x + 0.041, 1.551, z + 0.063), 0.015, "#F4D6AA");
            Stitch(head, new Point3D(x - 0.041, 1.551, z + 0.066), new Point3D(x + 0.041, 1.466, z + 0.066), 0.015, "#E6BD91");
        }
        for (var i = 0; i < 13; i++)
        {
            var y = 1.205 + i * 0.064;
            Stitch(head, OnFace(-0.032, y - 0.009, 0.009), OnFace(0.029, y + 0.015, 0.009), 0.010, stitch);
        }
        for (var i = -5; i <= 5; i++)
        {
            var x = i * 0.024;
            var y = 1.32 + x * x * 2.08;
            Stitch(head, OnFace(x, y, 0.010), OnFace(x + 0.024, y + x * 0.09, 0.010), 0.009, ink);
            if (i % 2 == 0)
                Stitch(head, OnFace(x, y - 0.018, 0.015), OnFace(x + 0.012, y + 0.027, 0.015), 0.007, stitch);
        }
        Mark(head, 0.285, 1.85, 0.135, 0.10, "#B85D4B", 0.012);
        for (var i = 0; i < 7; i++)
        {
            var a = i * Math.Tau / 7;
            var x = 0.285 + Math.Cos(a) * 0.121;
            var y = 1.85 + Math.Sin(a) * 0.09;
            Stitch(head, OnFace(x, y, 0.018), OnFace(x + Math.Cos(a) * 0.031, y + Math.Sin(a) * 0.022, 0.018),
                0.009, "#F1CCA1");
        }
        body.Ellipsoid(-0.16, 0.51, 0.177, 0.113, 0.085, 0.060, "#788D98", 16);
        body.Ellipsoid(0.13, 0.72, 0.22, 0.09, 0.081, 0.048, "#BC664F", 16);
        for (var i = 0; i < 6; i++)
        {
            var y = 0.444 + i * 0.076;
            Stitch(body, new Point3D(-0.034, y, 0.237), new Point3D(0.028, y + 0.019, 0.242), 0.009, stitch);
        }
    }

    private static void Bones(Shapes head, Shapes body, string bone)
    {
        foreach (var side in new[] { -1, 1 })
            Mark(head, side * 0.215, 1.51, 0.131, 0.146, "#442B23");
        Mark(head, 0, 1.331, 0.041, 0.051, "#583B30");
        for (var tooth = -1; tooth <= 1; tooth++)
            head.Ellipsoid(tooth * 0.102, 1.16, 0.258, 0.061, 0.093, 0.067, bone, 17);
        body.Ellipsoid(0, 0.591, -0.121, 0.073, 0.429, 0.097, "#C29467", 17);
        body.Ellipsoid(0, 0.424, -0.029, 0.261, 0.099, 0.153, bone, 20);
        body.Ellipsoid(0, 0.756, 0.206, 0.058, 0.211, 0.076, bone, 17);
        for (var rib = 0; rib < 3; rib++)
        for (var side = -1; side <= 1; side += 2)
            Tube(body, [new Point3D(side * 0.037, 0.665 + rib * 0.109, 0.203),
                new Point3D(side * 0.161, 0.69 + rib * 0.111, 0.177),
                new Point3D(side * 0.249, 0.732 + rib * 0.11, 0.079),
                new Point3D(side * 0.213, 0.762 + rib * 0.106, -0.08)],
                [0.036, 0.054, 0.048, 0.031], bone);
    }

    private static void LizardDetails(Shapes head, Shapes body, string skin)
    {
        const string belly = "#F6D58C", scales = "#87AA43";
        foreach (var side in new[] { -1, 1 })
        {
            Mark(head, side * 0.237, 1.512, 0.128, 0.141, "#433323");
            for (var i = 0; i < 4; i++)
                Mark(head, side * (0.32 + 0.035 * (i % 2)), 1.34 + i * 0.125, 0.043, 0.044, scales, 0.009);
        }
        Mark(head, 0, 1.879, 0.109, 0.065, scales, 0.009);
        Mark(head, -0.134, 1.791, 0.049, 0.04, scales, 0.009);
        Mark(head, 0.134, 1.791, 0.049, 0.04, scales, 0.009);
        head.Ellipsoid(0, 1.286, 0.245, 0.365, 0.112, 0.125, belly, 25);
        head.Ellipsoid(0, 1.379, 0.364, 0.171, 0.095, 0.112, belly, 23);
        foreach (var side in new[] { -1, 1 })
        {
            head.Ellipsoid(side * 0.068, 1.399, 0.465, 0.019, 0.025, 0.013, "#6C522A", 13);
            Tube(head, [new Point3D(side * 0.247, 1.944, -0.075), new Point3D(side * 0.271, 2.03, -0.085),
                new Point3D(side * 0.298, 2.115, -0.127)], [0.097, 0.068, 0.006], belly);
        }
        Tube(head, [new Point3D(0, 2.005, -0.082), new Point3D(0.012, 2.12, -0.100),
            new Point3D(0.015, 2.228, -0.171)], [0.112, 0.084, 0.006], belly);
        for (var i = 0; i < 4; i++)
            body.Ellipsoid(0, 0.46 + i * 0.137, 0.178 + i * 0.010, 0.214 - Math.Abs(i - 1) * 0.021,
                0.127, 0.102, belly, 22);
        Point3D[] tail = [new(0.08, 0.475, -0.174), new(0.25, 0.36, -0.346), new(0.50, 0.329, -0.452),
            new(0.706, 0.447, -0.469), new(0.824, 0.64, -0.46), new(0.857, 0.744, -0.444)];
        Tube(body, tail, [0.139, 0.136, 0.119, 0.091, 0.050, 0.005], skin);
        for (var i = 1; i <= 4; i++)
            body.Ellipsoid(tail[i].X, tail[i].Y + 0.079, tail[i].Z, 0.053, 0.067, 0.067, belly, 15);
    }

    private static void GhostDetails(Shapes head, Shapes body)
    {
        foreach (var side in new[] { -1, 1 })
            Mark(head, side * 0.209, 1.51, 0.129, 0.146, "#282634", 0.016);
        Mark(head, 0, 1.33, 0.044, 0.050, "#383343", 0.015);
        Tube(body, [new Point3D(-0.21, 0.044, 0.133), new Point3D(-0.045, -0.047, 0.115),
            new Point3D(0.143, 0.075, 0.066), new Point3D(0.184, 0.243, -0.06),
            new Point3D(0.024, 0.422, -0.042), new Point3D(-0.065, 0.653, -0.035),
            new Point3D(0, 0.88, -0.032), new Point3D(0, 1.17, -0.028)],
            [0.007, 0.039, 0.077, 0.144, 0.235, 0.326, 0.328, 0.205], "#D7CAE2F6");
        foreach (var side in new[] { -1, 1 })
            head.Ellipsoid(side * 0.654, side < 0 ? 1.91 : 1.74, -0.028,
                0.039, 0.063, 0.031, "#B9A6E8F5", 13);
    }

    private static Model3D Flames(int detail)
    {
        var fire = new Shapes(detail);
        var light = new Shapes(detail);
        for (var i = -2; i <= 2; i++)
        {
            var x = i * 0.19;
            var height = 1.07 - Math.Abs(i) * 0.15;
            var bend = i * 0.102 + 0.075;
            FlameTongue(fire, x, 1.48, -0.215, height, 0.207, bend,
                i % 2 == 0 ? "#F16C24" : "#FD8833");
            FlameTongue(light, x, 1.50, -0.105, height * 0.79, 0.124, bend * 0.82, "#FFD35A");
        }
        var model = new Model3DGroup { Children = { fire.Build(), light.Build(emissive: true) } };
        model.Freeze();
        return model;
    }

    private static void FlameTongue(Shapes shape, double x, double y, double z, double height,
        double width, double bend, string color)
    {
        var sides = Math.Clamp(shape.RoundedLimit, 9, 18);
        var rings = new Point3D[11, sides];
        for (var row = 0; row < 11; row++)
        {
            var t = (row + 1) / 12.0;
            var radius = width * Math.Pow(Math.Sin(Math.PI * t), 0.80) * (1.20 - t * 0.72);
            for (var side = 0; side < sides; side++)
            {
                var angle = side * Math.Tau / sides;
                rings[row, side] = new Point3D(Center(t) + Math.Cos(angle) * radius,
                    y + height * t, z - 0.055 * t + Math.Sin(angle) * radius * 0.85);
            }
        }
        shape.SmoothRings(rings, color, new Point3D(x, y, z), new Point3D(Center(1), y + height, z - 0.055));
        double Center(double t) => x + bend * (t + 0.30 * Math.Sin(t * Math.Tau));
    }

    private static double FaceDepth(double x, double y) =>
        -0.034 + 0.453 * Math.Sqrt(Math.Max(0.035, 1 - Math.Pow(x / 0.514, 2) - Math.Pow((y - 1.575) / 0.541, 2)));

    private static Point3D OnFace(double x, double y, double offset) => new(x, y, FaceDepth(x, y) + offset);

    private static void Mark(Shapes head, double x, double y, double rx, double ry, string color, double inset = 0.011)
    {
        var count = Math.Min(24, head.RoundedLimit);
        for (var i = 0; i < count; i++)
        {
            var a = i * Math.Tau / count;
            var b = (i + 1) * Math.Tau / count;
            head.Triangle(OnFace(x, y, inset), Point(a, 0.25), Point(b, 0.25), color);
            for (var ring = 1; ring < 4; ring++)
                head.Quad(Point(a, ring / 4.0), Point(a, (ring + 1) / 4.0),
                    Point(b, (ring + 1) / 4.0), Point(b, ring / 4.0), color);
        }

        Point3D Point(double angle, double radius) =>
            OnFace(x + Math.Cos(angle) * rx * radius, y + Math.Sin(angle) * ry * radius, inset);
    }

    private static void Stitch(Shapes mesh, Point3D from, Point3D to, double radius, string color)
    {
        var mid = from + (to - from) * 0.5 + new Vector3D(0, 0, radius * 0.6);
        Tube(mesh, [from, mid, to], [radius * 0.66, radius, radius * 0.61], color);
    }

    private static void Tube(Shapes mesh, Point3D[] path, double[] radii, string color)
    {
        var sides = Math.Clamp(mesh.RoundedLimit, 7, 16);
        var rings = new Point3D[path.Length, sides];
        for (var row = 0; row < path.Length; row++)
        {
            var tangent = path[Math.Min(row + 1, path.Length - 1)] - path[Math.Max(0, row - 1)];
            tangent.Normalize();
            var axis = Math.Abs(tangent.Z) > 0.93 ? new Vector3D(0, 1, 0) : new Vector3D(0, 0, 1);
            var across = Vector3D.CrossProduct(tangent, axis);
            across.Normalize();
            var normal = Vector3D.CrossProduct(across, tangent);
            for (var i = 0; i < sides; i++)
            {
                var angle = i * Math.Tau / sides;
                rings[row, i] = path[row] + (Math.Cos(angle) * across + Math.Sin(angle) * normal) * radii[row];
            }
        }
        mesh.SmoothRings(rings, color, path[0], path[^1]);
    }

    private void CaptureSpeciesFrame(int frame)
    {
        if (frame == 0 && (!GameLettering.Bold.TryGetGlyphTypeface(out var glyph) ||
            !glyph.FamilyNames.Values.Contains("Comfortaa")))
            throw new InvalidOperationException("The bundled Comfortaa font did not load.");
        if (frame % 20 == 0)
        {
            species = (AdventurerSpecies)(frame / 20);
            if (CharacterAsset.For(species, animate: false) is null)
                throw new InvalidOperationException($"Could not load the creator mesh for {species}.");
            ShowCreator();
        }
        orbitAngle = (frame % 20 - 10) * 0.105;
        View(frame * 0.125);
        creatorRig?.Pose(frame * 0.125, 0.4, false, frame * 0.42);
    }
}
