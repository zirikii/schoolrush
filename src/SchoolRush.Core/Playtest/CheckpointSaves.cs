namespace SchoolRush.Core;

/// <summary>
/// Writes a save for every stop of Act 1, with a file to double-click for each one on Windows, Ubuntu and macOS.
/// </summary>
public static class CheckpointSaves
{
    /// <summary>What to run on each system. The helper finds the game, and every checkpoint has a small file that calls it.</summary>
    private static readonly (string Folder, string Extension, string Helper, string HelperText, Func<string, string> Launcher)[] Systems =
    [
        ("windows", ".bat", "_open.bat", WindowsHelper.ReplaceLineEndings("\r\n"), save => $"@call \"%~dp0_open.bat\" \"%~dp0..\\saves\\{save}\"\r\n"),
        ("ubuntu", ".sh", "_open.sh", UnixHelper.ReplaceLineEndings("\n"), UnixLauncher),
        ("mac", ".command", "_open.sh", UnixHelper.ReplaceLineEndings("\n"), UnixLauncher)
    ];

    public static string FileName(Act1Sequence sequence, Act1Stop stop) =>
        $"{sequence.CodeOf(stop)}-{string.Concat(stop.Name.ToLowerInvariant().Where(c => c is ' ' || char.IsAsciiLetterOrDigit(c))).Replace(' ', '-')}";

    /// <summary>Writes everything into a folder and returns the saves' paths.</summary>
    public static IReadOnlyList<string> Write(string folder, StoryChoices choices)
    {
        var saves = Directory.CreateDirectory(Path.Combine(folder, "saves")).FullName;
        foreach (var system in Systems)
        {
            Directory.CreateDirectory(Path.Combine(folder, system.Folder));
            WriteScript(Path.Combine(folder, system.Folder, system.Helper), system.HelperText);
        }

        var written = new List<string>();
        foreach (var (sequence, stop) in Act1Sequences.Stops)
        {
            var name = FileName(sequence, stop);
            var path = Path.Combine(saves, name + ".json");
            if (!SaveSystem.Save(StoryRunner.JumpTo(stop, choices), path)) throw new IOException($"Could not write {path}.");
            foreach (var system in Systems) WriteScript(Path.Combine(folder, system.Folder, name + system.Extension), system.Launcher(name + ".json"));
            written.Add(path);
        }
        File.WriteAllText(Path.Combine(folder, "README.md"), Index(choices));
        return written;
    }

    private static string UnixLauncher(string save) => $"#!/bin/sh\nhere=$(cd \"$(dirname \"$0\")\" && pwd)\nexec sh \"$here/_open.sh\" \"$here/../saves/{save}\"\n";

    private static void WriteScript(string path, string text)
    {
        File.WriteAllText(path, text);
        if (OperatingSystem.IsWindows()) return;
        File.SetUnixFileMode(path, File.GetUnixFileMode(path) | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
    }

    private static string Index(StoryChoices choices)
    {
        var text = new StringWriter { NewLine = "\n" };
        text.WriteLine(
            $"""
            # School Rush checkpoints

            One save for every part of Act 1. Opening one starts the game in playtest mode, and never changes your own save.

            - Windows: double-click a file in `windows`.
            - Ubuntu: right-click a file in `ubuntu` and choose "Run as a Program", or run it from a terminal.
            - macOS: double-click a file in `mac`. If macOS blocks it, right-click it and choose Open.
            - Any system: `SchoolRush --dev --save saves/<name>.json`, or drop a save on the Windows game.

            The files look for the game in this folder and the folders above it, first a built game and then the source code.
            If yours is somewhere else, set `SCHOOLRUSH` to its full path.

            Every question on the way got its answer number {choices.Answer + 1}, and nobody trained with {StateDials.Name(choices.LeftOut)}.

            | Checkpoint | Part | File |
            |---|---|---|
            """.ReplaceLineEndings("\n"));
        foreach (var (sequence, stop) in Act1Sequences.Stops) text.WriteLine($"| {sequence.CodeOf(stop)} {stop.Name} | {sequence.Title} | `{FileName(sequence, stop)}` |");
        var missing = Act1Sequences.All.Where(s => !s.IsBuilt).Select(s => $"{s.Code} {s.Title}").ToArray();
        if (missing.Length > 0) text.Write($"\nNot built yet, so without a save: {string.Join(", ", missing)}.\n");
        return text.ToString();
    }

    private const string UnixHelper =
        """
        #!/bin/sh
        # Opens a save in School Rush: from $SCHOOLRUSH, or a built game or the source code in a folder above this one.
        save=$1
        if [ -n "$SCHOOLRUSH" ]; then exec "$SCHOOLRUSH" --dev --save "$save"; fi

        PATH="$PATH:$HOME/.dotnet:/usr/local/share/dotnet:/opt/homebrew/bin:/usr/local/bin"
        export PATH
        dir=$(cd "$(dirname "$0")" && pwd)
        while :; do
          for game in "$dir/SchoolRush" "$dir/SchoolRush/SchoolRush" "$dir/SchoolRush.app/Contents/MacOS/SchoolRush"; do
            if [ -f "$game" ] && [ -x "$game" ]; then exec "$game" --dev --save "$save"; fi
          done
          if [ -f "$dir/SchoolRush.sln" ]; then
            cd "$dir" || exit 1
            exec dotnet run --project src/SchoolRush -c Release -p:RestoreSources=https://api.nuget.org/v3/index.json -- --dev --save "$save"
          fi
          [ "$dir" = / ] && break
          dir=$(dirname "$dir")
        done
        game=/Applications/SchoolRush.app/Contents/MacOS/SchoolRush
        if [ -x "$game" ]; then exec "$game" --dev --save "$save"; fi
        echo "School Rush was not found. Set SCHOOLRUSH to the full path of the game and try again." >&2
        exit 1

        """;

    private const string WindowsHelper =
        """
        @echo off
        rem Opens a save in School Rush: from %SCHOOLRUSH%, or a built game or the source code in a folder above this one.
        setlocal
        set "save=%~f1"
        if defined SCHOOLRUSH (
          start "" "%SCHOOLRUSH%" --dev --save "%save%"
          exit /b
        )
        set "dir=%~dp0"
        :look
        for %%G in ("%dir%SchoolRush.exe" "%dir%SchoolRush\SchoolRush.exe") do if exist %%G (
          start "" %%G --dev --save "%save%"
          exit /b
        )
        if exist "%dir%SchoolRush.sln" (
          cd /d "%dir%"
          dotnet run --project src\SchoolRush -c Release -p:RestoreSources=https://api.nuget.org/v3/index.json -- --dev --save "%save%"
          if errorlevel 1 pause
          exit /b
        )
        for %%I in ("%dir%..") do set "up=%%~fI"
        if not "%up:~-1%"=="\" set "up=%up%\"
        if /i "%up%"=="%dir%" goto missing
        set "dir=%up%"
        goto look
        :missing
        echo School Rush was not found. Set SCHOOLRUSH to the full path of SchoolRush.exe and try again.
        pause
        exit /b 1

        """;
}
