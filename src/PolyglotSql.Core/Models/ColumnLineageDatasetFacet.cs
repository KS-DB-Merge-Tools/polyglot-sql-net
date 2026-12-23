using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace PolyglotSql.Models
{
    public record ColumnLineageDatasetFacet
    {
        [JsonPropertyName("_producer")]
        public string Producer { get; set; }

        [JsonPropertyName("_schemaURL")]
        public string SchemaUrl { get; set; }

        [JsonPropertyName("fields")]
        public Dictionary<string, ColumnLineageField> Fields { get; set; }

        // Input fields that affect the whole output dataset (join keys, filters, grouping, window and
        // sort keys), reported as INDIRECT transformations. Native omits it when there are none.
        [JsonPropertyName("dataset")]
        public OpenLineageInputField[] Dataset { get; set; } = Array.Empty<OpenLineageInputField>();
    }
}
