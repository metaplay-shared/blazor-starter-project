using Microsoft.Playwright;
using WebClient.Testing;

namespace WebClient.Tests;

/// <summary>
/// E2E tests of how a server restart, such as a deploy, affects a player who is playing. The fixture starts its own
/// game server (<see cref="GameServerProcess"/>), so it is <c>[NonParallelizable]</c>.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ServerRestartTests : GamePageTest
{
    static GameServerProcess? _server;

    [OneTimeSetUp]
    public static async Task StartServer() => _server = await GameServerProcess.StartAsync();

    [OneTimeTearDown]
    public static async Task StopServer()
    {
        if (_server != null)
            await _server.DisposeAsync();
        _server = null;
    }

    // TODO: Example content, replace with your own. The click count stands for whatever progress your game saves.
    [Test]
    public async Task Restart_KeepsThePlayersProgress()
    {
        await Page.GotoAsync(ClientUrl());
        TestState before = await ExpectConnectedAsync(Page);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Click" }).ClickAsync();
        TestState clicked = await ExpectTestStateAsync(Page, state => state.Clicks > 0, "a click in the model");

        // The client's count is its own prediction. A reload logs in again and shows the server's, so the server has
        // the click before it stops.
        await Page.GotoAsync(ClientUrl());
        await ExpectTestStateAsync(Page,
            state => state.ConnectionStatus == "Connected" && state.Clicks == clicked.Clicks, "the click on the server");
        before = await ExpectConnectedAsync(Page);

        // The client treats a lost server as a network loss and shows the Reconnect dialog. Wait for the dialog while
        // the server is still down. A server that comes back while the client is still resuming the session answers
        // that it is starting, and the client then reconnects on its own, so the dialog may never show.
        await _server!.StopAsync();
        ILocator reconnect = Page.GetByRole(AriaRole.Alertdialog).GetByRole(AriaRole.Button, new() { Name = "Reconnect" });
        await Expect(reconnect).ToBeVisibleAsync(new() { Timeout = 90000 });

        // The graceful stop saved the player, so reconnecting logs the same player in again, with the same progress.
        await _server.StartAgainAsync();
        await reconnect.ClickAsync();
        TestState after = await ExpectTestStateAsync(Page,
            state => state.ConnectionStatus == "Connected" && state.TotalLogins == before.TotalLogins + 1,
            "a login on the restarted server");
        Assert.That(after.PlayerId, Is.EqualTo(before.PlayerId));
        Assert.That(after.Clicks, Is.EqualTo(clicked.Clicks));
    }
}
