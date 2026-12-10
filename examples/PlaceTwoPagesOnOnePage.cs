namespace UglyToad.Examples
{
    using System;
    using System.IO;
    using PdfPig;
    using PdfPig.Core;
    using PdfPig.Writer;

    internal static class PlaceTwoPagesOnOnePage
    {
        public static void Run(string filePath)
        {
            using var source = PdfDocument.Open(filePath);

            // An A4 page in landscape with the first two pages of the source side by side.
            var builder = new PdfDocumentBuilder();
            var page = builder.AddPage(842, 595);

            for (var pageNumber = 1; pageNumber <= Math.Min(2, source.NumberOfPages); pageNumber++)
            {
                // The form XObject shows the page as it is displayed, so it has the width and height of the page.
                var form = builder.AddPageAsFormXObject(source, pageNumber);
                var sourcePage = source.GetPage(pageNumber);

                var scale = Math.Min(421 / sourcePage.Width, 595 / sourcePage.Height);
                var left = (pageNumber - 1) * 421;
                page.AddFormXObject(form, new PdfRectangle(left, 0, left + (sourcePage.Width * scale), sourcePage.Height * scale));
            }

            var fileBytes = builder.Build();

            try
            {
                var location = AppDomain.CurrentDomain.BaseDirectory;
                var output = Path.Combine(location, "outputWithTwoPagesOnOnePage.pdf");
                File.WriteAllBytes(output, fileBytes);
                Console.WriteLine($"File output to: {output}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to write output to file due to error: {ex}.");
            }
        }
    }
}
