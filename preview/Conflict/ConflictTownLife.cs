using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private sealed class ConflictTownLife
    {
        private sealed record Resident(string Name, string Line, bool Guard, double Lane, double Phase,
            CharacterRig Rig, ModelVisual3D Visual, AxisAngleRotation3D Turn, TranslateTransform3D Location);

        private readonly ConflictWorld world;
        private readonly Resident[] people;
        internal ModelVisual3D Visual { get; } = new();

        internal ConflictTownLife(ConflictWorld world)
        {
            this.world = world;
            people =
            [
                Spawn("Mira", "The lamp post farther up the road marks Open Homestead.", false, -2.85, 0.2, AdventurerSpecies.Ragdoll),
                Spawn("Tess", "The old ruin lies beyond the houses. Look for moss over the main arch.", false, 2.85, 2.3, AdventurerSpecies.Ghost),
                Spawn("Orin", "The mill wheel tells you which way the creek runs. Take the bridge to reach the village.", false, 3.4, 4.1, AdventurerSpecies.Lizard),
                Spawn("Order guard", "Accept a hunt contract here, then follow the road past the village to Wayside Ruin.", true, -3.38, 0, AdventurerSpecies.Lizard),
                Spawn("Order guard", "Bring the Cragwolf bounty back to Order. You can spend it on an iron sword or take another contract.", true, 3.38, 0.8, AdventurerSpecies.FlameSkull)
            ];
            foreach (var traveler in people)
                Visual.Children.Add(traveler.Visual);
        }

        internal void Tick(double time, double cameraX, double cameraZ)
        {
            foreach (var person in people)
            {
                var movement = person.Guard ? 0 : time * 0.20 + person.Phase;
                var route = person.Guard ? world.Sites[0].Z + 2.22 :
                    world.Sites[1].Z + Math.Sin(movement) * 4.5 + (person.Phase - 2.2) * 2.5;
                var x = world.Road(route) + person.Lane;
                var visible = Math.Abs(x - cameraX) < 42 && Math.Abs(route - cameraZ) < 42;
                var desired = visible ? person.Rig.Model : null;
                if (!ReferenceEquals(person.Visual.Content, desired))
                    person.Visual.Content = desired;
                if (!visible)
                    continue;
                person.Location.OffsetX = x;
                person.Location.OffsetZ = route;
                person.Location.OffsetY = world.WalkSurface(x, route);
                person.Turn.Angle = person.Guard ? Math.Sin(time * 0.54 + person.Phase) * 22 :
                    Math.Atan2(world.Road(route + 1) - world.Road(route - 1), 2) * 180 / Math.PI +
                    (Math.Cos(movement) < 0 ? 180 : 0);
                person.Rig.Pose(time + person.Phase, person.Guard ? 0 : 0.45, false, time * 3);
            }
        }

        internal (string Name, string Line)? Nearby(double x, double z)
        {
            foreach (var person in people)
            {
                var dx = person.Location.OffsetX - x;
                var dz = person.Location.OffsetZ - z;
                if (person.Visual.Content is not null && dx * dx + dz * dz < 8.6)
                    return (person.Name, person.Line);
            }
            return null;
        }

        private static Resident Spawn(string name, string line, bool guard, double lane, double phase, AdventurerSpecies species)
        {
            var rig = Character(species, guard ? TownRole.Guard : TownRole.Adventurer, detail: 13,
                animate: !guard, vividEffects: !guard, distantMesh: true);
            var turn = new AxisAngleRotation3D(new Vector3D(0, 1, 0), 0);
            var location = new TranslateTransform3D();
            var transform = new Transform3DGroup { Children = { new RotateTransform3D(turn), location } };
            return new Resident(name, line, guard, lane, phase, rig, new ModelVisual3D { Transform = transform }, turn, location);
        }
    }
}
