using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Text.Json;
using WpfImage = System.Windows.Controls.Image;

namespace LotusDesktopPet.Animation;

/// <summary>
/// Lightweight 2D bone-style renderer for a character pack.
/// Each PNG occupies the same normalized canvas; transforms are applied around
/// each layer's pivot so the parts move independently without frame swapping.
/// </summary>
public sealed class SkeletalAnimationPlayer : IDisposable
{
    private readonly Canvas _surface;
    private readonly WpfImage _body;
    private readonly WpfImage _head;
    private readonly ScaleTransform _bodyScale = new(1, 1);
    private readonly RotateTransform _bodyRotate = new();
    private readonly TranslateTransform _bodyTranslate = new();
    private readonly ScaleTransform _headScale = new(1, 1);
    private readonly RotateTransform _headRotate = new();
    private readonly TranslateTransform _headTranslate = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private bool _disposed;
    private bool _running;
    private double _patImpulse;
    private double? _blinkStarted;
    private double _idleDuration = 4.4;
    private double _bodyRotation = 1.9;
    private double _bodyVertical = 1.8;
    private double _bodyBreathScale = 0.010;
    private double _headCounterRotation = 0.72;
    private double _headVertical = 0.65;

    public SkeletalAnimationPlayer(Canvas surface, string characterRoot)
    {
        _surface = surface;
        LoadRig(Path.Combine(characterRoot, "rig.json"));
        var layerRoot = Path.Combine(characterRoot, "layers");
        _body = CreateLayer(Path.Combine(layerRoot, "body.png"), 0.5, 0.68,
            _bodyScale, _bodyRotate, _bodyTranslate);
        _head = CreateLayer(Path.Combine(layerRoot, "head.png"), 0.5, 0.38,
            _headScale, _headRotate, _headTranslate);
        _surface.Children.Clear();
        _surface.Children.Add(_body);
        _surface.Children.Add(_head);
    }

    private void LoadRig(string rigPath)
    {
        if (!File.Exists(rigPath))
            throw new FileNotFoundException("角色骨骼配置 rig.json 不存在。", rigPath);

        using var document = JsonDocument.Parse(File.ReadAllText(rigPath));
        var root = document.RootElement;
        if (root.TryGetProperty("animations", out var animations) &&
            animations.TryGetProperty("idle", out var idle))
        {
            _idleDuration = ReadNumber(idle, "durationSeconds", _idleDuration);
            if (idle.TryGetProperty("tracks", out var tracks))
            {
                if (tracks.TryGetProperty("body", out var body))
                {
                    _bodyRotation = ReadNumber(body, "rotationDegrees", _bodyRotation);
                    _bodyVertical = ReadNumber(body, "verticalPixels", _bodyVertical);
                    _bodyBreathScale = ReadNumber(body, "scaleY", _bodyBreathScale);
                }
                if (tracks.TryGetProperty("head", out var head))
                {
                    _headCounterRotation = ReadNumber(head, "rotationDegrees", _headCounterRotation);
                    _headVertical = ReadNumber(head, "verticalPixels", _headVertical);
                }
            }
        }

        _idleDuration = Math.Clamp(_idleDuration, 2.0, 12.0);
    }

    private static double ReadNumber(JsonElement element, string property, double fallback) =>
        element.TryGetProperty(property, out var value) && value.TryGetDouble(out var number)
            ? number : fallback;

    private static WpfImage CreateLayer(string path, double pivotX, double pivotY,
        ScaleTransform scale, RotateTransform rotate, TranslateTransform translate)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("角色骨骼图层不存在。", path);

        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = new Uri(path, UriKind.Absolute);
        bitmap.EndInit();
        bitmap.Freeze();

        var image = new WpfImage
        {
            Source = bitmap,
            Width = 382,
            Height = 382,
            Stretch = System.Windows.Media.Stretch.Fill,
            RenderTransformOrigin = new System.Windows.Point(pivotX, pivotY),
            RenderTransform = new TransformGroup
            {
                Children = new TransformCollection { scale, rotate, translate }
            },
            SnapsToDevicePixels = true,
            UseLayoutRounding = true
        };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        Canvas.SetLeft(image, -11);
        Canvas.SetTop(image, 0);
        return image;
    }

    public void StartIdle()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_running) return;
        _clock.Restart();
        CompositionTarget.Rendering += OnRendering;
        _running = true;
    }

    public void Blink()
    {
        _blinkStarted = _clock.Elapsed.TotalSeconds;
    }

    public void Pat()
    {
        _patImpulse = 1.0;
        Blink();
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (!_running) return;

        // A 4.4-second loop gives a slow, natural breathing rhythm.
        var t = _clock.Elapsed.TotalSeconds;
        var phase = (t % _idleDuration) / _idleDuration * Math.PI * 2.0;
        var breath = Math.Sin(phase);
        var sway = Math.Sin(phase - 0.55);

        _bodyRotate.Angle = _bodyRotation * sway;
        _bodyScale.ScaleY = 1.0 + _bodyBreathScale * breath;
        _bodyTranslate.Y = _bodyVertical * breath + _patImpulse * -1.5;

        // The head counter-rotates slightly; this prevents the old constant
        // shoulder-twisting appearance and keeps the face visually stable.
        _headRotate.Angle = -_headCounterRotation * sway;
        _headScale.ScaleY = 1.0 + 0.003 * breath;
        _headTranslate.Y = _headVertical * breath;

        if (_blinkStarted is double blinkAt)
        {
            var elapsed = t - blinkAt;
            if (elapsed >= 0.20)
            {
                _blinkStarted = null;
            }
            else
            {
                // Smooth close/open curve; the rest of the model keeps moving.
                var p = elapsed / 0.20;
                var blink = p < 0.48
                    ? 1.0 - 0.12 * SmoothStep(p / 0.48)
                    : 0.88 + 0.12 * SmoothStep((p - 0.48) / 0.52);
                _headScale.ScaleY *= blink;
            }
        }

        _patImpulse *= 0.90;
        if (_patImpulse < 0.005) _patImpulse = 0;
    }

    private static double SmoothStep(double value)
    {
        value = Math.Clamp(value, 0, 1);
        return value * value * (3 - 2 * value);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_running) CompositionTarget.Rendering -= OnRendering;
        _running = false;
        _surface.Children.Clear();
    }
}
