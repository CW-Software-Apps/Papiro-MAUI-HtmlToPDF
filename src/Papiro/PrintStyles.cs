using System.Net;
using System.Text.RegularExpressions;

namespace CwSoftware.Papiro;

/// <summary>Adds the default print rules to the document.</summary>
internal static partial class PrintStyles
{
    // Keeps table rows and images whole, repeats the table header on each page and keeps background colors.
    private const string Rules =
        "*{-webkit-print-color-adjust:exact;print-color-adjust:exact}" +
        "@media print{tr,img,svg{break-inside:avoid}thead{display:table-header-group}}";

    /// <summary>
    /// Inserts the rules before the document's own styles, so that the document can override them.
    /// They go after the doctype, because content before it would switch the page to quirks mode.
    /// </summary>
    public static string AddTo(string html, string extraRules = "", string? baseUrl = null)
    {
        var style = $"<style>{Rules}{extraRules}</style>";
        // The first <base> wins, so one that is already in the document must stay alone.
        if (baseUrl != null && !BaseTag().IsMatch(html))
            style = $"<base href=\"{WebUtility.HtmlEncode(baseUrl)}\">{style}";

        var match = InsertionPoint().Match(html);
        return match.Success ? html.Insert(match.Index + match.Length, style) : style + html;
    }

    [GeneratedRegex(@"<head(\s[^>]*)?>|\A\s*(<!doctype[^>]*>\s*)?<html(\s[^>]*)?>(?![\s\S]*<head[\s>])|\A\s*<!doctype[^>]*>(?![\s\S]*<(html|head)[\s>])", RegexOptions.IgnoreCase)]
    private static partial Regex InsertionPoint();

    [GeneratedRegex(@"<base\s", RegexOptions.IgnoreCase)]
    private static partial Regex BaseTag();
}
