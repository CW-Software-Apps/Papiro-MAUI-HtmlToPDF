namespace CwSoftware.Papiro;

/// <summary>
/// Page and rendering settings. All lengths are in points (1/72 inch), and one CSS pixel is one point,
/// so an A4 page without margins is 595 CSS pixels wide on every device.
/// </summary>
public sealed record HtmlToPdfOptions
{
    /// <summary>Paper size. The default is A4.</summary>
    public PdfPageSize PageSize { get; init; } = PdfPageSize.A4;

    /// <summary>Rotates the paper.</summary>
    public bool Landscape { get; init; }

    /// <summary>Blank space on every page. The default is none, leaving it to the padding in the HTML.</summary>
    public PdfMargins Margins { get; init; }

    /// <summary>Base for relative URLs, e.g. <c>file:///android_asset/wwwroot/</c>. It must end with a slash.</summary>
    public string? BaseUrl { get; init; }

    /// <summary>Extra wait after the page and its fonts load, for HTML that draws with JavaScript.</summary>
    public TimeSpan RenderDelay { get; init; }

    /// <summary>Time limit. When null, it grows with the HTML, from 1 to 5 minutes.</summary>
    public TimeSpan? Timeout { get; init; }

    internal bool HasRoomForContent
        => Paper.Width > Margins.Left + Margins.Right && Paper.Height > Margins.Top + Margins.Bottom;

    internal PdfPageSize Paper => Landscape ? new(PageSize.Height, PageSize.Width) : PageSize;
}

/// <summary>Paper size in points (1/72 inch).</summary>
public readonly record struct PdfPageSize(double Width, double Height)
{
    public static PdfPageSize A3 => new(842, 1191);
    public static PdfPageSize A4 => new(595, 842);
    public static PdfPageSize A5 => new(420, 595);
    public static PdfPageSize Letter => new(612, 792);
    public static PdfPageSize Legal => new(612, 1008);
}

/// <summary>Page margins in points (1/72 inch).</summary>
public readonly record struct PdfMargins(double Left, double Top, double Right, double Bottom)
{
    public PdfMargins(double all) : this(all, all, all, all)
    {
    }

    public PdfMargins(double horizontal, double vertical) : this(horizontal, vertical, horizontal, vertical)
    {
    }
}
