// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

using SatorImaging.DotnetTool.StaticImport.Core;

namespace SatorImaging.DotnetTool.StaticImport.Tests;

public class ConditionalDirectiveTreeTests
{
    [Test]
    public async Task CreateNodeTest()
    {
        string[] symbols = ["FOO", "BAR"];
        var fooAndBar = new List<string>() { "FOO", "BAR" };

        var rootNode = ConditionalDirectiveTree.CreateNode(symbols);

        await Assert.That(rootNode.Children).IsEmpty();
        await Assert.That(rootNode.Symbols.SequenceEqual(symbols)).IsTrue();
        await Assert.That(rootNode.ToSymbolNames()).SetEquals(symbols);
        await Assert
            .That(rootNode.ToSymbolCombinations())
            .SetEquals(new HashSet<SymbolCombo>() { new(), new("FOO"), new("BAR"), new(ref fooAndBar) });
    }

    [Test]
    public async Task CreateNodeWithNoSymbolsTest()
    {
        var rootNode = ConditionalDirectiveTree.CreateNode(Array.Empty<string>());

        await Assert.That(rootNode.Children).IsEmpty();
        await Assert.That(rootNode.Symbols).IsEmpty();
        await Assert.That(rootNode.ToSymbolNames()).IsEmpty();
        await Assert.That(rootNode.ToSymbolCombinations()).SetEquals(new HashSet<SymbolCombo>() { new() });
    }

    [Test]
    public async Task SimpleCombo()
    {
        IEnumerable<string>? diagnostics = null;

        await Assert
            .That(
                ConditionalDirectiveTree
                    .Parse(
                        $"""
                        #if DEBUG
                        #endif
                        """,
                        out diagnostics
                    )
                    .ToSymbolCombinations()
            )
            .SetEquals(
                new HashSet<SymbolCombo>()
                {
                    new("     "), // whitespace must be handled
                    new("DEBUG"),
                }
            );
        await Assert.That(diagnostics).IsNull();

        var empty = new List<string>();

        await Assert
            .That(
                ConditionalDirectiveTree
                    .Parse(
                        $"""
                        #if DEBUG && !DEBUG && true && false && DEBUG==DEBUG && DEBUG == DEBUG
                        #endif

                        #if DEBUG == true || DEBUG == false || true != DEBUG || false != DEBUG
                        #endif
                        """,
                        out diagnostics
                    )
                    .ToSymbolCombinations()
            )
            .SetEquals(new HashSet<SymbolCombo>() { new(ref empty), new("DEBUG") });
        await Assert.That(diagnostics).IsNull();

        await Assert.That(empty).IsNotNull();

        var foobar = new List<string>(["FOO", "BAR"]);

        await Assert
            .That(
                ConditionalDirectiveTree
                    .Parse(
                        $"""
                        #if FOO && BAR
                        #endif

                        #if BAR || FOO
                        #endif
                        """,
                        out diagnostics
                    )
                    .ToSymbolCombinations()
            )
            .SetEquals(
                new HashSet<SymbolCombo>()
                {
                    new(), // default ctor must work
                    new("FOO"),
                    new("BAR"),
                    new(ref foobar),
                }
            );
        await Assert.That(diagnostics).IsNull();

        await Assert.That(foobar).IsNull();

        await Assert
            .That(() =>
                ConditionalDirectiveTree
                    .Parse(
                        """
                        // here is line 1
                          #if false
                        #endif
                        """,
                        out diagnostics
                    )
                    .Symbols
            )
            .IsEmpty();

        await Assert
            .That(diagnostics)
            .IsEquivalentTo([
                "(2,3): Ignored a preprocessor directive that did not contain any symbols: #if false",
            ]);

        // seems that roslyn parser won't parse unnecessary directives
        /*
        await Assert
            .That(static () =>
                ConditionalDirectiveTree.Parse(
                    """
                    #endif
                    #if DEBUG
                    #endif
                    #endif
                    #if DEBUG
                    """
                )
            )
            .Throws<FormatException>();
        */
    }

    [Test]
    public async Task SymbolCombinationTest()
    {
        IEnumerable<string>? diagnostics;

        var rootNode = ConditionalDirectiveTree.Parse(
            """
            #if ONE && TWO
                #if THREE && FOUR
                  #if FIVE
                  #elif SIX
                  #endif
                #endif
            #elif SEVEN && EIGHT
                #if NINE
                #endif
            #endif

            #if TEN
            #endif

            // duplicates must be ignored
            #if TEN
            #if TEN == TEN
            #elif TEN == TEN
            #elif TEN == TEN
            #endif
            #elif TEN
            #endif

            // must be parsed as empty node
            #if true
            #endif
            """,
            out diagnostics
        );
        await Assert.That(diagnostics).IsNull();

        await Assert.That(rootNode.Children.Last().Symbols.Count()).IsEqualTo(0);

        double expected =
            // no symbol
            1
            // #if tree
            + (Math.Pow(2, 5) - 1)
            + (Math.Pow(2, 5) - 1)
            // remove same combinations (#if ONE && TWO + #if THREE && FOUR)
            - (Math.Pow(2, 4) - 1)
            // #elif tree
            + (Math.Pow(2, 3) - 1)
            // #if TEN and duplicates
            + 1
            // #if true
            + 0;

        DumpDirectiveTreeInfo(rootNode);

        await Assert.That(rootNode.ToSymbolCombinations().Count).IsEqualTo(expected);
    }

    [Test]
    public async Task ToSymbolNamesTest()
    {
        IEnumerable<string>? diagnostics;

        var rootNode = ConditionalDirectiveTree.Parse(
            """
            #if FOO && BAR
                #if BAZ
                #endif
            #elif QUUX
                #if FOO
                #endif
            #endif

            #if OUTSIDE
            #endif
            """,
            out diagnostics
        );
        await Assert.That(diagnostics).IsNull();

        await Assert
            .That(rootNode.ToSymbolNames())
            .SetEquals(new HashSet<string>() { "FOO", "BAR", "BAZ", "QUUX", "OUTSIDE" });

        await Assert
            .That(rootNode.Children.First().ToSymbolNames())
            .SetEquals(new HashSet<string>() { "FOO", "BAR", "BAZ" });

        var emptyRootNode = ConditionalDirectiveTree.Parse("", out diagnostics);
        await Assert.That(diagnostics).IsNull();
        await Assert.That(emptyRootNode.ToSymbolNames()).SetEquals(new HashSet<string>());
    }

    [Test]
    public async Task ToSymbolNamesDoesNotReturnDuplicatesTest()
    {
        var rootNode = ConditionalDirectiveTree.Parse(
            """
            #if FOO && FOO
                #if BAR && BAR
                #endif
            #elif BAZ && BAZ
            #endif

            #if QUUX && QUUX
            #endif
            """,
            out var diagnostics
        );
        await Assert.That(diagnostics).IsNull();

        var allNodes = new List<ConditionalDirectiveTree.Node>();
        var nodes = new Stack<ConditionalDirectiveTree.Node>();
        nodes.Push(rootNode);

        while (nodes.TryPop(out var node))
        {
            allNodes.Add(node);

            foreach (var child in node.Children)
            {
                nodes.Push(child);
            }
        }

        foreach (var node in allNodes)
        {
            var subtreeSymbols = new List<string>();
            var subtreeNodes = new Stack<ConditionalDirectiveTree.Node>();
            subtreeNodes.Push(node);

            while (subtreeNodes.TryPop(out var subtreeNode))
            {
                subtreeSymbols.AddRange(subtreeNode.Symbols);

                foreach (var child in subtreeNode.Children)
                {
                    subtreeNodes.Push(child);
                }
            }

            var distinctSymbols = subtreeSymbols.Distinct().Order().ToList();
            await Assert.That(subtreeSymbols.Count > distinctSymbols.Count).IsTrue();
            await Assert
                .That(node.ToSymbolNames().Order().SequenceEqual(distinctSymbols))
                .IsTrue();
        }
    }

    [Test]
    public async Task ParseComplexDirectiveTreeTest()
    {
        // Resolve the test source relative to the test assembly's output directory.
        var sourcePath = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "../../../SyntaxFixtures.cs")
        );

        var sourceCode = File.ReadAllText(sourcePath);

        var rootNode = ConditionalDirectiveTree.Parse(sourceCode, out var diagnostics);
        await Assert.That(diagnostics).IsNull();

        DumpDirectiveTreeInfo(rootNode);
    }

    private static void DumpDirectiveTreeInfo(ConditionalDirectiveTree.Node rootNode)
    {
        write(rootNode, level: 0);

        static void write(ConditionalDirectiveTree.Node node, int level)
        {
            Logger.Debug($"{level}: {new string(' ', level * 2)}{node}");

            foreach (var child in node.Children)
            {
                write(child, level + 1);
            }
        }

        var combinations = rootNode.ToSymbolCombinations();

        foreach (
            var combo in combinations
                .Select(static x => x.ToSymbolNames().Order().ThenByDescending(static y => y.Length))
                .OrderBy(static x => x.FirstOrDefault())
        )
        {
            Logger.Debug(string.Join(", ", combo));
        }

        Logger.Debug($"Total combination count: {combinations.Count:#,0}");
    }
}
