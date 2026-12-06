using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Model3DGroup Briarback(bool windup)
    {
        var shapes = new Shapes();
        var hide = windup ? "#CC8050" : "#927685";
        var mane = windup ? "#F1B266" : "#74767A";
        shapes.Form(0, 0.38, -0.18, 0.62, 0.86, 0.89, hide, 9);
        shapes.Form(0, 0.48, 0.49, 0.54, 0.78, 0.61, mane, 9);
        shapes.Form(0, 0.50, 0.93, 0.42, 0.44, 0.33, "#998088", 8);
        shapes.Form(0, 0.53, -0.85, 0.131, 0.41, 0.20, hide, 5);
        foreach (var side in new[] { -1, 1 })
        {
            shapes.Form(side * 0.38, 0, 0.44, 0.17, 0.65, 0.20, "#514B55", 6);
            shapes.Form(side * 0.39, 0, -0.51, 0.18, 0.71, 0.21, "#514B55", 6);
            shapes.Form(side * 0.40, 0.97, 0.43, 0.19, 0.39, 0.15, "#75616B", 5);
            shapes.Form(side * 0.32, 0.94, 0.89, 0.10, 0.095, 0.070, windup ? "#FCEBA7" : "#E7CC7B", 6);
            shapes.Form(side * 0.34, 0.53, 1.05, 0.085, 0.34, 0.103, "#FFF0CF", 6);
        }
        for (var spine = 0; spine < 4; spine++)
            shapes.Form(0, 0.98, -0.55 + spine * 0.30, 0.15, 0.36, 0.16, mane, 5);
        var creature = new Model3DGroup
        {
            Children = { shapes.Build() },
            Transform = new ScaleTransform3D(0.74, 0.76, 0.74)
        };
        creature.Freeze();
        return creature;
    }

    private static Model3DGroup FireboltModel()
    {
        var shapes = new Shapes();
        shapes.Form(0, -0.17, 0, 0.29, 0.35, 0.27, "#E16B38", 7);
        shapes.Form(0, -0.14, 0.05, 0.20, 0.28, 0.29, "#FFCA65", 7);
        return shapes.Build();
    }

    private static Model3DGroup CacheModel()
    {
        var shapes = new Shapes();
        shapes.Form(0, 0.04, 0, 0.29, 0.33, 0.32, "#8D603F", 8);
        shapes.Form(0, 0.34, 0, 0.16, 0.13, 0.16, "#EBC274", 7);
        return shapes.Build();
    }

    private static Model3DGroup LootSatchelModel()
    {
        var shapes = new Shapes();
        shapes.Form(0, 0.045, 0, 0.34, 0.42, 0.27, "#705148", 7);
        shapes.Form(0, 0.28, 0.05, 0.31, 0.19, 0.23, "#947458", 7);
        shapes.Form(0, 0.24, 0.26, 0.069, 0.13, 0.022, "#D6AA6B", 6);
        return shapes.Build();
    }

    private static Model3DGroup SwordModel(bool wooden = false)
    {
        var hilt = new Blocks();
        hilt.Box(-0.044, -0.29, -0.042, 0.088, 0.26, 0.084, "#594743");
        for (var wrap = 0; wrap < 5; wrap++)
            hilt.Box(-0.049, -0.254 + wrap * 0.044, -0.046, 0.098, 0.015, 0.092, "#967055");
        hilt.Box(-0.057, -0.32, -0.05, 0.114, 0.067, 0.10, "#A98653");
        hilt.Box(-0.158, -0.055, -0.055, 0.316, 0.067, 0.11, "#BB9560");
        hilt.Box(-0.180, -0.031, -0.047, 0.048, 0.048, 0.094, "#D5AA6A");
        hilt.Box(0.132, -0.031, -0.047, 0.048, 0.048, 0.094, "#D5AA6A");

        var blade = new Shapes();
        Point3D[] shoulder = [new(-0.093, 0.011, 0), new(0, 0.011, -0.035),
            new(0.093, 0.011, 0), new(0, 0.011, 0.035)];
        Point3D[] taper = [new(-0.059, 0.69, 0), new(0, 0.73, -0.025),
            new(0.059, 0.69, 0), new(0, 0.73, 0.025)];
        var tip = new Point3D(0, 0.88, 0);
        var steel = wooden ? new[] { "#A77956", "#D7B284", "#BA8F6A", "#946948" }
            : new[] { "#B5C8CD", "#E3EDEC", "#C3D5D6", "#8EA8B2" };
        for (var i = 0; i < steel.Length; i++)
        {
            var next = (i + 1) % steel.Length;
            blade.Triangle(shoulder[i], taper[i], shoulder[next], steel[i]);
            blade.Triangle(shoulder[next], taper[i], taper[next], steel[i]);
            blade.Triangle(taper[i], tip, taper[next], steel[i]);
        }

        var model = new Model3DGroup { Children = { hilt.Build(), blade.Build() } };
        model.Freeze();
        return model;
    }
}
