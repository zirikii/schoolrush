using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Regions of act1-fixtures.png, the parts of a building bigger or finer than one tile. tools/build_world_fixtures.py
/// draws the sheet and prints this table.
/// </summary>
public static class Act1Fixtures
{
    public static readonly Rectangle Shadow = new(0, 0, 64, 32);
    public static readonly Rectangle WallUpper = new(64, 0, 32, 32);
    public static readonly Rectangle WallLower = new(96, 0, 32, 32);
    public static readonly Rectangle CapWood = new(128, 0, 32, 32);
    public static readonly Rectangle CapShed = new(160, 0, 32, 32);
    public static readonly Rectangle CapHedge = new(192, 0, 32, 32);
    public static readonly Rectangle CapStone = new(224, 0, 32, 32);
    public static readonly Rectangle LeavesThick = new(256, 0, 32, 32);
    public static readonly Rectangle LeavesThin = new(288, 0, 32, 32);
    public static readonly Rectangle LeavesStray = new(320, 0, 32, 32);
    public static readonly Rectangle MirrorTop = new(352, 0, 32, 32);
    public static readonly Rectangle MirrorWall = new(384, 0, 32, 34);
    public static readonly Rectangle Clock = new(416, 0, 32, 32);
    public static readonly Rectangle Bunting = new(448, 0, 32, 22);
    public static readonly Rectangle GrassFringe = new(480, 0, 32, 8);
    public static readonly Rectangle Chalkboard = new(0, 40, 98, 44);
    public static readonly Rectangle DoubleDoor = new(100, 40, 76, 62);
    public static readonly Rectangle InsideExit = new(180, 40, 96, 32);
    public static readonly Rectangle StairsUp = new(280, 40, 64, 92);
    public static readonly Rectangle StairsDown = new(348, 40, 64, 64);

    /// <summary>
    /// The soft shadow where something meets the ground. It reaches a little past the base on every side, because a
    /// shadow the sprite covers grounds nothing. The ends keep their round shape however wide the base is.
    /// </summary>
    public static void DrawShadow(WorldBatch batch, ContentBank art, Rectangle dest, float strength = 1f)
    {
        const int end = 24;
        var cap = Math.Min(dest.Width / 2, dest.Height);
        var color = Color.White * strength;
        var surface = batch.Surface;
        batch.Surface = Surface.Underfoot;
        batch.Draw(art.Fixtures, new Rectangle(dest.X, dest.Y, cap, dest.Height), new Rectangle(Shadow.X, Shadow.Y, end, Shadow.Height), color);
        batch.Draw(art.Fixtures, new Rectangle(dest.X + cap, dest.Y, dest.Width - cap * 2, dest.Height), new Rectangle(Shadow.X + end, Shadow.Y, Shadow.Width - end * 2, Shadow.Height), color);
        batch.Draw(art.Fixtures, new Rectangle(dest.Right - cap, dest.Y, cap, dest.Height), new Rectangle(Shadow.Right - end, Shadow.Y, end, Shadow.Height), color);
        batch.Surface = surface;
    }

    /// <summary>The shadow under somebody's feet, for a cell from <see cref="WorldGeometry.ActorRect"/>.</summary>
    public static void DrawActorShadow(WorldBatch batch, ContentBank art, Rectangle cell) =>
        DrawShadow(batch, art, new Rectangle(cell.Center.X - 13, cell.Bottom - 8, 26, 11));
}
