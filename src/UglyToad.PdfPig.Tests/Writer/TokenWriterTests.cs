namespace UglyToad.PdfPig.Tests.Writer
{
    using System.Globalization;
    using System.Text;
    using PdfPig.Tokenization;
    using PdfPig.Writer;
    using UglyToad.PdfPig.Tokens;

    public class TokenWriterTests
    {
        [Fact]
        public void EscapeSpecialCharacter()
        {
            var writer = new TokenWriter();
            using (var memStream = new MemoryStream())
            {
                writer.WriteToken(new StringToken("\\"), memStream);
                writer.WriteToken(new StringToken("(Hello)"), memStream);

                // Read Test
                memStream.Position = 0;
                using (var streamReader = new StreamReader(memStream))
                {
                    var line = streamReader.ReadToEnd();
                    Assert.Equal("(\\\\) (\\(Hello\\)) ", line);
                }
            }
        }

        [Theory]
        [InlineData("595.303937007874")]
        [InlineData("-841.889763779528")]
        [InlineData("0.000000000001234")]
        [InlineData("2.97")]
        [InlineData("2.857142857142857")]
        [InlineData("351.49999999999994")]
        [InlineData("4503599627370495.5")]
        [InlineData("-1909196827")]
        [InlineData("-2147483648")]
        [InlineData("4294967292")]
        [InlineData("-9007199254740992")]
        [InlineData("-100000000000000000000")]
        public void NumberIsWrittenAsItWasRead(string number)
        {
            var input = StringBytesTestConverter.Convert(number);
            Assert.True(new NumericTokenizer().TryTokenize(input.First, input.Bytes, out var token));

            Assert.Equal(number + " ", Write(token));
        }

        [Theory]
        [InlineData(9.72917850289799, "9.72917850289799")]
        [InlineData(0.1 + 0.2, "0.30000000000000004")]
        [InlineData(-1E-05, "-0.00001")]
        [InlineData(-6.123233995736766E-17, "-0.0000000000000000612323399574")]
        [InlineData(-0.0, "0")]
        public void NumberIsWrittenWithTheDigitsOfItsValue(double value, string expected)
        {
            Assert.Equal(expected + " ", Write(new NumericToken(value)));
        }

        [Theory]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        [InlineData(double.NegativeInfinity)]
        public void ValueThatPdfCannotExpressIsWrittenAsInteger(double value)
        {
            Assert.Matches("^-?[0-9]+ $", Write(new NumericToken(value)));
        }

        [Fact]
        public void NumberDoesNotDependOnTheCulture()
        {
            var previousCulture = CultureInfo.CurrentCulture;
            try
            {
                // A decimal comma and, with ICU, U+2212 as minus sign
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("sv-SE");

                Assert.Equal("-769.3333333333334 ", Write(new NumericToken(-769.3333333333334)));
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
            }
        }

        private static string Write(IToken token)
        {
            using var stream = new MemoryStream();
            new TokenWriter().WriteToken(token, stream);

            return Encoding.ASCII.GetString(stream.ToArray());
        }
    }
}
