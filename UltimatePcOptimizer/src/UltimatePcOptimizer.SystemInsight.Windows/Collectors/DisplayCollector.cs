using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.SystemInsight.Windows.Collectors;

/// <summary>
/// Reads each display's current and maximum refresh rate via EnumDisplaySettings
/// (spec fiche 23: distinguish really-active vs supported refresh). This is a
/// read-only enumeration — it never changes the display mode.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class DisplayCollector
{
    private const int ENUM_CURRENT_SETTINGS = -1;

    public static IReadOnlyList<DisplayInfo> Collect(DateTimeOffset at, List<string> notes)
    {
        var result = new List<DisplayInfo>();
        try
        {
            var device = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
            uint index = 0;
            while (EnumDisplayDevices(null, index, ref device, 0))
            {
                index++;
                // Skip mirrors and devices not attached to the desktop.
                if ((device.StateFlags & DISPLAY_DEVICE_ATTACHED_TO_DESKTOP) == 0) continue;

                var name = device.DeviceString;
                var current = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
                int active = 0, maxHz = 0, w = 0, h = 0;
                if (EnumDisplaySettings(device.DeviceName, ENUM_CURRENT_SETTINGS, ref current))
                {
                    active = (int)current.dmDisplayFrequency;
                    w = current.dmPelsWidth; h = current.dmPelsHeight;
                }

                // Enumerate all modes at the current resolution to find the max refresh.
                var probe = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
                int mode = 0;
                while (EnumDisplaySettings(device.DeviceName, mode, ref probe))
                {
                    mode++;
                    if (probe.dmPelsWidth == w && probe.dmPelsHeight == h)
                        maxHz = Math.Max(maxHz, (int)probe.dmDisplayFrequency);
                }

                result.Add(new DisplayInfo
                {
                    Name = Sourced(name, at),
                    WidthPx = SourcedInt(w, at),
                    HeightPx = SourcedInt(h, at),
                    ActiveRefreshHz = active > 0
                        ? SourcedValue<int>.From(active, "user32!EnumDisplaySettings", at)
                        : SourcedValue<int>.Missing("user32!EnumDisplaySettings", at),
                    MaxSupportedRefreshHz = maxHz > 0
                        ? SourcedValue<int>.From(maxHz, "user32!EnumDisplaySettings", at)
                        : SourcedValue<int>.Missing("user32!EnumDisplaySettings", at),
                });
            }
        }
        catch (Exception ex)
        {
            notes.Add($"Écrans : énumération impossible ({ex.GetType().Name}).");
        }

        if (result.Count == 0)
            notes.Add("Écrans : aucun affichage actif détecté (ou pilote d'affichage générique).");
        return result;
    }

    private static SourcedValue<string> Sourced(string? v, DateTimeOffset at) =>
        string.IsNullOrWhiteSpace(v)
            ? SourcedValue<string>.Missing("user32!EnumDisplayDevices", at)
            : SourcedValue<string>.From(v!, "user32!EnumDisplayDevices", at);

    private static SourcedValue<int> SourcedInt(int v, DateTimeOffset at) =>
        v > 0 ? SourcedValue<int>.From(v, "user32!EnumDisplaySettings", at)
              : SourcedValue<int>.Missing("user32!EnumDisplaySettings", at);

    private const int DISPLAY_DEVICE_ATTACHED_TO_DESKTOP = 0x1;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplayDevices(string? lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettings(string? lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public int dmFields;
        public int dmPositionX, dmPositionY;
        public int dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel, dmPelsWidth, dmPelsHeight;
        public int dmDisplayFlags, dmDisplayFrequency;
        public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType;
        public int dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }
}
