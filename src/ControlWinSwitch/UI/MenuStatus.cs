using ControlWinSwitch.Native;
using static ControlWinSwitch.Native.Win32;

namespace ControlWinSwitch.UI;

/// <summary>
/// The clock and PC battery shown above the controllers in both menu layouts. <paramref name="Battery"/> is the charge in
/// percent, or -1 when the PC is plugged in or has no battery.
/// </summary>
internal readonly record struct MenuStatus(string Time, int Battery)
{
    private const string ClockGlyph = "\uE823", PcGlyph = "\uE7F8"; // Recent (a clock face), a laptop
    private const int IconDip = 18, IconGapDip = 5, ItemGapDip = 16;
    private const int LowPercent = 30, CriticalPercent = 15;

    private static readonly uint Amber = Rgb(0xE0, 0xA1, 0x2B), Red = Rgb(0xF2, 0x5C, 0x5C);

    public static unsafe MenuStatus Read()
    {
        SYSTEM_POWER_STATUS power;
        return new MenuStatus(CurrentTime(), GetSystemPowerStatus(&power) != 0 ? BatteryOf(power) : -1);
    }

    internal static int BatteryOf(SYSTEM_POWER_STATUS power)
    {
        const byte onBattery = 0, noBattery = 128;
        bool known = power.BatteryLifePercent <= 100 && (power.BatteryFlag == 255 || (power.BatteryFlag & noBattery) == 0); // 255 = unknown
        return power.ACLineStatus == onBattery && known ? power.BatteryLifePercent : -1;
    }

    /// <summary>The time in the user's Windows short format (asked from Windows: the app runs with invariant globalization).</summary>
    private static unsafe string CurrentTime()
    {
        const int size = 80;
        char* format = stackalloc char[size], text = stackalloc char[size];
        bool ok = GetLocaleInfoEx(null, LOCALE_SSHORTTIME, format, size) != 0 && GetTimeFormatEx(null, 0, null, format, text, size) != 0;
        return ok ? new string(text) : DateTime.Now.ToString("HH:mm");
    }

    private string BatteryText => $"{Battery}%";

    public int Width(uint dpi)
    {
        int width = ItemWidth(dpi, Time);
        return Battery < 0 ? width : width + Px(dpi, ItemGapDip) + ItemWidth(dpi, BatteryText);
    }

    /// <summary>Clock then battery, centered on (<paramref name="cx"/>, <paramref name="cy"/>).</summary>
    public void Paint(nint dc, uint dpi, int cx, int cy)
    {
        int x = cx - Width(dpi) / 2;
        PaintItem(dc, dpi, ClockGlyph, Time, Gdi.TextColor, x, cy);
        if (Battery < 0) return;
        uint color = Battery <= CriticalPercent ? Red : Battery <= LowPercent ? Amber : Gdi.TextColor;
        PaintItem(dc, dpi, PcGlyph, BatteryText, color, x + ItemWidth(dpi, Time) + Px(dpi, ItemGapDip), cy);
    }

    private static int ItemWidth(uint dpi, string text) =>
        Px(dpi, IconDip) + Px(dpi, IconGapDip) + RadialOverlay.MeasureText(text, Gdi.GetFonts(dpi).Detail);

    private static void PaintItem(nint dc, uint dpi, string glyph, string text, uint color, int x, int cy)
    {
        var fonts = Gdi.GetFonts(dpi);
        int half = Px(dpi, 14), icon = Px(dpi, IconDip), drop = Px(dpi, 2); // the glyphs sit higher than the digits
        Gdi.Text(dc, fonts.GlyphSmall, color, glyph, x, cy - half + drop, x + icon, cy + half + drop, DT_CENTER | DT_SINGLELINE | DT_VCENTER);
        Gdi.Text(dc, fonts.Detail, color, text, x + icon + Px(dpi, IconGapDip), cy - half, x + ItemWidth(dpi, text) + Px(dpi, 2), cy + half,
            DT_LEFT | DT_SINGLELINE | DT_VCENTER);
    }

    private static int Px(uint dpi, int dip) => (int)Math.Round(dip * dpi / 96.0);
}
