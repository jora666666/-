using System.Runtime.InteropServices;

namespace NvidiaTrueStretch;

internal static class DisplayMode
{
    private const int ENUM_CURRENT_SETTINGS = -1;
    private const int CDS_TEST = 0x00000002;
    private const int DM_BITSPERPEL = 0x00040000;
    private const int DM_PELSWIDTH = 0x00080000;
    private const int DM_PELSHEIGHT = 0x00100000;
    private const int DM_DISPLAYFREQUENCY = 0x00400000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmDeviceName;
        public short dmSpecVersion;
        public short dmDriverVersion;
        public short dmSize;
        public short dmDriverExtra;
        public int dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public int dmDisplayOrientation;
        public int dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel;
        public int dmPelsWidth;
        public int dmPelsHeight;
        public int dmDisplayFlags;
        public int dmDisplayFrequency;
        public int dmICMMethod;
        public int dmICMIntent;
        public int dmMediaType;
        public int dmDitherType;
        public int dmReserved1;
        public int dmReserved2;
        public int dmPanningWidth;
        public int dmPanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettings(string? deviceName, int modeNum, ref DEVMODE devMode);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ChangeDisplaySettingsEx(
        string? deviceName, ref DEVMODE devMode, IntPtr hwnd, int flags, IntPtr lParam);

    public sealed record Mode(int Width, int Height, int RefreshRate, int BitsPerPixel)
    {
        public override string ToString() => $"{Width}×{Height} @ {RefreshRate}Hz";
    }

    private static DEVMODE NewDevMode() => new()
    {
        dmDeviceName = new string('\0', 32),
        dmFormName = new string('\0', 32),
        dmSize = (short)Marshal.SizeOf<DEVMODE>()
    };

    public static Mode? GetCurrent()
    {
        var dm = NewDevMode();
        if (!EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref dm)) return null;
        return new Mode(dm.dmPelsWidth, dm.dmPelsHeight, dm.dmDisplayFrequency, dm.dmBitsPerPel);
    }

    public static bool IsModeAvailable(int width, int height, int refresh, out string message)
    {
        var dm = NewDevMode();
        for (int i = 0; EnumDisplaySettings(null, i, ref dm); i++)
        {
            if (dm.dmPelsWidth == width && dm.dmPelsHeight == height &&
                (dm.dmDisplayFrequency == refresh || dm.dmDisplayFrequency == 0))
            {
                message = $"Windows 显示模式列表中存在 {width}×{height} @ {refresh}Hz（最终以测试结果为准）。";
                return true;
            }
            dm = NewDevMode();
        }

        message = $"Windows 显示模式列表中未找到 {width}×{height} @ {refresh}Hz。请先在 NVIDIA 控制面板创建并测试自定义分辨率。";
        return false;
    }

    public static bool Test(int width, int height, int refresh, out string message)
        => Change(width, height, refresh, CDS_TEST, out message);

    public static bool TrySet(int width, int height, int refresh, out string message)
        => Change(width, height, refresh, 0, out message);

    private static bool Change(int width, int height, int refresh, int flags, out string message)
    {
        var dm = NewDevMode();
        if (!EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref dm))
        {
            message = "无法读取当前显示器模式。";
            return false;
        }

        dm.dmPelsWidth = width;
        dm.dmPelsHeight = height;
        dm.dmDisplayFrequency = refresh;
        dm.dmFields = DM_PELSWIDTH | DM_PELSHEIGHT | DM_DISPLAYFREQUENCY | DM_BITSPERPEL;

        int result = ChangeDisplaySettingsEx(null, ref dm, IntPtr.Zero, flags, IntPtr.Zero);
        if (result != 0)
        {
            message = $"Windows/NVIDIA 驱动拒绝该显示模式（返回代码 {result}）。没有应用设置。";
            return false;
        }

        message = flags == CDS_TEST
            ? $"测试通过：{width}×{height} @ {refresh}Hz，可以尝试应用。"
            : $"已切换到 {width}×{height} @ {refresh}Hz。";
        return true;
    }

    public static bool TryRestore(Mode mode, out string message)
        => TrySet(mode.Width, mode.Height, mode.RefreshRate, out message);
}
