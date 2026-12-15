using System.Text.RegularExpressions;
using Microsoft.Playwright;
using WebClient.Testing;

namespace WebClient.Tests;

/// <summary>
/// E2E tests for the connection warning (WebClientBase's ConnectionWarning, mounted once in App.razor), which shows
/// only while the session's connection is unhealthy. Requires a running game server and web client: a hand-started
/// pair, or the one run_e2e.py starts.
/// </summary>
[TestFixture]
public class ConnectionWarningTests : GamePageTest
{
    /// <summary>
    /// The server goes quiet: its messages are held back, so the SDK sees no reads and marks the connection unhealthy
    /// (after the transport's WarnAfterReadDuration, 15 s). The warning shows then, in the top layer, and goes away once
    /// the held messages arrive, before the transport's read timeout would drop the connection.
    /// </summary>
    [Test]
    public async Task ShowsOnlyWhileTheServerIsQuiet()
    {
        // The server's messages while they are held back; null while they are forwarded.
        List<IWebSocketFrame>? held = null;
        object gate = new();
        IWebSocketRoute? toPage = null;
        await Page.RouteWebSocketAsync(new Regex("."), page =>
        {
            toPage = page;
            IWebSocketRoute server = page.ConnectToServer();
            server.OnMessage(frame =>
            {
                lock (gate)
                {
                    if (held != null)
                        held.Add(frame);
                    else
                        Forward(page, frame);
                }
            });
        });

        await Page.GotoAsync(ClientUrl());
        await ExpectConnectedAsync(Page);
        ILocator warning = Page.GetByTestId("connection-warning");
        await Expect(warning).ToHaveCountAsync(0);

        lock (gate)
            held = [];
        await Expect(warning).ToBeVisibleAsync(new() { Timeout = 25_000 });
        await Expect(warning).ToHaveTextAsync("Connection unhealthy");
        Assert.That(await warning.EvaluateAsync<bool>("e => e.matches(':popover-open')"), Is.True, "the warning is not in the top layer");

        lock (gate)
        {
            foreach (IWebSocketFrame frame in held!)
                Forward(toPage!, frame);
            held = null;
        }
        await Expect(warning).ToHaveCountAsync(0, new() { Timeout = 10_000 });
        await ExpectConnectedAsync(Page);
    }

    private static void Forward(IWebSocketRoute page, IWebSocketFrame frame)
    {
        if (frame.Binary != null)
            page.Send(frame.Binary);
        else
            page.Send(frame.Text!);
    }
}
