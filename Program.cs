using Microsoft.Playwright;
using System;
using System.IO;
using System.Threading.Tasks;

class Program
{
    public static async Task Main()
    {
        string htmlFile = "sample2.html";
        string htmlPath = Path.GetFullPath(htmlFile);

        var pdfBytes = await HtmlFileToPdfAsync(htmlPath);
        await File.WriteAllBytesAsync("output.pdf", pdfBytes);

        Console.WriteLine("PDF generated: output.pdf");
    }

    static async Task<byte[]> HtmlFileToPdfAsync(string htmlPath)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();


        await page.GotoAsync("file://" + htmlPath, new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });

        var styleSheets = await page.EvaluateAsync<string[]>(@"
    () => Array.from(document.styleSheets).map(s => s.href || 'inline <style>')
");
        Console.WriteLine("Loaded stylesheets:");
        foreach (var s in styleSheets)
        {
            Console.WriteLine(" - " + s);
        }



        await page.EvaluateAsync("() => document.fonts.ready");
        await page.EvaluateAsync(@"() => Promise.all(Array.from(document.images)
            .filter(i => !i.complete)
            .map(i => new Promise(r => { i.onload = i.onerror = r; })))");
        await page.EvaluateAsync(@"() => Promise.all(Array.from(document.styleSheets)
            .map(s => new Promise(r => { if (s.href) { fetch(s.href).then(() => r()); } else { r(); } })))");



        var pdfBytes = await page.PdfAsync(new PagePdfOptions
        {
            Format = "A4",
            PrintBackground = true,
            Margin = new Margin { Top = "0px", Bottom = "0px", Left = "0px", Right = "0px" },
            PreferCSSPageSize = true,
            Scale = 1
        });

        return pdfBytes;
    }
}
