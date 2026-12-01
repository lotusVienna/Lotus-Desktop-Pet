using WpfImage = System.Windows.Controls.Image;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace LotusDesktopPet.Animation;

/// <summary>Character-agnostic WPF PNG sequence player with deterministic manifest ordering.</summary>
public sealed class FrameAnimationPlayer : IDisposable
{
    private readonly WpfImage _target;
    private readonly DispatcherTimer _timer;
    private readonly Dictionary<string, BitmapImage[]> _cache = new(StringComparer.OrdinalIgnoreCase);
    private BitmapImage[] _frames = [];
    private bool _loop;
    private Action? _completed;
    private int _index;
    private bool _disposed;

    public FrameAnimationPlayer(WpfImage target)
    {
        _target = target;
        _timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(125) };
        _timer.Tick += OnTick;
    }

    public string? CurrentAnimation { get; private set; }
    public bool IsPlaying => _timer.IsEnabled;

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

        _frames = frames;
        _index = 0;
        _loop = clip.Loop;
        _completed = completed;
        CurrentAnimation = clip.Name;
        _timer.Interval = TimeSpan.FromMilliseconds(1000d / Math.Clamp(clip.FramesPerSecond, 1, 60));
        _target.Source = _frames[0];
        _timer.Start();
        return true;
    }

    public void Stop()
    {
        _timer.Stop();
        _completed = null;
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_frames.Length == 0) return;
        _index++;
        if (_index >= _frames.Length)
        {
            if (_loop) _index = 0;
            else
            {
                _timer.Stop();
                _index = _frames.Length - 1;
                var callback = _completed;
                _completed = null;
                callback?.Invoke();
                return;
            }
        }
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
        _timer.Stop();
        _timer.Tick -= OnTick;
        _completed = null;
        _cache.Clear();
        _frames = [];
        _target.Source = null;
    }
}
