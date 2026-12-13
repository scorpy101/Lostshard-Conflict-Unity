using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

// The supplied OBJ files have no skeleton. Blend motion across the joints of
// the lighter gameplay meshes so texture seams and connected surfaces stay intact.
internal sealed class ImportedMotion
{
    private readonly record struct Profile(double Neck, double Shoulder, double ArmEdge, double ArmJoin, double Hip);
    private readonly record struct Vertex(Point3D Point, Vector3D Normal, double Weight, int Joint);
    private readonly record struct Surface(MeshGeometry3D Mesh, Vertex[] Vertices, bool HasNormals);

    private readonly Surface[] surfaces;
    private readonly double scale;
    private readonly Profile profile;
    private readonly AdventurerSpecies species;
    private readonly bool liveFire;
    private double lastFrame = double.NegativeInfinity;

    public Model3DGroup Model { get; } = new();
    public Point3D RightShoulder => Pivot(1);
    public Point3D RightElbow => Elbow(1);
    public Point3D RightGrip => new(-(profile.ArmEdge + 0.09) * scale,
        (profile.Shoulder - 0.19) * scale, 0.11);

    public static ImportedMotion? Create(Model3DGroup source, AdventurerSpecies species, bool vividEffects = false) =>
        source.Children.Count > 0 && source.Bounds.SizeY > 0 ? new ImportedMotion(source, species, vividEffects) : null;

    private ImportedMotion(Model3DGroup source, AdventurerSpecies species, bool vividEffects)
    {
        this.species = species;
        liveFire = vividEffects && species == AdventurerSpecies.FlameSkull;
        scale = source.Bounds.SizeY;
        profile = species switch
        {
            AdventurerSpecies.FlameSkull => new(0.41, 0.35, 0.17, 0.10, 0.20),
            AdventurerSpecies.Lizard => new(0.46, 0.43, 0.22, 0.14, 0.22),
            AdventurerSpecies.Ghost => new(0.46, 0.43, 0.21, 0.13, 0.17),
            _ => new(0.48, 0.43, 0.20, 0.11, 0.20)
        };
        var output = new List<Surface>();
        foreach (var surface in source.Children.OfType<GeometryModel3D>())
        {
            if (surface.Geometry is not MeshGeometry3D original)
                continue;
            var mesh = new MeshGeometry3D
            {
                TriangleIndices = original.TriangleIndices,
                TextureCoordinates = original.TextureCoordinates
            };
            var vertices = new Vertex[original.Positions.Count];
            var hasNormals = original.Normals.Count == vertices.Length;
            var points = new Point3DCollection(vertices.Length);
            var normals = new Vector3DCollection(hasNormals ? vertices.Length : 0);
            for (var i = 0; i < vertices.Length; i++)
            {
                var point = source.Transform.Transform(original.Positions[i]);
                if (species == AdventurerSpecies.FlameSkull && point.Y > 1.52)
                {
                    var flame = Ramp(point.Y, 1.52, 1.76);
                    point = new Point3D(point.X * (1 - flame * 0.22),
                        1.52 + (point.Y - 1.52) * (1 - flame * 0.45),
                        point.Z * (1 - flame * 0.10));
                }
                var normal = hasNormals ? original.Normals[i] : default;
                vertices[i] = Weight(point, normal);
                points.Add(point);
                if (hasNormals)
                    normals.Add(normal);
            }
            points.Freeze();
            normals.Freeze();
            mesh.Positions = points;
            mesh.Normals = normals;
            Model.Children.Add(new GeometryModel3D(mesh, surface.Material));
            output.Add(new Surface(mesh, vertices, hasNormals));
        }
        surfaces = output.ToArray();
    }

    private Vertex Weight(Point3D point, Vector3D normal)
    {
        var x = Math.Abs(point.X) / scale;
        var y = point.Y / scale;
        var z = point.Z / scale;
        var head = Ramp(y, profile.Neck - 0.02, profile.Neck + 0.07);
        if (head > 0.5)
            return new Vertex(point, normal, head, 0);
        var shoulder = Ramp(y, profile.Shoulder - 0.14, profile.Shoulder);
        var arm = Ramp(x, profile.ArmJoin - 0.020 + (1 - shoulder) * 0.035,
                      profile.ArmEdge + (1 - shoulder) * 0.035) *
                  Ramp(y, profile.Hip - 0.11, profile.Hip - 0.025) * (1 - head);
        if (arm > 0.045)
            return new Vertex(point, normal, arm, point.X < 0 ? 1 : 2);
        if (species == AdventurerSpecies.Ghost)
            return new Vertex(point, normal, 1 - Ramp(y, 0.08, 0.43), 5);
        if (species == AdventurerSpecies.Lizard && z < -0.13)
            return new Vertex(point, normal, Ramp(-z, 0.13, 0.27), 5);
        var leg = (1 - Ramp(y, profile.Hip - 0.06, profile.Hip + 0.07)) * Ramp(x, 0.012, 0.095);
        return new Vertex(point, normal, leg, point.X < 0 ? 3 : 4);
    }

    private Point3D Pivot(int joint) => joint switch
    {
        0 => new Point3D(0, profile.Neck * scale, 0),
        1 or 2 => new Point3D((joint == 1 ? -1 : 1) * profile.ArmJoin * scale, profile.Shoulder * scale, 0),
        3 or 4 => new Point3D((joint == 3 ? -1 : 1) * 0.10 * scale, profile.Hip * scale, 0),
        _ => new Point3D(0, profile.Hip * scale, 0)
    };

    private Point3D Elbow(int joint) => new((joint == 1 ? -1 : 1) * (profile.ArmJoin + 0.065) * scale,
        (profile.Shoulder - 0.10) * scale, 0.045);

    public void Pose(double time, double headNod, double headTilt, ArmPose rightArm, ArmPose leftArm,
        FootPose rightFoot, FootPose leftFoot)
    {
        if (time >= lastFrame && time - lastFrame < 1.0 / 32)
            return;
        lastFrame = time;
        Span<double> angles = [headNod, 0, 0, rightFoot.Pitch, leftFoot.Pitch, Math.Sin(time * 3.4) * 11];
        Span<Matrix3D> rotations = stackalloc Matrix3D[angles.Length];
        for (var joint = 0; joint < angles.Length; joint++)
        {
            var matrix = Matrix3D.Identity;
            var pivot = Pivot(joint);
            matrix.RotateAt(new Quaternion(joint == 5 ? new Vector3D(0, 1, 0) : new Vector3D(1, 0, 0),
                angles[joint]), pivot);
            if (joint == 0)
                matrix.RotateAt(new Quaternion(new Vector3D(0, 0, 1), headTilt), pivot);
            rotations[joint] = matrix;
        }
        rotations[1] = rightArm.AtShoulder(RightShoulder);
        rotations[2] = leftArm.AtShoulder(Pivot(2));
        var rightForearm = rightArm.AtForearm(RightShoulder, RightElbow);
        var leftForearm = leftArm.AtForearm(Pivot(2), Elbow(2));
        var rightAdjust = Plant(3, rightFoot, rotations[3]);
        var leftAdjust = Plant(4, leftFoot, rotations[4]);
        foreach (var surface in surfaces)
        {
            var points = new Point3DCollection(surface.Vertices.Length);
            var normals = new Vector3DCollection(surface.HasNormals ? surface.Vertices.Length : 0);
            foreach (var (point, normal, weight, joint) in surface.Vertices)
            {
                var rotation = rotations[joint];
                var jointPoint = rotation.Transform(point);
                var jointNormal = rotation.Transform(normal);
                if (joint is 1 or 2)
                {
                    var forearm = joint == 1 ? rightForearm : leftForearm;
                    var distal = 1 - Ramp(point.Y / scale, profile.Shoulder - 0.18, profile.Shoulder - 0.07);
                    jointPoint += (forearm.Transform(point) - jointPoint) * distal;
                    jointNormal += (forearm.Transform(normal) - jointNormal) * distal;
                }
                var posed = point + (jointPoint - point) * weight;
                if (joint is 3 or 4)
                {
                    var sole = 1 - Ramp(point.Y / scale, 0.045, profile.Hip + 0.025);
                    posed += (joint == 3 ? rightAdjust : leftAdjust) * (sole * Math.Min(1, weight * 1.5));
                }
                if (liveFire && point.Y > 1.55)
                {
                    var flame = Ramp(point.Y, 1.55, 2.23);
                    var wave = time * 15 + 9 * point.Y + 6 * point.X;
                    posed.X += Math.Sin(wave) * 0.075 * flame;
                    posed.Y += (Math.Sin(wave * 1.31) * 0.075 + Math.Sin(time * 11) * 0.085) * flame;
                    posed.Z += Math.Cos(wave) * flame * 0.07;
                }
                points.Add(posed);
                if (surface.HasNormals)
                {
                    var bent = normal + (jointNormal - normal) * weight;
                    if (bent.LengthSquared > 0)
                        bent.Normalize();
                    normals.Add(bent);
                }
            }
            points.Freeze();
            normals.Freeze();
            surface.Mesh.Positions = points;
            if (surface.HasNormals)
                surface.Mesh.Normals = normals;
        }

        Vector3D Plant(int joint, FootPose foot, Matrix3D rotation)
        {
            var anchor = new Point3D((joint == 3 ? -1 : 1) * 0.115 * scale, 0.02 * scale, 0.045 * scale);
            return anchor + foot.Offset - rotation.Transform(anchor);
        }
    }

    private static double Ramp(double value, double start, double end)
    {
        var progress = Math.Clamp((value - start) / (end - start), 0, 1);
        return progress * progress * (3 - 2 * progress);
    }
}
