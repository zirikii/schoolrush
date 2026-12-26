using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// The Music Room on the HUD canvas: the song book, the sheet of notes to play from, and the cards that say how it went.
/// What is being played lives in <see cref="RhythmPlay"/>; this only shows it and reads the keys.
/// </summary>
public sealed class MusicOverlay(UiSkin skin, ContentBank art)
{
    private const float RestBeforeBow = 0.8f;
    private const int NotePx = 18;
    private const int NoteAdvance = 11;
    private const int SmallPx = 16;
    private const int SmallAdvance = 10;

    private static readonly Color[] LaneColors = [new(196, 92, 46), new(214, 158, 44), new(72, 132, 160)];
    private static readonly Color Staff = new(198, 160, 112);
    private static readonly Color Gold = new(240, 190, 74);
    private static readonly Color Dull = new(138, 104, 74);

    private static readonly Dictionary<Keys, int> LaneKeys = new()
    {
        [Keys.A] = 0, [Keys.Left] = 0, [Keys.D1] = 0, [Keys.NumPad1] = 0,
        [Keys.S] = 1, [Keys.Down] = 1, [Keys.D2] = 1, [Keys.NumPad2] = 1,
        [Keys.D] = 2, [Keys.Right] = 2, [Keys.D3] = 2, [Keys.NumPad3] = 2
    };

    public RhythmPlay Play { get; } = new();

    /// <summary>Whether a key means something here, whatever else it is bound to. Escape in a recital still opens the pause menu.</summary>
    public static bool Claims(GameState state, KeyboardState keys) =>
        keys.IsKeyDown(Keys.Escape) ? state.LocalPlayer.Performance is not { ForRecital: true } : keys.IsKeyDown(Keys.Space) || LaneKeys.Keys.Any(keys.IsKeyDown);

    // -------------------------------------------------------------------------
    // Keys and clicks
    // -------------------------------------------------------------------------

    /// <summary>Reads the keys while a song is up, and returns the lanes that were just pressed.</summary>
    public List<int> ReadRhythm(GameState state, KeyboardState keys, KeyboardState before, bool clicked, Point mouse, Action<MusicRequest> request)
    {
        var lanes = new List<int>();
        if (state.LocalPlayer.Performance is not { } performance) return lanes;
        bool Hit(Keys key) => keys.IsKeyDown(key) && !before.IsKeyDown(key);
        var go = Hit(Keys.Space) || Hit(Keys.Enter);

        if (!performance.ForRecital && Hit(Keys.Escape))
        {
            request(new MusicRequest { Action = MusicAction.StopPlaying });
            return lanes;
        }
        if (performance.ForRecital && state.Music.Recital is { } recital)
        {
            if (recital.Phase == RecitalPhase.Gathering && (go || clicked && MusicLayout.Notice.Contains(mouse.X, mouse.Y))) request(new MusicRequest { Action = MusicAction.Hurry });
            if (recital.Phase == RecitalPhase.Medal && recital.Seconds > RestBeforeBow && (go || clicked && MusicLayout.MedalButton.Contains(mouse.X, mouse.Y))) request(new MusicRequest { Action = MusicAction.TakeBow });
        }
        if (Play.Session is not { } session) return lanes;

        foreach (var (key, lane) in LaneKeys) if (Hit(key)) lanes.Add(lane);
        if (session.Easy && lanes.Count == 0 && (go || clicked)) lanes.Add(1);
        else if (clicked)
        {
            var bar = MusicLayout.Bar(session.ForRecital);
            for (var lane = 0; lane < SongCharts.Lanes; lane++) if (MusicLayout.Row(bar, lane, easy: false).Contains(mouse.X, mouse.Y)) lanes.Add(lane);
        }
        return lanes;
    }

    /// <summary>Turns the pages of the song book.</summary>
    /// <returns>Whether something was picked, for the click.</returns>
    public bool UpdateBook(GameState state, SongPickerState book, KeyboardState keys, KeyboardState before, bool clicked, Point mouse, Action<MusicRequest> request, Action<CampusRequest> upgrade)
    {
        bool Hit(Keys key) => keys.IsKeyDown(key) && !before.IsKeyDown(key);
        bool On(UiRect area) => clicked && area.Contains(mouse.X, mouse.Y);

        if (Play.Result != null)
        {
            if (!Hit(Keys.Space) && !Hit(Keys.Enter) && !Hit(Keys.Escape) && !On(MusicLayout.ResultButton)) return false;
            Play.DismissResult();
            return true;
        }

        if (Hit(Keys.Escape) || On(MusicLayout.Close))
        {
            request(new MusicRequest { Action = MusicAction.Leave });
            return false;
        }

        var songs = MusicSystem.Songs;
        var at = songs.ToList().FindIndex(s => s.Id == book.Song);
        var turn = (Hit(Keys.Down) || Hit(Keys.S) ? 1 : 0) - (Hit(Keys.Up) || Hit(Keys.W) ? 1 : 0);
        if (turn != 0)
        {
            Pick(songs[(at + turn + songs.Count) % songs.Count]);
            return true;
        }
        for (var i = 0; i < songs.Count; i++)
        {
            if (!On(MusicLayout.Song(i)) && !Hit(Keys.D1 + i)) continue;
            Pick(songs[i]);
            return true;
        }

        var instruments = MusicSystem.Spec(book.Song).Instruments;
        var hand = Array.IndexOf(instruments, book.Instrument);
        var other = (Hit(Keys.Right) || Hit(Keys.D) ? 1 : 0) - (Hit(Keys.Left) || Hit(Keys.A) ? 1 : 0);
        if (other != 0) hand = (Math.Max(0, hand) + other + instruments.Length) % instruments.Length;
        for (var i = 0; i < instruments.Length; i++) if (On(MusicLayout.Instrument(i))) hand = i;
        if (hand >= 0 && instruments[hand] != book.Instrument)
        {
            if (MusicSystem.HasInstrument(state, instruments[hand])) book.Instrument = instruments[hand];
            return true;
        }

        if (Hit(Keys.E) || On(MusicLayout.Easy)) request(new MusicRequest { Action = MusicAction.ToggleEasyMode });
        else if (Hit(Keys.M) || On(MusicLayout.Medley))
        {
            book.Medley = !book.Medley && MusicSystem.SecondSong(state, book.Song) != null;
            return true;
        }
        else if (Hit(Keys.U) || On(MusicLayout.Upgrade)) upgrade(new CampusRequest { Upgrade = CampusUpgradeKind.MusicRoom });
        else if (MusicSystem.WhyLocked(state, book.Song) != null) return false;
        else if (Hit(Keys.R) || On(MusicLayout.Recital)) request(Start(MusicAction.BeginRecital));
        else if (Hit(Keys.Space) || Hit(Keys.Enter) || On(MusicLayout.Practice)) request(Start(MusicAction.StartPractice));
        return false;

        void Pick(SongSpec song) => (book.Song, book.Instrument, book.Medley) = (song.Id, MusicSystem.InstrumentFor(state, song.Id, book.Instrument), book.Medley && MusicSystem.SecondSong(state, song.Id) != null);

        MusicRequest Start(MusicAction action) => new() { Action = action, Song = book.Song, Instrument = MusicSystem.InstrumentFor(state, book.Song, book.Instrument), Medley = book.Medley };
    }

    // -------------------------------------------------------------------------
    // The sheet of notes
    // -------------------------------------------------------------------------

    /// <summary>Everything over the picture while this player is on: the notes, or what everyone is waiting for.</summary>
    public void DrawRhythm(GameState state, int mouseX, int mouseY, float time)
    {
        if (state.LocalPlayer.Performance is not { } performance) return;
        var recital = performance.ForRecital ? state.Music.Recital : null;
        if (recital?.Phase == RecitalPhase.Gathering)
        {
            DrawNotice(MusicLayout.Notice, "Everyone is finding a seat...   [Space] Start now");
            if (RecitalCheering.WhatItDoes(recital) is { } words) DrawNotice(MusicLayout.FrontRowNote, words);
        }
        if (recital?.Phase == RecitalPhase.Medal) DrawMedal(state, recital, mouseX, mouseY, time);
        if (Play.Session is { Finished: false } session) DrawSheet(session, time);
    }

    private void DrawNotice(UiRect plate, string words)
    {
        skin.WoodPlate(plate);
        skin.Body(words, plate.CenterX - words.Length * NoteAdvance / 2, plate.Y + 13, NotePx, NoteAdvance, UiSkin.Cream);
    }

    private void DrawSheet(RhythmSession session, float time)
    {
        var bar = MusicLayout.Bar(session.ForRecital);
        skin.TalkFrame(new UiRect(bar.X - 14, bar.Y - 10, bar.W + 28, bar.H + 20));
        DrawHeader(session, bar);

        var hitX = MusicLayout.HitX(bar);
        var rows = session.Easy ? 1 : SongCharts.Lanes;
        for (var lane = 0; lane < rows; lane++)
        {
            var row = MusicLayout.Row(bar, lane, session.Easy);
            var color = session.Easy ? LaneColors[1] : LaneColors[lane];
            skin.Fill(row, Color.Lerp(UiSkin.Cream, color, 0.10f));
            for (var line = 1; line <= 3; line++) skin.Fill(row.X, row.Y + row.H * line / 4, row.W, 1, Staff * 0.8f);
        }

        var top = MusicLayout.Row(bar, SongCharts.Lanes - 1, session.Easy).Y;
        var bottom = MusicLayout.Row(bar, 0, session.Easy).Bottom;
        for (var beat = (int)MathF.Ceiling(session.Beat - 1f); beat <= session.Chart.Beats; beat++)
        {
            var x = MusicLayout.NoteX(bar, beat * session.Chart.SecondsPerBeat - session.Seconds);
            if (x < hitX - 30 || x > bar.Right - 12) continue;
            var starts = beat % session.Chart.BeatsInBar == 0;
            skin.Fill(x, top, starts ? 2 : 1, bottom - top, (starts ? UiSkin.WoodMid : Staff) * (starts ? 0.8f : 0.6f));
        }

        for (var lane = 0; lane < rows; lane++) DrawTarget(session, bar, lane, hitX);
        for (var i = session.Chart.Notes.Count - 1; i >= 0; i--) DrawNote(session, bar, i, hitX);
        if (session.Seconds < 0f) DrawCountIn(session, bar, hitX, (top + bottom) / 2);
        DrawVerdict(session, bar, hitX);

        var hint = MusicLayout.Hint(bar);
        if (session.ForRecital) return;
        var words = session.Easy ? "[Space] on the gold ring. The band plays the quick notes for you.   [Esc] Stop" : "[A] [S] [D] or the arrow keys, when a note reaches its ring.   [Esc] Stop";
        skin.Fill(hint.CenterX - words.Length * SmallAdvance / 2 - 12, hint.Y + 6, words.Length * SmallAdvance + 24, 26, UiSkin.Ink * 0.72f);
        skin.Body(words, hint.CenterX - words.Length * SmallAdvance / 2, hint.Y + 11, SmallPx, SmallAdvance, UiSkin.Cream);
    }

    private void DrawHeader(RhythmSession session, UiRect bar)
    {
        var y = bar.Y + 9;
        var title = MusicSystem.Spec(session.Chart.Song).Title;
        skin.Text(title, bar.X + 12, y - 2, 2, UiSkin.Ink);
        var x = bar.X + 12 + UiSkin.TextWidth(title, 2) + 18;
        if (session.Easy) skin.Body("Cozy Easy", x, y, SmallPx, SmallAdvance, UiSkin.Confirm);

        var progress = new UiRect(bar.X + 424, y + 2, 200, 10);
        skin.ColorBar(progress.X, progress.Y, progress.W, progress.H, session.Progress, Gold);

        var streak = $"Streak {session.Streak}";
        skin.Body(streak, bar.Right - 440, y, SmallPx, SmallAdvance, session.Streak >= 8 ? UiSkin.AlertRed : UiSkin.WoodDark);
        for (var i = 0; i < 3; i++) DrawStar(bar.Right - 260 + i * 28, y - 4, 22, MusicSystem.StarsFor(session.Accuracy) > i);
        skin.Body($"{session.Accuracy * 100f:0}%", bar.Right - 160, y, SmallPx, SmallAdvance, UiSkin.Ink);
        skin.Body(session.Instrument.ToString() is var name && name.Length > 9 ? "Glocken" : name, bar.Right - 96, y, SmallPx, SmallAdvance, UiSkin.WoodDark);
    }

    private void DrawTarget(RhythmSession session, UiRect bar, int lane, int hitX)
    {
        var row = MusicLayout.Row(bar, lane, session.Easy);
        var pressed = session.Easy ? session.PressedAgo.Min() : session.PressedAgo[lane];
        var down = pressed < 0.12f;
        var color = session.Easy ? LaneColors[1] : LaneColors[lane];
        var key = MusicLayout.Key(row);
        skin.Fill(key, UiSkin.Ink);
        var cap = down ? key.Inset(3) : new UiRect(key.X + 2, key.Y + 1, key.W - 4, key.H - 6);
        skin.Fill(cap, down ? color : Color.Lerp(color, UiSkin.Cream, 0.25f));
        skin.Fill(cap.X, cap.Y, cap.W, 2, Color.White * 0.4f);
        var label = session.Easy ? "Space" : lane switch { 0 => "A", 1 => "S", _ => "D" };
        if (session.Easy) skin.Body(label, cap.CenterX - label.Length * 5, cap.CenterY - 8, SmallPx, SmallAdvance, UiSkin.Ink);
        else skin.Text(label, cap.CenterX - 7, cap.CenterY - 9, 2, UiSkin.Ink);

        var size = MusicLayout.NoteSize + 10 + (down ? 6 : 0);
        Disc(hitX, row.CenterY, size, UiSkin.Ink);
        Disc(hitX, row.CenterY, size - 4, down ? Color.White : color);
        Disc(hitX, row.CenterY, size - 12, Color.Lerp(UiSkin.Cream, color, down ? 0.5f : 0.15f));
    }

    private void DrawNote(RhythmSession session, UiRect bar, int index, int hitX)
    {
        var note = session.Chart.Notes[index];
        var row = MusicLayout.Row(bar, note.Lane, session.Easy);
        var result = session.ResultOf(index);
        var ago = session.PlayedAgo(index);
        var color = LaneColors[note.Lane];
        var y = row.CenterY;
        if (result is NoteResult.Perfect or NoteResult.Good or NoteResult.Carried)
        {
            const float burst = 0.35f;
            if (ago > burst || result == NoteResult.Carried) return;
            var life = ago / burst;
            var spread = MusicLayout.NoteSize + (int)(life * 40f);
            Disc(hitX, y, spread, (result == NoteResult.Perfect ? Gold : color) * (0.55f * (1f - life)));
            return;
        }

        var x = MusicLayout.NoteX(bar, session.TimeOf(index) - session.Seconds);
        if (x < hitX - 70 || x > bar.Right - 28) return;
        var carried = !session.IsForPlayer(index);
        var fade = result == NoteResult.Missed ? 0.35f : carried ? 0.5f : 1f;
        var size = carried ? MusicLayout.NoteSize / 2 : MusicLayout.NoteSize;
        var tail = Math.Min((int)((note.Beats - 0.5f) * session.Chart.SecondsPerBeat * MusicLayout.PixelsPerSecond), bar.Right - 14 - x);
        if (tail > size / 2 && !carried)
        {
            skin.Fill(x, y - 5, tail, 10, UiSkin.Ink * fade);
            skin.Fill(x, y - 3, tail - 2, 6, Color.Lerp(color, UiSkin.Cream, 0.35f) * fade);
        }
        Disc(x, y, size, UiSkin.Ink * fade);
        Disc(x, y, size - 6, color * fade);
        Disc(x - size / 8, y - size / 8, size / 3, Color.Lerp(color, Color.White, 0.6f) * fade);
    }

    private void DrawCountIn(RhythmSession session, UiRect bar, int hitX, int y)
    {
        var left = (int)MathF.Ceiling(-session.Beat);
        if (left is < 1 or > RhythmSession.CountInBeats) return;
        var number = $"{RhythmSession.CountInBeats + 1 - left}";
        var x = hitX + 90;
        Disc(x, y, 64, UiSkin.Ink);
        Disc(x, y, 58, UiSkin.Paper);
        skin.Text(number, x - 14, y - 18, 4, UiSkin.WoodDark);
    }

    private void DrawVerdict(RhythmSession session, UiRect bar, int hitX)
    {
        if (session.Last is not { Ago: < 0.6f } last) return;
        var (words, color) = last.Result switch
        {
            NoteResult.Perfect => ("Perfect!", UiSkin.Confirm),
            NoteResult.Good => ("Good", UiSkin.WoodDark),
            NoteResult.Missed => ("Missed", UiSkin.AlertRed),
            _ => throw new ArgumentOutOfRangeException(nameof(session), last.Result, null)
        };
        // Up in the header, where it never covers a note on its way in.
        var fade = Math.Min(1f, (0.6f - last.Ago) * 4f);
        skin.Text(words, bar.X + 646, bar.Y + 7, 2, color * fade);
    }

    // -------------------------------------------------------------------------
    // The song book and the cards
    // -------------------------------------------------------------------------

    public void DrawBook(GameState state, SongPickerState book, int mouseX, int mouseY, float time)
    {
        skin.Dim(0.5f);
        if (Play.Result is { } result)
        {
            DrawResult(state, result, mouseX, mouseY, time);
            return;
        }
        var window = MusicLayout.Book;
        skin.Window(window);
        skin.Text("Song Book", window.X + 30, window.Y + 28, 3, UiSkin.Ink);
        skin.Body(book.Note, window.X + 30, window.Y + 72, SmallPx, SmallAdvance, UiSkin.WoodDark);

        var rank = MusicSystem.Label(MusicSystem.RankOf(state));
        skin.Body(rank, window.Right - 30 - rank.Length * NoteAdvance, window.Y + 26, NotePx, NoteAdvance, UiSkin.WoodDark);
        var ready = $"Band readiness {state.Music.Readiness:0}/100";
        skin.Body(ready, window.Right - 294 - ready.Length * SmallAdvance, window.Y + 50, SmallPx, SmallAdvance, UiSkin.Ink);
        skin.ColorBar(window.Right - 280, window.Y + 52, 250, 14, state.Music.Readiness / 100f, state.Music.Readiness >= MusicSystem.ReadyForRecital ? UiSkin.Confirm : Gold);
        skin.Fill(window.Right - 280 + (int)(250 * MusicSystem.ReadyForRecital / 100f), window.Y + 49, 2, 20, UiSkin.Ink);

        for (var i = 0; i < MusicSystem.Songs.Count; i++) DrawSong(state, MusicSystem.Songs[i], MusicLayout.Song(i), book.Song);
        DrawDetails(state, book, mouseX, mouseY);

        bool Over(UiRect area) => area.Contains(mouseX, mouseY);
        var locked = MusicSystem.WhyLocked(state, book.Song);
        skin.Button(MusicLayout.Practice, "[Space] Practice", locked == null, Over(MusicLayout.Practice), false);
        var whyNot = Recitals.WhyNot(state);
        skin.Button(MusicLayout.Recital, "[R] Recital", locked == null && whyNot == null, Over(MusicLayout.Recital), false);
        var next = CampusUpgrades.Next(state, CampusUpgradeKind.MusicRoom);
        var price = next == null ? null : CampusUpgrades.PriceOf(state, next);
        skin.Button(MusicLayout.Upgrade, next == null ? "Room complete" : price == 0 ? "[U] Build: Free" : $"[U] Build: ${price}", next != null && state.Money >= price, Over(MusicLayout.Upgrade), false);
        skin.Button(MusicLayout.Close, "[Esc]", false, Over(MusicLayout.Close), false);

        var under = MusicLayout.Practice.Bottom + 14;
        skin.Body(state.Music.PracticedToday ? "Today's practice is in the book." : "The first song of the day counts.", MusicLayout.Practice.X, under, SmallPx, SmallAdvance, UiSkin.WoodDark);
        var stage = whyNot ?? (Recitals.IsRecitalNight(state) ? "It's recital night!" : "The stage is yours.");
        foreach (var (line, i) in DialogueLayout.Wrap(stage, 31).Select((l, i) => (l, i)))
            skin.Body(stage.Substring(line.Start, line.Length), MusicLayout.Recital.X, under + i * 18, SmallPx, SmallAdvance, whyNot == null ? UiSkin.Confirm : UiSkin.WoodDark);
        if (next != null) skin.Body($"Tier {next.Tier}: {next.Label}. You have ${state.Money}.", MusicLayout.Upgrade.X, under, SmallPx, SmallAdvance, UiSkin.WoodDark);
    }

    private void DrawSong(GameState state, SongSpec song, UiRect card, SongId picked)
    {
        skin.TooltipCard(card, song.Id == picked);
        var progress = MusicSystem.ProgressOf(state, song.Id);
        var locked = MusicSystem.WhyLocked(state, song.Id);
        skin.Text(song.Title, card.X + 20, card.Y + 18, 2, locked == null ? UiSkin.Ink : Dull);
        for (var i = 0; i < 3; i++) DrawStar(card.X + 20 + i * 34, card.Y + 46, 28, progress.Stars > i);
        if (locked != null)
        {
            skin.Body(locked, card.Right - 20 - locked.Length * NoteAdvance, card.Y + 20, NotePx, NoteAdvance, UiSkin.AlertRed);
        }
        else
        {
            var best = progress.TimesPracticed == 0 && progress.BestAccuracy == 0f ? "New" : $"Best {progress.BestAccuracy * 100f:0}%";
            skin.Body(best, card.Right - 90 - best.Length * NoteAdvance, card.Y + 20, NotePx, NoteAdvance, UiSkin.WoodDark);
        }
        skin.Body("Mastery", card.X + 140, card.Y + 54, SmallPx, SmallAdvance, UiSkin.WoodDark);
        skin.ColorBar(card.X + 220, card.Y + 56, 240, 12, progress.Mastery / 100f, LaneColors[2]);
        var chart = SongCharts.For(song.Id);
        skin.Body($"{chart.Notes.Count} notes, {chart.BeatsPerMinute:0} beats a minute", card.X + 20, card.Y + 84, SmallPx, SmallAdvance, UiSkin.WoodDark);
        if (progress.BestMedal != RecitalMedal.None) DrawRibbon(progress.BestMedal, medley: false, card.Right - 64, card.Y + 30, 3);
    }

    private void DrawDetails(GameState state, SongPickerState book, int mouseX, int mouseY)
    {
        var panel = MusicLayout.Details;
        skin.ParchmentPanel(panel);
        var words = About(book.Song);
        var y = panel.Y + 18;
        foreach (var (start, length) in DialogueLayout.Wrap(words, 41))
        {
            skin.Body(words.Substring(start, length), panel.X + 20, y, SmallPx, SmallAdvance, UiSkin.Ink);
            y += 22;
        }

        var instruments = MusicSystem.Spec(book.Song).Instruments;
        skin.Body(instruments.Length > 1 ? "Play it on   [Left/Right]" : "Play it on", panel.X + 20, panel.Y + 98, SmallPx, SmallAdvance, UiSkin.WoodDark);
        for (var i = 0; i < instruments.Length; i++)
        {
            var button = MusicLayout.Instrument(i);
            var has = MusicSystem.HasInstrument(state, instruments[i]);
            var name = instruments[i] switch { InstrumentKind.Glockenspiel => "Glockenspiel", InstrumentKind.Ensemble => "Full band", var other => other.ToString() };
            skin.TooltipCard(button, has && instruments[i] == book.Instrument);
            skin.Body(name, button.CenterX - name.Length * NoteAdvance / 2, button.Y + 12, NotePx, NoteAdvance, has ? UiSkin.Ink : Dull);
        }

        skin.Body("One button, and more time for every note.", panel.X + 20, MusicLayout.Easy.Y - 24, SmallPx, SmallAdvance, UiSkin.WoodDark);
        Toggle(MusicLayout.Easy, "[E] Cozy Easy", state.Music.EasyMode);

        var second = MusicSystem.SecondSong(state, book.Song);
        var medley = second is { } song ? $"Then \"{MusicSystem.Spec(song).Title}\", for $15 more." : "A medley takes two songs you can play.";
        skin.Body(medley, panel.X + 20, MusicLayout.Medley.Y - 24, SmallPx, SmallAdvance, UiSkin.WoodDark);
        Toggle(MusicLayout.Medley, "[M] Recital medley", book.Medley && second != null);

        var ribbons = state.Music.Ribbons;
        skin.Body(ribbons.Count == 0 ? "No recitals yet. The hooks are waiting." : $"Recitals held: {ribbons.Count}", panel.X + 20, panel.Y + 382, SmallPx, SmallAdvance, UiSkin.WoodDark);
        foreach (var (ribbon, i) in ribbons.TakeLast(11).Select((r, i) => (r, i))) DrawRibbon(ribbon.Medal, ribbon.Medley, panel.X + 20 + i * 38, panel.Y + 408, 3);

        void Toggle(UiRect area, string label, bool on)
        {
            skin.TooltipCard(area, on);
            skin.Body(label, area.X + 18, area.Y + 12, NotePx, NoteAdvance, UiSkin.Ink);
            var state = on ? "On" : "Off";
            skin.Body(state, area.Right - 20 - state.Length * NoteAdvance, area.Y + 12, NotePx, NoteAdvance, on ? UiSkin.Confirm : UiSkin.WoodDark);
        }
    }

    private static string About(SongId song) => song switch
    {
        SongId.WillowMorning => "The first tune anybody learns here. It goes with fog on the courtyard and nowhere to be.",
        SongId.HallwayStroll => "For walking past the principal's office as if you had a pass.",
        SongId.LanternsOnTheRoof => "A slow waltz. Nadia wrote it up there, the night the string held.",
        SongId.DetectivesEncore => "Brushes, a low piano, and somebody in a long coat. Lou says it's nobody he knows.",
        _ => throw new ArgumentOutOfRangeException(nameof(song), song, null)
    };

    private void DrawResult(GameState state, TakeResult result, int mouseX, int mouseY, float time)
    {
        var card = MusicLayout.Result;
        skin.Window(card);
        Centered(MusicSystem.Spec(result.Song).Title, card.CenterX, card.Y + 34, 3);
        var stars = MusicSystem.StarsFor(result.Accuracy);
        for (var i = 0; i < 3; i++) DrawStar(card.CenterX - 138 + i * 96, card.Y + 82 - (i == 1 ? 10 : 0), 84, stars > i);
        var percent = $"{result.Accuracy * 100f:0}%";
        Centered(percent, card.CenterX, card.Y + 192, 4);
        if (result is { IsBest: true, Accuracy: > 0f }) Line("Your best yet!", card.Y + 246, UiSkin.Confirm);
        Line($"Perfect {result.Perfects}     Good {result.Goods}     Missed {result.Misses}", card.Y + 282, UiSkin.Ink);
        Line($"Best streak {result.BestStreak}", card.Y + 310, UiSkin.WoodDark);

        var mastery = MusicSystem.ProgressOf(state, result.Song).Mastery;
        skin.Body("Mastery", card.X + 120, card.Y + 352, NotePx, NoteAdvance, UiSkin.WoodDark);
        skin.ColorBar(card.X + 210, card.Y + 352, 370, 18, mastery / 100f, UiSkin.Confirm);
        skin.Fill(card.X + 212, card.Y + 354, (int)(366 * result.MasteryBefore / 100f), 14, LaneColors[2]);
        if (mastery > result.MasteryBefore) skin.Body($"+{mastery - result.MasteryBefore:0}", card.X + 594, card.Y + 352, NotePx, NoteAdvance, UiSkin.Confirm);
        Line(result.Counted ? $"The band is at {state.Music.Readiness:0} of 100 for the next recital." : "You had practiced today already. That one was for fun.", card.Y + 394, UiSkin.WoodDark);
        skin.Button(MusicLayout.ResultButton, "[Space] Continue", true, MusicLayout.ResultButton.Contains(mouseX, mouseY), false);

        void Line(string words, int y, Color color) => skin.Body(words, card.CenterX - words.Length * NoteAdvance / 2, y, NotePx, NoteAdvance, color);
    }

    private void DrawMedal(GameState state, RecitalState recital, int mouseX, int mouseY, float time)
    {
        var card = MusicLayout.Medal;
        skin.Window(card);
        var left = card.X + 250;
        if (recital.Medal != RecitalMedal.None) DrawRibbon(recital.Medal, recital.Songs.Count > 1, card.X + 52, card.Y + 76 + (int)MathF.Round(MathF.Sin(time * 2f) * 3f), 14);
        else skin.Image(art.Music, Cell("guitar_stand"), card.X + 84, card.Y + 90, 4);
        skin.Text(Recitals.Label(recital.Medal), left, card.Y + 48, recital.Medal == RecitalMedal.StandingOvation ? 3 : 4, UiSkin.Ink);
        var y = card.Y + 108;
        for (var i = 0; i < recital.Songs.Count; i++)
        {
            var accuracy = i < recital.Accuracies.Count ? recital.Accuracies[i] : 0f;
            skin.Body(MusicSystem.Spec(recital.Songs[i]).Title, left, y, NotePx, NoteAdvance, UiSkin.Ink);
            for (var star = 0; star < 3; star++) DrawStar(card.Right - 190 + star * 26, y - 3, 22, MusicSystem.StarsFor(accuracy) > star);
            skin.Body($"{accuracy * 100f:0}%", card.Right - 96, y, NotePx, NoteAdvance, UiSkin.WoodDark);
            y += 32;
        }
        if (recital.Cheering.Count > 0)
        {
            skin.Heart(left, y + 128, filled: true, scale: 2);
            skin.Body($"+{RecitalCheering.Points} more with {(recital.Cheering.Count == 1 ? "your partner" : $"all {recital.Cheering.Count} partners")}", left + 30, y + 130, NotePx, NoteAdvance, UiSkin.Confirm);
        }
        skin.Body($"Best streak {recital.BestStreak}", left, y + 4, NotePx, NoteAdvance, UiSkin.WoodDark);
        if (recital.Medal == RecitalMedal.None)
        {
            skin.Body("No ribbon tonight, but the band is", left, y + 40, NotePx, NoteAdvance, UiSkin.WoodDark);
            skin.Body("still ready. Go again whenever.", left, y + 64, NotePx, NoteAdvance, UiSkin.WoodDark);
        }
        else
        {
            skin.Body($"+${recital.Money} from the hat", left, y + 40, NotePx, NoteAdvance, UiSkin.Confirm);
            skin.Heart(left, y + 68, filled: true, scale: 2);
            skin.Body($"+{recital.Hearts} with {recital.Audience.Count} friends who came", left + 30, y + 70, NotePx, NoteAdvance, UiSkin.Confirm);
            skin.Body("A ribbon for the wall, for good", left, y + 100, NotePx, NoteAdvance, UiSkin.Confirm);
        }
        skin.Button(MusicLayout.MedalButton, "[Space] Take a bow", true, MusicLayout.MedalButton.Contains(mouseX, mouseY), false);
    }

    private void Centered(string words, int centerX, int y, int scale) => skin.Text(words, centerX - UiSkin.TextWidth(words, scale) / 2, y, scale, UiSkin.Ink);

    private static Rectangle Cell(string name) => MusicArt.Cells[name] is var a ? new Rectangle(a.X, a.Y, a.W, a.H) : default;

    private void DrawRibbon(RecitalMedal medal, bool medley, int x, int y, int scale) => skin.Image(art.Music, Cell(MusicArt.RibbonCell(medal, medley)), x, y, scale);

    /// <summary>A five-pointed star out of short lines, so it is as sharp at any size.</summary>
    private void DrawStar(int x, int y, int size, bool lit)
    {
        Star(x, y, size, UiSkin.Ink);
        var inset = Math.Max(2, size / 11);
        Star(x + inset, y + inset + 1, size - inset * 2, lit ? Gold : new Color(206, 178, 138));
        if (lit) Star(x + size * 3 / 8, y + size * 3 / 8, size / 4, new Color(255, 240, 180));
    }

    private void Star(int x, int y, int size, Color color)
    {
        for (var row = 0; row < size; row++)
        {
            var v = (row + 0.5f) / size;
            if (v < 0.36f) Span(v / 0.36f * 0.13f, 0f);
            else if (v < 0.58f) Span(0.5f - (v - 0.36f) / 0.22f * 0.29f, 0f);
            else Span(0.21f + (v - 0.58f) / 0.42f * 0.11f, v < 0.76f ? 0f : (v - 0.76f) / 0.24f * 0.30f);

            void Span(float half, float gap)
            {
                var (w, g) = ((int)MathF.Round(half * size), (int)MathF.Round(gap * size));
                var mid = x + size / 2;
                if (g == 0) skin.Fill(mid - w, y + row, w * 2, 1, color);
                else if (w > g)
                {
                    skin.Fill(mid - w, y + row, w - g, 1, color);
                    skin.Fill(mid + g, y + row, w - g, 1, color);
                }
            }
        }
    }

    private void Disc(int cx, int cy, int size, Color color)
    {
        var r = size / 2f;
        for (var row = 0; row < size; row++)
        {
            var dy = row + 0.5f - r;
            var half = (int)MathF.Round(MathF.Sqrt(Math.Max(0f, r * r - dy * dy)));
            skin.Fill(cx - half, cy - size / 2 + row, half * 2, 1, color);
        }
    }
}
