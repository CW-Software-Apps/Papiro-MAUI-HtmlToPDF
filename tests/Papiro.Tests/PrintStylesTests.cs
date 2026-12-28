using CwSoftware.Papiro;
using Xunit;

namespace Papiro.Tests;

public class PrintStylesTests
{
    [Theory]
    [InlineData("<!DOCTYPE html><html><head><style>a{}</style></head><body><header>x</header></body></html>", "<!DOCTYPE html><html><head>")]
    [InlineData("<html>\n<HEAD lang='pt'>\n<title>x</title></HEAD></html>", "<html>\n<HEAD lang='pt'>")]
    [InlineData("<!doctype html>\n<html lang='pt'><body><header>x</header></body></html>", "<!doctype html>\n<html lang='pt'>")]
    [InlineData("<!DOCTYPE html><p>x</p>", "<!DOCTYPE html>")]
    [InlineData("<p>x</p>", "")]
    public void Inserts_rules_before_the_document_styles_and_after_the_doctype(string html, string before)
    {
        var result = PrintStyles.AddTo(html, "/*extra*/");

        Assert.StartsWith(before + "<style>", result);
        Assert.Contains("/*extra*/</style>" + html[before.Length..], result);
    }

    [Fact]
    public void Adds_the_base_url_first_in_the_head()
        => Assert.StartsWith("<html><head><base href=\"file:///C:/app/wwwroot/\"><style>",
            PrintStyles.AddTo("<html><head></head></html>", baseUrl: "file:///C:/app/wwwroot/"));

    [Fact]
    public void Keeps_the_base_url_of_the_document()
        => Assert.DoesNotContain("file:///", PrintStyles.AddTo("<head><base href='https://x/'></head>", baseUrl: "file:///C:/app/"));
}

public class HtmlToPdfOptionsTests
{
    [Fact]
    public void Landscape_swaps_the_paper()
        => Assert.Equal(new PdfPageSize(842, 595), new HtmlToPdfOptions { Landscape = true }.Paper);

    [Theory]
    [InlineData(0, true)]
    [InlineData(200, true)]
    [InlineData(300, false)]
    public void Margins_must_leave_room_for_content(double margin, bool expected)
        => Assert.Equal(expected, new HtmlToPdfOptions { Margins = new PdfMargins(margin) }.HasRoomForContent);
}
