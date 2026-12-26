using System.Globalization;

namespace SchoolRush.Core;

public enum GraphicsMode
{
    /// <summary>Lit when this computer can do that and still draw 60 frames a second, and classic when it can't.</summary>
    Auto,
    /// <summary>Lit by the sun and lamps however long that takes, where the driver can do it at all.</summary>
    Full,
    /// <summary>The art as it is painted, with no lighting. It suits old computers and ones without a graphics card.</summary>
    Classic
}

public sealed class LaunchOptions
{
    public const string Usage =
        """
        School Rush

          --mute                 start with the sound off
          --graphics <auto|full|classic>  auto lights the world only if that is fast enough, and classic never does
          --save <file>          open this save instead of your own (or drop a .json save on the game)
          --dev                  playtest mode: F9 opens the menu, F10 shows the physics
          --jump <code>          playtest mode, starting at a sequence such as 2.3, or one stop of it such as 2.3.2
          --answers <1|2|3>      the answer a jump gives to every question on the way
          --input <script>       playtest mode, played by a script (see tools/playtests)
          --record <file.mp4>    record what the game shows, and close it when the script ends (needs ffmpeg)
          --screenshots <folder> where F12 puts pictures in playtest mode
          --capture <folder>, --capture-slice2, --capture-combat, --capture-final   screenshot tours
          --capture-render <folder>  the same few places at the same time of day, to compare the picture between versions
          --self-check <folder>  check the window, sound, saves and LAN on this computer, and write a report
        """;

    public string? CaptureDir { get; init; }
    public string? CaptureSlice2Dir { get; init; }
    public string? CaptureCombatDir { get; init; }
    public string? CaptureFinalDir { get; init; }
    public string? CaptureRenderDir { get; init; }
    public string? SelfCheckDir { get; init; }
    public bool Mute { get; init; }
    public GraphicsMode Graphics { get; init; }
    public float CaptureViewScale { get; init; } = 1f;

    /// <summary>Turns on the playtest tools. Without it none of their keys do anything.</summary>
    public bool Dev { get; init; }

    /// <summary>A save to play instead of the player's own.</summary>
    public string? SavePath { get; init; }

    public string? Jump { get; init; }

    /// <summary>Which answer, counting from 0, a jump gives to every question.</summary>
    public int Answer { get; init; }

    public string? InputPath { get; init; }
    public string? RecordPath { get; init; }
    public string? ScreenshotDir { get; init; }
    public bool ShowHelp { get; init; }

    /// <summary>What could not be understood, for the player to read, or null.</summary>
    public string? Problem { get; init; }

    /// <summary>A session that must leave the player's own save and settings alone.</summary>
    public bool IsPlaytest => Dev || SavePath != null;

    public static LaunchOptions Parse(string[] args)
    {
        string? capture = null, captureSlice2 = null, captureCombat = null, captureFinal = null, captureRender = null, selfCheck = null;
        string? save = null, jump = null, input = null, record = null, screenshots = null, problem = null;
        var (mute, dev, help) = (false, false, false);
        var answer = 0;
        var viewScale = 1f;
        var graphics = GraphicsMode.Auto;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--capture" when i + 1 < args.Length: capture = args[++i]; break;
                case "--capture-slice2" when i + 1 < args.Length: captureSlice2 = args[++i]; break;
                case "--capture-combat" when i + 1 < args.Length: captureCombat = args[++i]; break;
                case "--capture-final" when i + 1 < args.Length: captureFinal = args[++i]; break;
                case "--capture-render" when i + 1 < args.Length: captureRender = args[++i]; break;
                case "--self-check" when i + 1 < args.Length: selfCheck = args[++i]; break;
                case "--view-scale" when i + 1 < args.Length:
                    if (float.TryParse(args[++i], NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
                        viewScale = Math.Clamp(parsed, 0.5f, 2f);
                    break;
                case "--graphics" when i + 1 < args.Length:
                    if (args[++i] is "auto" or "full" or "classic") graphics = args[i] switch { "auto" => GraphicsMode.Auto, "full" => GraphicsMode.Full, _ => GraphicsMode.Classic };
                    else problem = $"--graphics takes auto, full or classic, not \"{args[i]}\".";
                    break;
                case "--mute": mute = true; break;
                case "--dev": dev = true; break;
                case "--help" or "-h" or "/?": help = true; break;
                case "--save" when i + 1 < args.Length: save = args[++i]; break;
                case "--jump" when i + 1 < args.Length: jump = args[++i]; break;
                case "--input" when i + 1 < args.Length: input = args[++i]; break;
                case "--record" when i + 1 < args.Length: record = args[++i]; break;
                case "--screenshots" when i + 1 < args.Length: screenshots = args[++i]; break;
                case "--answers" when i + 1 < args.Length:
                    if (int.TryParse(args[++i], out var picked) && picked is >= 1 and <= 3) answer = picked - 1;
                    else problem = $"--answers takes 1, 2 or 3, not \"{args[i]}\".";
                    break;
                // A save dropped on the game, or opened with it, arrives as a bare path.
                case var file when file.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && !file.StartsWith('-'): save = file; break;
                // macOS adds this one when a game is opened from the Finder.
                case var added when added.StartsWith("-psn_"): break;
                case var other: problem = $"\"{other}\" is not an option, or it needs something after it."; break;
            }
        }
        if (jump != null && Act1Sequences.Find(jump) == null)
        {
            problem = $"There is no sequence \"{jump}\". They run from P.1 to 8.3.";
            jump = null;
        }
        return new LaunchOptions
        {
            CaptureDir = capture,
            CaptureSlice2Dir = captureSlice2,
            CaptureCombatDir = captureCombat,
            CaptureFinalDir = captureFinal,
            CaptureRenderDir = captureRender,
            SelfCheckDir = selfCheck,
            Mute = mute,
            Graphics = graphics,
            CaptureViewScale = viewScale,
            Dev = dev || jump != null || input != null,
            SavePath = save,
            Jump = jump,
            Answer = answer,
            InputPath = input,
            RecordPath = record,
            ScreenshotDir = screenshots,
            ShowHelp = help,
            Problem = problem
        };
    }
}
