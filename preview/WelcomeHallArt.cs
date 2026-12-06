using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Model3D DrawWelcomeHall()
    {
        var blocks = new Blocks();
        var roof = new Shapes();
        const double wall = OrderWelcomeHall.Wall;
        const double eaves = OrderWelcomeHall.Eaves;
        const double half = OrderWelcomeHall.Width / 2;
        var x = (double)OrderWelcomeHall.X;
        var ground = OrderWelcomeHall.Ground;
        var upper = OrderWelcomeHall.UpperFloor;
        var front = OrderWelcomeHall.Front;
        var back = OrderWelcomeHall.Back;
        var line = OrderWelcomeHall.Z + 2.45;
        var left = x - half;
        var right = x + half;
        var hall = new Model3DGroup();

        const string posts = "#71503D", planks = "#B48D64", baseStone = "#A4A39D";
        blocks.Box(left, ground - 0.16, back, half * 2, 0.18, front - back, baseStone);
        blocks.Box(left, ground, back, wall, eaves, front - back, planks);
        blocks.Box(left, ground, back, half * 2, eaves, wall, planks);
        blocks.Box(right - wall, ground, back, wall, eaves, line - 1.13 - back, planks);
        blocks.Box(right - wall, ground, line + 1.13, wall, eaves, front - line - 1.13, planks);
        blocks.Box(right - wall, upper - 0.19, line - 1.13, wall, ground + eaves - upper + 0.19, 2.26, planks);
        blocks.Box(left, upper - 0.19, back, half * 2, 0.19, front - back, posts);
        var halfDoor = OrderWelcomeHall.DoorWidth / 2;
        blocks.Box(left, ground, front - wall, half - halfDoor, eaves, wall, planks);
        blocks.Box(x + halfDoor, ground, front - wall, half - halfDoor, eaves, wall, planks);
        blocks.Box(x - halfDoor, ground, front - wall, halfDoor * 2, upper - ground, wall, planks);
        blocks.Box(x - halfDoor, upper + OrderWelcomeHall.DoorHeight, front - wall,
            halfDoor * 2, ground + eaves - upper - OrderWelcomeHall.DoorHeight, wall, posts);

        foreach (var corner in new[] { left, right - 0.24 })
        {
            blocks.Box(corner, ground + 0.08, front - 0.08, 0.24, eaves, 0.20, posts);
            blocks.Box(corner, ground + 0.08, back - 0.10, 0.24, eaves, 0.24, posts);
        }
        for (var board = 1; board < 15; board++)
        {
            var y = ground + board * 0.33;
            blocks.Box(left - 0.010, y, back + wall, 0.014, 0.039, front - back - wall, "#947055");
            blocks.Box(left + wall, y, front + 0.011, half - halfDoor - wall, 0.037, 0.014, "#977456");
            blocks.Box(x + halfDoor, y, front + 0.011, half - halfDoor - wall, 0.037, 0.014, "#977456");
        }

        const double curtain = 0.86;
        foreach (var side in new[] { -1, 1 })
        {
            var wx = x + side * 2.13 - curtain / 2;
            blocks.Box(wx - 0.095, upper + 0.53, front + 0.012, curtain + 0.19, 1.38, 0.046, posts);
            blocks.Box(wx, upper + 0.63, front + 0.058, curtain, 1.16, 0.037, "#719BAA");
            blocks.Box(wx + 0.40, upper + 0.62, front + 0.095, 0.069, 1.17, 0.026, "#DCCDB0");
            blocks.Box(wx - 0.003, upper + 1.11, front + 0.095, curtain, 0.069, 0.026, "#DCCDB0");
        }

        blocks.Box(x - 0.74, upper + 0.018, back + 0.44, 1.48, 0.016, front - back - 0.84, "#4B7395");
        for (var row = 0; row < 5; row++)
            blocks.Box(x - 0.57 + (row % 2) * 0.065, upper + 0.035, back + 0.73 + row * 1.40,
                1.10, 0.008, 0.21, "#B5C9CB");
        for (var bay = 0; bay < 3; bay++)
        {
            var at = back + 1.25 + bay * 2.05;
            blocks.Box(left + 0.48, upper + 0.027, at, 0.68, 0.48, 1.44, posts);
            blocks.Box(left + 0.48, upper + 0.483, at, 0.68, 0.105, 1.44, bay % 2 == 0 ? "#A95C50" : "#6C8293");
            blocks.Box(right - 1.42, upper + 0.04, at + 0.78, 0.92, 0.60, 0.51, "#9C704F");
            blocks.Box(right - 1.04, upper + 0.33, at + 1.29, 0.16, 0.07, 0.025, "#D3AD70");
        }

        var run = OrderWelcomeHall.StairRun / OrderWelcomeHall.Steps;
        var width = OrderWelcomeHall.StairHalfWidth * 2;
        for (var step = 0; step < OrderWelcomeHall.Steps; step++)
        {
            var at = front + OrderWelcomeHall.StairRun - (step + 1) * run;
            var top = OrderWelcomeHall.StepTop(step);
            blocks.Box(x - width / 2, top - 0.24, at, width, 0.24, run + 0.012, step % 3 == 0 ? "#A78262" : "#BE956E");
            foreach (var side in new[] { -1, 1 })
            {
                var edge = x + side * OrderWelcomeHall.StairHalfWidth - 0.05;
                if (step % 2 == 0)
                    blocks.Box(edge, top, at + 0.14, 0.10, 0.83, 0.10, posts);
                var a = new Point3D(edge, top + 0.74, at + run);
                var b = new Point3D(edge, top + 0.74 + OrderWelcomeHall.UpperRise / OrderWelcomeHall.Steps, at);
                roof.Quad(a, b, b + new Vector3D(0.10, 0, 0), a + new Vector3D(0.10, 0, 0), "#927053");
                roof.Quad(b, a, a - new Vector3D(0, 0.10, 0), b - new Vector3D(0, 0.10, 0), posts);
            }
        }

        roof.Roof(left - 0.34, right + 0.34, back - 0.32, front + 0.30, ground + eaves, ground + eaves + 1.63,
            "#685C6B", "#7E6E77", "#A88264");
        hall.Children.Add(blocks.Build());
        hall.Children.Add(roof.Build());
        hall.Children.Add(TownServiceSign("WELCOME TO LOSTSHARD", x, front + 0.092,
            ground + eaves - 0.34 - GroundAt(x, front + 0.092)));
        hall.Children.Add(TownServiceSign("MAP ROOM  |  M", right + 0.021, line,
            ground + 1.60 - GroundAt(right, line), 90));
        hall.Children.Add(TownServiceSign("ORDER  |  PUBLIC BEDS", x, back + 0.30,
            upper + 1.34 - GroundAt(x, back)));
        hall.Freeze();
        return hall;
    }
}
