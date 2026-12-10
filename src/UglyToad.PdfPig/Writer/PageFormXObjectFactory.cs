namespace UglyToad.PdfPig.Writer
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using Content;
    using Core;
    using Geometry;
    using Parser.Parts;
    using Tokenization.Scanner;
    using Tokens;
    using Util;

    /// <summary>
    /// Creates a form XObject with the content of a page for <see cref="PdfDocumentBuilder"/> and <see cref="PdfIncrementalUpdateBuilder"/>.
    /// </summary>
    internal static class PageFormXObjectFactory
    {
        // As in PDFBox's LayerUtility.importPageAsForm.
        private static readonly NameToken[] TransferredKeys = [NameToken.Group, NameToken.LastModified, NameToken.Metadata];

        /// <summary>
        /// Creates the form XObject of a page, based on PDFBox's LayerUtility.importPageAsForm. Its matrix places the crop box,
        /// turned by the rotation of the page, upright with its lower left corner at the origin, without the scaling that PDFBox
        /// applies to pages rotated by 90 or 270 degrees.
        /// </summary>
        /// <param name="source">The document of the page.</param>
        /// <param name="pageNumber">The page number, starting at 1.</param>
        /// <param name="copy">Copies a token of the source document into the document that gets the form XObject.</param>
        /// <returns>The form XObject and the size of the page as it is displayed.</returns>
        public static (StreamToken Form, double Width, double Height) Create(PdfDocument source, int pageNumber, Func<IToken, IToken> copy)
        {
            var pages = source.Structure.Catalog.Pages;
            if (pageNumber <= 0 || pageNumber > pages.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(pageNumber),
                    $"Page number {pageNumber} invalid, must be between 1 and {pages.Count}.");
            }

            var scanner = source.Structure.TokenScanner;
            var node = pages.GetPageNode(pageNumber);

            var mediaBox = GetRectangle(node, NameToken.MediaBox, scanner) ?? MediaBox.Letter.Bounds;
            var cropBox = GetRectangle(node, NameToken.CropBox, scanner) is { } crop
                ? mediaBox.Intersect(crop) ?? crop
                : mediaBox;
            var rotation = GetInherited<NumericToken>(node, NameToken.Rotate, scanner) is { } rotate
                ? new PageRotationDegrees(rotate.Int).Value
                : 0;

            // Content streams are read as one, split only between tokens (ISO 32000-1, 7.8.2).
            using var content = new MemoryStream();
            foreach (var stream in GetContentStreams(node.NodeDictionary, scanner))
            {
                content.Write(stream.Decode(source.Structure.FilterProvider, scanner).Span);
                content.WriteByte((byte)'\n');
            }

            var (left, bottom, right, top) = (cropBox.Left, cropBox.Bottom, cropBox.Right, cropBox.Top);
            double[] matrix = rotation switch
            {
                90 => [0, -1, 1, 0, -bottom, right],
                180 => [-1, 0, 0, -1, right, top],
                270 => [0, 1, -1, 0, top, -left],
                _ => [1, 0, 0, 1, -left, -bottom]
            };

            var dictionary = new Dictionary<NameToken, IToken>
            {
                { NameToken.Type, NameToken.Xobject },
                { NameToken.Subtype, NameToken.Form },
                { NameToken.Bbox, ToArray([left, bottom, right, top]) },
                { NameToken.Matrix, ToArray(matrix) },
                { NameToken.Filter, NameToken.FlateDecode }
            };

            if (GetInherited<DictionaryToken>(node, NameToken.Resources, scanner) is { } resources)
            {
                dictionary[NameToken.Resources] = copy(resources);
            }

            foreach (var key in TransferredKeys)
            {
                if (node.NodeDictionary.TryGet(key, out var value))
                {
                    dictionary[key] = copy(value);
                }
            }

            var form = new StreamToken(new DictionaryToken(dictionary), DataCompressor.CompressBytes(content.ToArray()));
            return rotation is 90 or 270
                ? (form, cropBox.Height, cropBox.Width)
                : (form, cropBox.Width, cropBox.Height);
        }

        private static T? GetInherited<T>(PageTreeNode node, NameToken key, IPdfTokenScanner scanner)
            where T : class, IToken
        {
            for (var current = node; current is not null; current = current.Parent)
            {
                if (current.NodeDictionary.TryGet(key, out var value) && DirectObjectFinder.TryGet(value, scanner, out T? token))
                {
                    return token;
                }
            }

            return null;
        }

        private static PdfRectangle? GetRectangle(PageTreeNode node, NameToken key, IPdfTokenScanner scanner)
        {
            return GetInherited<ArrayToken>(node, key, scanner) is { } array && array.TryToRectangle(scanner, out var rectangle)
                ? rectangle
                : null;
        }

        private static IEnumerable<StreamToken> GetContentStreams(DictionaryToken page, IPdfTokenScanner scanner)
        {
            if (!page.TryGet(NameToken.Contents, out var contents))
            {
                yield break;
            }

            if (DirectObjectFinder.TryGet(contents, scanner, out StreamToken? stream))
            {
                yield return stream;
            }
            else if (DirectObjectFinder.TryGet(contents, scanner, out ArrayToken? array))
            {
                foreach (var item in array.Data)
                {
                    if (DirectObjectFinder.TryGet(item, scanner, out StreamToken? part))
                    {
                        yield return part;
                    }
                }
            }
        }

        private static ArrayToken ToArray(double[] values)
        {
            var tokens = new IToken[values.Length];
            for (var i = 0; i < values.Length; i++)
            {
                tokens[i] = new NumericToken(values[i]);
            }

            return new ArrayToken(tokens);
        }
    }
}
