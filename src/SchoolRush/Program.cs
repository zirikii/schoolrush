using SchoolRush;

var options = LaunchOptions.Parse(args);
using var game = new SchoolRushGame(options);
game.Run();
