using SchoolRush;

if (OperatingSystem.IsLinux() && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ALSOFT_DRIVERS")))
{
    Environment.SetEnvironmentVariable("ALSOFT_DRIVERS", "pulse,alsa,pipewire,null");
}

var options = LaunchOptions.Parse(args);
using var game = new SchoolRushGame(options);
game.Run();
