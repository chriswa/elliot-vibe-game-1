using Game1.ArtGen;
using Game1.Defs;

// Regenerates every image in Assets/ from code. Safe to run at any time — output is a pure
// function of Game1.Defs plus the drawing code here, so it is byte-for-byte reproducible.
//
//   dotnet run --project tools/ArtGen [repoRoot]

// --preview <dir> renders inspection sheets instead of writing assets.
if (args.Length >= 2 && args[0] == "--preview")
{
    Preview.Generate(args[1]);
    return 0;
}

string root = args.Length > 0 ? args[0] : FindRepoRoot();
string assets = Path.Combine(root, "Assets");

var (sprites, width, height) = AtlasSheet.Generate(Path.Combine(assets, "atlas.png"));

Console.WriteLine($"Assets/atlas.png  {width}x{height} px, {Atlas.Columns}x{Atlas.Rows} cells");
Console.WriteLine($"  {sprites} sprites: {string.Join(", ", Atlas.All)}");
return 0;

// Walks up from the build output until it finds the game project, so the tool works no
// matter which directory it is invoked from.
static string FindRepoRoot()
{
    foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
    {
        var dir = new DirectoryInfo(start);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Game1.csproj"))) return dir.FullName;
            dir = dir.Parent;
        }
    }
    throw new DirectoryNotFoundException("could not locate Game1.csproj above the working directory");
}
