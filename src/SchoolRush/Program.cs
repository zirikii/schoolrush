using SchoolRush;
using SchoolRush.Core;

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
    return Environment.ExitCode;
}
catch (PlaytestException problem)
{
    Console.Error.WriteLine(problem.Message);
    return 1;
}
