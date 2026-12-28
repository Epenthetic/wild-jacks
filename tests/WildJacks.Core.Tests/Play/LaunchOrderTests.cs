using WildJacks.Core.Play;

namespace WildJacks.Core.Tests.Play;

public class LaunchOrderTests
{
    [Fact]
    public void The_game_starts_on_the_welcome_screen()
    {
        Assert.Equal(LaunchScreen.Welcome, LaunchOrder.First);
    }

    [Fact]
    public void A_fresh_install_goes_from_welcome_to_first_launch_to_home()
    {
        var next = LaunchOrder.Next(LaunchScreen.Welcome, firstLaunchDone: false);
        Assert.Equal(LaunchScreen.FirstLaunch, next);
        Assert.Equal(LaunchScreen.Home, LaunchOrder.Next(next, firstLaunchDone: false));
    }

    [Fact]
    public void Returning_players_go_from_welcome_straight_home()
    {
        Assert.Equal(LaunchScreen.Home, LaunchOrder.Next(LaunchScreen.Welcome, firstLaunchDone: true));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_home_screen_never_leads_back_to_the_welcome_screen(bool firstLaunchDone)
    {
        Assert.Equal(LaunchScreen.Home, LaunchOrder.Next(LaunchScreen.Home, firstLaunchDone));
    }
}
