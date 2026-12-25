#nullable disable

namespace UglyToad.PdfPig.Content
{
    using System.Collections.Generic;
    using Tokens;

    /// <summary>
    /// Contains the values inherited from the Page Tree for this page.
    /// </summary>
    public sealed class PageTreeMembers
    {
        /// <summary>
        /// The page media box.
        /// </summary>
        public MediaBox MediaBox { get; internal set; }

        /// <summary>
        /// The page crop box, not clipped to the <see cref="MediaBox"/>. <c>null</c> if there is none.
        /// </summary>
        public CropBox CropBox { get; internal set; }

        /// <summary>
        /// The page rotation.
        /// </summary>
        public int Rotation { get; internal set; }

        /// <summary>
        /// The page parent resources.
        /// </summary>
        public Queue<DictionaryToken> ParentResources { get; } = new Queue<DictionaryToken>();
    }
}