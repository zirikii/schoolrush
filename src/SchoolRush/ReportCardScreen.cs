using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>Ms. Mercer's report card: four subjects, one average, what it is worth, and a word from her at the bottom.</summary>
public sealed class ReportCardScreen
{
    private const int HeadPx = 18, HeadAdvance = 11;
    private const int NotePx = 16, NoteAdvance = 9;
    private const int NoteLine = 22;
    /// <summary>A new card opens by itself, so a key meant for whatever came before it must not put it away unread.</summary>
    private const float SettleSeconds = 0.6f;

    private static readonly UiRect Card = new(330, 110, 940, 764);
    private static readonly UiRect Done = new(Card.CenterX - 150, Card.Bottom - 66, 300, 42);
    private static readonly UiRect Marks = new(Card.X + 34, Card.Y + 108, 562, 412);
    private static readonly UiRect Result = new(Marks.Right + 18, Marks.Y, Card.Right - 34 - Marks.Right - 18, Marks.H);
    private static readonly UiRect Remark = new(Card.X + 34, Marks.Bottom + 18, Card.W - 68, 136);

    private static readonly Color RedPen = new(186, 44, 40);
    private static readonly Color Pencil = new(122, 104, 92);
    private static readonly Color Gold = new(176, 112, 14);

    private readonly UiSkin _skin;
    private float _openedAt;
    private float _drawnAt = float.NegativeInfinity;

    public ReportCardScreen(UiSkin skin) => _skin = skin;

    /// <summary>Whether the player is done reading.</summary>
    public bool Update(KeyboardState keys, KeyboardState prevKeys, bool clicked, Point mouse)
    {
        if (_drawnAt - _openedAt < SettleSeconds) return false;
        var done = clicked && Done.Contains(mouse.X, mouse.Y) || new[] { Keys.Space, Keys.Enter, Keys.Escape }.Any(k => keys.IsKeyDown(k) && prevKeys.IsKeyUp(k));
        if (done) _openedAt = _drawnAt;
        return done;
    }

    public void Draw(GameState state, ReportView view, int mouseX, int mouseY, float time)
    {
        if (time < _drawnAt || time - _drawnAt > 0.25f) _openedAt = time;
        _drawnAt = time;

        var card = AcademicRecordSystem.CardFor(state, view);
        var pencil = view == ReportView.Preview;
        _skin.Dim(0.5f);
        _skin.TalkFrame(Card);

        var title = pencil ? $"Term {card.Term} So Far" : $"Term {card.Term} Report Card";
        var plate = new UiRect(Card.CenterX - 230, Card.Y - 26, 460, 56);
        _skin.WoodPlate(plate);
        _skin.Text(title, plate.CenterX - UiSkin.TextWidth(title, 2) / 2, plate.Y + 18, 2, UiSkin.Cream, outline: true);

        var names = string.Join(" & ", state.Players.Select(p => p.Name));
        Head(names, Card.X + 38, Card.Y + 46, UiSkin.Ink);
        Note("Willow Creek Boarding High, Homeroom 2B", Card.X + 38, Card.Y + 74, UiSkin.WoodDark);
        var date = pencil ? $"Day {card.DayNumber}" : $"Week ending day {card.DayNumber}";
        Note(date, Card.Right - 38 - date.Length * NoteAdvance, Card.Y + 48, UiSkin.WoodDark);
        const string teacher = "Teacher: Ms. Mercer";
        Note(teacher, Card.Right - 38 - teacher.Length * NoteAdvance, Card.Y + 74, UiSkin.WoodDark);

        DrawMarks(card, pencil);
        DrawResult(state, card, pencil);
        DrawRemark(card, view);
        _skin.Button(Done, pencil ? "Back to Work" : "Keep It Safe", true, Done.Contains(mouseX, mouseY), false);
        const string hint = "[Space]";
        Note(hint, Done.Right + 14, Done.Y + 13, UiSkin.WoodDark);
    }

    private void DrawMarks(ReportCard card, bool pencil)
    {
        _skin.ParchmentPanel(Marks);
        var subjects = Enum.GetValues<SubjectId>();
        var rowHeight = (Marks.H - 12) / subjects.Length;
        for (var i = 0; i < subjects.Length; i++)
        {
            var (subject, score) = (subjects[i], card.Scores.GetValueOrDefault(subjects[i], AcademicRecordSystem.StartingScore));
            var y = Marks.Y + 12 + i * rowHeight;
            if (i > 0) _skin.Fill(Marks.X + 16, y - 4, Marks.W - 32, 1, UiSkin.WoodDark * 0.35f);
            _skin.SkillIcon(IconOf(subject), Marks.X + 18, y + 8, 32);
            Head(AcademicRecordSystem.Label(subject), Marks.X + 62, y + 6, UiSkin.Ink);
            _skin.ColorBar(Marks.X + 62, y + 32, 360, 14, score / AcademicRecordSystem.MaxScore, ColorOf(score));
            Note($"{score:0}", Marks.X + 432, y + 30, UiSkin.WoodDark);
            Note(AcademicRecordSystem.CommentOn(subject, score), Marks.X + 62, y + 60, UiSkin.WoodDark);
            _skin.Text(AcademicRecordSystem.LetterFor(score), Marks.Right - 88, y + 14, 4, pencil ? Pencil : RedPen);
        }
    }

    private void DrawResult(GameState state, ReportCard card, bool pencil)
    {
        _skin.ParchmentPanel(Result);
        const string average = "Grade Average";
        Head(average, Result.CenterX - average.Length * HeadAdvance / 2, Result.Y + 16, UiSkin.Ink);
        DrawAverage($"{card.Gpa:0.0}", pencil ? Pencil : RedPen);
        DrawStamp(card, pencil);

        var y = Result.Y + 192;
        Head(pencil ? "On Sunday it would bring" : "What it brings you", Result.X + 14, y, UiSkin.Ink);
        y += 28;
        foreach (var perk in AcademicRecordSystem.PerksOf(card.Honor))
        {
            _skin.Fill(Result.X + 17, y + 6, 6, 6, Gold);
            foreach (var line in Lines(perk, (Result.W - 44) / NoteAdvance))
            {
                Note(line, Result.X + 32, y, UiSkin.WoodDark);
                y += NoteLine;
            }
            y += 4;
        }
    }

    /// <summary>The big number. Its point sits close to both digits, which the letters of the skin don't do by themselves.</summary>
    private void DrawAverage(string gpa, Color ink)
    {
        const int scale = 6;
        var digit = UiSkin.TextWidth("0", scale);
        var x = Result.CenterX - (digit * 5 / 2 + scale) / 2;
        _skin.Text(gpa[..1], x, Result.Y + 46, scale, ink);
        _skin.Text(gpa[1..2], x + digit + scale, Result.Y + 46, scale, ink);
        _skin.Text(gpa[2..], x + digit * 3 / 2 + 2 * scale, Result.Y + 46, scale, ink);
    }

    /// <summary>Two inked borders with the standing between them. The Dean's List gets a star at each end.</summary>
    private void DrawStamp(ReportCard card, bool pencil)
    {
        var ink = pencil ? Pencil : card.Honor switch
        {
            HonorTier.DeansList => Gold,
            HonorTier.HonorRoll => UiSkin.Confirm,
            HonorTier.GoodStanding => new Color(44, 92, 142),
            _ => UiSkin.WoodDark
        };
        var label = AcademicRecordSystem.Label(card.Honor).ToUpperInvariant();
        var stars = card.Honor == HonorTier.DeansList;
        var w = UiSkin.TextWidth(label, 2) + (stars ? 84 : 32);
        var box = new UiRect(Result.CenterX - w / 2, Result.Y + 122, w, 46);
        for (var i = 0; i < 3; i++) _skin.Stroke(box.Inset(i), ink);
        _skin.Stroke(box.Inset(6), ink);
        _skin.Text(label, box.CenterX - UiSkin.TextWidth(label, 2) / 2, box.Y + 14, 2, ink);
        if (!stars) return;
        _skin.GoldStar(box.X + 11, box.Y + 14, 2);
        _skin.GoldStar(box.Right - 29, box.Y + 14, 2);
    }

    private void DrawRemark(ReportCard card, ReportView view)
    {
        _skin.ParchmentPanel(Remark);
        var frame = new UiRect(Remark.X + 16, Remark.Y + 12, 104, 112);
        _skin.Fill(frame, new Color(226, 186, 132));
        _skin.Face(new CastLook(CastSheet.Act1, 3), frame.X + 4, frame.Y + 4, 3);
        _skin.Stroke(frame, UiSkin.WoodDark);
        var y = Remark.Y + 16;
        foreach (var line in Lines(AcademicRecordSystem.RemarkOn(card, view), (Remark.W - 176) / HeadAdvance))
        {
            Head(line, Remark.X + 142, y, UiSkin.Ink);
            y += 26;
        }
        _skin.Text("- E. Mercer", Remark.X + 142, y + 6, 2, view == ReportView.Preview ? Pencil : RedPen);
    }

    private static List<string> Lines(string text, int room)
    {
        List<string> lines = [""];
        foreach (var word in text.Split(' '))
        {
            if (lines[^1].Length > 0 && lines[^1].Length + 1 + word.Length > room) lines.Add(word);
            else lines[^1] = lines[^1].Length == 0 ? word : $"{lines[^1]} {word}";
        }
        return lines;
    }

    private void Head(string text, int x, int y, Color color) => _skin.Body(text, x, y, HeadPx, HeadAdvance, color);

    private void Note(string text, int x, int y, Color color) => _skin.Body(text, x, y, NotePx, NoteAdvance, color);

    internal static SkillId IconOf(SubjectId subject) => subject switch
    {
        SubjectId.Homeroom => SkillId.Academics,
        SubjectId.Agriculture => SkillId.Investigation,
        SubjectId.Music => SkillId.Charm,
        SubjectId.Conduct => SkillId.Combat,
        _ => throw new ArgumentOutOfRangeException(nameof(subject), subject, null)
    };

    private static Color ColorOf(float score) => score switch
    {
        >= 87f => new Color(92, 156, 70),
        >= 70f => new Color(214, 158, 54),
        _ => new Color(200, 88, 62)
    };
}
