namespace CwSoftware.Papiro;

public partial class HtmlToPdfService : IHtmlToPdfService
{
    private const string OutputSubdirectory = "generated_pdfs";

    // PDFs gerados anteriores que não foram limpos pelo app (crash, forçar fechar, etc.) ficam
    // acumulando no cache do dispositivo indefinidamente. Uma limpeza best-effort a cada chamada
    // evita que isso vire um problema de espaço em disco com o uso contínuo do app.
    private static readonly TimeSpan MaxCacheAge = TimeSpan.FromHours(24);

    public Task<HtmlToPdfResult> ConvertAndSaveAsync(string htmlContent, string? fileName = null)
        => ConvertAndSaveAsync(htmlContent, fileName, new HtmlToPdfOptions());

    public async Task<HtmlToPdfResult> ConvertAndSaveAsync(string htmlContent, string? fileName, HtmlToPdfOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(htmlContent))
            return HtmlToPdfResult.Failure("HTML content cannot be empty.");

        if (!options.HasRoomForContent)
            return HtmlToPdfResult.Failure("The margins leave no room for content.");

        // Timeout scales with content size: base 60s + 1s per KB (max 5 minutes)
        var timeout = options.Timeout ?? TimeSpan.FromSeconds(Math.Min(300, 60 + htmlContent.Length / 1024));
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        string? outputPath = null;

        try
        {
            string outputDir = Path.Combine(FileSystem.CacheDirectory, OutputSubdirectory);
            Directory.CreateDirectory(outputDir);
            CleanupOldFiles(outputDir);

            fileName = SanitizeFileName(fileName) ?? $"doc_{DateTime.Now:yyyyMMdd_HHmmssfff}.pdf";
            outputPath = Path.Combine(outputDir, fileName);

            cts.CancelAfter(timeout);
            await RenderAsync(htmlContent, outputPath, options, cts.Token);
            return HtmlToPdfResult.Success(outputPath);
        }
        catch (Exception ex)
        {
            // Não deixa um PDF pela metade para trás.
            try { if (outputPath != null) File.Delete(outputPath); } catch { /* melhor esforço */ }

            if (cancellationToken.IsCancellationRequested)
                return HtmlToPdfResult.Failure("Conversion cancelled.");

            return HtmlToPdfResult.Failure(cts.IsCancellationRequested
                ? $"PDF generation timed out after {timeout.TotalSeconds:0} seconds. This might be caused by large images, complex loop in scripts, or resource loading issues."
                : $"Conversion failed: {ex.Message}");
        }
    }

    // Implementado por plataforma: grava o PDF em filePath ou lança. Deve parar e liberar a WebView quando o token cancelar.
    private partial Task RenderAsync(string html, string filePath, HtmlToPdfOptions options, CancellationToken cancellationToken);

    /// <summary>
    /// Garante que o nome do arquivo informado pelo chamador não escape do diretório de saída
    /// (path traversal, ex.: "../../etc/passwd") nem contenha caracteres inválidos para o sistema
    /// de arquivos. Retorna null se, após sanitizado, sobrar um nome vazio — nesse caso o chamador
    /// usa o nome gerado automaticamente.
    /// </summary>
    private static string? SanitizeFileName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return null;

        var safeName = Path.GetFileName(fileName.Trim());

        foreach (var invalidChar in Path.GetInvalidFileNameChars())
            safeName = safeName.Replace(invalidChar, '_');

        if (string.IsNullOrWhiteSpace(safeName))
            return null;

        if (!safeName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            safeName += ".pdf";

        return safeName;
    }

    /// <summary>
    /// Remove, em melhor esforço, PDFs antigos deixados no cache por gerações anteriores que não
    /// foram limpas pelo app chamador. Nunca lança — qualquer falha (arquivo em uso, permissão,
    /// etc.) é apenas ignorada, já que isso é só housekeeping e não pode atrapalhar a conversão
    /// atual.
    /// </summary>
    private static void CleanupOldFiles(string outputDir)
    {
        try
        {
            var cutoff = DateTime.UtcNow - MaxCacheAge;
            foreach (var file in Directory.EnumerateFiles(outputDir, "*.pdf"))
            {
                try
                {
                    if (File.GetLastWriteTimeUtc(file) < cutoff)
                        File.Delete(file);
                }
                catch
                {
                    // Ignora arquivo individual com problema (em uso, sem permissão, etc.) e
                    // continua limpando os demais.
                }
            }
        }
        catch
        {
            // Diretório inacessível ou outro problema de I/O — não é crítico, a conversão segue.
        }
    }
}
