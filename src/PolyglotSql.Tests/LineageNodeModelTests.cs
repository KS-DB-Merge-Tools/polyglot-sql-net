using PolyglotSql;
using PolyglotSql.Models;

namespace PolyglotSql.Tests;

// Pure parsing tests - no native library required
public class LineageNodeModelTests
{
    [Theory]
    [InlineData("union", SetOperator.union)]
    [InlineData("intersect", SetOperator.intersect)]
    [InlineData("except", SetOperator.except)]
    public void TestSetBranch(string op, SetOperator expected)
    {
        string json = @"{ ""name"": ""a"", ""source_name"": """", ""source_kind"": ""root"", ""reference_node_name"": """",
            ""downstream"": [ { ""name"": ""a"", ""source_name"": """", ""source_kind"": ""root"", ""reference_node_name"": """",
                ""downstream"": [], ""set_branch"": { ""operator"": """ + op + @""", ""ordinal"": 1, ""all"": true } } ] }";

        var node = LineageParser.Parse(json);

        Assert.Null(node.SetBranch);
        var branch = Assert.Single(node.Downstream).SetBranch;
        Assert.NotNull(branch);
        Assert.Equal(expected, branch.Operator);
        Assert.Equal(1, branch.Ordinal);
        Assert.True(branch.All);
    }

    [Fact]
    public void TestSetBranchNull()
    {
        var node = LineageParser.Parse(@"{ ""name"": ""a"", ""downstream"": [], ""set_branch"": null }");

        Assert.Null(node.SetBranch);
    }

    [Fact]
    public void TestColumnUses()
    {
        string json = @"{ ""name"": ""a"", ""downstream"": [ { ""name"": ""t.a"", ""downstream"": [] } ], ""column_uses"": [ {
            ""context"": ""distinct"", ""scopePath"": ""root.subqueries[0]"", ""expressionPath"": ""distinct_on[0]"", ""expressionSql"": ""o.k"",
            ""span"": { ""start"": 20, ""end"": 23 },
            ""references"": [ { ""sourceName"": ""orders"", ""sourceAlias"": ""o"", ""sourceKind"": ""table"", ""table"": ""s.orders"", ""column"": ""k"",
                ""unqualified"": true, ""confidence"": ""resolved"", ""pathTransformKind"": ""cast"", ""pathFunctions"": [""ROUND""], ""pathWindow"": true,
                ""span"": { ""start"": 21, ""end"": 22 } } ] } ] }";

        var node = LineageParser.Parse(json);

        Assert.Empty(Assert.Single(node.Downstream).ColumnUses);
        var use = Assert.Single(node.ColumnUses);
        Assert.Equal(ColumnUseContext.distinct, use.Context);
        Assert.Equal("root.subqueries[0]", use.ScopePath);
        Assert.Equal("distinct_on[0]", use.ExpressionPath);
        Assert.Equal("o.k", use.ExpressionSql);
        Assert.Equal(new QuerySourceSpan { Start = 20, End = 23 }, use.Span);

        var reference = Assert.Single(use.References);
        Assert.Equal("orders", reference.SourceName);
        Assert.Equal("o", reference.SourceAlias);
        Assert.Equal(SourceKind.table, reference.SourceKind);
        Assert.Equal("s.orders", reference.Table);
        Assert.Equal("k", reference.Column);
        Assert.True(reference.Unqualified);
        Assert.Equal(ReferenceConfidence.resolved, reference.Confidence);
        Assert.Equal(TransformKind.cast, reference.PathTransformKind);
        Assert.Equal(new[] { "ROUND" }, reference.PathFunctions);
        Assert.True(reference.PathWindow);
        Assert.Equal(new QuerySourceSpan { Start = 21, End = 22 }, reference.Span);
    }

    [Theory]
    [InlineData("")]
    [InlineData(@", ""column_uses"": []")]
    [InlineData(@", ""column_uses"": null")]
    public void TestColumnUsesAbsentOrEmpty(string columnUses)
    {
        var node = LineageParser.Parse(@"{ ""name"": ""a"", ""downstream"": []" + columnUses + " }");

        Assert.NotNull(node.ColumnUses);
        Assert.Empty(node.ColumnUses);
    }
}
