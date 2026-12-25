namespace UglyToad.PdfPig.AcroForms.Fields
{
    using Core;

    /// <summary>
    /// Information from the field dictionary which is common across all field types.
    /// All of this information is optional.
    /// </summary>
    public class AcroFieldCommonInformation
    {
        /// <summary>
        /// The reference to the field which is the parent of this one, if applicable.
        /// </summary>
        public IndirectReference? Parent { get; set; }

        /// <summary>
        /// The partial field name for this field. The fully qualified field name is the
        /// period '.' joined name of all parents' partial names and this field's partial name.
        /// </summary>
        public string? PartialName { get; }

        /// <summary>
        /// The fully qualified field name: the partial names of all parents and of this field, joined with periods.
        /// FDF and XFDF data, scripts and other tools refer to the field by this name. A field without a partial name
        /// has the name of its parent.
        /// </summary>
        public string? FullyQualifiedName
        {
            get
            {
                var parentName = ParentInformation?.FullyQualifiedName;
                if (parentName is null || PartialName is null)
                {
                    return PartialName ?? parentName;
                }

                return $"{parentName}.{PartialName}";
            }
        }

        /// <summary>
        /// The alternate field name to be used instead of the fully qualified field name where
        /// the field is being identified on the user interface or by screen readers.
        /// </summary>
        public string? AlternateName { get; }

        /// <summary>
        /// The mapping name used when exporting form field data from the document.
        /// </summary>
        public string? MappingName { get; }

        /// <summary>
        /// The information of the parent for the <see cref="FullyQualifiedName"/>.
        /// </summary>
        internal AcroFieldCommonInformation? ParentInformation { get; set; }

        /// <summary>
        /// Create a new <see cref="AcroFieldCommonInformation"/>.
        /// </summary>
        public AcroFieldCommonInformation(IndirectReference? parent, string? partialName, string? alternateName, string? mappingName)
        {
            Parent = parent;
            PartialName = partialName;
            AlternateName = alternateName;
            MappingName = mappingName;
        }

        /// <inheritdoc />
        public override string ToString()
        {
            string AppendIfNotNull(string? val, string label, string result)
            {
                if (val is null)
                {
                    return result;
                }

                if (result.Length > 0)
                {
                    result += " ";
                }

                result += $"{label}: {val}.";

                return result;
            }

            var s = string.Empty;
            
            if (Parent != null)
            {
                s += $"Parent: {Parent}.";
            }

            s = AppendIfNotNull(PartialName, "Partial Name", s);
            s = AppendIfNotNull(AlternateName, "Alternate Name", s);
            s = AppendIfNotNull(MappingName, "Mapping Name", s);

            return s;
        }
    }
}