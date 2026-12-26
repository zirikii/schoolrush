using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Runs the parts of the game that depend on the operating system, in the real window, and reports what works:
/// drawing, the lighting, window modes, the mouse, sound, the save folder and a LAN room on this computer. Started with
/// <c>--self-check &lt;folder&gt;</c>, which leaves screenshots and <c>self-check.json</c> there. The process
/// exits with 1 if anything failed. It never touches the player's settings or saves.
/// </summary>
public sealed class SelfCheck(string folder, GameWindow window, DisplayWindow display, AudioBank audio, GameSettings settings, Func<string, IEnumerable<SelfCheck.Check>> checkLighting)
{
    /// <summary>Long enough for a window to finish animating between modes.</summary>
    private const float Settle = 2.5f;
    /// <summary>The guest looks for a beacon for 12 seconds before it tries this computer.</summary>
    private const float LanTimeout = 20f;
    private const string LanCode = "TEST";
    /// <summary>The title screen has over 450 colours at any size. A blank or broken picture has a handful.</summary>
    private const int EnoughColours = 250;

    private enum Step { Windowed, FullScreen, WindowedAgain, Resized, Lighting, Lan, Done }

    private readonly List<Check> _checks = [];
    private readonly HashSet<Step> _shot = [];
    private Step _step;
    private float _held;
    private bool _shotDue;
    private (int W, int H) _startSize;
    private (int W, int H) _chosenSize;
    private LanLink? _host;
    private LanLink? _guest;
    private bool _greeted;

    public sealed record Check(string Name, bool Ok, string Detail);

    /// <summary>Call once a frame. Returns true when the checks are over and the game should close.</summary>
    public bool Update(float dt)
    {
        _held += dt;
        switch (_step)
        {
            case Step.Windowed:
                // Set every frame, because the window may still be moving into place.
                Mouse.SetPosition(window.ClientBounds.Width / 2, window.ClientBounds.Height / 2);
                if (_held < Settle || _shotDue) break;
                _startSize = Size;
                CheckMouse();
                Next(display.ToggleFullscreen);
                break;
            case Step.FullScreen:
                if (_held < Settle || _shotDue) break;
                Add("Full screen", settings.Fullscreen && display.View is var v && v.WindowW >= _startSize.W && v.WindowH >= _startSize.H, Describe());
                Next(display.ToggleFullscreen);
                break;
            case Step.WindowedAgain:
                if (_held < Settle || _shotDue) break;
                Add("Back to a window", Size == _startSize, $"{Describe()}, started at {_startSize.W}x{_startSize.H}");
                Next(() =>
                {
                    display.StepSize(-1);
                    _chosenSize = (settings.WindowWidth, settings.WindowHeight);
                });
                break;
            case Step.Resized:
                if (_held < Settle || _shotDue) break;
                Add("Change window size", Size == _chosenSize, _chosenSize == _startSize ? $"{Describe()}, the only size that fits this screen" : Describe());
                Next(() => { });
                break;
            case Step.Lighting:
                foreach (var check in checkLighting(folder)) Add(check.Name, check.Ok, check.Detail);
                Next(StartLan);
                break;
            case Step.Lan:
                if (!LanFinished()) break;
                CheckSound();
                CheckSaveFolder();
                WriteReport();
                Next(() => { });
                break;
            case Step.Done:
                return true;
            default:
                throw new ArgumentOutOfRangeException(nameof(_step), _step, null);
        }
        if (_held >= Settle * 0.8f && _step < Step.Lighting && _shot.Add(_step)) _shotDue = true;
        return false;
    }

    /// <summary>Call after the frame is drawn.</summary>
    public void AfterDraw(GraphicsDevice device)
    {
        if (!_shotDue) return;
        _shotDue = false;
        var file = $"{(int)_step + 1}-{_step.ToString().ToLowerInvariant()}.png";
        var colours = Screenshot.Save(device, Path.Combine(folder, file)).Distinct().Take(EnoughColours).Count();
        Add($"Draws ({_step})", colours >= EnoughColours, $"{file}, {Describe()}, {(colours >= EnoughColours ? $"{EnoughColours}+" : colours)} colours, {SdlNative.GlString(SdlNative.GlRenderer)}, OpenGL {SdlNative.GlString(SdlNative.GlVersion)}");
    }

    private (int W, int H) Size => (window.ClientBounds.Width, window.ClientBounds.Height);

    private string Describe() => $"window {Size.W}x{Size.H}, drawn at {display.View.WindowW}x{display.View.WindowH}";

    private void Add(string name, bool ok, string detail)
    {
        _checks.Add(new Check(name, ok, detail));
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}: {detail}");
    }

    private void Next(Action start)
    {
        _step++;
        _held = 0f;
        start();
    }

    private void CheckMouse()
    {
        if (SdlNative.VideoDriver == "wayland")
        {
            Add("Mouse lines up with the picture", true, "not checked, because Wayland does not let a program move the pointer");
            return;
        }
        var mouse = Mouse.GetState();
        var (x, y) = display.View.ToCanvas(mouse.X, mouse.Y);
        var ok = Math.Abs(x - HudLayout.DesignWidth / 2) <= 3 && Math.Abs(y - HudLayout.DesignHeight / 2) <= 3;
        Add("Mouse lines up with the picture", ok, $"the middle of the window is canvas point {x},{y}");
    }

    private void StartLan()
    {
        _host = new LanLink(host: true, LanCode);
        _host.Start();
        _guest = new LanLink(host: false, LanCode);
        _guest.Start();
    }

    private bool LanFinished()
    {
        var (host, guest) = (_host!, _guest!);
        if (host.Connected && guest.Connected && !_greeted)
        {
            guest.Send(new NetMessage { Type = "hello", Name = "Sam" });
            _greeted = true;
        }
        var heard = _greeted && host.Drain().Any(m => m is { Type: "hello", Name: "Sam" });
        if (!heard && _held < LanTimeout) return false;
        Add("LAN room", heard && guest.BeaconFrom != null, heard ? $"joined after {_held:0.0}s, beacon from {guest.BeaconFrom?.ToString() ?? $"nowhere ({host.BeaconReport})"}" : $"host: {host.Status}, guest: {guest.Status}");
        guest.Dispose();
        host.Dispose();
        return true;
    }

    private void CheckSound()
    {
        var (loaded, expected) = audio.ClipCount;
        Add("Sound", audio.DeviceError == null && loaded == expected, audio.DeviceError ?? $"{loaded} of {expected} clips loaded");
    }

    private void CheckSaveFolder()
    {
        var path = Path.Combine(UserData.Folder, "saves", $"self-check-{Guid.NewGuid():N}.json");
        try
        {
            var ok = Path.IsPathFullyQualified(path) && SaveSystem.Save(RpgSimulation.CreateNewCampaign(), path) && SaveSystem.Load(path) != null;
            Add("Save and load", ok, UserData.Folder);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private void WriteReport()
    {
        var failed = _checks.Count(c => !c.Ok);
        var report = new
        {
            System = RuntimeInformation.OSDescription,
            Runtime = RuntimeInformation.RuntimeIdentifier,
            VideoDriver = SdlNative.VideoDriver,
            Passed = failed == 0,
            Checks = _checks
        };
        File.WriteAllText(Path.Combine(folder, "self-check.json"), JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"Self-check on {report.System} ({report.Runtime}, {report.VideoDriver}): {(failed == 0 ? "everything works" : $"{failed} failed")}");
        if (failed > 0) Environment.ExitCode = 1;
    }
}
