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
/// Lightweight 2D skeletal-style renderer. The current Yunara artwork contains
/// two authored layers (body and head); this player adds render-time secondary
/// motion, damped spring response, autonomous blinking and non-repeating idle
/// gestures without allocating objects or reading files during playback.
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
    private readonly Random _random = new();

    private bool _disposed;
    private bool _running;
    private double _lastFrameSeconds;
    private double _nextBlinkAt;
    private double _nextGestureAt;
    private double _blinkStarted = -1;
    private double _blinkDuration = 0.16;
    private bool _doubleBlinkPending;
    private double _doubleBlinkAt;

    // Spring state: position and velocity are integrated using render delta.
    private double _headTilt;
    private double _headTiltVelocity;
    private double _headTiltTarget;
    private double _weightShift;
    private double _weightShiftVelocity;
    private double _weightShiftTarget;
    private double _patImpulse;
    private double _patVelocity;

    private double _idleDuration = 5.8;
    private double _bodyRotation = 0.72;
    private double _bodyVertical = 1.35;
    private double _bodyBreathScale = 0.006;
    private double _headCounterRotation = 0.34;
    private double _headVertical = 0.55;
    private double _gestureAngle = 2.2;
    private double _gestureShift = 1.35;
    private double _springStiffness = 34;
    private double _springDamping = 9.5;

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
        ScheduleNextBlink(0);
        ScheduleNextGesture(0);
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

        if (root.TryGetProperty("secondaryMotion", out var secondary))
        {
            _gestureAngle = ReadNumber(secondary, "headGestureDegrees", _gestureAngle);
            _gestureShift = ReadNumber(secondary, "weightShiftPixels", _gestureShift);
            _springStiffness = ReadNumber(secondary, "springStiffness", _springStiffness);
            _springDamping = ReadNumber(secondary, "springDamping", _springDamping);
        }

        _idleDuration = Math.Clamp(_idleDuration, 3.0, 12.0);
        _springStiffness = Math.Clamp(_springStiffness, 12, 80);
        _springDamping = Math.Clamp(_springDamping, 4, 22);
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
        _lastFrameSeconds = 0;
        ScheduleNextBlink(0);
        ScheduleNextGesture(0);
        CompositionTarget.Rendering += OnRendering;
        _running = true;
    }

    public void Blink()
    {
        var now = _clock.Elapsed.TotalSeconds;
        if (_blinkStarted < 0 || now - _blinkStarted > _blinkDuration + 0.08)
        {
            _blinkStarted = now;
            _blinkDuration = 0.15 + _random.NextDouble() * 0.045;
        }
    }

    public void Pat()
    {
        // A short, damped bounce rather than a fixed per-frame multiplier.
        _patVelocity = -38;
        Blink();
        _headTiltTarget = (_random.NextDouble() - 0.5) * 2.0;
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (!_running) return;

        var t = _clock.Elapsed.TotalSeconds;
        var dt = Math.Clamp(t - _lastFrameSeconds, 0.001, 0.05);
        _lastFrameSeconds = t;

        // Layered, incommensurate rhythms avoid the visibly mechanical single sine loop.
        var breathPhase = t * (Math.PI * 2.0 / _idleDuration);
        var breath = Math.Sin(breathPhase);
        var slowSway = Math.Sin(t * 0.83 + 0.45);
        var microSway = Math.Sin(t * 1.71 + 1.2);
        var bob = Math.Sin(t * 1.13 - 0.4);

        if (t >= _nextGestureAt)
        {
            _headTiltTarget = (_random.NextDouble() * 2 - 1) * _gestureAngle;
            _weightShiftTarget = (_random.NextDouble() * 2 - 1) * _gestureShift;
            ScheduleNextGesture(t);
        }

        IntegrateSpring(ref _headTilt, ref _headTiltVelocity, _headTiltTarget, dt);
        IntegrateSpring(ref _weightShift, ref _weightShiftVelocity, _weightShiftTarget, dt);
        IntegrateSpring(ref _patImpulse, ref _patVelocity, 0, dt, 44, 10.5);

        // Torso motion stays restrained; the head has its own counter-motion and small gestures.
        _bodyRotate.Angle = _bodyRotation * slowSway * 0.62;
        _bodyScale.ScaleX = 1.0 + 0.0018 * breath;
        _bodyScale.ScaleY = 1.0 + _bodyBreathScale * breath;
        _bodyTranslate.X = _weightShift + 0.45 * microSway;
        _bodyTranslate.Y = _bodyVertical * (0.55 * breath + 0.45 * bob) + _patImpulse;

        _headRotate.Angle = -_headCounterRotation * slowSway + _headTilt;
        _headScale.ScaleX = 1.0 - 0.0012 * breath;
        _headScale.ScaleY = 1.0 + 0.002 * breath;
        _headTranslate.X = -_weightShift * 0.22;
        _headTranslate.Y = _headVertical * breath - _patImpulse * 0.18;

        UpdateBlink(t);
    }

    private void UpdateBlink(double now)
    {
        if (_blinkStarted < 0 && now >= _nextBlinkAt)
        {
            _blinkStarted = now;
            _blinkDuration = 0.145 + _random.NextDouble() * 0.055;
        }

        if (_blinkStarted < 0) return;
        var elapsed = now - _blinkStarted;
        var progress = elapsed / _blinkDuration;
        if (progress >= 1)
        {
            _blinkStarted = -1;
            if (_doubleBlinkPending && now < _doubleBlinkAt)
            {
                _nextBlinkAt = _doubleBlinkAt;
            }
            else
            {
                _doubleBlinkPending = false;
                ScheduleNextBlink(now);
            }
            return;
        }

        // A brief, shallow squash. The source art does not yet have separate eyelids,
        // so keep the effect subtle instead of shrinking the entire head conspicuously.
        var close = progress < 0.42
            ? SmoothStep(progress / 0.42)
            : 1.0 - SmoothStep((progress - 0.42) / 0.58);
        _headScale.ScaleY *= 1.0 - 0.035 * close;
    }

    private void ScheduleNextBlink(double now)
    {
        _nextBlinkAt = now + 2.8 + _random.NextDouble() * 2.7;
        _doubleBlinkPending = _random.Next(5) == 0;
        _doubleBlinkAt = _nextBlinkAt + 0.24;
    }

    private void ScheduleNextGesture(double now) =>
        _nextGestureAt = now + 5.5 + _random.NextDouble() * 5.5;

    private void IntegrateSpring(ref double position, ref double velocity,
        double target, double dt, double? stiffness = null, double? damping = null)
    {
        var k = stiffness ?? _springStiffness;
        var d = damping ?? _springDamping;
        var acceleration = (target - position) * k - velocity * d;
        velocity += acceleration * dt;
        position += velocity * dt;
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
