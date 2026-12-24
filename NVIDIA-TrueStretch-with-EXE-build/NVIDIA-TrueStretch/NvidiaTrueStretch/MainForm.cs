using System.Diagnostics;
using System.Runtime.InteropServices;

namespace NvidiaTrueStretch;

public sealed class MainForm : Form
{
    private const string GameProcessName = "VALORANT-Win64-Shipping";
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1200 };
    private readonly Label _current = new();
    private readonly Label _status = new();
    private readonly NumericUpDown _width = new() { Minimum = 320, Maximum = 7680, Increment = 8, Width = 110 };
    private readonly NumericUpDown _height = new() { Minimum = 240, Maximum = 4320, Increment = 8, Width = 110 };
    private readonly NumericUpDown _refresh = new() { Minimum = 24, Maximum = 1000, Increment = 1, Width = 90 };
    private readonly CheckBox _auto = new() { Text = "自动检测 VALORANT 并切换", Checked = true, AutoSize = true };
    private readonly Button _test = new() { Text = "测试目标模式", AutoSize = true };
    private readonly Button _apply = new() { Text = "立即切换", AutoSize = true };
    private readonly Button _restore = new() { Text = "恢复原始分辨率", AutoSize = true };
    private DisplayMode.Mode? _original;
    private bool _stretched;
    private bool _gameWasRunning;
    private bool _busy;
    private int _hotKeyId = 0x4A31;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    protected override void WndProc(ref Message m)
    {
        const int WM_HOTKEY = 0x0312;
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == _hotKeyId)
            RestoreOriginal();
        base.WndProc(ref m);
    }

    public MainForm()
    {
        Text = "NVIDIA TrueStretch for VALORANT";
        Width = 610;
        Height = 390;
        MinimumSize = new Size(610, 390);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);

        var title = new Label
        {
            Text = "NVIDIA TrueStretch",
            Font = new Font("Segoe UI", 19, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(24, 18)
        };
        var subtitle = new Label
        {
            Text = "VALORANT 4:3 全屏拉伸 · 自动分辨率切换",
            AutoSize = true,
            ForeColor = Color.DimGray,
            Location = new Point(27, 56)
        };
        _current.Location = new Point(27, 91);
        _current.AutoSize = true;

        var targetLabel = new Label { Text = "目标分辨率：", AutoSize = true, Location = new Point(27, 132) };
        _width.Location = new Point(125, 127);
        var x = new Label { Text = "×", AutoSize = true, Location = new Point(242, 132) };
        _height.Location = new Point(263, 127);
        var hz = new Label { Text = "Hz", AutoSize = true, Location = new Point(369, 132) };
        _refresh.Location = new Point(397, 127);

        _auto.Location = new Point(27, 174);
        _test.Location = new Point(27, 210);
        _apply.Location = new Point(155, 210);
        _restore.Location = new Point(260, 210);
        _status.Location = new Point(27, 258);
        _status.AutoSize = true;
        _status.MaximumSize = new Size(540, 0);

        Controls.AddRange([title, subtitle, _current, targetLabel, _width, x, _height, hz,
            _refresh, _auto, _test, _apply, _restore, _status]);

        Load += (_, _) =>
        {
            var mode = DisplayMode.GetCurrent();
            if (mode is not null)
            {
                int fourThreeWidth = (int)Math.Round(mode.Height * 4.0 / 3.0 / 8.0) * 8;
                _width.Value = Math.Clamp(fourThreeWidth, (int)_width.Minimum, (int)_width.Maximum);
                _height.Value = Math.Clamp(mode.Height, (int)_height.Minimum, (int)_height.Maximum);
                _refresh.Value = Math.Clamp(mode.RefreshRate, (int)_refresh.Minimum, (int)_refresh.Maximum);
            }
            RefreshCurrent();
            RegisterHotKey(Handle, _hotKeyId, 0, (uint)Keys.F10);
            SetStatus("就绪。先在 NVIDIA 控制面板设置 GPU 全屏缩放，再测试目标模式。F10 可紧急恢复。");
        };

        _test.Click += (_, _) => TestTarget();
        _apply.Click += (_, _) => ApplyTarget();
        _restore.Click += (_, _) => RestoreOriginal();
        _timer.Tick += (_, _) => MonitorGame();
        _timer.Start();
    }

    private void RefreshCurrent()
    {
        var mode = DisplayMode.GetCurrent();
        _current.Text = mode is null ? "当前桌面：读取失败" : $"当前桌面：{mode}";
    }

    private void SetStatus(string text)
    {
        _status.Text = "状态：" + text;
        RefreshCurrent();
    }

    private bool ValidInput()
    {
        int w = (int)_width.Value, h = (int)_height.Value, r = (int)_refresh.Value;
        if (Math.Abs(w * 3.0 - h * 4.0) > 8)
        {
            SetStatus("目标分辨率不是 4:3，请检查宽高。");
            return false;
        }
        if (r < 24)
        {
            SetStatus("刷新率不正确。");
            return false;
        }
        return true;
    }

    private void TestTarget()
    {
        if (!ValidInput()) return;
        if (DisplayMode.Test((int)_width.Value, (int)_height.Value, (int)_refresh.Value, out string msg))
            SetStatus(msg);
        else
            SetStatus(msg);
    }

    private void ApplyTarget()
    {
        if (_busy || !ValidInput()) return;
        _original ??= DisplayMode.GetCurrent();
        if (_original is null)
        {
            SetStatus("读取原始显示模式失败，取消切换。");
            return;
        }

        _busy = true;
        try
        {
            if (DisplayMode.Test((int)_width.Value, (int)_height.Value, (int)_refresh.Value, out string testMsg))
            {
                if (DisplayMode.TrySet((int)_width.Value, (int)_height.Value, (int)_refresh.Value, out string applyMsg))
                {
                    _stretched = true;
                    SetStatus(applyMsg + " 若画面异常，按 F10 或点击恢复。");
                }
                else SetStatus(applyMsg);
            }
            else SetStatus(testMsg);
        }
        finally { _busy = false; }
    }

    private bool IsGameRunning()
    {
        try { return Process.GetProcessesByName(GameProcessName).Length > 0; }
        catch { return false; }
    }

    private void MonitorGame()
    {
        bool running = IsGameRunning();
        if (running && !_gameWasRunning && _auto.Checked && !_stretched)
            ApplyTarget();
        else if (!running && _gameWasRunning && _stretched)
            RestoreOriginal();
        _gameWasRunning = running;
    }

    private void RestoreOriginal()
    {
        if (_busy) return;
        if (_original is null)
        {
            SetStatus("尚未保存原始显示模式。");
            return;
        }

        _busy = true;
        try
        {
            if (DisplayMode.TryRestore(_original, out string msg))
            {
                _stretched = false;
                SetStatus("已恢复原始桌面：" + msg);
            }
            else SetStatus("恢复失败：" + msg + "。请到 Windows 显示设置手动恢复。");
        }
        finally { _busy = false; }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _timer.Stop();
        UnregisterHotKey(Handle, _hotKeyId);
        if (_stretched && _original is not null)
            DisplayMode.TryRestore(_original, out _);
        base.OnFormClosing(e);
    }
}
