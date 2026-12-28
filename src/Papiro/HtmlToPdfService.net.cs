#if !ANDROID && !IOS && !WINDOWS
namespace CwSoftware.Papiro;

public partial class HtmlToPdfService
{
    private partial Task RenderAsync(string html, string filePath, HtmlToPdfOptions options, CancellationToken cancellationToken)
        => throw new PlatformNotSupportedException("Platform not supported for Native PDF generation.");
}
#endif
