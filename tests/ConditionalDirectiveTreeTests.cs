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

        var rootNode = ConditionalDirectiveTree.CreateNode(symbols);

        await Assert.That(rootNode.Children).IsEmpty();
        await Assert.That(rootNode.Symbols.SequenceEqual(symbols)).IsTrue();
        await Assert.That(rootNode.ToSymbolNames()).SetEquals(symbols);
        await Assert
            .That(rootNode.ToSymbolCombinations())
            .SetEquals(GetExpectedSymbolCombinations(symbols));
    }

    [Test]
    public async Task CreateNodeWithMoreThanEightSymbolsTest()
    {
        string[] symbols = ["ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE"];

        var rootNode = ConditionalDirectiveTree.CreateNode(symbols);

        await Assert
            .That(rootNode.ToSymbolCombinations())
            .SetEquals(GetExpectedSymbolCombinations(symbols));
    }

    [Test]
    public async Task SimpleCombo()
    {
        await Assert
            .That(
                ConditionalDirectiveTree
                    .Parse(
                        $"""
                        #if DEBUG
                        #endif
                        """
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
                        """
                    )
                    .ToSymbolCombinations()
            )
            .SetEquals(new HashSet<SymbolCombo>() { new(ref empty), new("DEBUG") });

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
                        """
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

        await Assert.That(foobar).IsNull();

        await Assert
            .That(static () =>
                ConditionalDirectiveTree.Parse(
                    """
                    #if false
                    #endif
                    """
                )
            )
            .Throws<FormatException>();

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
            """
        );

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
            """
        );

        await Assert
            .That(rootNode.ToSymbolNames())
            .SetEquals(new HashSet<string>() { "FOO", "BAR", "BAZ", "QUUX", "OUTSIDE" });

        await Assert
            .That(rootNode.Children.First().ToSymbolNames())
            .SetEquals(new HashSet<string>() { "FOO", "BAR", "BAZ" });

        await Assert
            .That(ConditionalDirectiveTree.Parse("").ToSymbolNames())
            .SetEquals(new HashSet<string>());
    }

    [Test]
    public void ParseComplexDirectiveTreeTest()
    {
        // Resolve the test source relative to the test assembly's output directory.
        var sourcePath = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "../../../SyntaxFixtures.cs")
        );

        var sourceCode = File.ReadAllText(sourcePath);

        var rootNode = ConditionalDirectiveTree.Parse(sourceCode);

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
                .Select(static x => x.Order().ThenByDescending(static y => y.Length))
                .OrderBy(static x => x.FirstOrDefault())
        )
        {
            Logger.Debug(string.Join(", ", combo));
        }

        Logger.Debug($"Total combination count: {combinations.Count:#,0}");
    }

    private static HashSet<SymbolCombo> GetExpectedSymbolCombinations(string[] symbols)
    {
        var combinations = new HashSet<SymbolCombo>() { new() };

        for (int mask = 1; mask < (1 << symbols.Length); mask++)
        {
            var comboSymbols = new List<string>();
            for (int index = 0; index < symbols.Length; index++)
            {
                if (((mask >> index) & 1) != 0)
                {
                    comboSymbols.Add(symbols[index]);
                }
            }

            combinations.Add(new(ref comboSymbols));
        }

        return combinations;
    }
}
