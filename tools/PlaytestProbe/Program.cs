using SchoolRush.Core;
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
    case ["saves", var folder, .. var answer] when answer is [] or ["1" or "2" or "3"]:
        var saves = CheckpointSaves.Write(folder, new StoryChoices(answer is [var number] ? int.Parse(number) - 1 : 0));
        Console.WriteLine($"Wrote {saves.Count} checkpoints to {Path.GetFullPath(folder)}. Its README.md says how to open them.");
        return 0;
    case ["shots", var folder]:
        Directory.CreateDirectory(folder);
        using (var shots = new ShotProbe(folder)) shots.Run();
        return 0;
    case ["upgrades", var folder]:
        Directory.CreateDirectory(folder);
        using (var upgrades = new UpgradesProbe(folder)) upgrades.Run();
        return 0;
    case ["story", var folder, .. var size]:
        Directory.CreateDirectory(folder);
        var (width, height) = size is [var w, var h] ? (int.Parse(w), int.Parse(h)) : (1600, 960);
        using (var story = new StoryProbe(folder, width, height)) story.Run();
        return 0;
    case ["film", var file, var part, var parts]:
        using (var film = new FilmProbe(file, int.Parse(part), int.Parse(parts))) film.Run();
        return 0;
    case ["walk", var film, .. [] or ["cozy"]]:
        using (var walk = new WalkthroughProbe(film, cozyOnly: args.Length > 2)) walk.Run();
        return 0;
    default:
        Console.Error.WriteLine("Usage: PlaytestProbe fights [rounds] | campaign [runs] | saves <folder> [answer 1-3] | shots <folder> | upgrades <folder> | story <folder> [width height] | walk <file.mp4> [cozy] | film <file.mp4> <part> <parts>");
        return 1;
}
