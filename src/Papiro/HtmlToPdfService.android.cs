#if ANDROID
using Android.OS;
using Android.Print;
using Android.Webkit;
using AndroidWebView = Android.Webkit.WebView;

namespace CwSoftware.Papiro;

/// <summary>
/// Android: the WebView prints itself (Chromium's own print layout), so page breaks follow the CSS and the text stays text.
/// </summary>
public partial class HtmlToPdfService
{
    // Chromium prints 96 CSS pixels per inch and a point is 1/72 inch. The zoom makes one CSS pixel equal one point,
    // the same as on iOS, so an A4 page is 595 CSS pixels wide on both platforms.
    private const string OnePixelPerPoint = "@media print{html{zoom:1.33333}}";
    private const double Zoom = 1.33333;

    // One dot per point. The WebView reads the margins in dots as if they were points, so any other value multiplies them.
    // It does not reduce the quality: the output is vector.
    private const int Dpi = 72;

    private partial Task RenderAsync(string html, string filePath, HtmlToPdfOptions options, CancellationToken cancellationToken)
        => MainThread.InvokeOnMainThreadAsync(async () =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            var webView = new AndroidWebView(Platform.CurrentActivity ?? Platform.AppContext);
            try
            {
                webView.Settings.JavaScriptEnabled = true;
                webView.Settings.DomStorageEnabled = true;
                // The system font size must not change the layout of the document.
                webView.Settings.TextZoom = 100;

                await LoadAsync(webView, PrintStyles.AddTo(html, OnePixelPerPoint), options.BaseUrl, cancellationToken);
                await WaitForFontsAsync(webView, cancellationToken);
                await Task.Delay(options.RenderDelay, cancellationToken);
                await PrintAsync(webView, filePath, options, cancellationToken);
            }
            finally
            {
                // Frees the native (Chromium) memory now instead of waiting for the GC.
                webView.StopLoading();
                webView.Destroy();
            }
        });

    private static async Task LoadAsync(AndroidWebView webView, string html, string? baseUrl, CancellationToken cancellationToken)
    {
        var loaded = new TaskCompletionSource();
        webView.SetWebViewClient(new LoadClient(loaded));
        webView.LoadDataWithBaseURL(baseUrl, html, "text/html", "utf-8", null);
        await loaded.Task.WaitAsync(cancellationToken);
    }

    private static async Task WaitForFontsAsync(AndroidWebView webView, CancellationToken cancellationToken)
    {
        while (true)
        {
            var ready = new TaskCompletionSource<string?>();
            webView.EvaluateJavascript("document.fonts.status", new ValueCallback(ready));
            if (await ready.Task.WaitAsync(cancellationToken) != "\"loading\"")
                return;

            await Task.Delay(50, cancellationToken);
        }
    }

    private static async Task PrintAsync(AndroidWebView webView, string filePath, HtmlToPdfOptions options, CancellationToken cancellationToken)
    {
        var paper = options.Paper;
        var margins = options.Margins;
        // The zoom of the page also applies to its margins.
        PrintAttributes.Margins minMargins = new(
            Mils(margins.Left / Zoom), Mils(margins.Top / Zoom), Mils(margins.Right / Zoom), Mils(margins.Bottom / Zoom));

        using var attributes = new PrintAttributes.Builder()
            .SetMediaSize(new PrintAttributes.MediaSize("papiro", "Papiro", Mils(paper.Width), Mils(paper.Height)))!
            .SetMinMargins(minMargins)!
            .SetResolution(new PrintAttributes.Resolution("papiro", "Papiro", Dpi, Dpi))!
            .SetColorMode(PrintColorMode.Color)!
            .Build()!;

        using var adapter = webView.CreatePrintDocumentAdapter(Path.GetFileNameWithoutExtension(filePath));
        using var file = new Java.IO.File(filePath);
        var output = ParcelFileDescriptor.Open(file, ParcelFileMode.ReadWrite | ParcelFileMode.Create | ParcelFileMode.Truncate)!;
        // Not disposed here: after a cancellation, Chromium still uses them for a moment.
        var cancel = new CancellationSignal();

        var written = new TaskCompletionSource<string?>();
        var callback = new ValueCallback(written);

        PapiroPrint.Write(adapter, attributes, output, cancel, callback);

        using var registration = cancellationToken.Register(cancel.Cancel);
        try
        {
            if (await written.Task.WaitAsync(cancellationToken) is { } error)
                throw new InvalidOperationException(error);
        }
        finally
        {
            // Closing the file while Chromium is still writing could send the bytes to another file.
            _ = written.Task.ContinueWith(_ => output.Close(), TaskScheduler.Default);
        }
    }

    private static int Mils(double points) => (int)Math.Ceiling(points * 1000 / 72);

    private sealed class ValueCallback(TaskCompletionSource<string?> result) : Java.Lang.Object, IValueCallback
    {
        public void OnReceiveValue(Java.Lang.Object? value) => result.TrySetResult(value?.ToString());
    }

    private sealed class LoadClient(TaskCompletionSource loaded) : WebViewClient
    {
        public override void OnPageFinished(AndroidWebView? view, string? url) => loaded.TrySetResult();

        // Only the page itself: a missing image must not lose the document.
        public override void OnReceivedError(AndroidWebView? view, IWebResourceRequest? request, WebResourceError? error)
        {
            if (request?.IsForMainFrame == true)
                loaded.TrySetException(new InvalidOperationException($"WebView Error: {error?.Description} (Code: {error?.ErrorCode})"));
        }

        // The renderer can be killed for lack of memory. Without this override, Android would close the whole app.
        public override bool OnRenderProcessGone(AndroidWebView? view, RenderProcessGoneDetail? detail)
        {
            loaded.TrySetException(new InvalidOperationException("The WebView process was closed by the system."));
            return true;
        }
    }
}
#endif
