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
        return zone.Props.Where(p => p.UnlocksOnFlag == null || !state.WorldFlags.Contains(p.UnlocksOnFlag)).ToList();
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
