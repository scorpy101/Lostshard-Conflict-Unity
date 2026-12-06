using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Model3D FieldhenModel()
    {
        var shapes = new Shapes();
        shapes.Form(0, 0.10, -0.03, 0.214, 0.39, 0.27, "#BD835A", 8);
        shapes.Form(0, 0.34, 0.17, 0.127, 0.26, 0.14, "#E8B47D", 7);
        shapes.Form(0, 0.405, 0.29, 0.069, 0.075, 0.10, "#EAB447", 5);
        shapes.Form(0, 0.538, 0.189, 0.079, 0.104, 0.050, "#963D4C", 5);
        shapes.Form(0, 0.34, -0.227, 0.17, 0.221, 0.17, "#74505A", 6);
        foreach (var side in new[] { -1, 1 })
        {
            shapes.Form(side * 0.144, 0.165, -0.04, 0.09, 0.225, 0.187, "#996247", 7);
            shapes.Form(side * 0.074, 0, 0.055, 0.034, 0.16, 0.045, "#9B684B", 5);
            shapes.Form(side * 0.092, 0.469, 0.25, 0.029, 0.035, 0.026, "#31252D", 5);
        }
        return shapes.Build();
    }

    private static Model3D CragwolfModel(bool windup)
    {
        var shapes = new Shapes();
        var coat = windup ? "#A47962" : "#737787";
        shapes.Form(0, 0.27, -0.10, 0.30, 0.54, 0.56, coat, 8);
        shapes.Form(0, 0.37, 0.31, 0.27, 0.56, 0.34, "#56606C", 7);
        shapes.Form(0, 0.50, 0.58, 0.191, 0.34, 0.23, coat, 7);
        shapes.Form(0, 0.54, 0.78, 0.126, 0.18, 0.19, "#4A4956", 6);
        shapes.Form(0, 0.39, -0.63, 0.105, 0.31, 0.28, "#535868", 5);
        foreach (var side in new[] { -1, 1 })
        {
            shapes.Form(side * 0.155, 0, -0.41, 0.085, 0.41, 0.115, "#515666", 6);
            shapes.Form(side * 0.17, 0, 0.28, 0.078, 0.43, 0.117, "#565B68", 6);
            shapes.Form(side * 0.132, 0.73, 0.52, 0.082, 0.23, 0.12, "#5E576C", 4);
            shapes.Form(side * 0.077, 0.663, 0.744, 0.040, 0.048, 0.036,
                windup ? "#F6AC63" : "#D5A95F", 5);
        }
        return shapes.Build();
    }
}
