namespace UglyToad.PdfPig.Tests.Integration
{
    using UglyToad.PdfPig.Core;

    public class CrossReferenceParserTests
    {
        [Fact]
        public void CanReadDocumentWithMissingWhitespaceAfterXRef()
        {
            string path = IntegrationHelpers.GetSpecificTestDocumentPath("xref-with-no-whitespace.pdf");
            using var document = PdfDocument.Open(path);
            Assert.Equal(3, document.NumberOfPages);
        }

        [Fact]
        public void CanReadDocumentWithCircularXRef()
        {
            string path = IntegrationHelpers.GetSpecificTestDocumentPath("B17-2000-transportation-fuels.pdf");

            // If parser can't deal with xrefs that have circular references then
            // opening the document will loop forever
            using var document = PdfDocument.Open(path);

            Assert.Equal(1, document.NumberOfPages);
            Assert.Empty(document.Structure.Revisions);
        }

        [Fact]
        public void CanHandleInvalidFieldSize()
        {
            var path = IntegrationHelpers.GetSpecificTestDocumentPath("GHOSTSCRIPT-695040-0.zip-89");
            var ex = Assert.Throws<PdfDocumentFormatException>(() => PdfDocument.Open(path, new ParsingOptions() { UseLenientParsing = true }));
            Assert.Equal("The root object in the trailer did not resolve to a readable dictionary.", ex.Message);

            // NB: There might be a way to not throw when lenient is ON, out of scope for now
        }

        [Fact]
        public void CanReadXRefStreamWithInvalidPredictorColumns()
        {
            // The xref stream locating the page fonts and colour spaces declares /Columns 4444444444444444444444444444444.
            var path = IntegrationHelpers.GetSpecificTestDocumentPath("GHOSTSCRIPT-695040-0.zip-87");
            using var document = PdfDocument.Open(path, new ParsingOptions() { UseLenientParsing = true });

            Assert.Equal(10, document.NumberOfPages);

            var page = document.GetPage(1);
            Assert.Contains("Avant d’entamer la procédure de demande d’intervention financière pour effectuer un séjour", page.Text);
        }

        [Theory]
        [InlineData("cat-genetics.pdf", 516248)] // 10 cross-reference tables
        [InlineData("AcroFormsBasicFields.pdf", 170199)] // 5 cross-reference streams
        [InlineData("bold-italic.pdf", 100737)] // hybrid-reference file
        [InlineData("Single Page Non Latin - from acrobat distiller.pdf", 116)] // linearized
        public void XrefOffsetIsTheOffsetStartxrefPointsTo(string documentName, long startxref)
        {
            using var document = PdfDocument.Open(IntegrationHelpers.GetDocumentPath(documentName));

            Assert.Equal(startxref, document.Structure.XrefOffset);
        }

        [Theory]
        [InlineData("annotation-comments.pdf", "/Prev", 13342, 13341)] // linearized
        [InlineData("bold-italic.pdf", "/XRefStm", 99551, 99549)] // hybrid-reference file
        public void PrevAndXRefStmCanPointToTheWhitespaceBeforeACrossReferenceStream(string documentName, string key, int offset, int inexactOffset)
        {
            var bytes = File.ReadAllBytes(IntegrationHelpers.GetDocumentPath(documentName));

            // The inexact offset is right after the endobj that precedes the stream.
            var entry = bytes.AsSpan().IndexOf(OtherEncodings.StringAsLatin1Bytes($"{key} {offset}"));
            OtherEncodings.StringAsLatin1Bytes($"{key} {inexactOffset}").CopyTo(bytes, entry);

            using var document = PdfDocument.Open(bytes);

            Assert.False(document.Structure.CrossReferenceTable.IsBruteForced);
            Assert.Contains(document.Structure.CrossReferenceTable.Parts, x => x.Offset == offset);
        }

        [Fact]
        public void XrefOffsetIsTheLastCrossReferenceSectionInTheFileWhenFoundByBruteForce()
        {
            var bytes = File.ReadAllBytes(IntegrationHelpers.GetDocumentPath("cat-genetics.pdf"));

            // Point startxref past the end of the file so that the cross-reference sections are found by a brute-force search.
            var startxref = bytes.AsSpan().LastIndexOf("516248"u8);
            "999999"u8.CopyTo(bytes.AsSpan(startxref));

            using var document = PdfDocument.Open(bytes);

            Assert.Equal(516248, document.Structure.XrefOffset);
            Assert.Empty(document.Structure.Revisions);
        }
    }
}
