using System.Text.Json.Nodes;
using WarOrganConverter.Load;
using WarOrganConverter.Resolve;
using WarOrganConverter.Extract;

namespace Converter.Tests;

public class BsdDatabaseTests
{
    [Fact]
    public void Duplicate_entry_ids_resolve_to_the_definition_in_the_owning_catalogue()
    {
        var directory = Path.Combine(Path.GetTempPath(), "bsdata-id-scope-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(Path.Combine(directory, "A.json"),
                """{"catalogue":{"id":"catalogue-a","name":"A","selectionEntries":[{"id":"shared-id","name":"Wrong Aeldari entry"}]}}""");
            File.WriteAllText(Path.Combine(directory, "B.json"),
                """{"catalogue":{"id":"catalogue-b","name":"B","selectionEntries":[{"id":"shared-id","name":"Correct Death Guard entry"}]}}""");

            var db = BsdDatabase.Load(directory);
            var context = db.Roots["B.json"];

            Assert.Equal("B.json", db.FileOf(context));
            Assert.Equal("Wrong Aeldari entry", BsdDatabase.Str(db.ById["shared-id"].Node, "name"));
            Assert.True(db.TryResolve(context, "shared-id", out var resolved));
            Assert.Equal("B.json", resolved.File);
            Assert.Equal("Correct Death Guard entry", BsdDatabase.Str(resolved.Node, "name"));
            Assert.Equal("Correct Death Guard entry", db.Name(context, "shared-id"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Linked_nodes_keep_their_own_catalogue_scope_for_nested_links()
    {
        var directory = Path.Combine(Path.GetTempPath(), "bsdata-id-scope-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(Path.Combine(directory, "A.json"),
                """{"catalogue":{"id":"catalogue-a","name":"A","selectionEntries":[{"id":"shared-child","name":"Wrong Aeldari child"}]}}""");
            File.WriteAllText(Path.Combine(directory, "B.json"),
                """{"catalogue":{"id":"catalogue-b","name":"B","selectionEntries":[{"id":"shared-child","name":"Correct Death Guard child"},{"id":"parent","name":"Parent","entryLinks":[{"targetId":"shared-child"}]}]}}""");

            var db = BsdDatabase.Load(directory);
            var parent = db.TryResolve(db.Roots["B.json"], "parent", out var p) ? p.Node : throw new InvalidOperationException();
            Assert.True(db.TryResolve(parent, "shared-child", out var child));
            Assert.Equal("B.json", child.File);
            Assert.Equal("Correct Death Guard child", BsdDatabase.Str(child.Node, "name"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
 
    [Fact]
    public void External_links_resolve_only_through_catalogues_explicitly_linked_by_the_owner()
    {
        var directory = Path.Combine(Path.GetTempPath(), "bsdata-linked-scope-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(Path.Combine(directory, "A-Death-Guard.json"),
                """{"catalogue":{"id":"dg-root","name":"Death Guard","catalogueLinks":[{"targetId":"linked-library-root","type":"catalogue","importRootEntries":true}]}}""");
            File.WriteAllText(Path.Combine(directory, "B-Aeldari.json"),
                """{"catalogue":{"id":"aeldari-root","name":"Aeldari","selectionEntries":[{"id":"colliding-entry-id","name":"Wrong Aeldari upgrade"},{"id":"unlinked-only-id","name":"Unlinked Aeldari-only entry"}]}}""");
            File.WriteAllText(Path.Combine(directory, "C-Linked-Library.json"),
                """{"catalogue":{"id":"linked-library-root","name":"Death Guard linked library","library":true,"selectionEntries":[{"id":"colliding-entry-id","name":"Correct linked upgrade"}]}}""");

            var db = BsdDatabase.Load(directory);
            var context = db.Roots["A-Death-Guard.json"];

            // The global index deliberately points to the unlinked Aeldari file because it sorts first.
            Assert.Equal("Wrong Aeldari upgrade", BsdDatabase.Str(db.ById["colliding-entry-id"].Node, "name"));
            Assert.True(db.TryResolve(context, "colliding-entry-id", out var resolved));
            Assert.Equal("C-Linked-Library.json", resolved.File);
            Assert.Equal("Correct linked upgrade", BsdDatabase.Str(resolved.Node, "name"));
            Assert.False(db.TryResolve(context, "unlinked-only-id", out _));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }


    [Fact]
    public void Army_rule_frequency_is_counted_per_catalogue_scoped_rule_target()
    {
        var directory = Path.Combine(Path.GetTempPath(), "bsdata-army-rule-scope-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(Path.Combine(directory, "A.json"),
                """{"catalogue":{"id":"catalogue-a","name":"A","selectionEntries":[{"id":"shared-rule-id","name":"A common rule","type":"rule"},{"id":"a1","name":"A unit 1","type":"unit","infoLinks":[{"targetId":"shared-rule-id","type":"rule"}]},{"id":"a2","name":"A unit 2","type":"unit","infoLinks":[{"targetId":"shared-rule-id","type":"rule"}]},{"id":"a3","name":"A unit 3","type":"unit","infoLinks":[{"targetId":"shared-rule-id","type":"rule"}]}]}}""");
            File.WriteAllText(Path.Combine(directory, "B.json"),
                """{"catalogue":{"id":"catalogue-b","name":"B","selectionEntries":[{"id":"shared-rule-id","name":"B unit rule","type":"rule"},{"id":"b1","name":"B unit 1","type":"unit","infoLinks":[{"targetId":"shared-rule-id","type":"rule"}]},{"id":"b2","name":"B unit 2","type":"unit","infoLinks":[{"targetId":"shared-rule-id","type":"rule"}]}]}}""");

            var db = BsdDatabase.Load(directory);
            var resolved = new List<ResolvedUnit>();
            foreach (var (file, ids) in new[]
                     {
                         ("A.json", new[] { "a1", "a2", "a3" }),
                         ("B.json", new[] { "b1", "b2" })
                     })
                foreach (var id in ids)
                {
                    Assert.True(db.TryResolve(db.Roots[file], id, out var unit));
                    resolved.Add(new ResolvedUnit(unit.Node, unit.File, Imported: file == "A.json"));
                }

            var armyRules = UnitExtractor.FindArmyRules(db, resolved);

            Assert.Contains(("A.json", "shared-rule-id"), armyRules);
            Assert.DoesNotContain(("B.json", "shared-rule-id"), armyRules);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

}
