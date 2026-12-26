using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Xna.Framework.Graphics;

namespace SchoolRush;

/// <summary>
/// Films what the game draws by handing every picture to ffmpeg. Nothing has to capture the screen, so it works the same on
/// Windows, Ubuntu and macOS, and with no screen or speakers at all.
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

    /// <summary>What the film sounds like.</summary>
    public SoundMixer Sound { get; } = new(Path.Combine(ContentBank.ContentRoot, "audio"));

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
        Console.WriteLine(_ffmpeg.ExitCode == 0 && AddSound() ? $"Recorded {_path}" : $"ffmpeg could not finish {_path}.");
        _ffmpeg.Dispose();
        _ffmpeg = null;
    }

    private bool AddSound()
    {
        var (sound, whole) = (Path.ChangeExtension(_path, ".sound.wav"), Path.ChangeExtension(_path, ".whole" + Path.GetExtension(_path)));
        Sound.Save(sound);
        using var mux = Process.Start(new ProcessStartInfo("ffmpeg", ["-loglevel", "error", "-y", "-i", _path, "-i", sound, "-c:v", "copy", "-c:a", "aac", "-b:a", "160k", "-shortest", "-movflags", "+faststart", whole]) { UseShellExecute = false })!;
        mux.WaitForExit();
        File.Delete(sound);
        if (mux.ExitCode != 0) return false;
        File.Move(whole, _path, overwrite: true);
        return true;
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
