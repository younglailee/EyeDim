using Microsoft.Win32;

namespace EyeDim;

internal sealed class EyeDimAppContext : ApplicationContext
{
    private const int HotkeyId = 0xE1D0;
    private static readonly int[] PresetPercents = [30, 50, 70, 80];

    private readonly AppSettings _settings;
    private readonly HotkeyWindow _hotkeyWindow;
    private readonly NotifyIcon _notifyIcon;
    private readonly Icon _inactiveIcon;
    private readonly Icon _activeIcon;
    private readonly List<DimOverlayForm> _overlays = [];

    private readonly ToolStripMenuItem _toggleMenuItem;
    private readonly ToolStripMenuItem _autoStartMenuItem;
    private readonly Dictionary<int, ToolStripMenuItem> _levelMenuItems = [];

    private bool _isDimmed;

    public EyeDimAppContext()
    {
        _settings = SettingsManager.Load();
        _inactiveIcon = TrayIconGenerator.CreateMoonIcon(isDimmed: false);
        _activeIcon = TrayIconGenerator.CreateMoonIcon(isDimmed: true);

        _toggleMenuItem = new ToolStripMenuItem("어둡게 켜기 (Ctrl+Alt+D)", null, (_, _) => ToggleDim());
        _toggleMenuItem.Font = new Font(_toggleMenuItem.Font, FontStyle.Bold);

        var levelMenu = new ToolStripMenuItem("어둡기 강도");
        foreach (int percent in PresetPercents)
        {
            string label = percent == 50 ? "50% (기본)" : $"{percent}%";
            var item = new ToolStripMenuItem(label, null, (_, _) => SetDimLevel(percent));
            _levelMenuItems[percent] = item;
            levelMenu.DropDownItems.Add(item);
        }

        _autoStartMenuItem = new ToolStripMenuItem("Windows 시작 시 자동 실행", null, ToggleAutoStart)
        {
            Checked = SettingsManager.IsAutoStartEnabled()
        };

        var exitMenuItem = new ToolStripMenuItem("종료", null, (_, _) => ExitThread());

        var contextMenu = new ContextMenuStrip();
        contextMenu.Items.Add(_toggleMenuItem);
        contextMenu.Items.Add(levelMenu);
        contextMenu.Items.Add(new ToolStripSeparator());
        contextMenu.Items.Add(_autoStartMenuItem);
        contextMenu.Items.Add(new ToolStripSeparator());
        contextMenu.Items.Add(exitMenuItem);

        _notifyIcon = new NotifyIcon
        {
            Icon = _inactiveIcon,
            ContextMenuStrip = contextMenu,
            Visible = true
        };
        _notifyIcon.MouseClick += OnTrayMouseClick;

        _hotkeyWindow = new HotkeyWindow(ToggleDim);
        bool registered = NativeMethods.RegisterHotKey(
            _hotkeyWindow.Handle,
            HotkeyId,
            NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT,
            (uint)Keys.D);

        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

        UpdateUiState();

        if (!registered)
        {
            _notifyIcon.ShowBalloonTip(
                4000,
                "EyeDim",
                "단축키(Ctrl+Alt+D) 등록에 실패했습니다. 다른 프로그램에서 사용 중일 수 있습니다. 트레이 아이콘 클릭으로 전환할 수 있습니다.",
                ToolTipIcon.Warning);
        }
    }

    private void OnTrayMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            ToggleDim();
        }
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        if (_isDimmed)
        {
            RebuildOverlays();
        }
    }

    private void ToggleDim()
    {
        if (_isDimmed)
        {
            HideOverlays();
            _isDimmed = false;
        }
        else
        {
            RebuildOverlays();
            _isDimmed = true;
        }

        UpdateUiState();
    }

    private void SetDimLevel(int percent)
    {
        _settings.DimPercent = percent;
        SettingsManager.Save(_settings);

        foreach (DimOverlayForm overlay in _overlays)
        {
            overlay.SetDimPercent(percent);
        }

        UpdateUiState();
    }

    private void ToggleAutoStart(object? sender, EventArgs e)
    {
        bool next = !_autoStartMenuItem.Checked;
        SettingsManager.SetAutoStart(next);
        _autoStartMenuItem.Checked = SettingsManager.IsAutoStartEnabled();
    }

    private void RebuildOverlays()
    {
        HideOverlays();

        foreach (Screen screen in Screen.AllScreens)
        {
            var overlay = new DimOverlayForm(screen.Bounds, _settings.DimPercent);
            overlay.Show();
            overlay.EnsureTopMost();
            _overlays.Add(overlay);
        }
    }

    private void HideOverlays()
    {
        foreach (DimOverlayForm overlay in _overlays)
        {
            overlay.Close();
            overlay.Dispose();
        }
        _overlays.Clear();
    }

    private void UpdateUiState()
    {
        _notifyIcon.Icon = _isDimmed ? _activeIcon : _inactiveIcon;
        _notifyIcon.Text = _isDimmed
            ? $"EyeDim - {_settings.DimPercent}% 어둡게 켜짐 (Ctrl+Alt+D)"
            : "EyeDim - 꺼짐 (Ctrl+Alt+D)";
        _toggleMenuItem.Text = _isDimmed
            ? "어둡게 끄기 (Ctrl+Alt+D)"
            : "어둡게 켜기 (Ctrl+Alt+D)";

        foreach ((int percent, ToolStripMenuItem item) in _levelMenuItems)
        {
            item.Checked = percent == _settings.DimPercent;
        }
    }

    protected override void ExitThreadCore()
    {
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        NativeMethods.UnregisterHotKey(_hotkeyWindow.Handle, HotkeyId);
        _hotkeyWindow.DestroyHandle();

        HideOverlays();

        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _inactiveIcon.Dispose();
        _activeIcon.Dispose();

        base.ExitThreadCore();
    }

    private sealed class HotkeyWindow : NativeWindow
    {
        private readonly Action _onHotkey;

        public HotkeyWindow(Action onHotkey)
        {
            _onHotkey = onHotkey;
            CreateHandle(new CreateParams());
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            {
                _onHotkey();
                return;
            }

            base.WndProc(ref m);
        }
    }
}
