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
    private readonly Dictionary<string, DimOverlayForm> _overlays = new(StringComparer.OrdinalIgnoreCase);

    private readonly ToolStripMenuItem _toggleMenuItem;
    private readonly ToolStripMenuItem _allMonitorsMenuItem;
    private readonly ToolStripMenuItem _perMonitorMenuItem;
    private readonly ToolStripMenuItem _autoStartMenuItem;
    private readonly ContextMenuStrip _contextMenu;
    private readonly Dictionary<int, ToolStripMenuItem> _allMonitorLevelItems = [];

    private bool _isDimmed;

    public EyeDimAppContext()
    {
        _settings = SettingsManager.Load();
        _inactiveIcon = TrayIconGenerator.CreateMoonIcon(isDimmed: false);
        _activeIcon = TrayIconGenerator.CreateMoonIcon(isDimmed: true);

        _toggleMenuItem = new ToolStripMenuItem("어둡게 켜기 (Ctrl+Alt+D)", null, (_, _) => ToggleDim());
        _toggleMenuItem.Font = new Font(_toggleMenuItem.Font, FontStyle.Bold);

        _allMonitorsMenuItem = new ToolStripMenuItem("모든 모니터");
        foreach (int percent in PresetPercents)
        {
            string label = percent == 50 ? "50% (기본)" : $"{percent}%";
            var item = new ToolStripMenuItem(label, null, (_, _) => SetAllMonitorsLevel(percent));
            _allMonitorLevelItems[percent] = item;
            _allMonitorsMenuItem.DropDownItems.Add(item);
        }

        _perMonitorMenuItem = new ToolStripMenuItem("개별 모니터");

        _autoStartMenuItem = new ToolStripMenuItem("Windows 시작 시 자동 실행", null, ToggleAutoStart)
        {
            Checked = SettingsManager.IsAutoStartEnabled()
        };

        var exitMenuItem = new ToolStripMenuItem("종료", null, (_, _) => ExitThread());

        _contextMenu = new ContextMenuStrip();
        _contextMenu.Items.Add(_toggleMenuItem);
        _contextMenu.Items.Add(_allMonitorsMenuItem);
        _contextMenu.Items.Add(_perMonitorMenuItem);
        _contextMenu.Items.Add(new ToolStripSeparator());
        _contextMenu.Items.Add(_autoStartMenuItem);
        _contextMenu.Items.Add(new ToolStripSeparator());
        _contextMenu.Items.Add(exitMenuItem);
        _contextMenu.Opening += (_, _) =>
        {
            RebuildPerMonitorMenu();
            ThemeManager.ApplyTheme(_contextMenu);
        };

        ThemeManager.ApplyTheme(_contextMenu);

        _notifyIcon = new NotifyIcon
        {
            Icon = _inactiveIcon,
            ContextMenuStrip = _contextMenu,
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
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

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
        UpdateUiState();
    }

    private void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        ThemeManager.ApplyTheme(_contextMenu);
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
            bool anyEnabled = Screen.AllScreens.Any(s => _settings.GetEffectiveDimPercent(s.DeviceName) > 0);
            if (!anyEnabled)
            {
                _settings.EnableAllDisabledMonitors();
                SettingsManager.Save(_settings);
            }

            RebuildOverlays();
            _isDimmed = _overlays.Count > 0;
        }

        UpdateUiState();
    }

    private void SetAllMonitorsLevel(int percent)
    {
        _settings.SetAllMonitorsDimPercent(percent);
        SettingsManager.Save(_settings);

        if (_isDimmed)
        {
            RebuildOverlays();
        }

        UpdateUiState();
    }

    private void SetSingleMonitorLevel(string deviceName, int? percent)
    {
        _settings.SetMonitorDimPercent(deviceName, percent);
        SettingsManager.Save(_settings);

        if (_isDimmed)
        {
            Screen? targetScreen = Screen.AllScreens.FirstOrDefault(
                s => string.Equals(s.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase));

            if (targetScreen is not null)
            {
                int effective = _settings.GetEffectiveDimPercent(deviceName);
                if (effective <= 0)
                {
                    if (_overlays.Remove(deviceName, out DimOverlayForm? existing))
                    {
                        existing.Close();
                        existing.Dispose();
                    }
                }
                else if (_overlays.TryGetValue(deviceName, out DimOverlayForm? existing))
                {
                    existing.Bounds = targetScreen.Bounds;
                    existing.SetDimPercent(effective);
                    existing.EnsureTopMost();
                }
                else
                {
                    var overlay = new DimOverlayForm(targetScreen.Bounds, effective);
                    overlay.Show();
                    overlay.EnsureTopMost();
                    _overlays[deviceName] = overlay;
                }
            }
        }

        UpdateUiState();
    }

    private void RebuildPerMonitorMenu()
    {
        _perMonitorMenuItem.DropDownItems.Clear();

        Screen[] screens = Screen.AllScreens;
        for (int i = 0; i < screens.Length; i++)
        {
            Screen screen = screens[i];
            string deviceName = screen.DeviceName;
            int effective = _settings.GetEffectiveDimPercent(deviceName);
            bool hasOverride = _settings.MonitorDimPercents.ContainsKey(deviceName);

            string primaryTag = screen.Primary ? "주, " : "";
            string statusTag = effective <= 0
                ? "사용 안 함"
                : hasOverride ? $"{effective}% (개별)" : $"{effective}%";

            string title = $"모니터 {i + 1} ({primaryTag}{screen.Bounds.Width}×{screen.Bounds.Height}) - {statusTag}";
            var monitorItem = new ToolStripMenuItem(title)
            {
                Checked = effective > 0
            };

            var disableItem = new ToolStripMenuItem("사용 안 함", null, (_, _) => SetSingleMonitorLevel(deviceName, 0))
            {
                Checked = effective <= 0
            };
            monitorItem.DropDownItems.Add(disableItem);
            monitorItem.DropDownItems.Add(new ToolStripSeparator());

            var followGlobalItem = new ToolStripMenuItem(
                $"전체 설정 따름 ({_settings.DimPercent}%)",
                null,
                (_, _) => SetSingleMonitorLevel(deviceName, null))
            {
                Checked = !hasOverride
            };
            monitorItem.DropDownItems.Add(followGlobalItem);

            foreach (int percent in PresetPercents)
            {
                string label = percent == 50 ? "50% (기본)" : $"{percent}%";
                var levelItem = new ToolStripMenuItem(label, null, (_, _) => SetSingleMonitorLevel(deviceName, percent))
                {
                    Checked = hasOverride && effective == percent
                };
                monitorItem.DropDownItems.Add(levelItem);
            }

            _perMonitorMenuItem.DropDownItems.Add(monitorItem);
        }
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
            int effective = _settings.GetEffectiveDimPercent(screen.DeviceName);
            if (effective <= 0)
            {
                continue;
            }

            var overlay = new DimOverlayForm(screen.Bounds, effective);
            overlay.Show();
            overlay.EnsureTopMost();
            _overlays[screen.DeviceName] = overlay;
        }
    }

    private void HideOverlays()
    {
        foreach (DimOverlayForm overlay in _overlays.Values)
        {
            overlay.Close();
            overlay.Dispose();
        }
        _overlays.Clear();
    }

    private void UpdateUiState()
    {
        _notifyIcon.Icon = _isDimmed ? _activeIcon : _inactiveIcon;

        int totalScreens = Screen.AllScreens.Length;
        int enabledScreens = Screen.AllScreens.Count(s => _settings.GetEffectiveDimPercent(s.DeviceName) > 0);

        if (_isDimmed)
        {
            string scope = enabledScreens == totalScreens
                ? $"모든 모니터 {_settings.DimPercent}%"
                : $"{enabledScreens}/{totalScreens}대 모니터 켜짐";
            _notifyIcon.Text = $"EyeDim - {scope} (Ctrl+Alt+D)";
        }
        else
        {
            _notifyIcon.Text = "EyeDim - 꺼짐 (Ctrl+Alt+D)";
        }

        _toggleMenuItem.Text = _isDimmed
            ? "어둡게 끄기 (Ctrl+Alt+D)"
            : "어둡게 켜기 (Ctrl+Alt+D)";

        bool uniformGlobal = !_settings.HasCustomMonitorSettings;
        foreach ((int percent, ToolStripMenuItem item) in _allMonitorLevelItems)
        {
            item.Checked = uniformGlobal && percent == _settings.DimPercent;
        }
    }

    protected override void ExitThreadCore()
    {
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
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
