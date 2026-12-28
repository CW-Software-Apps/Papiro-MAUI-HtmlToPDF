using CwSoftware.Papiro;
namespace PapiroSample.WinUI;
public partial class App
{
    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        base.OnLaunched(args);
        _ = RunAsync(Environment.GetEnvironmentVariable("PAPIRO_SELFTEST")!);
    }
    static async Task RunAsync(string dir)
    {
        void Log(string s) => File.AppendAllText(Path.Combine(dir, "log.txt"), s + "\n");
        try
        {
            IHtmlToPdfService s = new HtmlToPdfService();
            var t = new PapiroSample.Services.TemplateService();
            async Task Do(string name, string html, HtmlToPdfOptions? o = null, CancellationToken ct = default)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var r = await s.ConvertAndSaveAsync(html, name, o ?? new(), ct);
                Log($"{name}: {r.IsSuccess} {r.ErrorMessage} {sw.ElapsedMilliseconds} ms {(r.IsSuccess ? new FileInfo(r.FilePath!).Length : 0)}");
                if (r.IsSuccess) File.Copy(r.FilePath!, Path.Combine(dir, name + ".pdf"), true);
            }
            Log("webview2 " + Microsoft.Web.WebView2.Core.CoreWebView2Environment.GetAvailableBrowserVersionString());
            foreach (var i in PapiroSample.Services.TemplateService.GetAvailableTemplates())
                await Do(i.FileName.Replace(".html", ""), await t.LoadTemplateAsync(i.FileName), i.Options);
            var min = await t.LoadTemplateAsync("minimalist_report.html");
            var k = min.LastIndexOf("</body>");
            await Do("issue2", min.Insert(k, "<div class='page-break'></div><div class='header'>This is my second page</div>").Replace("</head>", "<style>.page-break{break-after:page;page-break-after:always}</style></head>"));
            var box = "<html><head><meta charset='iso-8859-1'></head><body style='margin:0;background:#fde'><div style='width:200px;height:100px;background:#06c;color:#fff'>200x100 ação €</div><p id=x>no js</p><script>document.getElementById('x').textContent='js '+innerWidth;alert(1);setTimeout(()=>document.body.append('late'),800)</script></body></html>";
            await Do("landscape_letter", box, new() { Landscape = true, PageSize = PdfPageSize.Letter, Margins = new(72, 36, 18, 9), RenderDelay = TimeSpan.FromSeconds(1.2) });
            await Do("base_url", "<style>@font-face{font-family:q;src:url(OpenSans-Semibold.ttf)}p{font:30px q}</style><img src='papiro_logo.png' width=200><p>Local font ação</p>", new() { BaseUrl = new Uri(AppContext.BaseDirectory).AbsoluteUri });
            await Do("big_3mb", "<p>" + string.Join("</p><p>", Enumerable.Range(0, 30000).Select(i => $"Linha {i} " + new string('x', 80))) + "</p>");
            await Task.WhenAll(Enumerable.Range(0, 3).Select(i => Do("parallel" + i, $"<h1>doc {i}</h1>")));
            using var c = new CancellationTokenSource(500);
            await Do("cancel", box, new() { RenderDelay = TimeSpan.FromSeconds(20) }, c.Token);
            await Do("timeout", box, new() { RenderDelay = TimeSpan.FromSeconds(20), Timeout = TimeSpan.FromSeconds(2) });
            await Task.Run(() => Do("background_thread", "<h1>ok</h1>"));
            Log("left: " + string.Join(",", Directory.GetFiles(Path.Combine(FileSystem.CacheDirectory, "generated_pdfs")).Select(Path.GetFileName)));
        }
        catch (Exception e) { Log(e.ToString()); }
        Log("webview processes: " + System.Diagnostics.Process.GetProcessesByName("msedgewebview2").Length);
        Environment.Exit(0);
    }
}
