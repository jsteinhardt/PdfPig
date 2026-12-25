namespace UglyToad.PdfPig.Tests.Integration
{
    using AcroForms.Fields;

    public class AcroFormsBasicFieldsTests
    {
        private static string GetFilename()
        {
            return IntegrationHelpers.GetDocumentPath("AcroFormsBasicFields");
        }

        [Fact]
        public void TryGetFormNotNull()
        {
            using (var document = PdfDocument.Open(GetFilename(), ParsingOptions.LenientParsingOff))
            {
                document.TryGetForm(out var form);
                Assert.NotNull(form);
            }
        }

        [Fact]
        public void TryGetFormDisposedThrows()
        {
            var document = PdfDocument.Open(GetFilename());

            document.Dispose();

            Action action = () => document.TryGetForm(out _);

            Assert.Throws<ObjectDisposedException>(action);
        }

        [Fact]
        public void TryGetGetsAllFormFields()
        {
            using (var document = PdfDocument.Open(GetFilename(), ParsingOptions.LenientParsingOff))
            {
                document.TryGetForm(out var form);
                Assert.Equal(18, form.Fields.Count);
            }
        }

        [Fact]
        public void TryGetFormFieldsByPage()
        {
            using (var document = PdfDocument.Open(GetFilename(), ParsingOptions.LenientParsingOff))
            {
                document.TryGetForm(out var form);
                var fields = form.GetFieldsForPage(1).ToList();
                Assert.Equal(18, fields.Count);
            }
        }

        [Fact]
        public void TryGetGetsRadioButtonState()
        {
            using (var document = PdfDocument.Open(GetFilename(), ParsingOptions.LenientParsingOff))
            {
                document.TryGetForm(out var form);
                var radioButtons = form.Fields.OfType<AcroRadioButtonsField>().ToList();

                Assert.Equal(2, radioButtons.Count);

                // ReSharper disable once PossibleInvalidOperationException
                var ordered = radioButtons.OrderBy(x => x.Children.Min(y => y.Bounds.Value.Left)).ToList();

                var left = ordered[0];

                Assert.Equal(2, left.Children.Count);
                foreach (var acroFieldBase in left.Children)
                {
                    var button = Assert.IsType<AcroRadioButtonField>(acroFieldBase);
                    Assert.False(button.IsSelected);
                }

                var right = ordered[1];
                Assert.Equal(2, right.Children.Count);

                var buttonOn = Assert.IsType<AcroRadioButtonField>(right.Children[0]);
                Assert.True(buttonOn.IsSelected);

                var buttonOff = Assert.IsType<AcroRadioButtonField>(right.Children[1]);
                Assert.False(buttonOff.IsSelected);
            }
        }

        [Fact]
        public void NoButtonIsSelectedIfTheValueOfTheirFieldIsOff()
        {
            var pdf = IntegrationHelpers.BuildPdf(
                "<< /Type /Catalog /Pages 2 0 R /AcroForm << /Fields [4 0 R 6 0 R] >> >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 100 100] >>",
                "<< /FT /Btn /Ff 32768 /T (radio) /V /Off /Kids [5 0 R] >>",
                "<< /Subtype /Widget /Parent 4 0 R /AS /Off >>",
                "<< /FT /Btn /T (check) /V /Off /Kids [7 0 R] >>",
                "<< /Subtype /Widget /Parent 6 0 R /AS /Off >>");

            using var document = PdfDocument.Open(pdf);

            Assert.True(document.TryGetForm(out var form));
            var radioButtons = Assert.IsType<AcroRadioButtonsField>(form.Fields[0]);
            Assert.False(Assert.IsType<AcroRadioButtonField>(Assert.Single(radioButtons.Children)).IsSelected);
            var checkboxes = Assert.IsType<AcroCheckboxesField>(form.Fields[1]);
            Assert.False(Assert.IsType<AcroCheckboxField>(Assert.Single(checkboxes.Children)).IsChecked);
        }
    }
}
