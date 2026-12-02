using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LotusDesktopPet.Animation;

/// <summary>
/// Character-agnostic PNG sequence player synchronized to WPF's render loop.
/// Frames are decoded once and frozen so playback does not perform disk I/O.
/// </summary>
public sealed class FrameAnimationPlayer : IDisposable
{
    private readonly System.Windows.Controls.Image _target;
    private readonly Dictionary<string, BitmapImage[]> _cache = new(StringComparer.OrdinalIgnoreCase);
    private BitmapImage[] _frames = [];
    private bool _loop;
    private Action? _completed;
    private int _index;
    private bool _disposed;
    private TimeSpan _frameInterval = TimeSpan.FromMilliseconds(100);
    private TimeSpan _lastFrameTime;
    private bool _renderSubscribed;

    public FrameAnimationPlayer(System.Windows.Controls.Image target) => _target = target;

    public string? CurrentAnimation { get; private set; }
    public bool IsPlaying => _renderSubscribed;

    public bool Play(AnimationClip clip, string characterRoot, Action? completed = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var animationDirectory = Path.GetFullPath(Path.Combine(characterRoot, clip.Directory));
        var root = Path.GetFullPath(characterRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!animationDirectory.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !Directory.Exists(animationDirectory))
            return false;

        var paths = clip.Frames is { Count: > 0 }
            ? clip.Frames.Select(file => Path.GetFullPath(Path.Combine(animationDirectory, file)))
                .Where(path => path.StartsWith(root, StringComparison.OrdinalIgnoreCase) && File.Exists(path)).ToArray()
            : Directory.GetFiles(animationDirectory, clip.Pattern).OrderBy(ParseFrameNumber).ThenBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
        if (paths.Length == 0) return false;

        var cacheKey = string.Join("|", paths);
        if (!_cache.TryGetValue(cacheKey, out var frames))
        {
            frames = paths.Select(LoadBitmap).ToArray();
            _cache[cacheKey] = frames;
        }

        Stop();
        _frames = frames;
        _index = 0;
        _loop = clip.Loop;
        _completed = completed;
        CurrentAnimation = clip.Name;
        _frameInterval = TimeSpan.FromSeconds(1d / Math.Clamp(clip.FramesPerSecond, 1, 60));
        _lastFrameTime = Stopwatch.GetElapsedTime(0);
        _target.Source = _frames[0];
        CompositionTarget.Rendering += OnRendering;
        _renderSubscribed = true;
        return true;
    }

    public void Stop()
    {
        if (_renderSubscribed)
        {
            CompositionTarget.Rendering -= OnRendering;
            _renderSubscribed = false;
        }
        _completed = null;
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (_frames.Length == 0 || !_renderSubscribed) return;

        var now = Stopwatch.GetElapsedTime(0);
        var elapsed = now - _lastFrameTime;
        if (elapsed < _frameInterval) return;

        // Advance by the number of elapsed frame intervals to avoid accumulating timer drift.
        var steps = Math.Max(1, (int)(elapsed.Ticks / _frameInterval.Ticks));
        _lastFrameTime += TimeSpan.FromTicks(_frameInterval.Ticks * steps);

        var next = _index + steps;
        if (next >= _frames.Length)
        {
            if (_loop)
                next %= _frames.Length;
            else
            {
                _index = _frames.Length - 1;
                _target.Source = _frames[_index];
                var callback = _completed;
                Stop();
                callback?.Invoke();
                return;
            }
        }

        _index = next;
        _target.Source = _frames[_index];
    }

    private static BitmapImage LoadBitmap(string path)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
        image.UriSource = new Uri(path, UriKind.Absolute);
        image.EndInit();
        image.Freeze();
        return image;
    }

    private static int ParseFrameNumber(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        var digits = new string(name.Reverse().TakeWhile(char.IsDigit).Reverse().ToArray());
        return int.TryParse(digits, out var value) ? value : int.MaxValue;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
        _cache.Clear();
        _frames = [];
        _target.Source = null;
    }
}
