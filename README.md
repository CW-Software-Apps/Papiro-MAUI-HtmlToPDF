# Papiro: native HTML to PDF for .NET MAUI

![Papiro Logo](https://raw.githubusercontent.com/CW-Software-Apps/Papiro-MAUI-HtmlToPDF/main/PapiroLogo.png)

[![NuGet](https://img.shields.io/nuget/v/CwSoftware.Papiro.svg)](https://www.nuget.org/packages/CwSoftware.Papiro)
[![Downloads](https://img.shields.io/nuget/dt/CwSoftware.Papiro.svg)](https://www.nuget.org/packages/CwSoftware.Papiro)
[![.NET](https://img.shields.io/badge/.NET-10%20%7C%2011-purple)](https://dotnet.microsoft.com/)
[![Platforms](https://img.shields.io/badge/Platforms-Android%20%7C%20iOS%20%7C%20Windows-lightgrey)](#platform-support)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](https://github.com/CW-Software-Apps/Papiro-MAUI-HtmlToPDF/blob/main/README.md#license)
[![Buy Me a Coffee](https://img.shields.io/badge/Buy%20Me%20a%20Coffee-FFDD00?style=flat&logo=buymeacoffee&logoColor=000000)](https://buymeacoffee.com/wagenheimer)

Write your report in HTML and CSS, fill in the data, and get a real PDF on the device. Papiro uses the web engine that Android, iOS and Windows already have, so it adds no browser, no server and no paid license to your app.

```csharp
var result = await pdfService.ConvertAndSaveAsync("<h1>Hello, PDF!</h1>", "hello.pdf");
```

![Pages made with the sample templates: a colorful report and a long table with its header repeated on the second page](https://raw.githubusercontent.com/CW-Software-Apps/Papiro-MAUI-HtmlToPDF/main/docs/preview.png)

**Contents:** [Features](#features) · [Installation](#installation) · [Quick start](#quick-start) · [Page setup](#page-setup) · [Page breaks](#page-breaks) · [Templates](#templates) · [Images and fonts](#images-and-fonts) · [API](#api) · [Platform support](#platform-support) · [Troubleshooting](#troubleshooting) · [Upgrading from 1.x](#upgrading-from-1x)

## Features

- **Free and small.** MIT license and no third-party dependencies.
- **Whole rows.** Table rows and images are kept in one piece, table headers repeat on each page, and CSS page breaks work.
- **Text stays text.** It is sharp at any zoom, selectable and searchable.
- **Page setup.** A3, A4, A5, Letter, Legal or your own size, landscape and margins.
- **Same layout on every screen.** One CSS pixel is one point, whatever the screen density or the font size set on the device.
- **Templates.** `{{Tag}}` replacement and helpers for images, currency and dates.
- **Safe to wait for.** Time limit and `CancellationToken`, and errors come back in the result instead of being thrown.

> **New in 2.0:** Windows support, a new Android engine, page setup, cancellation and .NET 11. See [Upgrading from 1.x](#upgrading-from-1x).

## Installation

```bash
dotnet add package CwSoftware.Papiro
```

Then register the service in `MauiProgram.cs`:

```csharp
using CwSoftware.Papiro;

builder
    .UseMauiApp<App>()
    .UsePapiro();
```

## Quick start

Ask for `IHtmlToPdfService` in the constructor of a page, view model or service registered in the container:

```csharp
using CwSoftware.Papiro;

public class ReportService(IHtmlToPdfService pdfService)
{
    public async Task CreateAsync()
    {
        const string html = """
            <!DOCTYPE html>
            <html>
            <head>
                <style>
                    body { font-family: sans-serif; margin: 0; }
                    table { width: 100%; border-collapse: collapse; }
                    th { background: #6b4f2a; color: white; text-align: left; }
                    th, td { padding: 8px; border-bottom: 1px solid #ddd; }
                </style>
            </head>
            <body>
                <h1>Sales report</h1>
                <table>
                    <thead><tr><th>Product</th><th>Total</th></tr></thead>
                    <tbody>
                        <tr><td>Widget Pro</td><td>$1,500.00</td></tr>
                        <tr><td>Widget Basic</td><td>$2,500.00</td></tr>
                    </tbody>
                </table>
            </body>
            </html>
            """;

        var options = new HtmlToPdfOptions { Margins = new PdfMargins(40) };
        var result = await pdfService.ConvertAndSaveAsync(html, "sales.pdf", options);

        if (!result.IsSuccess)
        {
            // result.ErrorMessage says what went wrong.
            return;
        }

        await Launcher.Default.OpenAsync(new OpenFileRequest("Sales report", new ReadOnlyFile(result.FilePath!)));
    }
}
```

> **Important:** the PDF is saved in the app's cache folder. Papiro deletes files older than 24 hours from there on the next conversion, so copy the PDF somewhere else if you need to keep it.

## Page setup

```csharp
var options = new HtmlToPdfOptions
{
    PageSize = PdfPageSize.Letter,
    Landscape = true,
    Margins = new PdfMargins(horizontal: 40, vertical: 30)
};

var result = await pdfService.ConvertAndSaveAsync(html, "report.pdf", options, cancellationToken);
```

| Option | Default | Description |
|--------|---------|-------------|
| `PageSize` | `A4` | `A3`, `A4`, `A5`, `Letter`, `Legal` or `new PdfPageSize(width, height)` |
| `Landscape` | `false` | Turns the paper sideways |
| `Margins` | none | Blank space on every page |
| `BaseUrl` | none | Base for relative URLs, ending with a slash. See [Images and fonts](#images-and-fonts) |
| `RenderDelay` | zero | Extra wait for pages that draw with JavaScript, such as charts |
| `Timeout` | 1 to 5 min | Time limit. By default it grows with the size of the HTML |

Lengths are in points (1/72 inch), and one CSS pixel is one point. The width available to your HTML is the paper width minus the margins:

| Paper | Portrait | Landscape |
|-------|----------|-----------|
| A4 | 595 × 842 px | 842 × 595 px |
| Letter | 612 × 792 px | 792 × 612 px |

## Page breaks

Papiro adds a few print rules before your own CSS: rows, images and SVGs are not split, `<thead>` repeats, and background colors are kept. Your CSS can override any of them.

```css
/* Start a new page */
.chapter { break-before: page; }

/* Keep a card or a signature block in one piece */
.card { break-inside: avoid; }

/* Keep a title with what comes after it */
h2 { break-after: avoid; }

/* Only in the PDF, not in a preview on screen */
@media print { .buttons { display: none; } }
```

For the header to repeat, the table needs a real `<thead>`.

## Templates

Keep each template as an `.html` file in `Resources/Raw`, where you can also open it in a browser while you design it:

```html
<h1>{{CompanyName}}</h1>
<p>Client: {{ClientName}}</p>
<table>
    <thead><tr><th>Item</th><th>Price</th></tr></thead>
    <tbody>{{Rows}}</tbody>
</table>
```

Then load it, replace the tags and convert:

```csharp
using var stream = await FileSystem.OpenAppPackageFileAsync("Templates/invoice.html");
using var reader = new StreamReader(stream);
var template = await reader.ReadToEndAsync();

var rows = string.Concat(items.Select(i =>
    $"<tr><td>{HtmlTemplateHelper.HtmlEncode(i.Name)}</td><td>{HtmlTemplateHelper.FormatCurrency(i.Price, "en-US")}</td></tr>"));

var html = HtmlTemplateHelper.ReplaceTags(template, new Dictionary<string, string?>
{
    ["CompanyName"] = "ACME Corporation",
    ["ClientName"] = HtmlTemplateHelper.HtmlEncode(clientName),
    ["Rows"] = rows
});

var result = await pdfService.ConvertAndSaveAsync(html, "invoice.pdf");
```

> **Warning:** `ReplaceTags` inserts the values as they are. Use `HtmlEncode` on anything typed by a user, or a `<` in a name can break the document or run a script.

`ReplaceTags` also takes an object, such as `new { CompanyName = "ACME" }`. That version uses reflection, so prefer the dictionary in apps published with full trimming or NativeAOT. A tag without a value stays in the text, which makes it easy to spot.

## Images and fonts

Embedded images are the most reliable, because they need no network:

```csharp
// From Resources/Raw
var logo = await HtmlTemplateHelper.EmbeddedResourceToBase64Async("logo.png");

// From a file
var photo = await HtmlTemplateHelper.ImageToBase64Async(path, "image/jpeg");
```

```html
<img src="{{Logo}}" alt="Logo" style="width: 120px">
```

A method that does not find the image returns an empty string. Fonts can be embedded the same way, with `@font-face` and a `data:` URL.

For files that ship with the app, such as the `wwwroot` of a Blazor Hybrid app, you can also set `BaseUrl` and use relative paths like `<img src="images/logo.png">`:

```csharp
#if ANDROID
var baseUrl = "file:///android_asset/wwwroot/";
#elif WINDOWS
var baseUrl = new Uri(Path.Combine(AppContext.BaseDirectory, "wwwroot/")).AbsoluteUri;
#endif

var options = new HtmlToPdfOptions { BaseUrl = baseUrl };
```

## API

### `IHtmlToPdfService`

```csharp
Task<HtmlToPdfResult> ConvertAndSaveAsync(string htmlContent, string? fileName = null);

Task<HtmlToPdfResult> ConvertAndSaveAsync(string htmlContent, string? fileName,
    HtmlToPdfOptions options, CancellationToken cancellationToken = default);
```

Without a file name, Papiro creates one from the date and time. A second PDF with the same name replaces the first.

### `HtmlToPdfResult`

| Property | Description |
|----------|-------------|
| `IsSuccess` | Whether the PDF was created |
| `FilePath` | Full path of the PDF |
| `ErrorMessage` | What went wrong, including a time limit or a cancellation |

### `HtmlTemplateHelper`

| Method | Description |
|--------|-------------|
| `ReplaceTags(template, values)` | Replaces `{{Tag}}` with values from a dictionary or an object |
| `HtmlEncode(text)` | Makes text safe to put in HTML |
| `EmbeddedResourceToBase64Async(name, mimeType)` | `data:` URL of a file in `Resources/Raw` |
| `ImageToBase64Async(path, mimeType)` | `data:` URL of an image file |
| `StreamToBase64Async(stream, mimeType)` | `data:` URL of a stream |
| `FormatCurrency(value, culture)` | Currency. The default culture is `pt-BR` |
| `FormatDate(date, format)` | Date. The default format is `dd/MM/yyyy` |

The default `mimeType` is `image/png`.

## Platform support

| Platform | Minimum with .NET 11 | How it works |
|----------|----------------------|--------------|
| Android | 7.0 (API 24) | Android's `WebView` (Chromium) prints itself to a file, without the print dialog |
| iOS | 15.0 | `WKWebView` (WebKit) is drawn page by page with `UIPrintPageRenderer` |
| Windows | 10, version 1809 | A hidden WebView2 (Chromium) prints itself to a file |

The package has assemblies for .NET 10 and .NET 11. Mac Catalyst is not supported yet.

Windows needs the [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/), which is part of Windows 11 and of updated Windows 10 machines.

The engines are not identical. Check long tables and custom page breaks on each platform you ship.

## Troubleshooting

| Problem | What to do |
|---------|------------|
| The content is cut on the right | It is wider than the page. Use `width: 100%` instead of fixed widths, or `Landscape` |
| A chart is missing or half drawn | It is drawn after the page loads. Set `RenderDelay`, and turn off its animation |
| An image is missing | Embed it as a `data:` URL, or set `BaseUrl` if the path is relative |
| From the second page on, the text touches the top edge | The padding of `<body>` applies only where the document starts. Use `HtmlToPdfOptions.Margins` |
| The margins are not the ones in `@page` | Use `HtmlToPdfOptions.Margins`. WebViews differ in how they read `@page` |
| The last page is blank | Look for a `break-after: page` on the last element, or a fixed height close to the page height |
| The table header does not repeat | Put the header row inside `<thead>` |
| The conversion runs out of time | Shrink large images first, then raise `Timeout` |

## Sample app

[`samples/PapiroSample`](https://github.com/CW-Software-Apps/Papiro-MAUI-HtmlToPDF/tree/main/samples/PapiroSample) has a form, three templates (colorful, minimalist and a long table) and opens the PDF at the end.

```bash
git clone https://github.com/CW-Software-Apps/Papiro-MAUI-HtmlToPDF.git
cd Papiro-MAUI-HtmlToPDF/samples/PapiroSample
dotnet build -t:Run -f net11.0-android
```

On Windows, with the `maui-windows` workload:

```bash
dotnet run -f net11.0-windows10.0.19041.0 -p:PapiroWindows=true
```

## Upgrading from 1.x

Your calls to `ConvertAndSaveAsync(html, fileName)` do not change. The output on Android does:

- **The document is printed, not drawn.** Version 1.x drew the view and cut it at a fixed height, which could split a row in half.
- **`@media print` now applies**, as it already did on iOS. Check templates that have rules for print.
- **Page breaks in your CSS now work**, so a template may have more pages than before.
- **Size and margins** are better set in `HtmlToPdfOptions` than in `@page`.
- **With .NET 11, the minimum is Android 7.0 (API 24)**, which is a limit of .NET 11 itself.

If you implement `IHtmlToPdfService` yourself, for example in tests, add the new overload.

## Contributing

Issues and pull requests are welcome. For a layout problem, please include a small HTML that shows it, the platform and its version.

```bash
dotnet test tests/Papiro.Tests
```

## License

MIT. Free for commercial and personal use.

Made by [CW Software](https://github.com/CW-Software-Apps).
