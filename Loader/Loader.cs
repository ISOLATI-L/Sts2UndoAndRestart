using System.Reflection;
using System.Runtime.Loader;
using MegaCrit.Sts2.Core.Debug;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace UndoAndRestartLoader;

/// <summary>
/// The game loads only UndoAndRestart.dll from the mod folder. This loader picks
/// the full build made for the running game and loads only that one:
/// UndoAndRestart.Beta.dll for game 0.113 and later, UndoAndRestart.Main.dll
/// for older (main branch) games. The two builds are compiled against different
/// game versions and must never both be loaded, since each patches the game.
/// Only sts2 types that exist unchanged in both game versions are used here.
/// </summary>
[ModInitializer(nameof(Initialize))]
public static class Loader
{
    private const string BetaBuild = "UndoAndRestart.Beta.dll";
    private const string MainBuild = "UndoAndRestart.Main.dll";
    private static readonly Version FirstBetaGame = new(0, 113);
    private static readonly Logger Logger = new("UndoAndRestart", LogType.Generic);
    private static bool _loaded;

    public static void Initialize()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        string? gameVersion = ReadGameVersion();
        bool beta = UsesBetaBuild(gameVersion);
        string folder = Path.GetDirectoryName(typeof(Loader).Assembly.Location)!;
        string path = Path.Combine(folder, beta ? BetaBuild : MainBuild);
        if (!File.Exists(path))
        {
            Logger.Error($"Undo And Restart build {Path.GetFileName(path)} for game {gameVersion ?? "unknown"} is missing; reinstall the mod.");
            return;
        }

        Logger.Info($"Game {gameVersion ?? "unknown"}: loading {Path.GetFileName(path)}.");
        AssemblyLoadContext context = AssemblyLoadContext.GetLoadContext(typeof(Loader).Assembly) ?? AssemblyLoadContext.Default;
        Assembly build = context.LoadFromAssemblyPath(path);
        foreach (Type type in build.GetTypes())
        {
            if (type.GetCustomAttribute<ModInitializerAttribute>() is { } initializer)
            {
                type.GetMethod(initializer.initializerMethod, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)!
                    .Invoke(null, null);
            }
        }
    }

    private static string? ReadGameVersion()
    {
        try
        {
            return ReleaseInfoManager.Instance.ReleaseInfo?.Version;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Could not read the game version: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// "v0.114.0" style versions; without one, the Fool's arrow type (new in 0.113)
    /// tells the builds apart.
    /// </summary>
    private static bool UsesBetaBuild(string? gameVersion)
    {
        string[] parts = (gameVersion ?? "").TrimStart('v', 'V').Split('.');
        if (parts.Length >= 2 && int.TryParse(parts[0], out int major) && int.TryParse(parts[1], out int minor))
        {
            return new Version(major, minor) >= FirstBetaGame;
        }

        return typeof(ReleaseInfoManager).Assembly.GetType("MegaCrit.Sts2.Core.Entities.FoolArrows.ArrowSlot") != null;
    }
}
