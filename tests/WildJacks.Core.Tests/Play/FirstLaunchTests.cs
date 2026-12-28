using WildJacks.Core.Play;

namespace WildJacks.Core.Tests.Play;

public class FirstLaunchTests
{
    [Fact]
    public void A_fresh_install_shows_the_first_launch_screen()
    {
        Assert.False(FirstLaunch.IsDone(settingsFileExists: false, savedFlag: null));
    }

    [Fact]
    public void Players_with_settings_from_an_earlier_version_never_see_it()
    {
        Assert.True(FirstLaunch.IsDone(settingsFileExists: true, savedFlag: null));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_saved_flag_decides(bool saved)
    {
        // A file saved during the first launch (say the text size was picked) without pressing Start still shows it again.
        Assert.Equal(saved, FirstLaunch.IsDone(settingsFileExists: true, savedFlag: saved));
    }
}
