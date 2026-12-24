namespace SchoolRush.Core;

/// <summary>
/// The part maps baked by tools/build_player_layers.py, as packed pixels: red is the part, green its shade,
/// blue flags the ankle.
/// </summary>
public sealed class PlayerLayers
{
    public const string BodyFile = "act1-player-body.png";
    public const string HeadsFile = "act1-player-heads.png";
    public const int BodyWidth = 14 * PlayerSpriteCompositor.CellWidth;
    public const int BodyHeight = 16 * PlayerSpriteCompositor.CellHeight;
    public const int HeadHeight = 36;
    public const int HeadsWidth = 7 * 5 * PlayerSpriteCompositor.CellWidth;
    public const int HeadsHeight = 9 * HeadHeight;

    public uint[] Body { get; }
    public uint[] Heads { get; }

    public PlayerLayers(uint[] body, uint[] heads)
    {
        if (body.Length != BodyWidth * BodyHeight) throw new ArgumentException($"{BodyFile} must be {BodyWidth}x{BodyHeight}.", nameof(body));
        if (heads.Length != HeadsWidth * HeadsHeight) throw new ArgumentException($"{HeadsFile} must be {HeadsWidth}x{HeadsHeight}.", nameof(heads));
        Body = body;
        Heads = heads;
    }
}

/// <summary>The drawn poses, in the column order of Content/act1-player-body.png. Side poses face west except attack and dash.</summary>
public enum PlayerPose { Front, FrontStep, Back, BackStepA, BackStepB, BackStepC, Side, SideStepA, SideStepB, SidePass, Attack, Guard, Dash, KnockedOut }

/// <summary>
/// Paints a player's look into the frame layout of the cast sheet. Pure pixel work with no drawing API, so it can
/// be tested on its own.
/// </summary>
public static class PlayerSpriteCompositor
{
    public const int CellWidth = 32;
    public const int CellHeight = 64;
    public const int Columns = 28;
    public const int SheetWidth = Columns * CellWidth;
    /// <summary>Row 0 walks and row 1 fights, column for column as on act1-characters.png.</summary>
    public const int SheetHeight = 2 * CellHeight;

    private const int Cell = CellWidth * CellHeight;
    private const int BottomsRow = 5;
    private const int BagBehindRow = 8;
    private const int BagOverRow = 11;
    private const int ScarfRow = 14;
    private const int PoseDataRow = 15;
    private const int ViewsPerHeadwear = 5;

    /// <summary>What a mapped pixel is made of. The numbers are the red channel written by the layer tool.</summary>
    private enum Part : byte
    {
        Outline = 1, Skin, Hair, EyeWhite, Pupil, Iris, Accent, Accessory, Lens, Uniform, Shirt, Trim, Bottoms, Shoe, Sock, Bag, BagTrim, Book, Page
    }

    private readonly record struct Frame(PlayerPose Pose, bool Mirrored = false, bool Breathing = false);

    private static readonly Frame[] WalkFrames =
    [
        new(PlayerPose.Back), new(PlayerPose.Back, Breathing: true), new(PlayerPose.BackStepA), new(PlayerPose.BackStepB),
        new(PlayerPose.BackStepC), new(PlayerPose.Back, Breathing: true), new(PlayerPose.Back),
        .. SideFrames(mirrored: true),
        new(PlayerPose.Front), new(PlayerPose.Front, Breathing: true), new(PlayerPose.FrontStep), new(PlayerPose.Front, Breathing: true),
        new(PlayerPose.FrontStep, Mirrored: true), new(PlayerPose.Front), new(PlayerPose.Front),
        .. SideFrames(mirrored: false)
    ];

    private static readonly Frame[] CombatFrames =
    [
        .. Idle(new(PlayerPose.Back)), .. Idle(new(PlayerPose.Side, Mirrored: true)), .. Idle(new(PlayerPose.Front)), .. Idle(new(PlayerPose.Side)),
        new(PlayerPose.Attack), new(PlayerPose.Attack, Mirrored: true), new(PlayerPose.Guard), new(PlayerPose.Guard, Mirrored: true),
        new(PlayerPose.Dash), new(PlayerPose.Dash, Mirrored: true), new(PlayerPose.KnockedOut), new(PlayerPose.KnockedOut, Mirrored: true),
        new(PlayerPose.Guard), new(PlayerPose.Front), new(PlayerPose.Attack, Breathing: true), new(PlayerPose.Attack, Mirrored: true, Breathing: true)
    ];

    private static readonly ColorRamp Shirt = ColorRamp.From(0x9C8468, 0xDCC294, 0xFAECCE);
    private static readonly ColorRamp Brass = ColorRamp.From(0x7A4C20, 0xB47836, 0xE0A650);
    private static readonly ColorRamp Lens = ColorRamp.From(0x222838, 0x4A5872, 0xC4E2F0);
    private static readonly ColorRamp EyeWhite = ColorRamp.From(0xA8A090, 0xE0D4B8, 0xFFF4D4);
    private static readonly ColorRamp Sock = ColorRamp.From(0xA0968C, 0xE0D8CA, 0xFCF8F0);
    private static readonly ColorRamp BookCover = ColorRamp.From(0x1A2034, 0x243054, 0x3A4C7C);
    private static readonly uint OutlineColor = new Rgb(42, 24, 16).Packed;
    private static readonly uint PupilColor = new Rgb(12, 8, 8).Packed;

    private static Frame[] SideFrames(bool mirrored) =>
    [
        new(PlayerPose.Side, mirrored), new(PlayerPose.Side, mirrored, true), new(PlayerPose.SideStepA, mirrored), new(PlayerPose.Side, mirrored),
        new(PlayerPose.SideStepB, mirrored), new(PlayerPose.SidePass, mirrored), new(PlayerPose.Side, mirrored)
    ];

    private static Frame[] Idle(Frame frame) => [frame, frame, frame, frame];

    /// <summary>Paints every walk and combat frame into a <see cref="SheetWidth"/> x <see cref="SheetHeight"/> image.</summary>
    public static void ComposeSheet(PlayerLayers layers, PlayerAppearance look, Span<uint> sheet)
    {
        if (sheet.Length != SheetWidth * SheetHeight) throw new ArgumentException("The sheet has the wrong size.", nameof(sheet));
        sheet.Clear();
        var poses = Enum.GetValues<PlayerPose>();
        var painted = new uint[poses.Length * Cell];
        foreach (var pose in poses) PaintPose(layers, look, pose, painted.AsSpan((int)pose * Cell, Cell));

        for (var column = 0; column < Columns; column++)
        {
            Place(layers, WalkFrames[column], painted, sheet, column, 0);
            Place(layers, CombatFrames[column], painted, sheet, column, 1);
        }
    }

    /// <summary>Paints one pose as drawn into cell <paramref name="column"/> of a one-row image that is <paramref name="columns"/> cells wide.</summary>
    public static void ComposePose(PlayerLayers layers, PlayerAppearance look, PlayerPose pose, Span<uint> strip, int columns, int column)
    {
        Span<uint> cell = stackalloc uint[Cell];
        cell.Clear();
        PaintPose(layers, look, pose, cell);
        for (var y = 0; y < CellHeight; y++)
            cell.Slice(y * CellWidth, CellWidth).CopyTo(strip.Slice((y * columns + column) * CellWidth, CellWidth));
    }

    private static void Place(PlayerLayers layers, Frame frame, uint[] painted, Span<uint> sheet, int column, int row)
    {
        var breathLine = frame.Breathing ? (int)(PoseData(layers, frame.Pose, 1) & 0xFF) : 0;
        for (var y = 0; y < CellHeight; y++)
        {
            var fromY = y < breathLine ? y - 1 : y;
            if (fromY < 0) continue;
            for (var x = 0; x < CellWidth; x++)
            {
                var fromX = frame.Mirrored ? CellWidth - 1 - x : x;
                sheet[(row * CellHeight + y) * SheetWidth + column * CellWidth + x] = painted[(int)frame.Pose * Cell + fromY * CellWidth + fromX];
            }
        }
    }

    private static uint PoseData(PlayerLayers layers, PlayerPose pose, int index) =>
        layers.Body[PoseDataRow * CellHeight * PlayerLayers.BodyWidth + (int)pose * CellWidth + index];

    private static void PaintPose(PlayerLayers layers, PlayerAppearance look, PlayerPose pose, Span<uint> cell)
    {
        Span<uint> map = stackalloc uint[Cell];
        map.Clear();
        var bag = (int)look.Backpack - 1;
        if (look.Backpack != BackpackStyle.None) StampBody(layers, pose, BagBehindRow + bag, map);
        StampBody(layers, pose, BottomsRow + (int)look.Bottoms, map);
        StampBody(layers, pose, (int)look.Uniform, map);
        if (look.Backpack != BackpackStyle.None) StampBody(layers, pose, BagOverRow + bag, map);
        if (look.Accessory == Accessory.Scarf) StampBody(layers, pose, ScarfRow, map);
        StampHead(layers, look, pose, map);

        var palette = new Palette(look);
        for (var i = 0; i < Cell; i++)
        {
            if (map[i] != 0) cell[i] = palette.Tint(map[i], i % CellWidth, i / CellWidth);
        }
    }

    private static void StampBody(PlayerLayers layers, PlayerPose pose, int row, Span<uint> map)
    {
        for (var y = 0; y < CellHeight; y++)
        {
            var from = (row * CellHeight + y) * PlayerLayers.BodyWidth + (int)pose * CellWidth;
            for (var x = 0; x < CellWidth; x++)
            {
                var pixel = layers.Body[from + x];
                if (pixel != 0) map[y * CellWidth + x] = pixel;
            }
        }
    }

    private static void StampHead(PlayerLayers layers, PlayerAppearance look, PlayerPose pose, Span<uint> map)
    {
        var placement = PoseData(layers, pose, 0);
        var shiftX = (int)(placement & 0xFF) - 128;
        var shiftY = (int)(placement >> 8 & 0xFF) - 128;
        var view = (int)(placement >> 16 & 0xFF);
        var mirrored = (PoseData(layers, pose, 1) >> 8 & 0xFF) != 0;
        var headwear = look.Accessory <= Accessory.Beanie ? (int)look.Accessory : 0;
        var left = (headwear * ViewsPerHeadwear + view) * CellWidth;
        for (var y = 0; y < PlayerLayers.HeadHeight; y++)
        {
            var toY = y + shiftY;
            if (toY is < 0 or >= CellHeight) continue;
            for (var x = 0; x < CellWidth; x++)
            {
                var toX = (mirrored ? CellWidth - 1 - x : x) + shiftX;
                if (toX is < 0 or >= CellWidth) continue;
                var pixel = layers.Heads[((int)look.Hair * PlayerLayers.HeadHeight + y) * PlayerLayers.HeadsWidth + left + x];
                if (pixel != 0) map[toY * CellWidth + toX] = pixel;
            }
        }
    }

    private readonly struct Palette(PlayerAppearance look)
    {
        private readonly ColorRamp _skin = AppearanceCatalog.Skin(look.Skin);
        private readonly ColorRamp _hair = AppearanceCatalog.Hair(look.HairColor);
        private readonly ColorRamp _eyes = AppearanceCatalog.Eyes(look.Eyes);
        private readonly ColorRamp _uniform = AppearanceCatalog.Cloth(look.UniformColor);
        private readonly ColorRamp _accent = AppearanceCatalog.Cloth(look.AccentColor);
        private readonly ColorRamp _bottoms = AppearanceCatalog.Bottoms(look.BottomsColor);
        private readonly ColorRamp? _plaid = AppearanceCatalog.Plaid(look.BottomsColor);
        private readonly ColorRamp _shoes = AppearanceCatalog.Shoes(look.Shoes);
        private readonly ColorRamp _accessory = AppearanceCatalog.Cloth(look.AccessoryColor);
        private readonly ColorRamp _bag = AppearanceCatalog.Cloth(look.BackpackColor);
        private readonly bool _tallShoes = AppearanceCatalog.IsTall(look.Shoes);

        public uint Tint(uint pixel, int x, int y)
        {
            var part = (Part)(pixel & 0xFF);
            var shade = (byte)(pixel >> 8);
            var ankle = (pixel >> 16 & 0xFF) != 0;
            if (ankle && _tallShoes && part != Part.Outline) return _shoes.At((byte)Math.Clamp((int)shade, 70, 190)).Packed;
            return part switch
            {
                Part.Outline => OutlineColor,
                Part.Skin => _skin.At(shade).Packed,
                Part.Hair => _hair.At(shade).Packed,
                Part.EyeWhite => EyeWhite.At(shade).Packed,
                Part.Pupil => PupilColor,
                Part.Iris => _eyes.At(shade).Packed,
                Part.Accent => _accent.At(shade).Packed,
                Part.Accessory => _accessory.At(shade).Packed,
                Part.Lens => Lens.At(shade).Packed,
                Part.Uniform => _uniform.At(shade).Packed,
                Part.Shirt => Shirt.At(shade).Packed,
                Part.Trim => Brass.At(shade).Packed,
                Part.Bottoms => (_plaid is { } lines && (x % 4 == 1 || y % 4 == 1) ? lines : _bottoms).At(shade).Packed,
                Part.Shoe => _shoes.At(shade).Packed,
                Part.Sock => Sock.At(shade).Packed,
                Part.Bag => _bag.At(shade).Packed,
                Part.BagTrim => Brass.At(shade).Packed,
                Part.Book => BookCover.At(shade).Packed,
                Part.Page => Shirt.At(shade).Packed,
                _ => throw new InvalidDataException($"The player layers use an unknown part {(int)part}.")
            };
        }
    }
}
