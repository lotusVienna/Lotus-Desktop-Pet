using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;
using WpfMouseEventArgs = System.Windows.Input.MouseEventArgs;
using WpfPoint = System.Windows.Point;
using LotusDesktopPet.Animation;
using LotusDesktopPet.Characters;
using LotusDesktopPet.Models;
using LotusDesktopPet.Services;

namespace LotusDesktopPet;

public partial class MainWindow : Window
{
    private const double BaseWidth = 360;
    private const double BaseHeight = 420;
    private const double MinScale = 0.40;
    private const double MaxScale = 1.60;
    private const double DefaultScale = 1.0;

    private readonly CharacterCatalog _characterCatalog = new();
    private readonly SettingsService _settingsService = new();
    private readonly DispatcherTimer _idleTimer = new() { Interval = TimeSpan.FromSeconds(7) };
    private readonly DispatcherTimer _speechTimer = new();
    private readonly Forms.NotifyIcon _tray = new();
    private readonly Random _random = new();
    private readonly PetSettings _settings;
    private CharacterPack? _currentCharacter;
    private FrameAnimationPlayer? _player;
    private bool _oneShot;
    private bool _dragCandidate;
    private WpfPoint _dragStart;
    private int _patCount;

    private static readonly string[] IdleWords =
    [
        "我在这里陪着你。", "今天也一起加油吧！", "需要一点好运气吗？", "主人，记得休息一下。"
    ];

    public MainWindow()
    {
        InitializeComponent();
        _settings = _settingsService.Load();
        _currentCharacter = _characterCatalog.Find(_settings.CharacterId)
            ?? _characterCatalog.Find("yunara")
            ?? _characterCatalog.All.FirstOrDefault();

        if (_currentCharacter is not null) _settings.CharacterId = _currentCharacter.Id;
        Topmost = _settings.AlwaysOnTop;
        ApplyScale(_settings.Scale);
        if (_settings.Left is double left && _settings.Top is double top)
        {
            Left = Math.Clamp(left, 0, Math.Max(0, SystemParameters.WorkArea.Width - Width));
            Top = Math.Clamp(top, 0, Math.Max(0, SystemParameters.WorkArea.Height - Height));
        }

        BuildMenus();
        _tray.Icon = Drawing.SystemIcons.Application;
        _tray.Text = "Lotus Desktop Pet";
        _tray.Visible = true;
        _tray.DoubleClick += (_, _) => ShowPet();
        _idleTimer.Tick += (_, _) => IdleTick();
        _speechTimer.Tick += (_, _) =>
        {
            _speechTimer.Stop();
            SpeechBubble.Visibility = Visibility.Collapsed;
        };
        Loaded += (_, _) => InitializePet();
        LocationChanged += (_, _) => SaveWindowPosition();
        Closed += (_, _) =>
        {
            _idleTimer.Stop();
            _speechTimer.Stop();
            SaveSettings();
            _player?.Dispose();
            _tray.Visible = false;
            _tray.Dispose();
        };
    }

    private void InitializePet()
    {
        if (_currentCharacter is null)
        {
            MessageBox.Show(this,
                "没有找到可用角色素材。请确认 Assets/Characters/<character-id>/character.json 存在。",
                "Lotus Desktop Pet · 角色素材缺失", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Title = $"Lotus Desktop Pet · {_currentCharacter.DisplayName}";
        _player = new FrameAnimationPlayer(PetImage);
        if (!PlayDefaultAnimation())
        {
            MessageBox.Show(this,
                $"角色“{_currentCharacter.DisplayName}”没有可播放的默认动画。\n请检查角色配置和 PNG 帧素材。",
                "Lotus Desktop Pet · 动画素材错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _idleTimer.Start();
        if (_settings.ShowSpeechBubble) Speak("你好！", 4);
    }

    private bool PlayAnimation(string name, Action? completed = null)
    {
        if (_currentCharacter is null || _player is null || !_currentCharacter.TryGetAnimation(name, out var clip))
            return false;
        return _player.Play(clip, _currentCharacter.RootDirectory, completed);
    }

    private bool PlayDefaultAnimation()
    {
        if (_currentCharacter is null) return false;
        return PlayAnimation(_currentCharacter.Manifest.DefaultAnimation);
    }

    private void BuildMenus()
    {
        var trayMenu = new Forms.ContextMenuStrip();
        trayMenu.Items.Add("待机", null, (_, _) => PlayIdle());
        trayMenu.Items.Add("摸摸头", null, (_, _) => Pat());
        trayMenu.Items.Add("说句话", null, (_, _) => Speak(IdleWords[_random.Next(IdleWords.Length)], 4));
        trayMenu.Items.Add("宠物大小...", null, (_, _) => ShowSizeSettings());
        var trayCharacters = new Forms.ToolStripMenuItem("切换角色");
        foreach (var character in _characterCatalog.All.OrderBy(c => c.DisplayName))
        {
            var item = new Forms.ToolStripMenuItem(character.DisplayName);
            item.Click += (_, _) => SwitchCharacter(character.Id);
            trayCharacters.DropDownItems.Add(item);
        }
        trayMenu.Items.Add(trayCharacters);
        trayMenu.Items.Add(new Forms.ToolStripSeparator());
        trayMenu.Items.Add("检查更新", null, async (_, _) => await UpdateService.CheckAndUpdateAsync(this));
        trayMenu.Items.Add("隐藏宠物", null, (_, _) => Hide());
        trayMenu.Items.Add("退出", null, (_, _) => Close());
        _tray.ContextMenuStrip = trayMenu;

        var context = new System.Windows.Controls.ContextMenu();
        AddMenu(context, "待机", (_, _) => PlayIdle());
        AddMenu(context, "摸摸头", (_, _) => Pat());
        AddMenu(context, "说句话", (_, _) => Speak(IdleWords[_random.Next(IdleWords.Length)], 4));
        AddMenu(context, "宠物大小...", (_, _) => ShowSizeSettings());
        var characterMenu = new System.Windows.Controls.MenuItem { Header = "切换角色" };
        foreach (var character in _characterCatalog.All.OrderBy(c => c.DisplayName))
            AddMenu(characterMenu, character.DisplayName, (_, _) => SwitchCharacter(character.Id));
        context.Items.Add(characterMenu);
        context.Items.Add(new System.Windows.Controls.Separator());
        AddMenu(context, "检查更新", async (_, _) => await UpdateService.CheckAndUpdateAsync(this));
        AddMenu(context, "隐藏", (_, _) => Hide());
        AddMenu(context, "退出", (_, _) => Close());
        ContextMenu = context;
    }

    private static void AddMenu(System.Windows.Controls.ItemsControl menu, string title, RoutedEventHandler action)
    {
        var item = new System.Windows.Controls.MenuItem { Header = title };
        item.Click += action;
        menu.Items.Add(item);
    }

    private void SwitchCharacter(string id)
    {
        var character = _characterCatalog.Find(id);
        if (character is null || character.Id == _currentCharacter?.Id) return;
        _currentCharacter = character;
        _settings.CharacterId = character.Id;
        _oneShot = false;
        Title = $"Lotus Desktop Pet · {character.DisplayName}";
        _tray.Text = $"Lotus Pet · {character.DisplayName}";
        if (!PlayDefaultAnimation())
            Speak($"{character.DisplayName}的默认动画素材尚未准备好。", 4);
        else
            Speak($"你好！我是{character.DisplayName}。", 3);
        SaveSettings();
    }

    private void PlayIdle()
    {
        _oneShot = false;
        PlayDefaultAnimation();
    }

    private void PlayBlink()
    {
        if (_oneShot || _player is null) return;
        if (!PlayAnimation("blink", () => { _oneShot = false; PlayDefaultAnimation(); }))
        {
            var transform = new ScaleTransform(1, 1);
            PetImage.RenderTransform = transform;
            transform.BeginAnimation(ScaleTransform.ScaleYProperty,
                new DoubleAnimation(1, 0.97, TimeSpan.FromMilliseconds(110))
                { AutoReverse = true, RepeatBehavior = new RepeatBehavior(2), EasingFunction = new SineEase() });
            return;
        }
        _oneShot = true;
    }

    private void IdleTick()
    {
        if (!IsVisible || _oneShot || _currentCharacter is null) return;
        if (_random.Next(3) == 0) PlayBlink();
        if (_random.Next(5) == 0) Speak(IdleWords[_random.Next(IdleWords.Length)], 3);
    }

    private void Pet_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount > 1)
        {
            _dragCandidate = false;
            Speak("有什么想和我聊的吗？", 4);
        }
        else
        {
            _dragCandidate = true;
            _dragStart = e.GetPosition(this);
        }
        PetImage.CaptureMouse();
        e.Handled = true;
    }

    private void Pet_MouseMove(object sender, WpfMouseEventArgs e)
    {
        if (!_dragCandidate || e.LeftButton != MouseButtonState.Pressed) return;
        var current = e.GetPosition(this);
        if (Math.Abs(current.X - _dragStart.X) < 5 && Math.Abs(current.Y - _dragStart.Y) < 5) return;
        _dragCandidate = false;
        try { DragMove(); } catch (InvalidOperationException) { }
        if (PetImage.IsMouseCaptured) PetImage.ReleaseMouseCapture();
    }

    private void Pet_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_dragCandidate) Pat();
        _dragCandidate = false;
        if (PetImage.IsMouseCaptured) PetImage.ReleaseMouseCapture();
        e.Handled = true;
    }

    private void Window_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource == PetImage) return;
        if (ContextMenu is not null) ContextMenu.IsOpen = true;
        e.Handled = true;
    }

    private void Pet_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (ContextMenu is not null) ContextMenu.IsOpen = true;
        e.Handled = true;
    }

    private void Pat()
    {
        _patCount++;
        var replies = new[] { "嗯？是在叫我吗？", "好舒服……", "我也很喜欢你！", "✦ 感受到你的心意了。" };
        Speak(_patCount % 5 == 0 ? "嘿嘿……你今天已经摸了我好多次啦！" : replies[_random.Next(replies.Length)], 4);

        var transform = new ScaleTransform(1, 1);
        PetImage.RenderTransform = transform;
        transform.BeginAnimation(ScaleTransform.ScaleYProperty,
            new DoubleAnimation(1, 0.95, TimeSpan.FromMilliseconds(150))
            { AutoReverse = true, RepeatBehavior = new RepeatBehavior(2), EasingFunction = new SineEase() });
        PlayBlink();
    }

    private void Speak(string message, int seconds)
    {
        if (!_settings.ShowSpeechBubble) return;
        SpeechText.Text = message;
        SpeechBubble.Visibility = Visibility.Visible;
        _speechTimer.Stop();
        _speechTimer.Interval = TimeSpan.FromSeconds(seconds);
        _speechTimer.Start();
    }

    private void ApplyScale(double scale)
    {
        _settings.Scale = Math.Clamp(double.IsFinite(scale) ? scale : DefaultScale, MinScale, MaxScale);
        Root.LayoutTransform = new ScaleTransform(_settings.Scale, _settings.Scale);
        Width = BaseWidth * _settings.Scale;
        Height = BaseHeight * _settings.Scale;
    }

    private void ShowSizeSettings()
    {
        var original = _settings.Scale;
        var dialog = new Window
        {
            Title = "桌面宠物 · 显示大小", Owner = this, Width = 380, Height = 210,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, WindowStyle = WindowStyle.ToolWindow,
            ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true,
            Background = new SolidColorBrush(Color.FromRgb(250, 247, 255))
        };
        var panel = new StackPanel { Margin = new Thickness(18, 14, 18, 12) };
        var label = new TextBlock { Text = $"调整显示大小：{(int)(original * 100)}%", FontSize = 14, FontWeight = FontWeights.SemiBold };
        panel.Children.Add(label);
        var slider = new Slider
        {
            Minimum = MinScale, Maximum = MaxScale, Value = original, TickFrequency = 0.05,
            IsSnapToTickEnabled = true, Margin = new Thickness(0, 20, 0, 20)
        };
        slider.ValueChanged += (_, e) =>
        {
            var value = Math.Round(e.NewValue / 0.05) * 0.05;
            ApplyScale(value);
            label.Text = $"调整显示大小：{(int)(value * 100)}%";
        };
        panel.Children.Add(slider);
        var buttons = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var reset = new System.Windows.Controls.Button { Content = "恢复默认", Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(9, 5, 9, 5) };
        reset.Click += (_, _) => slider.Value = DefaultScale;
        var cancel = new System.Windows.Controls.Button { Content = "取消", Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(12, 5, 12, 5), IsCancel = true };
        cancel.Click += (_, _) => dialog.DialogResult = false;
        var save = new System.Windows.Controls.Button { Content = "保存", Padding = new Thickness(14, 5, 14, 5), IsDefault = true };
        save.Click += (_, _) => dialog.DialogResult = true;
        buttons.Children.Add(reset); buttons.Children.Add(cancel); buttons.Children.Add(save);
        panel.Children.Add(buttons);
        dialog.Content = panel;
        if (dialog.ShowDialog() == true) SaveSettings();
        else ApplyScale(original);
    }

    private void SaveWindowPosition()
    {
        if (!IsLoaded || WindowState != WindowState.Normal) return;
        _settings.Left = Left;
        _settings.Top = Top;
    }

    private void SaveSettings()
    {
        SaveWindowPosition();
        try { _settingsService.Save(_settings); }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"设置保存失败：{ex.Message}", "Lotus Desktop Pet", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ShowPet()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }
}
