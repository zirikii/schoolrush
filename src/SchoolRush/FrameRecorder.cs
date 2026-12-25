using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Xna.Framework.Graphics;

namespace SchoolRush;

/// <summary>
/// Films what the game draws by handing every picture to ffmpeg. Nothing has to capture the screen, so it works the same on
/// Windows, Ubuntu and macOS, and with no screen at all. The film has no sound.
/// </summary>
public sealed class FrameRecorder : IDisposable
{
    /// <summary>The game time one update covers while filming.</summary>
    public const float StepSeconds = 1f / 60f;

    private const int FramesPerSecond = 30;

    private readonly string _path;
    private Process? _ffmpeg;
    private byte[] _pixels = [];
    private float _due;

    public FrameRecorder(string path)
    {
        _path = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
    }

    public void Advance(float dt) => _due += dt * FramesPerSecond;

    /// <summary>Adds the picture on screen, as often as the time that has passed asks for.</summary>
    public void Film(GraphicsDevice device)
    {
        // A little slack, because sixty sixtieths do not quite add up to one.
        const float slack = 0.001f;
        if (_due < 1f - slack) return;
        var screen = device.PresentationParameters;
        var size = screen.BackBufferWidth * screen.BackBufferHeight * 4;
        if (_ffmpeg == null)
        {
            _ffmpeg = Start(screen.BackBufferWidth, screen.BackBufferHeight);
            _pixels = new byte[size];
        }
        if (size != _pixels.Length) throw new PlaytestException("The window changed size during the recording.");
        device.GetBackBufferData(_pixels);
        try
        {
            for (; _due >= 1f - slack; _due -= 1f) _ffmpeg.StandardInput.BaseStream.Write(_pixels);
        }
        catch (IOException)
        {
            throw new PlaytestException($"ffmpeg stopped while recording to {_path}.");
        }
    }

    public void Dispose()
    {
        if (_ffmpeg == null) return;
        try
        {
            _ffmpeg.StandardInput.Close();
        }
        catch (IOException)
        {
            // It has already gone, and its exit code below says so.
        }
        _ffmpeg.WaitForExit();
        Console.WriteLine(_ffmpeg.ExitCode == 0 ? $"Recorded {_path}" : $"ffmpeg could not finish {_path}.");
        _ffmpeg.Dispose();
        _ffmpeg = null;
    }

    private Process Start(int width, int height)
    {
        string[] arguments =
        [
            "-loglevel", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgba", "-s", $"{width}x{height}", "-r", $"{FramesPerSecond}", "-i", "-",
            // The usual players need even sizes and this pixel format.
            "-vf", "crop=trunc(iw/2)*2:trunc(ih/2)*2", "-c:v", "libx264", "-preset", "veryfast", "-crf", "20", "-pix_fmt", "yuv420p", "-movflags", "+faststart", _path
        ];
        try
        {
            return Process.Start(new ProcessStartInfo("ffmpeg", arguments) { RedirectStandardInput = true, UseShellExecute = false })!;
        }
        catch (Win32Exception)
        {
            throw new PlaytestException("Recording needs ffmpeg. Install it with \"winget install ffmpeg\" on Windows, \"sudo apt install ffmpeg\" on Ubuntu or \"brew install ffmpeg\" on macOS.");
        }
    }
}
