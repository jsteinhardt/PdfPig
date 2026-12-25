namespace UglyToad.PdfPig.Tests.Integration
{
    using PdfPig.AcroForms.Fields;
    using PdfPig.Core;
    using PdfPig.Tokens;
    using PdfPig.Writer;

    /// <summary>
    /// The fully qualified names and the references of form fields.
    /// </summary>
    public class AcroFormFieldNameTests
    {
        [Fact]
        public void NamesOfTheParentsAreJoinedWithTheNameOfTheField()
        {
            using var document = OpenForm("4 0 R 8 0 R",
                "<< /T (person) /Kids [5 0 R 6 0 R] >>",
                "<< /FT /Tx /T (name) /Parent 4 0 R >>",
                "<< /T (address) /Parent 4 0 R /Kids [7 0 R] >>",
                "<< /FT /Tx /T (city) /Parent 6 0 R >>",
                "<< /FT /Sig /T (signature) >>");

            Assert.Equal(["4 person", "5 person.name", "6 person.address", "7 person.address.city", "8 signature"], GetNames(document));
        }

        [Fact]
        public void FieldWithoutPartialNameHasTheNameOfItsParent()
        {
            // Two radio buttons, two check boxes, a field without a name between two others, and one without any name.
            using var document = OpenForm("4 0 R 7 0 R 10 0 R 13 0 R",
                "<< /FT /Btn /Ff 32768 /T (size) /Kids [5 0 R 6 0 R] >>",
                "<< /Parent 4 0 R >>",
                "<< /Parent 4 0 R >>",
                "<< /FT /Btn /T (agree) /Kids [8 0 R 9 0 R] >>",
                "<< /Parent 7 0 R >>",
                "<< /Parent 7 0 R >>",
                "<< /T (a) /Kids [11 0 R] >>",
                "<< /Parent 10 0 R /Kids [12 0 R] >>",
                "<< /FT /Tx /T (c) /Parent 11 0 R >>",
                "<< /FT /Tx >>");

            Assert.Equal(["4 size", "5 size", "6 size", "7 agree", "8 agree", "9 agree", "10 a", "11 a", "12 a.c", "13 null"], GetNames(document));
        }

        [Theory]
        [InlineData("(a.b)", "(c)", "a.b.c")]
        [InlineData("()", "(b)", ".b")]
        [InlineData("(a)", "()", "a.")]
        [InlineData("<FEFF00E4>", "<62>", "\u00E4.b")]
        public void PartialNamesAreUsedAsTheyAre(string parentName, string name, string expected)
        {
            using var document = OpenForm("4 0 R",
                $"<< /T {parentName} /Kids [5 0 R] >>",
                $"<< /FT /Tx /T {name} /Parent 4 0 R >>");

            Assert.Equal($"5 {expected}", GetNames(document).Last());
        }

        [Fact]
        public void KidsThatAreListedInsteadOfTheirParentsHaveTheNamesOfTheirParents()
        {
            using var document = OpenForm("6 0 R 8 0 R",
                "<< /T (person) /Kids [5 0 R] >>",
                "<< /T (address) /Parent 4 0 R /Kids [6 0 R 8 0 R] >>",
                "<< /T (country) /Parent 5 0 R /Kids [7 0 R] >>",
                "<< /FT /Tx /T (code) /Parent 6 0 R >>",
                "<< /FT /Tx /T (city) /Parent 5 0 R >>");

            Assert.Equal(["6 person.address.country", "7 person.address.country.code", "8 person.address.city"], GetNames(document));
        }

        [Fact]
        public void KidOfTwoFieldsHasTheNameOfTheFieldItIsReadWith()
        {
            using var document = OpenForm("4 0 R 5 0 R",
                "<< /T (a) /Kids [6 0 R] >>",
                "<< /T (b) /Kids [6 0 R] >>",
                "<< /FT /Tx /T (c) /Parent 5 0 R >>");

            Assert.Equal(["4 a", "6 a.c", "5 b"], GetNames(document));
        }

        [Theory]
        [InlineData("4 0 R", "null", "null", "a")]
        [InlineData("5 0 R", "<< /T (b) /Parent 4 0 R >>", "null", "b.a")]
        [InlineData("5 0 R", "<< /T (b) /Parent 6 0 R >>", "<< /T (c) /Parent 5 0 R >>", "c.b.a")]
        [InlineData("5 0 R", "(b)", "null", "a")]
        [InlineData("99 0 R", "null", "null", "a")]
        public void ParentsThatRepeatOrCannotBeReadAreLeftOut(string parent, string object5, string object6, string expected)
        {
            using var document = OpenForm("4 0 R", $"<< /FT /Tx /T (a) /Parent {parent} >>", object5, object6);

            Assert.Equal([$"4 {expected}"], GetNames(document));
        }

        [Fact]
        public void LongChainOfParentsIsNotReadToItsEnd()
        {
            var parents = Enumerable.Range(5, 10_000).Select(number => $"<< /T (a) /Parent {number + 1} 0 R >>");
            using var document = OpenForm("4 0 R", ["<< /FT /Tx /T (a) /Parent 5 0 R >>", .. parents]);

            Assert.True(document.TryGetForm(out var form));
            Assert.Equal(64, Assert.Single(form.Fields).Information.FullyQualifiedName.Split('.').Length);
        }

        [Fact]
        public void ParentOfSeveralListedFieldsIsReadOnce()
        {
            // The parent is a stream of 1 MB instead of a dictionary, which takes 1 MB for each time it is read.
            const int count = 100;
            var numbers = Enumerable.Range(5, count).ToArray();
            using var document = OpenForm(string.Join(" ", numbers.Select(number => $"{number} 0 R")),
            [
                $"<< /Length 1000000 >>\nstream\n{new string(' ', 1_000_000)}\nendstream",
                .. numbers.Select(_ => "<< /FT /Tx /T (a) /Parent 4 0 R >>")
            ]);

#if NET
            var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
#endif
            Assert.True(document.TryGetForm(out var form));
#if NET
            Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - allocatedBefore, 0L, 16L * 1024 * 1024);
#endif
            Assert.Equal(count, form.Fields.Count);
            Assert.All(form.Fields, field => Assert.Equal("a", field.Information.FullyQualifiedName));
        }

        [Fact]
        public void LongNameIsNotCopiedForEachKidWhileTheFormIsRead()
        {
            // Together, the names of the kids take 400 MB.
            const int count = 2_000;
            var kids = Enumerable.Range(5, count).ToArray();
            using var document = OpenForm("4 0 R",
            [
                $"<< /T ({new string('a', 100_000)}) /Kids [{string.Join(" ", kids.Select(number => $"{number} 0 R"))}] >>",
                .. kids.Select(number => $"<< /FT /Tx /T (b{number}) /Parent 4 0 R >>")
            ]);

#if NET
            var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
#endif
            Assert.True(document.TryGetForm(out var form));
#if NET
            Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - allocatedBefore, 0L, 64L * 1024 * 1024);
#endif
            var parent = Assert.IsType<AcroNonTerminalField>(Assert.Single(form.Fields));
            Assert.Equal(count, parent.Children.Count);
            Assert.EndsWith("a.b5", parent.Children[0].Information.FullyQualifiedName);
        }

        [Fact]
        public void ReferencesLeadToTheDictionariesOfTheFields()
        {
            using var document = PdfDocument.Open(IntegrationHelpers.GetDocumentPath("AcroFormsBasicFields"));

            Assert.True(document.TryGetForm(out var form));
            var fields = GetFieldsWithChildren(form.Fields).ToArray();

            // 18 fields, two of them with two radio buttons each and two with four check boxes each.
            Assert.Equal(30, fields.Length);
            foreach (var field in fields)
            {
                var dictionary = Assert.IsType<DictionaryToken>(document.Structure.GetObject(field.Reference.Value).Data);
                Assert.All(dictionary.Data, entry => Assert.Same(entry.Value, field.Dictionary.Data[entry.Key]));
            }
        }

        [Fact]
        public void FieldReplacedThroughItsReferenceIsChangedInTheUpdate()
        {
            byte[] updated;
            using (var document = OpenForm("4 0 R",
                "<< /T (address) /Kids [5 0 R 6 0 R] >>",
                "<< /FT /Tx /T (city) /V (Bonn) /Parent 4 0 R >>",
                "<< /FT /Tx /T (street) /V (Markt 1) /Parent 4 0 R >>"))
            {
                var reference = GetTextFields(document)["address.city"].Reference.Value;

                var builder = new PdfIncrementalUpdateBuilder(document);
                Assert.True(builder.TryGetObject(reference, out var token));
                builder.ReplaceObject(reference, Assert.IsType<DictionaryToken>(token).With(NameToken.V, new StringToken("Berlin")));
                updated = builder.Build();
            }

            using var updatedDocument = PdfDocument.Open(updated);
            var fields = GetTextFields(updatedDocument);
            Assert.Equal("Berlin", fields["address.city"].Value);
            Assert.Equal("Markt 1", fields["address.street"].Value);
        }

        [Fact]
        public void FieldThatIsNotFromADocumentHasItsPartialNameAndNoReference()
        {
            var information = new AcroFieldCommonInformation(null, "name", null, null);
            var field = new AcroSignatureField(DictionaryToken.Empty, NameToken.Sig, 0, information, null, null);

            Assert.Equal("name", field.Information.FullyQualifiedName);
            Assert.Null(field.Reference);
        }

        /// <summary>
        /// Opens a document whose form lists the given references. The first of the objects is object 4.
        /// </summary>
        private static PdfDocument OpenForm(string fields, params string[] objects)
        {
            return PdfDocument.Open(IntegrationHelpers.BuildPdf(
            [
                $"<< /Type /Catalog /Pages 2 0 R /AcroForm << /Fields [{fields}] >> >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 100 100] >>",
                .. objects
            ]));
        }

        /// <summary>
        /// The object number and the name of each field, the parents before their children.
        /// </summary>
        private static IEnumerable<string> GetNames(PdfDocument document)
        {
            Assert.True(document.TryGetForm(out var form));
            return GetFieldsWithChildren(form.Fields)
                .Select(field => $"{field.Reference?.ObjectNumber} {field.Information.FullyQualifiedName ?? "null"}");
        }

        private static Dictionary<string, AcroTextField> GetTextFields(PdfDocument document)
        {
            Assert.True(document.TryGetForm(out var form));
            return GetFieldsWithChildren(form.Fields).OfType<AcroTextField>().ToDictionary(field => field.Information.FullyQualifiedName);
        }

        private static IEnumerable<AcroFieldBase> GetFieldsWithChildren(IEnumerable<AcroFieldBase> fields)
        {
            return fields.SelectMany(field => GetFieldsWithChildren(field is AcroNonTerminalField parent ? parent.Children : []).Prepend(field));
        }
    }
}
