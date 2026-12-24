using SchoolRush.PlaytestProbe;

switch (args)
{
    case ["fights"]:
        FightProbe.Run(rounds: 300);
        return 0;
    case ["fights", var rounds] when int.TryParse(rounds, out var count) && count > 0:
        FightProbe.Run(count);
        return 0;
    case ["campaign", .. var many] when many.Length <= 1:
        return FightProbe.RunCampaign(many is [var n] ? int.Parse(n) : 3);
    case ["shots", var folder]:
        Directory.CreateDirectory(folder);
        using (var shots = new ShotProbe(folder)) shots.Run();
        return 0;
    case ["story", var folder, .. var size]:
        Directory.CreateDirectory(folder);
        var (width, height) = size is [var w, var h] ? (int.Parse(w), int.Parse(h)) : (1600, 960);
        using (var story = new StoryProbe(folder, width, height)) story.Run();
        return 0;
    default:
        Console.Error.WriteLine("Usage: PlaytestProbe fights [rounds] | campaign [runs] | shots <folder> | story <folder> [width height]");
        return 1;
}
