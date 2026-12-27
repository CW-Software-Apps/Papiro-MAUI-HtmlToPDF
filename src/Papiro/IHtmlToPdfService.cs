namespace CwSoftware.Papiro;

public interface IHtmlToPdfService
{
    /// <summary>
    /// Converts the provided HTML string to a PDF file and saves it to a temporary location.
    /// </summary>
    /// <param name="htmlContent">The complete HTML content to render.</param>
    /// <param name="fileName">Optional filename. If not provided, one is generated from the date and time.</param>
    /// <returns>IsSuccess: Boolean indicating success. FilePath: Full path to the generated PDF. ErrorMessage: Error details if failed.</returns>
    Task<HtmlToPdfResult> ConvertAndSaveAsync(string htmlContent, string? fileName = null);

    /// <summary>
    /// Converts the provided HTML string to a PDF file with the given page settings.
    /// </summary>
    /// <param name="htmlContent">The complete HTML content to render.</param>
    /// <param name="fileName">File name, or null to generate one.</param>
    /// <param name="options">Page size, margins and rendering settings.</param>
    /// <param name="cancellationToken">Stops the conversion. A cancelled conversion returns a failure; it does not throw.</param>
    Task<HtmlToPdfResult> ConvertAndSaveAsync(string htmlContent, string? fileName, HtmlToPdfOptions options, CancellationToken cancellationToken = default);
}

public class HtmlToPdfResult
{
    public bool IsSuccess { get; set; }
    public string? FilePath { get; set; }
    public string? ErrorMessage { get; set; }

    public static HtmlToPdfResult Success(string path) => new() { IsSuccess = true, FilePath = path };
    public static HtmlToPdfResult Failure(string error) => new() { IsSuccess = false, ErrorMessage = error };
}
