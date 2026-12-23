using System.Text.Json.Serialization;

namespace PolyglotSql.Models
{
    // The syntactic role of a column-containing expression.
    [JsonConverter(typeof(JsonStringEnumConverter<ColumnUseContext>))]
    public enum ColumnUseContext
    {
        join,
        filter,
        group,
        // A key of DISTINCT: a DISTINCT ON expression or (without ON) a projection that reads a column.
        distinct,
        having,
        qualify,
        window_partition,
        window_order,
        window_frame,
        order,
        aggregate_order,
        set_operation_filter,
        // A table function argument that determines which rows are produced.
        table_function_input
    }
}
