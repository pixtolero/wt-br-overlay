using System.Text.RegularExpressions;
using WTBrOverlay.Core.GameLog;
using Xunit;

namespace WTBrOverlay.Core.Tests;

public class GameLogWatcherTests : IDisposable
{
    private readonly string _path;

    public GameLogWatcherTests()
    {
        _path = Path.Combine(Path.GetTempPath(), $"wtbr-log-{Guid.NewGuid():N}.log");
        File.WriteAllText(_path, "seed line\n");
    }

    public void Dispose()
    {
        try
        {
            File.Delete(_path);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public void Emits_event_for_matching_line()
    {
        using var watcher = new GameLogWatcher(_path, GameLogWatcher.DefaultPatterns);
        string? actor = null;
        string? vehicle = null;
        watcher.VehicleResolved += (a, v) =>
        {
            actor = a;
            vehicle = v;
        };

        watcher.Poll();
        File.AppendAllText(_path, "DEBUG: user 'Toto' with vehicle 'ussr_t_34_85' spawned\n");
        watcher.Poll();

        Assert.Equal("Toto", actor);
        Assert.Equal("ussr_t_34_85", vehicle);
    }

    [Fact]
    public void Does_not_emit_for_lines_without_vehicle()
    {
        using var watcher = new GameLogWatcher(_path, GameLogWatcher.DefaultPatterns);
        var raised = false;
        watcher.VehicleResolved += (_, _) => raised = true;

        watcher.Poll();
        File.AppendAllText(_path, "DEBUG: user 'Toto' joined the battle\n");
        watcher.Poll();

        Assert.False(raised);
        Assert.Contains(watcher.RecentLines, l => l.Contains("Toto"));
    }

    [Fact]
    public void Handles_file_truncation()
    {
        using var watcher = new GameLogWatcher(_path, GameLogWatcher.DefaultPatterns);
        string? vehicle = null;
        watcher.VehicleResolved += (_, v) => vehicle = v;

        watcher.Poll();
        File.WriteAllText(_path, "reset\n");
        File.AppendAllText(_path, "DEBUG: user 'Zoe' with vehicle 'us_m4a2_76_w' spawned\n");
        watcher.Poll();

        Assert.Equal("us_m4a2_76_w", vehicle);
    }

    [Fact]
    public void Default_patterns_match_expected_format()
    {
        var rx = new Regex(GameLogWatcher.DefaultPatterns[0]);
        var m = rx.Match("SOMETHING: user 'Jean [TAG]' at spawn with vehicle 'germ_pz_kpfw_tiger_h1' ok");

        Assert.True(m.Success);
        Assert.Equal("Jean [TAG]", m.Groups["actor"].Value);
        Assert.Equal("germ_pz_kpfw_tiger_h1", m.Groups["vehicle"].Value);
    }

    [Fact]
    public void Invalid_pattern_is_ignored()
    {
        using var watcher = new GameLogWatcher(_path, new[] { "(bad pattern" });

        var ex = Record.Exception(() => watcher.Poll());

        Assert.Null(ex);
    }
}
