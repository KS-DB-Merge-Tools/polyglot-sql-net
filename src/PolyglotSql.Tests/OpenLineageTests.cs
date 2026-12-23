using System;
using PolyglotSql;
using PolyglotSql.Bundle;
using PolyglotSql.Models;

namespace PolyglotSql.Tests;

public class OpenLineageTests
{
    static OpenLineageTests()
    {
        BundleInitializer.Initialize();
    }

    private static OpenLineageOptions BasicOptions()
    {
        return new OpenLineageOptions
        {
            Dialect = Dialect.PostgreSQL,
            Producer = "https://github.com/tobilg/polyglot",
            DatasetNamespace = "postgres://warehouse",
            OutputDataset = new OpenLineageDatasetId { Namespace = "postgres://warehouse", Name = "analytics.out" },
            JobNamespace = "polyglot-tests",
            JobName = "lineage-test",
            EventTime = "2026-05-18T00:00:00Z",
            RunId = "3b452093-782c-4ef2-9c0c-aafe2aa6f34d",
            EventType = OpenLineageRunEventType.COMPLETE,
        };
    }

    [Fact]
    public void TestOpenLineageColumnLineage()
    {
        string sql = "SELECT a FROM t";
        var options = BasicOptions();
        var result = Polyglot.OpenLineageColumnLineage(sql, options);
        Console.WriteLine($"Output: {result.Outputs?.Length ?? 0} dataset(s), field 'a' inputs: {result.Facet?.Fields["a"].InputFields.Length}");

        Assert.NotNull(result);
        Assert.NotNull(result.Facet);
        Assert.NotNull(result.Facet.Fields);
        Assert.True(result.Facet.Fields.ContainsKey("a"));
        Assert.Contains(result.Facet.Fields["a"].InputFields, f => f.Name == "t" && f.Field == "a");
    }

    [Fact]
    public void TestOpenLineageJobEvent()
    {
        string sql = "SELECT a FROM t";
        var options = BasicOptions();
        var result = Polyglot.OpenLineageJobEvent(sql, options);

        Assert.NotNull(result);
        Assert.True(result.Event.ValueKind == System.Text.Json.JsonValueKind.Object);
        Assert.Equal("polyglot-tests", result.Event.GetProperty("job").GetProperty("namespace").GetString());
        Assert.True(result.Event.TryGetProperty("outputs", out var outputs) && outputs.GetArrayLength() > 0);
    }

    [Fact]
    public void TestOpenLineageRunEvent()
    {
        string sql = "SELECT a FROM t";
        var options = BasicOptions();
        var result = Polyglot.OpenLineageRunEvent(sql, options);

        Assert.NotNull(result);
        Assert.Equal("COMPLETE", result.Event.GetProperty("eventType").GetString());
        Assert.Equal("3b452093-782c-4ef2-9c0c-aafe2aa6f34d", result.Event.GetProperty("run").GetProperty("runId").GetString());
    }

    [Theory]
    [InlineData("SELECT x.a FROM t x JOIN u y ON x.id = y.id", "JOIN", "t.id,u.id")]
    [InlineData("SELECT a FROM t WHERE b > 1", "FILTER", "t.b")]
    [InlineData("SELECT b, SUM(a) AS s FROM t GROUP BY b", "GROUP_BY", "t.b")]
    [InlineData("SELECT DISTINCT b FROM t", "GROUP_BY", "t.b")]
    [InlineData("SELECT a, ROW_NUMBER() OVER (PARTITION BY b ORDER BY c) AS n FROM t", "WINDOW", "t.b,t.c")]
    [InlineData("SELECT a FROM t ORDER BY b", "SORT", "t.b")]
    public void TestOpenLineageDatasetDependencies(string sql, string subtype, string expectedFields)
    {
        var result = Polyglot.OpenLineageColumnLineage(sql, BasicOptions());

        Assert.Equal(expectedFields.Split(','), result.Facet.Dataset.Select(f => $"{f.Name}.{f.Field}"));
        Assert.All(result.Facet.Dataset, f =>
        {
            Assert.Equal("postgres://warehouse", f.Namespace);
            var transformation = Assert.Single(f.Transformations);
            Assert.Equal("INDIRECT", transformation.Type);
            Assert.Equal(subtype, transformation.Subtype);
            Assert.Null(transformation.Description);
            Assert.False(transformation.Masking);
        });
    }

    [Fact]
    public void TestOpenLineageDatasetEmpty()
    {
        Assert.Empty(Polyglot.OpenLineageColumnLineage("SELECT a FROM t", BasicOptions()).Facet.Dataset);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TestOpenLineageEventDataset(bool runEvent)
    {
        string sql = "SELECT a FROM t WHERE b > 1";
        var result = runEvent ? Polyglot.OpenLineageRunEvent(sql, BasicOptions()) : Polyglot.OpenLineageJobEvent(sql, BasicOptions());

        var dataset = result.Event.GetProperty("outputs")[0].GetProperty("facets").GetProperty("columnLineage").GetProperty("dataset");
        Assert.Equal(1, dataset.GetArrayLength());
        Assert.Equal("b", dataset[0].GetProperty("field").GetString());
        Assert.Equal("FILTER", dataset[0].GetProperty("transformations")[0].GetProperty("subtype").GetString());
    }
}
