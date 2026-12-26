namespace SchoolRush.Core;

/// <summary>A classmate sitting at a homeroom desk. Drawn from the seated rows of characters.png.</summary>
public readonly record struct SeatedStudent(int SpriteRow, float WorldX, float WorldY, Direction Facing);

/// <summary>Where props actually stand right now, after unlocks and the player's dorm arrangement.</summary>
public static class PropLayout
{
    public static IReadOnlyList<ZoneProp> For(ZoneDefinition zone, GameState? state)
    {
        if (state == null) return zone.Props;
        if (zone.Id == ZoneId.DormRoom) return DormCustomization.ArrangedProps(state);
        return zone.Props.Where(p => (p.UnlocksOnFlag == null || !state.WorldFlags.Contains(p.UnlocksOnFlag)) && p.Tiers?.Includes(state) != false).Concat(RomanceDates.SetOutIn(zone.Id, state)).ToList();
    }

    /// <summary>
    /// True when someone standing here could put a hand on the prop: no wall in between, and not from behind something
    /// that has a front. Distance is up to the caller.
    /// </summary>
    public static bool IsWithinReach(ZoneDefinition zone, ZoneProp prop, float worldX, float worldY)
    {
        const float clear = 0.05f;
        var foot = WorldGeometry.FootY(worldY) - WorldGeometry.FootDepth * 0.5f;
        var (left, top, right, bottom) = (prop.TileX + clear, prop.TileY + clear, prop.TileX + prop.TileW - clear, prop.TileY + prop.TileH - clear);
        if (prop.Solid)
        {
            (left, top) = (prop.Colliders.Min(s => s.X), prop.Colliders.Min(s => s.Y));
            (right, bottom) = (prop.Colliders.Max(s => s.Right), prop.Colliders.Max(s => s.Bottom));
        }
        var behind = prop.View.UseSide switch
        {
            null => false,
            Direction.S => foot < top,
            Direction.N => foot > bottom,
            Direction.E => worldX < left,
            Direction.W => worldX > right,
            _ => throw new ArgumentOutOfRangeException(nameof(prop), prop.View.UseSide, null)
        };
        if (behind) return false;

        var (x, y) = (Math.Clamp(worldX, left, right), Math.Clamp(foot, top, bottom));
        // A prop on a wall is used from the floor in front of it.
        if (prop.Definition.Mount == PropMount.Wall)
        {
            (x, y) = prop.View.UseSide switch
            {
                Direction.S => (x, prop.TileY + prop.TileH + clear),
                Direction.E => (prop.TileX + prop.TileW + clear, y),
                Direction.W => (prop.TileX - clear, y),
                _ => (x, y)
            };
        }
        return ZoneSweeps.HasClearLine(zone, worldX, worldY, x, WorldGeometry.WorldYForFoot(y + WorldGeometry.FootDepth * 0.5f), []);
    }

    /// <summary>
    /// True when a fading prop would hide this actor: the actor stands behind its depth line and
    /// the sprite overlaps the actor's body.
    /// </summary>
    public static bool Hides(ZoneProp prop, float worldX, float worldY)
    {
        if (!prop.Definition.FadesWhenBehind) return false;
        var body = WorldGeometry.ActorBodyRect(worldX, worldY);
        var sort = WorldGeometry.ActorSortY(worldY);
        foreach (var part in prop.View.Parts)
        {
            if (sort >= prop.SortY(part)) continue;
            var art = prop.PartRect(part);
            const int margin = 6;
            if (art.X + margin < body.Right && body.X < art.Right - margin && art.Y + margin < body.Bottom && body.Y < art.Bottom)
                return true;
        }
        return false;
    }
}
