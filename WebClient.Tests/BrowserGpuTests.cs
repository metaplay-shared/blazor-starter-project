namespace WebClient.Tests;

/// <summary>
/// Checks that the test browsers have WebGL on any machine, including CI without a GPU (<see cref="BrowserGpu"/>), and
/// logs the renderer.
/// Requires a running web client: a hand-started one, or the one run_e2e.py starts.
/// </summary>
[TestFixture]
public class BrowserGpuTests : GamePageTest
{
    /// <summary>The renderer WebGL reports, or an empty string when the page has no WebGL.</summary>
    const string RendererScript = """
        () => {
          const gl = document.createElement('canvas').getContext('webgl2');
          if (!gl) return '';
          const info = gl.getExtension('WEBGL_debug_renderer_info');
          return info ? gl.getParameter(info.UNMASKED_RENDERER_WEBGL) : gl.getParameter(gl.RENDERER);
        }
        """;

    [Test]
    public async Task TheBrowser_HasWebGL()
    {
        await Page.GotoAsync(ClientUrl());
        string renderer = await Page.EvaluateAsync<string>(RendererScript);
        TestContext.Out.WriteLine($"WebGL renderer: {renderer}");

        Assert.That(renderer, Is.Not.Empty, "The browser has no WebGL.");
        if (BrowserGpu.HasWslGpu && !BrowserGpu.IsSoftwareOnly)
        {
            Assert.That(
                renderer, Does.Not.Contain("SwiftShader"), "WSL2 has a GPU, but the browser draws in software.");
        }
    }
}
