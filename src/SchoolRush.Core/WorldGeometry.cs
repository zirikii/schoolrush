namespace SchoolRush.Core;

/// <summary>
/// Pixel geometry of the world render target: where tiles, furniture, chairs,
/// and actors land, their footprint colliders, how the camera maps screen
/// pixels to tiles, and the base-line y-sort keys.
/// </summary>
public static class WorldGeometry
{
    public const int Tile = Constants.TileSize;
    public const int ActorWidth = Tile;
    public const int ActorHeight = Tile * 2;
    /// <summary>An actor's feet (or a seated actor's chair legs) sit half a tile below its world point.</summary>
    public const float FootBelow = 0.5f;
    public const int FurnitureWidth = Tile;
    public const int FurnitureHeight = Tile * 3 / 2;
    /// <summary>Furniture art rises half a tile above its footprint so tall pieces read in 3/4 view.</summary>
    public const int FurnitureLift = Tile / 2;
    /// <summary>Visible body of a standing student, measured up from the feet.</summary>
    public const int StandingBodyHeight = 54;
    /// <summary>Visible head and torso of a seated student, measured up from the chair legs.</summary>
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

    /// <summary>
    /// The 32x64 atlas cell for an actor. Every frame, standing or seated,
    /// is drawn with the cell bottom on the actor's foot line.
    /// </summary>
    public static UiRect ActorRect(float worldX, float worldY, int bob = 0)
    {
        var x = (int)MathF.Round(worldX * Tile) - ActorWidth / 2;
        var foot = (int)MathF.Round(FootY(worldY) * Tile);
        return new(x, foot - ActorHeight + bob, ActorWidth, ActorHeight);
    }

    /// <summary>The part of the actor's cell that shows the body: head to feet, or head to seat.</summary>
    public static UiRect ActorBodyRect(float worldX, float worldY, bool seated)
    {
        var cell = ActorRect(worldX, worldY);
        var x = cell.X + (ActorWidth - BodyWidth) / 2;
        return seated
            ? new(x, cell.Bottom - SeatedBodyHeight, BodyWidth, SeatedBodyHeight - SeatedBodyBottom)
            : new(x, cell.Bottom - StandingBodyHeight, BodyWidth, StandingBodyHeight);
    }

    /// <summary>
    /// Where the chair, desk, and seated student of one desk tile go. The
    /// desk's facing is the direction its student looks.
    /// </summary>
    public static SeatPlacement Seat(int deskWorldX, int deskWorldY, Direction facing)
    {
        float x = deskWorldX, y = deskWorldY;
        return facing switch
        {
            // Facing the board: desk on the far half of the tile, chair back toward the camera.
            Direction.N => new SeatPlacement(facing, x + 0.5f, y + 31 / 32f, x + 0.5f, y + 0.5f, x + 0.5f, y + 1.32f),
            Direction.S => new SeatPlacement(facing, x + 0.5f, y + 13 / 32f, x + 0.5f, y + 1f, x + 0.5f, y - 0.3f),
            Direction.E => new SeatPlacement(facing, x + 0.3f, y + 30 / 32f, x + 0.62f, y + 1f, x - 0.32f, y + 0.9f),
            Direction.W => new SeatPlacement(facing, x + 0.7f, y + 30 / 32f, x + 0.38f, y + 1f, x + 1.32f, y + 0.9f),
            _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, null)
        };
    }

    /// <summary>
    /// Back-to-front draw order inside one desk tile. A student facing the
    /// camera sits in front of the chair back with the desk hiding the lap;
    /// a student facing the board sits between the desk beyond and the chair
    /// back nearest the camera.
    /// </summary>
    public static SeatLayer[] SeatLayers(Direction facing) => facing switch
    {
        Direction.N => [SeatLayer.Desk, SeatLayer.Student, SeatLayer.Chair],
        Direction.S => [SeatLayer.Chair, SeatLayer.Student, SeatLayer.Desk],
        Direction.E => [SeatLayer.Chair, SeatLayer.Student, SeatLayer.Desk],
        Direction.W => [SeatLayer.Chair, SeatLayer.Student, SeatLayer.Desk],
        _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, null)
    };

    /// <summary>Side-view seated frames carry their own chair, so only N and S seats draw the chair sprite.</summary>
    public static bool SeatDrawsChair(Direction facing) => facing is Direction.N or Direction.S;

    /// <summary>A 32x48 furniture cell whose bottom sits on the given base line.</summary>
    public static UiRect CellOnBase(float centerX, float baseY) =>
        new((int)MathF.Round(centerX * Tile) - FurnitureWidth / 2, (int)MathF.Round(baseY * Tile) - FurnitureHeight, FurnitureWidth, FurnitureHeight);

    public static UiRect DeskRect(SeatPlacement seat) => CellOnBase(seat.DeskX, seat.DeskBase);

    public static UiRect ChairRect(SeatPlacement seat) => CellOnBase(seat.ChairX, seat.ChairBase);

    /// <summary>
    /// Footprint of a furniture piece in pixels relative to its tile, on the
    /// 8 px sub-grid. The bottom edge is the art's base line.
    /// </summary>
    public static UiRect FurnitureFootprint(FurnitureType type, Direction facing)
    {
        var sideways = facing is Direction.E or Direction.W;
        return type switch
        {
            FurnitureType.Desk => new(0, 0, Tile, Tile),
            FurnitureType.Whiteboard => new(0, 16, Tile, 16),
            FurnitureType.Bookshelf => new(0, 8, Tile, 24),
            FurnitureType.Plant => new(8, 16, 16, 16),
            FurnitureType.Espresso => new(0, 16, Tile, 16),
            FurnitureType.Fan => new(8, 16, 16, 16),
            FurnitureType.Divider => sideways ? new(8, 0, 16, Tile) : new(0, 16, Tile, 16),
            FurnitureType.Bench => new(0, 16, Tile, 16),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };
    }

    public static WorldRect FurnitureCollider(FurnitureType type, Direction facing, int worldX, int worldY)
    {
        var fp = FurnitureFootprint(type, facing);
        return new WorldRect(worldX + fp.X / (float)Tile, worldY + fp.Y / (float)Tile, fp.W / (float)Tile, fp.H / (float)Tile);
    }

    /// <summary>The box an actor's feet occupy, the only part of an actor that collides.</summary>
    public static WorldRect FootBox(float worldX, float worldY)
    {
        var foot = FootY(worldY);
        return new WorldRect(worldX - FootHalfWidth, foot - FootDepth, FootHalfWidth * 2, FootDepth);
    }

    /// <summary>Furniture sorts on the bottom of its footprint, which is the bottom of its tile.</summary>
    public static float FurnitureSortY(int worldY) => worldY + 1f;

    /// <summary>Actors sort on their foot line, so walking behind or in front of a desk layers correctly.</summary>
    public static float ActorSortY(float worldY) => FootY(worldY);

    /// <summary>
    /// The world render target is drawn at an integer zoom so every art pixel
    /// stays square. Whatever does not divide evenly is letterboxed around it.
    /// </summary>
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

    /// <summary>True when the world point lies on the drawn body of an actor: head to feet, or head to seat.</summary>
    public static bool ActorHit(float poseX, float poseY, bool seated, float worldX, float worldY)
    {
        var rect = ActorBodyRect(poseX, poseY, seated);
        var px = (int)MathF.Floor(worldX * Tile);
        var py = (int)MathF.Floor(worldY * Tile);
        return rect.Contains(px, py);
    }
}

public enum SeatLayer { Chair, Student, Desk }

/// <summary>
/// Seat geometry for one desk, in tiles. <c>SeatX/SeatBase</c> is where the
/// chair legs and the seated student's cell bottom meet the floor;
/// <c>StandX/StandFoot</c> is where the student stands before sitting down.
/// </summary>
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
