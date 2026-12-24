namespace SchoolRush.Core;

/// <summary>
/// Someone in the goodbye photo. X runs from -1 at the left edge to 1 at the right, and row 0 is the back. Player is set
/// for the players, who are drawn as they really look.
/// </summary>
public readonly record struct PhotoPerson(string Key, float X, int Row, Direction Facing = Direction.S, int? Player = null, bool Close = false, bool Running = false);

/// <summary>
/// Who stands where in the photo at the gate. Whoever the player talked to under the lanterns is right next to them, and
/// Ms. Mercer is either in it or watching from the side, depending on what she was told.
/// </summary>
public static class GroupPhoto
{
    private const float PlayerX = -0.08f;
    private const float Beside = 0.22f;

    public static IReadOnlyList<PhotoPerson> LineUp(GameState state)
    {
        var companion = FairRounds.CompanionOf(state) ?? NpcId.Danny;
        var truth = state.WorldFlags.Contains(SceneLibrary.MercerTruthFlag);
        var inCoop = state.Players.Count(p => p.IsConnected) > 1;
        var line = new List<PhotoPerson>
        {
            new(SceneCast.Lou, -0.3f, 0),
            new(SceneCast.Pembrook, 0.62f, 0),
            truth ? new(SceneCast.Mercer, 0.3f, 0) : new(SceneCast.Mercer, 0.92f, 0, Direction.W),
            new(SceneCast.FirstYear, 0.62f, 2),
            new(SceneCast.You, PlayerX, 1, Player: 0)
        };
        if (inCoop) line.Add(new(SceneCast.Partner, PlayerX - Beside, 1, Player: 1));
        line.Add(new(FairRounds.KeyOf(companion), PlayerX + Beside, 1, Close: true, Running: companion == NpcId.Danny));

        // Danny set the timer, so when he is not next to the player he is still on his way in.
        float[] free = inCoop ? [-0.54f, 0.4f, -0.8f] : [-0.34f, 0.4f, -0.8f];
        NpcId[] others = [NpcId.Nadia, NpcId.Rocco, NpcId.Tessa, NpcId.Danny];
        var spot = 0;
        foreach (var friend in others.Where(f => f != companion))
        {
            var late = friend == NpcId.Danny;
            line.Add(new(FairRounds.KeyOf(friend), free[spot++], 1, late ? Direction.E : Direction.S, Running: late));
        }
        return line;
    }

    public static string Caption(GameState state) => $"WILLOW CREEK, DAY {state.Clock.DayNumber}. EVERYBODY IN FOCUS.";
}
