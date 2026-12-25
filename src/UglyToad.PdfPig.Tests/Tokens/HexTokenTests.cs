namespace UglyToad.PdfPig.Tests.Tokens
{
    using PdfPig.Tokens;

    public class HexTokenTests
    {
        [Theory]
        [InlineData("AE", "®")]
        [InlineData("61", "a")]
        [InlineData("0061", "a")]
        [InlineData("7465787420736f", "text so")]
        [InlineData("6170", "ap")]
        [InlineData("617", "ap")]
        public void MapsCorrectlyToString(string input, string expected)
        {
            var token = new HexToken(input.ToCharArray());

            Assert.Equal(expected, token.Data);
        }

        [Theory]
        [InlineData("4120852042907320A0", "A – B’s €")]
        [InlineData("18191A1B1C1D1E1F", "˘ˇˆ˙˝˛˚˜")]
        [InlineData("FEFF00412013", "A–")]
        [InlineData("FFFE41001320", "A–")]
        [InlineData("EFBBBF41E28093", "A–")]
        public void ReadsTheSameTextAsAStringTokenOfTheSameBytes(string input, string expected)
        {
            var token = new HexToken(input.AsSpan());

            Assert.Equal(expected, token.Data);
            Assert.Equal(new StringToken(token.Bytes.ToArray()).Data, token.Data);
        }

        [Fact]
        public void ReadsEachByteAsAStringTokenDoes()
        {
            for (var i = 1; i <= 255; i++)
            {
                Assert.Equal(new StringToken([(byte)i]).Data, new HexToken(i.ToString("X2").AsSpan()).Data);
            }
        }

        [Fact]
        public void ByteThatPdfDocEncodingDoesNotDefineMakesTheStringLatin1()
        {
            Assert.Equal("A\u0085\u007F", new HexToken("41857F".AsSpan()).Data);
        }

        [Fact]
        public void LeavesOutZeroBytesOfStringsWithoutAByteOrderMark()
        {
            Assert.Equal("Hi", new HexToken("00480069".AsSpan()).Data);
            Assert.Equal("\u0085", new HexToken("0085".AsSpan()).Data);

            Assert.Equal("H\0", new HexToken("FEFF00480000".AsSpan()).Data);
            Assert.Equal("H\0", new HexToken("FFFE48000000".AsSpan()).Data);
        }

        [Theory]
        [InlineData("0003", 3)]
        [InlineData("0011", 17)]
        [InlineData("0024", 36)]
        [InlineData("0037", 55)]
        [InlineData("0044", 68)]
        [InlineData("005B", 91)]
        public void MapsCorrectlyToInt(string input, int expected)
        {
            var token = new HexToken(input.ToCharArray());

            var value = HexToken.ConvertHexBytesToInt(token);

            Assert.Equal(expected, value);
        }

        [Fact]
        public void EqualsAndGetHashCode()
        {
            var token1 = new HexToken("AE".ToCharArray());
            var token2 = new HexToken("AE".ToCharArray());
            var token3 = new HexToken("61".ToCharArray());

            Assert.Equal(token1, token2);
            Assert.Equal(token1.GetHashCode(), token2.GetHashCode());
            Assert.NotEqual(token1, token3);
            Assert.False(token1.Equals(null));
            Assert.False(token1.Equals(new object()));
        }

        [Fact]
        public void EqualsIgnoresHexDigitCase()
        {
            var upper = new HexToken("AE".ToCharArray());
            var lower = new HexToken("ae".ToCharArray());

            Assert.Equal(upper, lower);
            Assert.Equal(upper.GetHashCode(), lower.GetHashCode());
        }

        [Fact]
        public void NotEqualToStringTokenWithSameText()
        {
            var hex = new HexToken("61".ToCharArray());
            var str = new StringToken("a");

            Assert.Equal("a", hex.Data);
            Assert.False(hex.Equals(str));
            Assert.False(str.Equals(hex));
        }
    }
}
