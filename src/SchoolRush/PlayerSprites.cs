using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>Where a player's frames are: a texture in the cast sheet layout, and which rows walk, fight and sit.</summary>
/// <param name="SeatedRow">The row they sit in, or null for anyone who was only ever drawn on their feet.</param>
public readonly record struct PlayerSheet(Texture2D Texture, int WalkRow, int CombatRow, int? SeatedRow = null)
{
    public Rectangle WalkFrame(Direction facing, int frame)
    {
        var side = facing switch
        {
            Direction.N => 0,
            Direction.E => 1,
            Direction.S => 2,
            Direction.W => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, null)
        };
        return new Rectangle((side * 7 + frame) * WorldGeometry.ActorWidth, WalkRow * WorldGeometry.ActorHeight, WorldGeometry.ActorWidth, WorldGeometry.ActorHeight);
    }
}

/// <summary>
/// Keeps one painted sheet per player and one for the customizer's draft. A sheet is repainted only when its look
/// changes, so drawing a player costs the same as drawing anyone else.
/// </summary>
public sealed class PlayerSprites(GraphicsDevice device, ContentBank art) : IDisposable
{
    public const int DraftSlot = 2;
    /// <summary>How many of Viper's crew walk in the first rows of their sheet, before the rows where they fight.</summary>
    public const int CrewSize = 3;

    private readonly PlayerAppearance[] _worn = [PlayerAppearance.Sam, PlayerAppearance.Jules, PlayerAppearance.Sam];
    private readonly PlayerAppearance?[] _painted = new PlayerAppearance?[DraftSlot + 1];
    private readonly Texture2D?[] _textures = new Texture2D?[DraftSlot + 1];
    private readonly uint[] _pixels = new uint[PlayerSpriteCompositor.SheetWidth * PlayerSpriteCompositor.SheetHeight];

    /// <summary>Told about every sheet that has just been painted, with its pixels.</summary>
    public Action<Texture2D, uint[]>? Painted { get; set; }

    /// <summary>Sets what a slot wears. Slots 0 and 1 are the two players.</summary>
    public void Wear(int slot, PlayerAppearance look) => _worn[slot] = look;

    public PlayerSheet Sheet(int slot)
    {
        var look = _worn[slot];
        if (look.CastRow is { } row) return new PlayerSheet(art.Act1Characters ?? art.Characters, row, 20 + row, 10 + row);

        var texture = _textures[slot] ??= new Texture2D(device, PlayerSpriteCompositor.SheetWidth, PlayerSpriteCompositor.SheetHeight);
        if (_painted[slot] != look)
        {
            PlayerSpriteCompositor.ComposeSheet(art.PlayerLayers, look, _pixels);
            texture.SetData(_pixels);
            Painted?.Invoke(texture, _pixels);
            _painted[slot] = look;
        }
        return new PlayerSheet(texture, 0, 1);
    }

    /// <summary>The walk frames of anyone in the cast. Act1 rows 0 and 1 are the two players, in whatever they wear.</summary>
    public PlayerSheet SheetOf(CastLook look) => look.Sheet switch
    {
        CastSheet.Act1 when look.Row is 0 or 1 => Sheet(look.Row),
        CastSheet.Act1 => new PlayerSheet(art.Act1Characters ?? art.Characters, look.Row, 20 + look.Row, 10 + look.Row),
        CastSheet.School => new PlayerSheet(art.Characters, look.Row, look.Row),
        CastSheet.Crew => new PlayerSheet(art.Act1Crew, look.Row, CrewSize + look.Row),
        CastSheet.Romance => new PlayerSheet(art.Act1Romance, look.Row, look.Row, 2 + look.Row),
        CastSheet.Story => new PlayerSheet(art.Act1Story, look.Row, look.Row),
        _ => throw new ArgumentOutOfRangeException(nameof(look), look, null)
    };

    public void Dispose()
    {
        foreach (var texture in _textures) texture?.Dispose();
    }
}
