namespace UglyToad.Examples
{
    using System;
    using System.Linq;
    using PdfPig;
    using PdfPig.AcroForms.Fields;

    internal static class GetFormContents
    {
        public static void Run(string filePath)
        {
            using (var document = PdfDocument.Open(filePath))
            {
                if (!document.TryGetForm(out var form))
                {
                    Console.WriteLine($"No form found in file: {filePath}.");
                    return;
                }

                var page1Fields = form.GetFieldsForPage(1);

                foreach (var field in page1Fields)
                {
                    var name = field.Information.FullyQualifiedName;

                    switch (field)
                    {
                        case AcroTextField text:
                            Console.WriteLine($"Found text field '{name}' on page 1 with text: {text.Value}.");
                            break;
                        case AcroCheckboxesField cboxes:
                            Console.WriteLine($"Found checkboxes field '{name}' on page 1 with {cboxes.Children.Count} checkboxes.");
                            break;
                        case AcroListBoxField listbox:
                            var opts = string.Join(", ", listbox.Options.Select(x => x.Name));
                            Console.WriteLine($"Found listbox field '{name}' on page 1 with options: {opts}.");
                            break;
                    }
                }
            }
        }
    }
}