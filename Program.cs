using System;

// Entry point. Every headless mode is selected by an environment variable rather than an
// argument, so `dotnet run` stays the way to play and the tools in tools/ can set one
// variable without fighting `--` argument forwarding. See src/App/Dev.cs for the rest.

// Headless invariant checks (no window, no graphics device). See src/App/SelfTest.cs.
if (Environment.GetEnvironmentVariable("GAME_SELFTEST") == "1")
    return Game1.App.SelfTest.Run();

// Plays a whole run unattended and checks it ends properly. See src/App/SoakGame.cs.
if (Environment.GetEnvironmentVariable("GAME_SOAK") == "1")
{
    using var soak = new Game1.App.SoakGame();
    soak.RunOneFrame();
    return soak.ExitCode;
}

// Headless render benchmark across a sweep of zoom levels. See src/App/BenchGame.cs.
if (Environment.GetEnvironmentVariable("GAME_BENCH") == "1")
{
    int frames = int.TryParse(Environment.GetEnvironmentVariable("GAME_BENCH_FRAMES"), out var f) ? f : 60;
    using var bench = new Game1.App.BenchGame(frames);
    bench.RunOneFrame();
    return 0;
}

// Headless screenshot: render one frame to a PNG off-screen. See src/App/ScreenshotGame.cs.
var shotPath = Environment.GetEnvironmentVariable("GAME_SCREENSHOT");
if (!string.IsNullOrEmpty(shotPath))
{
    int warmup = int.TryParse(Environment.GetEnvironmentVariable("GAME_WARMUP"), out var w) ? w : 30;
    using var shot = new Game1.App.ScreenshotGame(shotPath, warmup);
    shot.RunOneFrame(); // NOT Run(): avoids RunLoop()'s window Show, so nothing appears
    return 0;
}

using var game = new Game1.App.MainGame();
game.Run();
return 0;
