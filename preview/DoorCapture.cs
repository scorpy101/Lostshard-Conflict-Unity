using Lostshard.Protocol;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private Cell captureFloor;
    private Cell captureDoor;

    private void CaptureDoorFrame(int frame)
    {
        if (frame < 8)
        {
            View(frame * 0.125);
            return;
        }
        switch (frame)
        {
            case 8:
                networked = true;
                StartPlay(interactive: false);
                EnterNetwork(ReadFromCapture(BuildAction.Read, default));
                GatherCaptureTimber();
                starterGuideEnabled = false;
                for (var batch = 0; batch < 3; batch++)
                {
                    QueueCombat(CombatIntent.CraftTimberBlocks);
                    ExchangeCaptureAction(CombatNotice.Crafted);
                }
                ToggleInventory();
                captureServer = true;
                break;
            case 15:
                CaptureCraft("3 wooden doors");
                if (survivalStatus.Doors != 3 || survivalStatus.TimberBlocks != 6)
                    throw new InvalidOperationException("Crafting did not exchange six planks for three doors.");
                AssignSlot(0, Item.TimberBlock);
                AssignSlot(1, Item.Door);
                break;
            case 23:
                HandleEscape();
                Thread.Sleep(1100);
                position = new Point3D(-11.2, GroundAt(-11.2, 5.4), 5.4);
                yaw = Math.PI;
                pitch = -0.59;
                ExchangeCaptureAction();
                SetHotbarSlot(0);
                break;
            case 30:
                if (FindBuildTarget() is not { } target || !EditBlock(place: true))
                    throw new InvalidOperationException("Could not place the first floor block.");
                captureFloor = target.Placement;
                break;
            case 35:
                SetHotbarSlot(1);
                captureDoor = captureFloor with { Y = captureFloor.Y + 1 };
                AimForDoorCapture(captureFloor.Corner + new Vector3D(BlockSize * 0.5, BlockSize - 0.05, BlockSize * 0.37));
                break;
            case 43:
                if (FindBuildTarget() is not { } doorway || doorway.Placement != captureDoor || !EditBlock(place: true))
                    throw new InvalidOperationException("Could not place the door on the plank floor.");
                ExchangeCaptureAction();
                if (survivalStatus.Doors != 2)
                    throw new InvalidOperationException("Door placement did not spend one door.");
                AimForDoorCapture(captureDoor.Corner + new Vector3D(BlockSize * 0.5, BlockSize, BlockSize * 0.5));
                AssertDoorCollision(blocked: true);
                break;
            case 55:
                if (!UseAimedDoor())
                    throw new InvalidOperationException("Could not open the door using its interaction.");
                AssertDoorCollision(blocked: false);
                break;
            case 65:
                if (!UseAimedDoor())
                    throw new InvalidOperationException("Could not close the door using its interaction.");
                AssertDoorCollision(blocked: true);
                break;
            case 73:
                if (!EditBlock(place: false))
                    throw new InvalidOperationException("Could not remove the door.");
                ExchangeCaptureAction();
                if (survivalStatus.Doors != 3 || placed.ContainsKey(captureDoor) ||
                    placed.ContainsKey(captureDoor with { Y = captureDoor.Y + 1 }))
                    throw new InvalidOperationException("Breaking the door did not return exactly one item.");
                break;
        }
        DrawSparring(0.125);
        ViewPlayer();
    }

    private void AimForDoorCapture(Point3D point)
    {
        var look = point - CombatEye();
        yaw = Math.Atan2(look.X, look.Z);
        pitch = Math.Atan2(look.Y, Math.Sqrt(look.X * look.X + look.Z * look.Z));
    }

    private void AssertDoorCollision(bool blocked)
    {
        var center = captureDoor.Corner + new Vector3D(BlockSize * 0.5, 0.02, BlockSize * 0.5);
        if (BlockIntersectsPlayer(center.X, center.Y, center.Z) != blocked)
            throw new InvalidOperationException("Door collision did not match its open or closed state.");
    }
}
