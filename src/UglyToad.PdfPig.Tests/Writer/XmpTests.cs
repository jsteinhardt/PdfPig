namespace UglyToad.PdfPig.Tests.Writer
{
    using Integration;
    using PdfPig.Content;
    using PdfPig.Writer;
    using System.Xml.Linq;

    public class XmpTests
    {
        const string RdfNamespace = "http://www.w3.org/1999/02/22-rdf-syntax-ns#";
        const string PdfaidNamespace = "http://www.aiim.org/pdfa/ns/id/";
        const string FtxFormsNamespace = "http://ns.ftx.com/forms/1.0/";
        const string FtxControldataNamespace = "http://ns.ftx.com/forms/1.0/controldata/";
        const string DublinCoreNamespace = "http://purl.org/dc/elements/1.1/";
        const string XmpBasicNamespace = "http://ns.adobe.com/xap/1.0/";

        [Fact]
        public void XmpInfoIsWrittenToPdfADocument()
        {
            byte[] pdfA2aDocument = BuildPdfA2aDocument();

            using (PdfDocument newDocument = PdfDocument.Open(pdfA2aDocument))
            {
                Assert.True(newDocument.TryGetXmpMetadata(out XmpMetadata xmpMetadata));
                XDocument xmp = xmpMetadata.GetXDocument();
                /* Should contain the the PDF/A-2a XMP nodes.
                 * <pdfaid:part>2</pdfaid:part>
                 * <pdfaid:conformance>A</pdfaid:conformance>
                 */
                Assert.Equal("2", xmp.Descendants(XNamespace.Get(PdfaidNamespace) + "part").First().Value);
                Assert.Equal("A", xmp.Descendants(XNamespace.Get(PdfaidNamespace) + "conformance").First().Value);
            }
        }

        [Fact]
        public void TitleAuthorAndSubjectAreArraysInXmp()
        {
            string xmp = BuildXmp(new PdfDocumentBuilder
            {
                ArchiveStandard = PdfAStandard.A2B,
                DocumentInformation = { Title = "Quarterly report", Author = "Jane Doe", Subject = "Figures & outlook" }
            }).ToString(SaveOptions.DisableFormatting);

            Assert.Contains("<dc:title><rdf:Alt><rdf:li xml:lang=\"x-default\">Quarterly report</rdf:li></rdf:Alt></dc:title>", xmp);
            Assert.Contains("<dc:creator><rdf:Seq><rdf:li>Jane Doe</rdf:li></rdf:Seq></dc:creator>", xmp);
            Assert.Contains("<dc:description><rdf:Alt><rdf:li xml:lang=\"x-default\">Figures &amp; outlook</rdf:li></rdf:Alt></dc:description>", xmp);
        }

        [Fact]
        public void KeywordsAndDatesAreWrittenToXmp()
        {
            string xmp = BuildXmp(new PdfDocumentBuilder
            {
                ArchiveStandard = PdfAStandard.A1B,
                DocumentInformation =
                {
                    Keywords = "report, figures",
                    CreationDate = "D:20261224093000+01'00'",
                    ModifiedDate = "D:20261225084500+01'00'"
                }
            }).ToString(SaveOptions.DisableFormatting);

            Assert.Contains("<pdf:Keywords>report, figures</pdf:Keywords>", xmp);
            Assert.Contains("<xmp:CreateDate>2026-12-24T09:30:00+01:00</xmp:CreateDate>", xmp);
            Assert.Contains("<xmp:ModifyDate>2026-12-25T08:45:00+01:00</xmp:ModifyDate>", xmp);
        }

        [Theory]
        [InlineData("D:20261225084500-03'30", "2026-12-25T08:45:00-03:30")]
        [InlineData("D:20261225084500Z", "2026-12-25T08:45:00+00:00")]
        // A date without an offset is GMT (ISO 32000-1, 7.9.4).
        [InlineData("D:20261225084500", "2026-12-25T08:45:00+00:00")]
        [InlineData("D:2026", "2026-01-01T00:00:00+00:00")]
        [InlineData("25.12.2026 08:45", null)]
        [InlineData("", null)]
        public void DatesHaveTheFormOfXmpOrAreLeftOut(string date, string? expected)
        {
            XDocument xmp = BuildXmp(new PdfDocumentBuilder
            {
                ArchiveStandard = PdfAStandard.A1B,
                DocumentInformation = { CreationDate = date, ModifiedDate = date }
            });

            Assert.Equal(expected, xmp.Descendants(XNamespace.Get(XmpBasicNamespace) + "CreateDate").SingleOrDefault()?.Value);
            Assert.Equal(expected, xmp.Descendants(XNamespace.Get(XmpBasicNamespace) + "ModifyDate").SingleOrDefault()?.Value);
        }

        [Fact]
        public void CharactersThatXmlDoesNotAllowAreLeftOutOfXmp()
        {
            XDocument xmp = BuildXmp(new PdfDocumentBuilder
            {
                ArchiveStandard = PdfAStandard.A1B,
                DocumentInformation =
                {
                    Title = "Report\0",
                    // A pair of surrogates is a character, a surrogate on its own is not.
                    Keywords = "\u0004smile \ud83d\ude00 \ude00\ud83d"
                }
            });

            Assert.Equal("Report", xmp.Descendants(XNamespace.Get(DublinCoreNamespace) + "title").Single().Value);
            Assert.Equal("smile \ud83d\ude00 ", xmp.Descendants().Single(x => x.Name.LocalName == "Keywords").Value);
        }

        [Fact]
        public void DocumentInformationReplacesTheSamePropertiesOfCustomXmp()
        {
            string xmp = BuildXmp(new PdfDocumentBuilder
            {
                ArchiveStandard = PdfAStandard.A2B,
                DocumentInformation = { Title = "Quarterly report", Keywords = "report, figures" },
                XmpMetadata = XDocument.Parse("""
                    <x:xmpmeta xmlns:x="adobe:ns:meta/">
                      <rdf:RDF xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#">
                        <rdf:Description rdf:about="" xmlns:xmp="http://ns.adobe.com/xap/1.0/" xmlns:pdf="http://ns.adobe.com/pdf/1.3/"
                          xmp:Rating="3" pdf:Keywords="custom keywords" />
                        <rdf:Description rdf:about="" xmlns:dc="http://purl.org/dc/elements/1.1/">
                          <dc:creator><rdf:Seq><rdf:li>Custom author</rdf:li></rdf:Seq></dc:creator>
                          <dc:title><rdf:Alt><rdf:li xml:lang="x-default">Custom title</rdf:li></rdf:Alt></dc:title>
                        </rdf:Description>
                      </rdf:RDF>
                    </x:xmpmeta>
                    """)
            }).ToString(SaveOptions.DisableFormatting);

            Assert.Contains("<rdf:li xml:lang=\"x-default\">Quarterly report</rdf:li>", xmp);
            Assert.DoesNotContain("Custom title", xmp);
            Assert.Contains("<pdf:Keywords>report, figures</pdf:Keywords>", xmp);
            Assert.DoesNotContain("custom keywords", xmp);

            // The information has no author and no rating.
            Assert.Contains("<dc:creator><rdf:Seq><rdf:li>Custom author</rdf:li></rdf:Seq></dc:creator>", xmp);
            Assert.Contains("xmp:Rating=\"3\"", xmp);
        }

        [Fact]
        public void CustomXmpInfoIsMergedIntoPdfADocumentXmp()
        {
            using (PdfDocument simpleDocument = PdfDocument.Open(BuildPdfA2aDocument()))
            {
                PdfDocumentBuilder pdfDocumentBuilder = new()
                {
                    ArchiveStandard = PdfAStandard.A2A,
                    IncludeDocumentInformation = true,
                    XmpMetadata = XDocument.Parse(@"<x:xmpmeta xmlns:x=""adobe:ns:meta/"" x:xmptk=""Adobe XMP Core 5.6-c014 79.156797, 2014/08/20-09:53:02        "">
                          <rdf:RDF xmlns:rdf=""http://www.w3.org/1999/02/22-rdf-syntax-ns#"">
                            <rdf:Description
	                         xmlns:ftx=""http://ns.ftx.com/forms/1.0/""
	                         xmlns:control=""http://ns.ftx.com/forms/1.0/controldata/""
	                         xmlns:pdfaid=""http://www.aiim.org/pdfa/ns/id/""
	                         xmlns:pdf=""http://ns.adobe.com/pdf/1.3/""
	                         >
                              <ftx:ControlData rdf:parseType=""Resource"">
                                <control:Anzahl_Zeichen_Titel>0</control:Anzahl_Zeichen_Titel>
                                <control:Anzahl_Zeichen_Vorname>0</control:Anzahl_Zeichen_Vorname>
                                <control:Anzahl_Zeichen_Namenszusatz>0</control:Anzahl_Zeichen_Namenszusatz>
                                <control:Anzahl_Zeichen_Hausnummer>0</control:Anzahl_Zeichen_Hausnummer>
                                <control:Anzahl_Zeichen_Postleitzahl>0</control:Anzahl_Zeichen_Postleitzahl>
                                <control:Anzahl_Zeichen_Wohnsitzlaendercode>0</control:Anzahl_Zeichen_Wohnsitzlaendercode>
                                <control:Auftragsnummer_Einsender>0</control:Auftragsnummer_Einsender>
                                <control:Formularnummer>10</control:Formularnummer>
                                <control:Formularversion>10.2020</control:Formularversion>
                                <control:Technische_Version>6</control:Technische_Version>
                              </ftx:ControlData>
                              <pdfaid:part>1</pdfaid:part>
                              <pdfaid:conformance>B</pdfaid:conformance>
                            </rdf:Description>
                          </rdf:RDF>
                        </x:xmpmeta>"),
                };
                pdfDocumentBuilder.AddPage(simpleDocument, 1);

                using (PdfDocument xmpDocument = PdfDocument.Open(pdfDocumentBuilder.Build()))
                {
                    Assert.True(xmpDocument.TryGetXmpMetadata(out XmpMetadata xmpMetadata));
                    XDocument xmp = xmpMetadata.GetXDocument();
                    /* Should still contain exact one each of the correct PDF/A-2a XMP nodes.
                     * PDF/A-1b from the added XMP document must not be there.
                     * <pdfaid:part>2</pdfaid:part>
                     * <pdfaid:conformance>A</pdfaid:conformance>
                     */
                    Assert.Equal("2", xmp.Descendants(XNamespace.Get(PdfaidNamespace) + "part").First().Value);
                    Assert.Single(xmp.Descendants(XNamespace.Get(PdfaidNamespace) + "part"));
                    Assert.Equal("A", xmp.Descendants(XNamespace.Get(PdfaidNamespace) + "conformance").First().Value);
                    Assert.Single(xmp.Descendants(XNamespace.Get(PdfaidNamespace) + "conformance"));

                    // Should also contain the nodes from the added XMP document
                    Assert.Single(xmp.Descendants(XNamespace.Get(FtxFormsNamespace) + "ControlData"));
                    Assert.Equal("0", xmp.Descendants(XNamespace.Get(FtxControldataNamespace) + "Anzahl_Zeichen_Titel").First().Value);
                }
            }
        }

        private byte[] BuildPdfA2aDocument()
        {
            string simpleDoc = IntegrationHelpers.GetDocumentPath("Single Page Simple - from inkscape.pdf");
            using (PdfDocument pdfPigDocument = PdfDocument.Open(simpleDoc))
            {
                PdfDocumentBuilder pdfDocumentBuilder = new()
                {
                    ArchiveStandard = PdfAStandard.A2A,
                };
                pdfDocumentBuilder.AddPage(pdfPigDocument, 1);

                return pdfDocumentBuilder.Build();
            }
        }

        private static XDocument BuildXmp(PdfDocumentBuilder pdfDocumentBuilder)
        {
            pdfDocumentBuilder.AddPage(PageSize.A4);

            using (PdfDocument document = PdfDocument.Open(pdfDocumentBuilder.Build()))
            {
                Assert.True(document.TryGetXmpMetadata(out XmpMetadata xmpMetadata));
                return xmpMetadata.GetXDocument();
            }
        }
    }
}
