using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class PresenceRoster
{
    private static readonly string[] Compass = ["north", "northeast", "east", "southeast", "south", "southwest", "west", "northwest"];

    private string Track(Fighter tracker, string search, long now)
    {
        var creatures = search.Length == 0 || search.Equals("creatures", StringComparison.OrdinalIgnoreCase);
        var skill = construction.ReadTradeSkills(tracker.PublicId).Survivalism;
        if (creatures ? !SkillTiers.CanTrackCreatures(skill) : !SkillTiers.CanTrackPlayers(skill))
            return creatures ? "Track creatures unlocks at Survivalism level 50." : "Track players unlocks at Survivalism level 100.";
        if (tracker.Stamina < 12)
            return "Tracking needs 12 stamina.";
        if (now < tracker.NextTrack)
            return "Wait a moment before tracking again.";
        tracker.Stamina -= 12;
        tracker.NextTrack = now + 3500;

        var origin = Position(tracker.Pose);
        if (creatures)
        {
            var nearest = wildlife.Where(creature => creature.Health > 0 && creature.Mode != CreatureMode.Hidden &&
                    NearTracks(origin, creature.Location))
                .OrderBy(creature => Vector3.DistanceSquared(origin, creature.Location)).FirstOrDefault();
            return nearest is null ? "No fresh creature tracks nearby." : Trail(HuntRules.Name(nearest.Kind), nearest.Location);
        }

        var anyone = search.Equals("players", StringComparison.OrdinalIgnoreCase);
        var person = players.Values.Where(other => other != tracker && !other.Creative && other.Health > 0 &&
                (anyone || other.Alias.Equals(search, StringComparison.OrdinalIgnoreCase)) &&
                NearTracks(origin, Position(other.Pose)))
            .OrderBy(other => Vector3.DistanceSquared(origin, Position(other.Pose))).FirstOrDefault();
        if (person is null)
            return "No fresh player tracks nearby.";
        var quarry = construction.ReadTradeSkills(person.PublicId).Survivalism;
        if (!RollPerk(SkillTiers.TrackChance(quarry)))
            return "The trail has gone cold.";
        if (RollPerk(SkillTiers.TrackNoticeChance(quarry)))
            person.SkillReply = "You notice signs that someone is following your tracks.";
        return Trail(person.Alias.Length > 0 ? person.Alias : "Adventurer", Position(person.Pose));

        string Trail(string name, Vector3 target)
        {
            var dx = target.X - origin.X;
            var dz = target.Z - origin.Z;
            var horizontal = MathF.Sqrt(dx * dx + dz * dz);
            if (horizontal < 4)
                return $"{name} tracks are very close.";
            var heading = (int)MathF.Round(MathF.Atan2(dx, -dz) * 4 / MathF.PI);
            var distance = MathF.Round(horizontal / 5) * 5;
            return $"{name} tracks lead {Compass[(heading + 8) % 8]}, about {distance:0} units away.";
        }

        static bool NearTracks(Vector3 from, Vector3 to) =>
            MathF.Abs(from.Y - to.Y) < 6 && Vector3.DistanceSquared(from, to) <= 62 * 62;
    }
}
