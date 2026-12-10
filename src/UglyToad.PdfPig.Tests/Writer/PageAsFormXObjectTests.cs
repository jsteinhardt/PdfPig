namespace UglyToad.PdfPig.Tests.Writer
{
    using System.Text;
    using Integration;
    using PdfPig.Core;
    using PdfPig.Tokens;
    using PdfPig.Writer;

    public class PageAsFormXObjectTests
    {
        private const string Content = "BT /F1 12 Tf 50 100 Td (Hi) Tj ET";

        // The advance of H in Helvetica at 12 points: 722 / 1000 * 12.
        private const double WidthOfH = 8.664;

        [Theory]
        // The crop box [10 20 290 180] shows 280 by 160 points of the media box; the text starts at (50, 100).
        [InlineData(0, 280, 160, 40, 80, 1, 0)]
        [InlineData(90, 160, 280, 80, 240, 0, -1)]
        [InlineData(180, 280, 160, 240, 80, -1, 0)]
        [InlineData(270, 160, 280, 80, 40, 0, 1)]
        public void PageIsPlacedAsItIsDisplayed(int rotation, double width, double height, double x, double y, int directionX, int directionY)
        {
            using var source = PdfDocument.Open(CreateSource($"/CropBox [10 20 290 180] /Rotate {rotation}"));

            var builder = new PdfDocumentBuilder();
            var form = builder.AddPageAsFormXObject(source, 1);
            builder.AddPage(width, height).AddFormXObject(form, new PdfRectangle(0, 0, width, height));

            using var document = PdfDocument.Open(builder.Build());
            var letters = document.GetPage(1).Letters;
            Assert.Equal("Hi", string.Concat(letters.Select(l => l.Value)));
            Assert.Equal(x, letters[0].StartBaseLine.X, 3);
            Assert.Equal(y, letters[0].StartBaseLine.Y, 3);
            Assert.Equal(x + (directionX * WidthOfH), letters[1].StartBaseLine.X, 3);
            Assert.Equal(y + (directionY * WidthOfH), letters[1].StartBaseLine.Y, 3);
        }

        [Fact]
        public void PageIsScaledToTheRectangle()
        {
            using var source = PdfDocument.Open(CreateSource("/CropBox [10 20 290 180]"));

            var builder = new PdfDocumentBuilder();
            var form = builder.AddPageAsFormXObject(source, 1);
            builder.AddPage(300, 300).AddFormXObject(form, new PdfRectangle(100, 50, 240, 210));

            // Half the width and the full height: (40, 80) on the page becomes (100 + 20, 50 + 80).
            using var document = PdfDocument.Open(builder.Build());
            var letters = document.GetPage(1).Letters;
            Assert.Equal(120, letters[0].StartBaseLine.X, 3);
            Assert.Equal(130, letters[0].StartBaseLine.Y, 3);
            Assert.Equal(120 + (WidthOfH / 2), letters[1].StartBaseLine.X, 3);
            Assert.Equal(130, letters[1].StartBaseLine.Y, 3);
        }

        [Fact]
        public void CropBoxIsClippedToTheMediaBox()
        {
            using var source = PdfDocument.Open(CreateSource("/CropBox [10 20 400 180]"));

            var builder = new PdfDocumentBuilder();
            var form = builder.AddPageAsFormXObject(source, 1);

            // The visible part is [10 20 300 180], 290 by 160 points, placed at half its size.
            builder.AddPage(300, 200).AddFormXObject(form, new PdfRectangle(0, 0, 145, 80));

            using var document = PdfDocument.Open(builder.Build());
            var letters = document.GetPage(1).Letters;
            Assert.Equal(20, letters[0].StartBaseLine.X, 3);
            Assert.Equal(40, letters[0].StartBaseLine.Y, 3);
            Assert.Equal(20 + (WidthOfH / 2), letters[1].StartBaseLine.X, 3);
        }

        [Fact]
        public void PageGetsWhatItInheritsAndAllItsContentStreams()
        {
            using var source = PdfDocument.Open(IntegrationHelpers.BuildPdf(
                "<< /Type /Catalog /Pages 2 0 R >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 /MediaBox [0 0 300 200] /CropBox [10 20 290 180] /Rotate 90 /Resources << /Font << /F1 4 0 R >> >> >>",
                "<< /Type /Page /Parent 2 0 R /Contents [5 0 R 6 0 R] /Group << /S /Transparency /CS /DeviceRGB >> /LastModified (D:20261210120000Z) >>",
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
                "<< /Length 12 >>\nstream\nBT /F1 12 Tf\nendstream",
                "<< /Length 21 >>\nstream\n50 100 Td (Hi) Tj ET\nendstream"));

            var builder = new PdfDocumentBuilder();
            var form = builder.AddPageAsFormXObject(source, 1);
            builder.AddPage(160, 280).AddFormXObject(form, new PdfRectangle(0, 0, 160, 280));

            // As for the page rotated by 90 degrees in PageIsPlacedAsItIsDisplayed.
            using var document = PdfDocument.Open(builder.Build());
            var page = document.GetPage(1);
            Assert.Equal("Hi", page.Text);
            Assert.Equal(80, page.Letters[0].StartBaseLine.X, 3);
            Assert.Equal(240, page.Letters[0].StartBaseLine.Y, 3);

            var scanner = document.Structure.TokenScanner;
            var xObjects = page.Dictionary.Get<DictionaryToken>(NameToken.Resources, scanner).Get<DictionaryToken>(NameToken.Xobject, scanner);
            var formReference = Assert.IsType<IndirectReferenceToken>(Assert.Single(xObjects.Data).Value);
            var formDictionary = Assert.IsType<StreamToken>(document.Structure.GetObject(formReference.Data).Data).StreamDictionary;

            var boundingBox = Assert.IsType<ArrayToken>(formDictionary.Data[NameToken.Bbox.Data]);
            Assert.Equal([10, 20, 290, 180], boundingBox.Data.Select(x => ((NumericToken)x).Double));
            var group = Assert.IsType<DictionaryToken>(formDictionary.Data[NameToken.Group.Data]);
            Assert.Equal(NameToken.Transparency, group.Data[NameToken.S.Data]);
            Assert.Equal("D:20261210120000Z", Assert.IsType<StringToken>(formDictionary.Data[NameToken.LastModified.Data]).Data);
        }

        [Fact]
        public void PageTreeIsNotCopied()
        {
            // The resources refer back to the page (3), whose /Parent would bring the whole page tree with it.
            using var source = PdfDocument.Open(CreateSource(string.Empty, "/Properties << /P1 3 0 R >>"));

            var builder = new PdfDocumentBuilder();
            var form = builder.AddPageAsFormXObject(source, 1);
            builder.AddPage(300, 200).AddFormXObject(form, new PdfRectangle(0, 0, 300, 200));

            using var document = PdfDocument.Open(builder.Build());
            Assert.Equal("Hi", document.GetPage(1).Text);
            var pageObjects = document.Structure.CrossReferenceTable.ObjectOffsets.Keys
                .Select(x => document.Structure.GetObject(x).Data)
                .OfType<DictionaryToken>()
                .Count(x => x.TryGet(NameToken.Type, out NameToken? type) && type == NameToken.Page);
            Assert.Equal(1, pageObjects);
        }

        [Fact]
        public void FormXObjectOfAnotherBuilderIsRejected()
        {
            using var source = PdfDocument.Open(CreateSource(string.Empty));
            var form = new PdfDocumentBuilder().AddPageAsFormXObject(source, 1);

            var builder = new PdfDocumentBuilder();
            var page = builder.AddPage(300, 200);

            Assert.Throws<ArgumentException>(() => page.AddFormXObject(form, new PdfRectangle(0, 0, 300, 200)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        public void PageNumberOutsideTheDocumentThrows(int pageNumber)
        {
            using var source = PdfDocument.Open(CreateSource(string.Empty));

            Assert.Throws<ArgumentOutOfRangeException>(() => new PdfDocumentBuilder().AddPageAsFormXObject(source, pageNumber));
        }

        [Fact]
        public void PageOfAnotherDocumentIsCopiedIntoTheUpdate()
        {
            using var source = PdfDocument.Open(CreateSource("/CropBox [10 20 290 180]"));
            using var document = PdfDocument.Open(IntegrationHelpers.BuildPdf(
                "<< /Type /Catalog /Pages 2 0 R >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 280 160] >>"));

            var builder = new PdfIncrementalUpdateBuilder(document);
            var first = builder.AddPageAsFormXObject(source, 1);
            var second = builder.AddPageAsFormXObject(source, 1);
            PlaceOnPage(builder, document, new IndirectReference(3, 0), first, second);

            using var updated = PdfDocument.Open(builder.Build());

            // The null object for the page tree of the source (4) and the font (5) are added once, then come the two form
            // XObjects (6, 7) and the content stream (8).
            Assert.Equal(9, updated.Structure.Trailer.Size);
            var letters = updated.GetPage(1).Letters;
            Assert.Equal("HiHi", string.Concat(letters.Select(l => l.Value)));
            Assert.Equal(40, letters[0].StartBaseLine.X, 3);
            Assert.Equal(80, letters[0].StartBaseLine.Y, 3);
        }

        [Fact]
        public void PageOfTheUpdatedDocumentUsesItsObjects()
        {
            using var document = PdfDocument.Open(CreateSource(string.Empty));

            var builder = new PdfIncrementalUpdateBuilder(document);
            var form = builder.AddPageAsFormXObject(document, 1);
            PlaceOnPage(builder, document, new IndirectReference(3, 0), form);

            using var updated = PdfDocument.Open(builder.Build());

            // The source has 5 objects; the update adds only the form XObject (6) and the content stream (7), which replaces
            // the content of the page, so the text comes from the form XObject with the font of the document.
            Assert.Equal(8, updated.Structure.Trailer.Size);
            Assert.Equal("Hi", updated.GetPage(1).Text);
        }

        [Fact]
        public void PageTreeOfAnotherDocumentIsNotCopiedIntoTheUpdate()
        {
            // The resources refer back to the page (3), whose /Parent would bring the whole page tree with it.
            using var source = PdfDocument.Open(CreateSource(string.Empty, "/Properties << /P1 3 0 R >>"));
            using var document = PdfDocument.Open(IntegrationHelpers.BuildPdf(
                "<< /Type /Catalog /Pages 2 0 R >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 300 200] >>"));

            var builder = new PdfIncrementalUpdateBuilder(document);
            PlaceOnPage(builder, document, new IndirectReference(3, 0), builder.AddPageAsFormXObject(source, 1));

            using var updated = PdfDocument.Open(builder.Build());

            // The null object for the page tree (4), the font (5), the form XObject (6) and the content stream (7).
            Assert.Equal(8, updated.Structure.Trailer.Size);
            Assert.Equal("Hi", updated.GetPage(1).Text);
        }

        [Fact]
        public void ResourcesThatReferToThemselvesAreCopiedOnce()
        {
            // The form XObject 6 has itself in its resources.
            using var source = PdfDocument.Open(IntegrationHelpers.BuildPdf(
                "<< /Type /Catalog /Pages 2 0 R >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 300 200] /Resources << /Font << /F1 4 0 R >> /XObject << /X1 6 0 R >> >> /Contents 5 0 R >>",
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
                $"<< /Length {Content.Length} >>\nstream\n{Content}\nendstream",
                "<< /Type /XObject /Subtype /Form /BBox [0 0 10 10] /Resources << /XObject << /X1 6 0 R >> >> /Length 0 >>\nstream\n\nendstream"));
            using var document = PdfDocument.Open(IntegrationHelpers.BuildPdf(
                "<< /Type /Catalog /Pages 2 0 R >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 300 200] >>"));

            var builder = new PdfIncrementalUpdateBuilder(document);
            var form = builder.AddPageAsFormXObject(source, 1);
            PlaceOnPage(builder, document, new IndirectReference(3, 0), form);

            using var updated = PdfDocument.Open(builder.Build());
            var scanner = updated.Structure.TokenScanner;
            var formDictionary = Assert.IsType<StreamToken>(updated.Structure.GetObject(form.Data).Data).StreamDictionary;
            var copy = Assert.IsType<IndirectReferenceToken>(formDictionary.Get<DictionaryToken>(NameToken.Resources, scanner)
                .Get<DictionaryToken>(NameToken.Xobject, scanner).Data["X1"]);
            var copiedDictionary = Assert.IsType<StreamToken>(updated.Structure.GetObject(copy.Data).Data).StreamDictionary;
            Assert.Equal(copy, copiedDictionary.Get<DictionaryToken>(NameToken.Resources, scanner).Get<DictionaryToken>(NameToken.Xobject, scanner).Data["X1"]);
            Assert.Equal("Hi", updated.GetPage(1).Text);
        }

        // Replaces the content of the page with the form XObjects, placed at the origin without scaling.
        private static void PlaceOnPage(PdfIncrementalUpdateBuilder builder, PdfDocument document, IndirectReference page, params IndirectReferenceToken[] forms)
        {
            var xObjects = DictionaryToken.Empty;
            var content = new StringBuilder();
            for (var i = 0; i < forms.Length; i++)
            {
                xObjects = xObjects.With($"Fm{i}", forms[i]);
                content.Append($"q /Fm{i} Do Q\n");
            }

            var contentStream = builder.AddObject(new StreamToken(DictionaryToken.Empty, Encoding.ASCII.GetBytes(content.ToString())));
            var pageDictionary = Assert.IsType<DictionaryToken>(document.Structure.GetObject(page).Data);
            builder.ReplaceObject(page, pageDictionary
                .With(NameToken.Resources, DictionaryToken.Empty.With(NameToken.Xobject, xObjects))
                .With(NameToken.Contents, contentStream));
        }

        private static byte[] CreateSource(string pageEntries, string resourceEntries = "")
        {
            return IntegrationHelpers.BuildPdf(
                "<< /Type /Catalog /Pages 2 0 R >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 300 200] {pageEntries} /Resources << /Font << /F1 4 0 R >> {resourceEntries} >> /Contents 5 0 R >>",
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
                $"<< /Length {Content.Length} >>\nstream\n{Content}\nendstream");
        }
    }
}
