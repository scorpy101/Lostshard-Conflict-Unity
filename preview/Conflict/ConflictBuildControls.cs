using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private sealed partial class ConflictWalk
    {
        private static readonly string plotRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "LostshardConflict", "homesteads-v1");
        private static readonly ConflictPiece[] availablePieces = Enum.GetValues<ConflictPiece>();
        private readonly ModelVisual3D plotVisual = new();
        private readonly ModelVisual3D permitBorder = new();
        private readonly ModelVisual3D buildTarget = new();
        private ConflictPlot plot = null!;
        private ConflictCell? markedBuildCell;
        private Point buildClickOrigin;
        private ConflictPiece buildPiece;
        private int buildLevel, buildTurn;
        private bool buildMode, dragged, plotReadFailed;

        private bool AtHomestead => world.Homestead.Distance(x, z) <= 10.8;

        private void OpenPlot()
        {
            plotReadFailed = false;
            try
            {
                plot = new ConflictPlot(world, capturing ? null : plotRoot);
            }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                plotReadFailed = true;
                plot = new ConflictPlot(world, null);
                notice = "This homestead save could not be read.";
            }
            ResetBuildMode();
            RefreshPlot();
        }

        private void RefreshPlot() => plotVisual.Content = ConflictPlotArt.Draw(plot);

        private void ResetBuildMode()
        {
            buildMode = false;
            buildLevel = 0;
            buildTurn = 0;
            permitBorder.Content = null;
            buildTarget.Content = null;
            markedBuildCell = null;
        }

        private void BuildKey(Key key)
        {
            if (key == Key.B)
            {
                if (buildMode)
                {
                    ResetBuildMode();
                    notice = "Left build mode. Your pieces are saved.";
                }
                else if (AtHomestead)
                {
                    if (plotReadFailed)
                    {
                        notice = "Building is locked because this homestead save could not be read.";
                        return;
                    }
                    buildMode = true;
                    permitBorder.Content = ConflictPlotArt.Mark(plot.Center(default),
                        (ConflictPlot.Radius + 0.5) * ConflictPlot.Unit, "#C5AD78");
                    notice = "Click to place · Right-click remove · Z/X piece · PgUp/PgDn level · R rotate";
                }
                else
                    notice = "Follow the road to Open Homestead to build.";
                return;
            }
            if (!buildMode)
                return;
            switch (key)
            {
                case Key.Z:
                    buildPiece = availablePieces[((int)buildPiece + availablePieces.Length - 1) % availablePieces.Length];
                    break;
                case Key.X:
                    buildPiece = availablePieces[((int)buildPiece + 1) % availablePieces.Length];
                    break;
                case Key.PageUp:
                    buildLevel = Math.Min(ConflictPlot.Levels - 1, buildLevel + 1);
                    break;
                case Key.PageDown:
                    buildLevel = Math.Max(0, buildLevel - 1);
                    break;
                case Key.R:
                    buildTurn = (buildTurn + 1) % 4;
                    break;
            }
        }

        private double PlotFloor(double x, double z, double maximumStep) =>
            plot.Floor(x, world.WalkSurface(x, z), z, maximumStep);

        private ConflictCell? PickPlotCell(Point point)
        {
            if (surface.ActualWidth <= 0 || surface.ActualHeight <= 0)
                return null;
            var ray = camera.LookDirection;
            ray.Normalize();
            var right = Vector3D.CrossProduct(ray, camera.UpDirection);
            right.Normalize();
            var up = Vector3D.CrossProduct(right, ray);
            var halfWidth = Math.Tan(camera.FieldOfView * Math.PI / 360);
            ray += right * ((2 * point.X / surface.ActualWidth - 1) * halfWidth);
            ray += up * ((surface.ActualHeight - 2 * point.Y) / surface.ActualWidth * halfWidth);
            if (ray.Y >= -0.001)
                return null;
            var level = world.HomesteadFloor + buildLevel * ConflictPlot.Unit;
            var distance = (level - camera.Position.Y) / ray.Y;
            if (distance < 0 || distance > 35)
                return null;
            var hit = camera.Position + ray * distance;
            var cell = plot.CellAt(hit) with { Y = buildLevel };
            return ConflictPlot.Contains(cell) ? cell : null;
        }

        private void ShowBuildTarget()
        {
            if (!buildMode)
                return;
            if (!AtHomestead)
            {
                ResetBuildMode();
                return;
            }
            var next = PickPlotCell(Mouse.GetPosition(surface));
            if (next == markedBuildCell)
                return;
            markedBuildCell = next;
            buildTarget.Content = next is { } cell
                ? ConflictPlotArt.Mark(plot.Center(cell), 0.57, plot.Occupied(cell) ? "#E2A173" : "#B0D59D")
                : null;
        }

        private void EditPlot(Point cursor, bool remove)
        {
            if (!AtHomestead || PickPlotCell(cursor) is not { } cell)
                return;
            if (!remove && expeditionPack.BuildMaterials <= 0)
            {
                notice = "No building pieces. Buy a builder's bundle in Order with V.";
                return;
            }
            var feet = plot.CellAt(new Point3D(x, world.WalkSurface(x, z) + 0.06, z));
            if (!remove && cell.X == feet.X && cell.Z == feet.Z && cell.Y <= feet.Y + 1)
            {
                notice = "Step away from that square first.";
                return;
            }
            try
            {
                ConflictPlacement? removed = remove
                    ? plot.Pieces.Where(piece => piece.Cell == cell).Select(piece => (ConflictPlacement?)piece).FirstOrDefault()
                    : null;
                var changed = remove ? plot.TryRemove(cell) : plot.TryPlace(new ConflictPlacement(cell, buildPiece, buildTurn));
                if (!changed)
                {
                    notice = remove ? "Remove any piece resting above it first." : "Choose an empty square with a foundation.";
                    return;
                }
                var nextMaterials = expeditionPack.BuildMaterials + (remove ? 1 : -1);
                if (!SaveExpedition(expeditionPack with { BuildMaterials = nextMaterials }))
                {
                    if (remove && removed is { } oldPiece)
                        plot.TryPlace(oldPiece);
                    else if (!remove)
                        plot.TryRemove(cell);
                    RefreshPlot();
                    notice = "The piece change was rolled back because your supply save failed.";
                    return;
                }
                RefreshPlot();
                markedBuildCell = null;
                ShowBuildTarget();
                notice = remove ? "Piece removed and returned to your pack." : $"Piece placed · {expeditionPack.BuildMaterials} left.";
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                notice = "Could not write the homestead save.";
            }
        }

        private void CaptureHomestead(string directory)
        {
            ChangeSeed(settings.Seeds[0]);
            var temp = Path.Combine(Path.GetTempPath(), "ConflictPlot-" + Guid.NewGuid().ToString("N"));
            try
            {
                plot = new ConflictPlot(world, temp);
                Place(0, 0, -1, ConflictPiece.Arch);
                Place(-1, 0, -1, ConflictPiece.Stone);
                Place(1, 0, -1, ConflictPiece.Stone);
                Place(-1, 1, -1, ConflictPiece.Window);
                Place(1, 1, -1, ConflictPiece.Window);
                for (var row = 0; row <= 2; row++)
                for (var side = -1; side <= 1; side += 2)
                {
                    Place(side, 0, row, ConflictPiece.Stone);
                    Place(side, 1, row, ConflictPiece.Timber, 1);
                    Place(side, 2, row, ConflictPiece.Roof, side < 0 ? 0 : 2);
                }
                for (var row = 0; row <= 2; row++)
                    Place(0, 2, row, ConflictPiece.Ridge);
                for (var u = -1; u <= 1; u++)
                {
                    Place(u, 0, 3, ConflictPiece.Stone);
                    Place(u, 1, 3, ConflictPiece.Timber);
                    Place(u, 2, 3, ConflictPiece.Roof);
                }
                Place(-2, 0, -1, ConflictPiece.Lamp);
                Place(2, 0, -1, ConflictPiece.Lamp);
                if (plot.TryRemove(new ConflictCell(-1, 0, 0)) ||
                    plot.TryPlace(new ConflictPlacement(new ConflictCell(3, 4, -3), ConflictPiece.Roof, 0)))
                    throw new InvalidOperationException("The homestead accepted a missing foundation.");

                var count = plot.Pieces.Count();
                plot = new ConflictPlot(world, temp);
                var entry = plot.Center(new ConflictCell(0, 0, -1));
                var wall = plot.Center(new ConflictCell(-1, 0, 0));
                if (count != plot.Pieces.Count() || plot.Obstructs(entry.X, entry.Y + 0.05, entry.Z) ||
                    !plot.Obstructs(wall.X, wall.Y + 0.05, wall.Z))
                    throw new InvalidOperationException("The saved layout, arch clearance, or wall collision did not survive reload.");
                RefreshPlot();
                var site = world.Homestead;
                Shot(directory, "built-homestead", site.X - 3.7, site.Z - 6.8, site.X, site.Z);
                BuildKey(Key.B);
                var editCell = new ConflictCell(-2, 0, -2);
                var screen = ProjectPlotPoint(plot.Center(editCell) + new Vector3D(0, 0.01, 0));
                buildPiece = ConflictPiece.Lamp;
                if (!SaveExpedition(expeditionPack with { BuildMaterials = Math.Max(1, expeditionPack.BuildMaterials) }))
                    throw new InvalidOperationException("Could not prepare a building supply for the placement check.");
                if (!buildMode || PickPlotCell(screen) != editCell)
                    throw new InvalidOperationException("The homestead cursor missed the projected grid square.");
                EditPlot(screen, remove: false);
                if (!plot.Occupied(editCell))
                    throw new InvalidOperationException("The click could not place a piece.");
                EditPlot(screen, remove: true);
                if (plot.Occupied(editCell))
                    throw new InvalidOperationException("The second click could not remove the piece.");
            }
            finally
            {
                var save = Path.Combine(temp, world.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".json");
                if (File.Exists(save))
                    File.Delete(save);
                if (Directory.Exists(temp))
                    Directory.Delete(temp);
            }

            void Place(int x, int level, int z, ConflictPiece piece, int turn = 0)
            {
                if (!plot.TryPlace(new ConflictPlacement(new ConflictCell(x, level, z), piece, turn)))
                    throw new InvalidOperationException("A supported test build piece could not be placed.");
            }
        }

        private Point ProjectPlotPoint(Point3D worldPoint)
        {
            var forward = camera.LookDirection;
            forward.Normalize();
            var right = Vector3D.CrossProduct(forward, camera.UpDirection);
            right.Normalize();
            var up = Vector3D.CrossProduct(right, forward);
            var offset = worldPoint - camera.Position;
            var size = surface.ActualWidth * 0.5 /
                (Math.Tan(camera.FieldOfView * Math.PI / 360) * Vector3D.DotProduct(forward, offset));
            return new Point(surface.ActualWidth * 0.5 + size * Vector3D.DotProduct(offset, right),
                surface.ActualHeight * 0.5 - size * Vector3D.DotProduct(offset, up));
        }
    }
}
