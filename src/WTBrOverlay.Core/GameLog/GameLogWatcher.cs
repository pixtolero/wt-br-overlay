using System.Text;
using System.Text.RegularExpressions;

namespace WTBrOverlay.Core.GameLog;

/// <summary>
/// Tails the War Thunder game.log and extracts "player -> vehicle" matches
/// with configurable regular expressions. The default patterns are
/// experimental: verify them against your own game.log and adjust them in
/// the settings file if needed.
/// </summary>
public sealed class GameLogWatcher : IDisposable
{
    public static readonly string[] DefaultPatterns =
    {
        @"user '(?<actor>[^']{1,64})'.{0,120}?vehicle '(?<vehicle>[A-Za-z]{2,8}_[A-Za-z0-9_\-]{1,80})'",
    };

    private readonly string _path;
    private readonly List<Regex> _patterns;
    private const int MaxSampleLines = 200;

    private readonly object _gate = new();
    private readonly StringBuilder _pending = new();
    private long _offset;
    private bool _primed;

    /// <summary>Rolling sample of the last lines read, for pattern tuning.</summary>
    public List<string> RecentLines { get; } = new();

    public event Action<string, string>? VehicleResolved;

    public GameLogWatcher(string path, IEnumerable<string> patterns)
    {
        _path = path;
        _patterns = patterns
            .Select(Compile)
            .Where(r => r is not null)
            .Cast<Regex>()
            .ToList();
    }

    private static Regex? Compile(string pattern)
    {
        try
        {
            return new Regex(pattern, RegexOptions.Compiled | RegexOptions.CultureInvariant);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    public void Poll()
    {
        lock (_gate)
        {
            if (!File.Exists(_path))
            {
                return;
            }

            try
            {
                using var fs = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                if (!_primed)
                {
                    _offset = fs.Length;
                    _primed = true;
                    return;
                }

                if (fs.Length < _offset)
                {
                    _offset = 0;
                    _pending.Clear();
                }

                if (fs.Length == _offset)
                {
                    return;
                }

                fs.Seek(_offset, SeekOrigin.Begin);
                using var ms = new MemoryStream();
                fs.CopyTo(ms);
                _offset = fs.Position;

                var raw = _pending.ToString() + Encoding.UTF8.GetString(ms.ToArray());
                var lines = raw.Split('\n');
                _pending.Clear();
                _pending.Append(lines[^1]);
                for (var i = 0; i < lines.Length - 1; i++)
                {
                    HandleLine(lines[i].TrimEnd('\r'));
                }
            }
            catch (IOException)
            {
            }
        }
    }

    private void HandleLine(string line)
    {
        if (RecentLines.Count >= MaxSampleLines)
        {
            RecentLines.RemoveAt(0);
        }

        RecentLines.Add(line);

        foreach (var rx in _patterns)
        {
            var m = rx.Match(line);
            if (!m.Success)
            {
                continue;
            }

            var actor = m.Groups["actor"].Value.Trim();
            var vehicle = m.Groups["vehicle"].Value.Trim();
            if (actor.Length > 0 && vehicle.Length > 0)
            {
                VehicleResolved?.Invoke(actor, vehicle);
            }

            return;
        }
    }

    public void Dispose() => VehicleResolved = null;
}
