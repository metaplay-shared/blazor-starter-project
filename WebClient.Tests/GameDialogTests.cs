using Microsoft.Playwright;

namespace WebClient.Tests;

/// <summary>
/// E2E tests for the two modes of WebClientBase's GameDialog, driven through its script on a loaded page: with an
/// owner (OnClose), Escape and a press on the dimmed area call Close; without one, nothing dismisses the dialog.
/// </summary>
[TestFixture]
public class GameDialogTests : GamePageTest
{
    /// <summary>
    /// Opens a dialog with one button, as GameDialog renders it. With <paramref name="dismissable"/>, the owner
    /// counts its Close calls in <c>window.closes</c>.
    /// </summary>
    private async Task<ILocator> OpenDialogAsync(bool dismissable)
    {
        await Page.GotoAsync(ClientUrl());
        await ExpectConnectedAsync(Page);
        await Page.EvaluateAsync(@"dismissable => {
            const dialog = document.createElement('dialog');
            dialog.className = 'mp-dialog';
            dialog.dataset.testid = 'test-dialog';
            dialog.innerHTML = '<button type=""button"">Inside</button>';
            document.body.append(dialog);
            window.closes = 0;
            mpGameDialog.show(dialog, dismissable ? { invokeMethodAsync: () => window.closes++ } : null);
        }", dismissable);
        ILocator dialog = Page.GetByTestId("test-dialog");
        await Expect(dialog).ToBeVisibleAsync();
        return dialog;
    }

    private Task<int> ClosesAsync() => Page.EvaluateAsync<int>("() => window.closes");

    [Test]
    public async Task WithOnClose_EscapeAndTheDimmedAreaCallIt()
    {
        ILocator dialog = await OpenDialogAsync(dismissable: true);
        await Expect(dialog.GetByRole(AriaRole.Button)).ToBeFocusedAsync();

        await dialog.GetByRole(AriaRole.Button).ClickAsync();
        Assert.That(await ClosesAsync(), Is.EqualTo(0), "a press inside the panel called Close");

        await Page.Keyboard.PressAsync("Escape");
        Assert.That(await ClosesAsync(), Is.EqualTo(1), "Escape did not call Close");

        await Page.Mouse.ClickAsync(5, 5);
        Assert.That(await ClosesAsync(), Is.EqualTo(2), "a press on the dimmed area did not call Close");

        // The owner decides: until it stops rendering the dialog, the dialog stays open.
        await Expect(dialog).ToBeVisibleAsync();
    }

    [Test]
    public async Task WithoutOnClose_NothingDismissesIt()
    {
        ILocator dialog = await OpenDialogAsync(dismissable: false);

        await Page.Keyboard.PressAsync("Escape");
        await Page.Mouse.ClickAsync(5, 5);
        await Expect(dialog).ToBeVisibleAsync();

        // The browser can close a dialog regardless, such as on a repeated Escape. It reopens.
        await dialog.EvaluateAsync("dialog => dialog.close()");
        await Expect(dialog).ToBeVisibleAsync();
        Assert.That(await dialog.EvaluateAsync<bool>("dialog => dialog.matches(':modal')"), Is.True);
    }
}
