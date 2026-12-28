#if WINDOWS
using System.Text;
using Microsoft.Web.WebView2.Core;
using Rect = Windows.Foundation.Rect;

namespace CwSoftware.Papiro;

/// <summary>
/// Windows: a hidden WebView2 prints itself, so page breaks follow the CSS and the text stays text.
/// </summary>
public partial class HtmlToPdfService
{
    // Chromium prints 96 CSS pixels per inch and a point is 1/72 inch. This makes one CSS pixel equal one point, as on the other platforms.
    private const double Scale = 96.0 / 72;

    // HWND_MESSAGE: the parent of windows that are never shown, so no window of the app is needed.
    private static readonly CoreWebView2ControllerWindowReference HiddenWindow
        = CoreWebView2ControllerWindowReference.CreateFromWindowHandle(unchecked((ulong)-3L));

    private partial Task RenderAsync(string html, string filePath, HtmlToPdfOptions options, CancellationToken cancellationToken)
        => MainThread.InvokeOnMainThreadAsync(async () =>
        {
            // The page is a file because NavigateToString is limited to 2 MB and cannot show local images.
            var pagePath = Path.Combine(Path.GetDirectoryName(filePath)!, $"{Guid.NewGuid():N}.html");
            CoreWebView2Controller? controller = null;
            try
            {
                // The BOM makes the encoding win over any <meta charset> in the document.
                await File.WriteAllTextAsync(pagePath, PrintStyles.AddTo(html, baseUrl: options.BaseUrl),
                    new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), cancellationToken);

                // The default data folder is next to the .exe, where an installed app cannot write.
                var environment = await CoreWebView2Environment.CreateWithOptionsAsync(
                    null, Path.Combine(FileSystem.AppDataDirectory, "papiro_webview2"), new CoreWebView2EnvironmentOptions());

                controller = await environment.CreateCoreWebView2ControllerAsync(HiddenWindow);
                cancellationToken.ThrowIfCancellationRequested();

                controller.Bounds = new Rect(0, 0, options.Paper.Width, options.Paper.Height);
                var webView = controller.CoreWebView2;
                // Nobody could close an alert() in a hidden page.
                webView.Settings.AreDefaultScriptDialogsEnabled = false;

                await LoadAsync(webView, new Uri(pagePath).AbsoluteUri, cancellationToken);
                await WaitForFontsAsync(webView, cancellationToken);
                await Task.Delay(options.RenderDelay, cancellationToken);

                if (!await webView.PrintToPdfAsync(filePath, CreatePrintSettings(environment, options)).AsTask().WaitAsync(cancellationToken))
                    throw new IOException("WebView2 could not save the PDF.");
            }
            finally
            {
                controller?.Close();
                try { File.Delete(pagePath); } catch { /* best effort */ }
            }
        });

    private static async Task LoadAsync(CoreWebView2 webView, string url, CancellationToken cancellationToken)
    {
        var loaded = new TaskCompletionSource();

        // Only the page itself: a missing image does not fail the navigation.
        webView.NavigationCompleted += (_, e) =>
        {
            if (e.IsSuccess)
                loaded.TrySetResult();
            else
                loaded.TrySetException(new InvalidOperationException($"WebView2 error: {e.WebErrorStatus}"));
        };
        webView.ProcessFailed += (_, e) =>
            loaded.TrySetException(new InvalidOperationException($"The WebView2 process failed: {e.ProcessFailedKind}"));

        webView.Navigate(url);
        await loaded.Task.WaitAsync(cancellationToken);
    }

    private static async Task WaitForFontsAsync(CoreWebView2 webView, CancellationToken cancellationToken)
    {
        while (await webView.ExecuteScriptAsync("document.fonts.status").AsTask().WaitAsync(cancellationToken) == "\"loading\"")
            await Task.Delay(50, cancellationToken);
    }

    private static CoreWebView2PrintSettings CreatePrintSettings(CoreWebView2Environment environment, HtmlToPdfOptions options)
    {
        var settings = environment.CreatePrintSettings();
        settings.ScaleFactor = Scale;
        settings.ShouldPrintBackgrounds = true;
        settings.ShouldPrintHeaderAndFooter = false;
        // In inches. Paper is already rotated, so the orientation stays the default (portrait).
        settings.PageWidth = options.Paper.Width / 72;
        settings.PageHeight = options.Paper.Height / 72;
        settings.MarginLeft = options.Margins.Left / 72;
        settings.MarginTop = options.Margins.Top / 72;
        settings.MarginRight = options.Margins.Right / 72;
        settings.MarginBottom = options.Margins.Bottom / 72;
        return settings;
    }
}
#endif
