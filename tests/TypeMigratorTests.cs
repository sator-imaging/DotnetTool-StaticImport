// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

using System.Text;
using Microsoft.CodeAnalysis.CSharp;
using SatorImaging.DotnetTool.StaticImport.Core;

namespace SatorImaging.DotnetTool.StaticImport.Tests;

public class TypeMigratorTests
{
    [Test]
    public void TypeMigratorTest()
    {
        var sourceCode = """
            namespace Foo.Bar.Baz
            {
                namespace Untouched
                {
                    public class MyClass
                    {
                        public enum UntouchedEnum { }
                        public struct UntouchedStruct { }
                        public record UntouchedRecord { }
                        public interface IUntouched { }
                    }
                }
            }
            """;

        var sourceCodeBytes = Encoding.UTF8.GetBytes(sourceCode);

        _ = new TypeMigrator(newNamespace: null, makeTypeInternal: false).Transform(
            sourceCodeBytes
        );

        _ = new TypeMigrator(newNamespace: null, makeTypeInternal: true).Transform(sourceCodeBytes);
        _ = new TypeMigrator("ReplacedNamespace", makeTypeInternal: false).Transform(
            sourceCodeBytes
        );

        _ = new TypeMigrator("PrefixMode.", makeTypeInternal: true).Transform(sourceCodeBytes);
    }

    [Test]
    public async Task RewriterTest()
    {
        var nestedNamespaces = """
            namespace Root.Name.Space
            {
                namespace NestedNS
                {
                    namespace DeepNestNS { }
                }
            }
            """;

        var root = CSharpSyntaxTree.ParseText(nestedNamespaces).GetRoot();

        var ns = new TypeMigrator.NamespaceRewriter("REP");

        ns.Visit(root);

        await Assert.That(ns.ChangeLog.Count).IsEqualTo(1);
        await Assert.That(ns.ChangeLog[0].from).IsEqualTo("Root.Name.Space");
        await Assert.That(ns.ChangeLog[0].to).IsEqualTo("REP");

        ns = new TypeMigrator.NamespaceRewriter("PREFIX.");

        ns.Visit(root);
        await Assert.That(ns.ChangeLog.Count).IsEqualTo(1);
        await Assert.That(ns.ChangeLog[0].from).IsEqualTo("Root.Name.Space");
        await Assert.That(ns.ChangeLog[0].to).IsEqualTo("PREFIX.Root.Name.Space");

        var fileScopedNsWithTypes = """
            namespace File.Scoped;

            public class Root
            {
                public class Nested
                {
                    public class DeepNest { }
                }
            }
            public record RootRecord { }
            public struct RootStruct { }
            public interface IRoot { }
            public enum ERoot { }
            """;

        root = CSharpSyntaxTree.ParseText(fileScopedNsWithTypes).GetRoot();

        ns = new TypeMigrator.NamespaceRewriter("REP");

        ns.Visit(root);
        await Assert.That(ns.ChangeLog.Count).IsEqualTo(1);
        await Assert.That(ns.ChangeLog[0].from).IsEqualTo("File.Scoped");
        await Assert.That(ns.ChangeLog[0].to).IsEqualTo("REP");

        ns = new TypeMigrator.NamespaceRewriter("PREFIX.");

        ns.Visit(root);
        await Assert.That(ns.ChangeLog.Count).IsEqualTo(1);
        await Assert.That(ns.ChangeLog[0].from).IsEqualTo("File.Scoped");
        await Assert.That(ns.ChangeLog[0].to).IsEqualTo("PREFIX.File.Scoped");

        var modifier = new TypeMigrator.TypeModifierRewriter(
            SyntaxKind.PublicKeyword,
            SyntaxKind.InternalKeyword
        );

        modifier.Visit(root);
        await Assert.That(modifier.ChangeLog.Count).IsEqualTo(5);
        await Assert.That(modifier.ChangeLog[0]).IsEqualTo("Root");
        await Assert.That(modifier.ChangeLog[1]).IsEqualTo("RootRecord");
        await Assert.That(modifier.ChangeLog[2]).IsEqualTo("RootStruct");
        await Assert.That(modifier.ChangeLog[3]).IsEqualTo("IRoot");
        await Assert.That(modifier.ChangeLog[4]).IsEqualTo("ERoot");
    }
}
