namespace SchoolRush.Core;

/// <summary>
/// Pixel geometry of the 32px world render target: tile rects, 32x64 actor cells,
/// 8px-aligned prop footprints, foot-line y-sort keys, hit-testing, and camera math.
/// </summary>
public static class WorldGeometry
{
    public const int Tile = Constants.TileSize;
    public const int ActorWidth = Tile;
    public const int ActorHeight = Tile * 2;
    /// <summary>An actor's feet sit half a tile below its world point.</summary>
    public const float FootBelow = 0.5f;
    public const int FurnitureWidth = Tile;
    public const int FurnitureHeight = Tile * 3 / 2;
    public const int FurnitureLift = Tile / 2;
    public const int StandingBodyHeight = 54;
    public const int SeatedBodyHeight = 46;
    public const int SeatedBodyBottom = 14;
    public const int BodyWidth = 22;

    /// <summary>Half-width and depth of the foot box an actor collides with, in tiles.</summary>
    public const float FootHalfWidth = 0.28f;
    public const float FootDepth = 0.22f;

    public static UiRect TileRect(int worldX, int worldY) => new(worldX * Tile, worldY * Tile, Tile, Tile);

    public static UiRect FurnitureRect(int worldX, int worldY) =>
        new(worldX * Tile, worldY * Tile - FurnitureLift, FurnitureWidth, FurnitureHeight);

    public static float FootY(float worldY) => worldY + FootBelow;

    public static float WorldYForFoot(float footY) => footY - FootBelow;

    /// <summary>32x64 atlas cell with its bottom on the actor's foot line.</summary>
    public static UiRect ActorRect(float worldX, float worldY, int bob = 0)
    {
        var x = (int)MathF.Round(worldX * Tile) - ActorWidth / 2;
        var foot = (int)MathF.Round(FootY(worldY) * Tile);
        return new(x, foot - ActorHeight + bob, ActorWidth, ActorHeight);
    }

    public static UiRect ActorBodyRect(float worldX, float worldY, bool seated = false)
    {
        var cell = ActorRect(worldX, worldY);
        var x = cell.X + (ActorWidth - BodyWidth) / 2;
        return seated
            ? new(x, cell.Bottom - SeatedBodyHeight, BodyWidth, SeatedBodyHeight - SeatedBodyBottom)
            : new(x, cell.Bottom - StandingBodyHeight, BodyWidth, StandingBodyHeight);
    }

    public static SeatPlacement Seat(int deskWorldX, int deskWorldY, Direction facing)
    {
        float x = deskWorldX, y = deskWorldY;
        return facing switch
        {
            Direction.N => new SeatPlacement(facing, x + 0.5f, y + 31 / 32f, x + 0.5f, y + 0.5f, x + 0.5f, y + 1.32f),
            Direction.S => new SeatPlacement(facing, x + 0.5f, y + 13 / 32f, x + 0.5f, y + 1f, x + 0.5f, y - 0.3f),
            Direction.E => new SeatPlacement(facing, x + 0.3f, y + 30 / 32f, x + 0.62f, y + 1f, x - 0.32f, y + 0.9f),
            Direction.W => new SeatPlacement(facing, x + 0.7f, y + 30 / 32f, x + 0.38f, y + 1f, x + 1.32f, y + 0.9f),
            _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, null)
        };
    }

    public static SeatLayer[] SeatLayers(Direction facing) => facing switch
    {
        Direction.N => [SeatLayer.Desk, SeatLayer.Student, SeatLayer.Chair],
        Direction.S => [SeatLayer.Chair, SeatLayer.Student, SeatLayer.Desk],
        Direction.E => [SeatLayer.Chair, SeatLayer.Student, SeatLayer.Desk],
        Direction.W => [SeatLayer.Chair, SeatLayer.Student, SeatLayer.Desk],
        _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, null)
    };

    public static bool SeatDrawsChair(Direction facing) => facing is Direction.N or Direction.S;

    public static UiRect CellOnBase(float centerX, float baseY) =>
        new((int)MathF.Round(centerX * Tile) - FurnitureWidth / 2, (int)MathF.Round(baseY * Tile) - FurnitureHeight, FurnitureWidth, FurnitureHeight);

    /// <summary>Builds a footprint collider aligned to the 8px sub-grid inside a prop's tile span.</summary>
    public static WorldRect PropCollider(int tileX, int tileY, int tileW, int tileH, int insetX = 0, int insetTop = 8)
    {
        var wPx = Math.Max(8, tileW * Tile - insetX * 2);
        var hPx = Math.Max(8, tileH * Tile - insetTop);
        return new WorldRect(
            tileX + insetX / (float)Tile,
            tileY + insetTop / (float)Tile,
            wPx / (float)Tile,
            hPx / (float)Tile);
    }

    public static WorldRect FootBox(float worldX, float worldY)
    {
        var foot = FootY(worldY);
        return new WorldRect(worldX - FootHalfWidth, foot - FootDepth, FootHalfWidth * 2, FootDepth);
    }

    public static float FurnitureSortY(int worldY) => worldY + 1f;

    public static float PropSortY(int tileY, int tileH) => tileY + tileH;

    public static float ActorSortY(float worldY) => FootY(worldY);

    public static WorldViewport Viewport(UiRect view, int zoom)
    {
        var srcW = Math.Min(Constants.LogicalWidth, Math.Max(1, view.W / zoom));
        var srcH = Math.Min(Constants.LogicalHeight, Math.Max(1, view.H / zoom));
        var destW = srcW * zoom;
        var destH = srcH * zoom;
        var dest = new UiRect(view.X + (view.W - destW) / 2, view.Y + (view.H - destH) / 2, destW, destH);
        return new WorldViewport(dest, srcW, srcH, zoom);
    }

    public static (float X, float Y) ScreenToWorld(WorldViewport viewport, float camX, float camY, int sx, int sy)
    {
        var px = camX + (sx - viewport.Dest.X) / (float)viewport.Zoom;
        var py = camY + (sy - viewport.Dest.Y) / (float)viewport.Zoom;
        return (px / Tile, py / Tile);
    }

    public static (int X, int Y) WorldToScreen(WorldViewport viewport, float camX, float camY, float worldX, float worldY) =>
        PixelToScreen(viewport, camX, camY, worldX * Tile, worldY * Tile);

    public static (int X, int Y) PixelToScreen(WorldViewport viewport, float camX, float camY, float pixelX, float pixelY) =>
        (viewport.Dest.X + (int)MathF.Round((pixelX - camX) * viewport.Zoom),
         viewport.Dest.Y + (int)MathF.Round((pixelY - camY) * viewport.Zoom));

    public static bool ActorHit(float poseX, float poseY, bool seated, float worldX, float worldY)
    {
        var rect = ActorBodyRect(poseX, poseY, seated);
        var px = (int)MathF.Floor(worldX * Tile);
        var py = (int)MathF.Floor(worldY * Tile);
        return rect.Contains(px, py);
    }
}

public enum SeatLayer { Chair, Student, Desk }

public readonly record struct SeatPlacement(
    Direction Facing,
    float SeatX,
    float SeatBase,
    float DeskX,
    float DeskBase,
    float StandX,
    float StandFoot)
{
    public float ChairX => SeatX;
    public float ChairBase => SeatBase;
    public float SeatWorldY => WorldGeometry.WorldYForFoot(SeatBase);
    public float StandWorldY => WorldGeometry.WorldYForFoot(StandFoot);
}

public readonly record struct WorldRect(float X, float Y, float W, float H)
{
    public float Right => X + W;
    public float Bottom => Y + H;

    public bool Intersects(WorldRect other) =>
        X < other.Right && other.X < Right && Y < other.Bottom && other.Y < Bottom;

    public bool Contains(float x, float y) => x >= X && x < Right && y >= Y && y < Bottom;
}

public readonly record struct WorldViewport(UiRect Dest, int SrcW, int SrcH, int Zoom);
