namespace UglyToad.PdfPig.Tests.Integration
{
    using AcroForms.Fields;
    using PdfPig.Actions;

    /// <summary>
    /// Text means the same in a hexadecimal string as in a literal string (ISO 32000-1, 7.3.4).
    /// </summary>
    public class HexadecimalTextStringTests
    {
        // In PDFDocEncoding 85 is an en dash, 90 a right quote and A0 a euro sign.
        private const string Hex = "<4120852042907320A0>";
        private const string Literal = @"(A \205 B\220s \240)";
        private const string Text = "A – B’s €";

        [Theory]
        [InlineData(Hex)]
        [InlineData(Literal)]
        public void TextOfFieldsBookmarksAndAnnotationsIsRead(string text)
        {
            var pdf = IntegrationHelpers.BuildPdf(
                "<< /Type /Catalog /Pages 2 0 R /AcroForm << /Fields [4 0 R 5 0 R] >> /Outlines 6 0 R >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 100 100] /Annots [<< /Subtype /Text /Rect [0 0 9 9] /Contents {text} >>] >>",
                $"<< /FT /Tx /T {text} /V {text} >>",
                $"<< /FT /Ch /Ff 131072 /T (choice) /Opt [(a) [(b) {text}]] /V {text} >>",
                "<< /Type /Outlines /First 7 0 R /Last 7 0 R /Count 1 >>",
                $"<< /Title {text} /Parent 6 0 R /Dest [3 0 R /Fit] >>");

            using var document = PdfDocument.Open(pdf);

            Assert.True(document.TryGetForm(out var form));
            var textField = Assert.IsType<AcroTextField>(form.Fields[0]);
            Assert.Equal(Text, textField.Information.PartialName);
            Assert.Equal(Text, textField.Value);

            var comboBox = Assert.IsType<AcroComboBoxField>(form.Fields[1]);
            Assert.Equal(["a", Text], comboBox.Options.Select(x => x.Name));
            Assert.Equal([false, true], comboBox.Options.Select(x => x.IsSelected));

            Assert.True(document.TryGetBookmarks(out var bookmarks));
            Assert.Equal(Text, Assert.Single(bookmarks.Roots).Title);

            Assert.Equal(Text, Assert.Single(document.GetPage(1).GetAnnotations()).Content);
        }

        [Fact]
        public void DestinationIsFoundByItsNameInTheOtherNotation()
        {
            var pdf = IntegrationHelpers.BuildPdf(
                $"<< /Type /Catalog /Pages 2 0 R /Names << /Dests << /Names [{Literal} [4 0 R /Fit]] >> >> >>",
                "<< /Type /Pages /Kids [3 0 R 4 0 R] /Count 2 >>",
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 100 100] /Annots [<< /Subtype /Link /Rect [0 0 9 9] /Dest {Hex} >>] >>",
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 100 100] >>");

            using var document = PdfDocument.Open(pdf);

            var link = Assert.Single(document.GetPage(1).GetAnnotations());
            Assert.Equal(2, Assert.IsType<GoToAction>(link.Action).Destination.PageNumber);
        }
    }
}
