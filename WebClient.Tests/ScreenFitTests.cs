using Microsoft.Playwright;

namespace WebClient.Tests;

// TODO: Example content, replace with your own. The test waits for the example's Click button. Keep a test like it for
// each of the game's screens.

[TestFixture]
public class ScreenFitTests : GamePageTest
{
    [Test]
    public async Task HomeScreen_FitsTheWindow()
    {
        ExpectNoGameServerConnections();
        await Page.GotoAsync(OfflineUrl);
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Click" })).ToBeVisibleAsync(new() { Timeout = 30000 });

        await ExpectScreenFitsAsync(Page);
    }
}
