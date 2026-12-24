using SchoolRush;
using SchoolRush.Core;

if (OperatingSystem.IsLinux() && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ALSOFT_DRIVERS")))
{
    Environment.SetEnvironmentVariable("ALSOFT_DRIVERS", "pulse,alsa,pipewire,null");
}

var options = LaunchOptions.Parse(args);
if (options.ShowHelp)
{
    Console.WriteLine(LaunchOptions.Usage);
    return 0;
}
try
{
    using var game = new SchoolRushGame(options);
    game.Run();
    return 0;
}
catch (PlaytestException problem)
{
    Console.Error.WriteLine(problem.Message);
    return 1;
}
