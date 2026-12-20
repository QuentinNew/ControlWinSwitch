using ControlWinSwitch.Native;
using ControlWinSwitch.UI;
using Xunit;

namespace ControlWinSwitch.Tests;

public class MenuStatusTests
{
    [Theory]
    [InlineData(0, 0, 76, 76)]     // unplugged
    [InlineData(0, 4, 3, 3)]       // unplugged, critical
    [InlineData(1, 8, 76, -1)]     // plugged in, charging
    [InlineData(1, 128, 255, -1)]  // desktop PC
    [InlineData(0, 128, 0, -1)]    // no battery
    [InlineData(0, 0, 255, -1)]    // percentage unknown
    [InlineData(255, 255, 50, -1)] // power source unknown
    public void BatteryShowsOnlyWhenUnplugged(byte line, byte flag, byte percent, int expected) =>
        Assert.Equal(expected, MenuStatus.BatteryOf(new SYSTEM_POWER_STATUS { ACLineStatus = line, BatteryFlag = flag, BatteryLifePercent = percent }));
}
