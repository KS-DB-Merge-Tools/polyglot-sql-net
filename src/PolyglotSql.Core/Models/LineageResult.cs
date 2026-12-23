using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PolyglotSql.Models
{
    // Filled by LineageParser; [JsonPropertyName] documents the native JSON keys
    // (and lets the API drift script compare this type against Rust).
    public record LineageNode
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("expression")]
        public Expression Expression { get; set; }

        [JsonPropertyName("source")]
        public Expression Source { get; set; }

        [JsonPropertyName("downstream")]
        public List<LineageNode> Downstream { get; set; } = new List<LineageNode>();

        // Clause-level dependencies of the whole query (filters, join keys, ...).
        // Native fills them on the root node only; empty on all other nodes.
        [JsonPropertyName("column_uses")]
        public ColumnUseFact[] ColumnUses { get; set; } = Array.Empty<ColumnUseFact>();

        [JsonPropertyName("source_name")]
        public string SourceName { get; set; } = string.Empty;

        [JsonPropertyName("source_kind")]
        public SourceKind SourceKind { get; set; } = SourceKind.unknown;

        [JsonPropertyName("source_alias")]
        public string SourceAlias { get; set; } = string.Empty;

        // Immediate set-operation branch metadata, when this node is a branch root; otherwise null.
        [JsonPropertyName("set_branch")]
        public SetBranch SetBranch { get; set; }

        [JsonPropertyName("reference_node_name")]
        public string ReferenceNodeName { get; set; } = string.Empty;

        public override string ToString()
        {
            return $"LineageNode {{ Name: {Name}, SourceName: {SourceName}, SourceKind: {SourceKind}, Downstream: {Downstream.Count} }}";
        }
    }

    public class LineageParser
    {
        public static LineageNode Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;

            var doc = JsonDocument.Parse(json);
            return ParseNode(doc.RootElement);
        }

        private static LineageNode ParseNode(JsonElement elem)
        {
            var node = new LineageNode();

            if (elem.TryGetProperty("name", out var name))
                node.Name = name.GetString() ?? string.Empty;

            if (elem.TryGetProperty("expression", out var expr) && expr.ValueKind != JsonValueKind.Null)
                node.Expression = new Expression(expr.Clone());

            if (elem.TryGetProperty("source", out var src) && src.ValueKind != JsonValueKind.Null)
                node.Source = new Expression(src.Clone());

            if (elem.TryGetProperty("column_uses", out var columnUses) && columnUses.ValueKind == JsonValueKind.Array)
                node.ColumnUses = columnUses.Deserialize(PolyglotJsonContext.Default.ColumnUseFactArray);

            if (elem.TryGetProperty("source_name", out var sourceName))
                node.SourceName = sourceName.GetString() ?? string.Empty;

            if (elem.TryGetProperty("source_kind", out var sourceKind))
            {
                var kindStr = sourceKind.GetString() ?? string.Empty;
                node.SourceKind = Enum.TryParse<SourceKind>(kindStr, false, out var kind) ? kind : SourceKind.unknown;
            }

            if (elem.TryGetProperty("source_alias", out var sourceAlias))
                node.SourceAlias = sourceAlias.GetString() ?? string.Empty;

            if (elem.TryGetProperty("set_branch", out var setBranch) && setBranch.ValueKind == JsonValueKind.Object)
                node.SetBranch = setBranch.Deserialize(PolyglotJsonContext.Default.SetBranch);

            if (elem.TryGetProperty("reference_node_name", out var refName))
                node.ReferenceNodeName = refName.GetString() ?? string.Empty;

            if (elem.TryGetProperty("downstream", out var downstream) && downstream.ValueKind == JsonValueKind.Array)
            {
                foreach (var child in downstream.EnumerateArray())
                    node.Downstream.Add(ParseNode(child.Clone()));
            }

            return node;
        }
    }
}
