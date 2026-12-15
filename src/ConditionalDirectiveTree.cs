// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SatorImaging.DotnetTool.StaticImport.Core;

namespace SatorImaging.DotnetTool.StaticImport;

#pragma warning disable CA1051  // Do not declare visible instance fields

/// <summary>
/// Parses conditional compilation directives and builds their symbol combinations.
/// </summary>
public static class ConditionalDirectiveTree
{
    /// <summary>
    /// A node in a parsed conditional directive tree.
    /// </summary>
    public sealed class Node
    {
        /// <summary>
        /// The parent node, or <see langword="null"/> for the root.
        /// </summary>
        internal Node? Parent;

        /// <summary>
        /// The child nodes in directive order.
        /// </summary>
        public IEnumerable<Node> Children => RawChildren;

        internal readonly List<Node> RawChildren = new(capacity: 0); // 0 (cached) -> 4 -> 8

        /// <summary>
        /// The symbol identifiers found in this node's <c>#if</c> or <c>#elif</c> condition.
        /// </summary>
        public IEnumerable<string> Symbols => RawSymbols;

        internal readonly List<string> RawSymbols = new(capacity: 0); // 0 (cached) -> 4 -> 8

        /// <summary>
        /// Returns a string representation of this node, including its ancestors when it has symbols.
        /// </summary>
        public override string ToString()
        {
            if (Parent == null)
            {
                return "[ROOT]";
            }

            return RawSymbols.Count == 0 ? "[EMPTY]" : $"{string.Join(",", RawSymbols)} --> {Parent}";
        }

        /// <summary>
        /// Returns all unique symbol combinations in the node tree including the empty combination.
        /// </summary>
        public HashSet<SymbolCombo> ToSymbolCombinations()
        {
            return BuildSymbolCombinations(this);
        }

        /// <summary>
        /// Returns all unique symbol names in the node tree.
        /// </summary>
        public HashSet<string> ToSymbolNames()
        {
            var set = new HashSet<string>(capacity: 64);

            var stack = new Stack<Node>(capacity: 16);

            stack.Push(this);

            while (stack.TryPop(out var current))
            {
                set.UnionWith(current.RawSymbols);

                var children = current.RawChildren;
                for (int i = 0, count = children.Count; i < count; i++)
                {
                    stack.Push(children[i]);
                }
            }

            return set;
        }
    }

    /// <summary>
    /// Creates a root node containing the specified symbols.
    /// </summary>
    /// <param name="symbols">The symbols to associate with the root node.</param>
    /// <returns>The root node containing the specified symbols.</returns>
    public static Node CreateNode(IEnumerable<string> symbols)
    {
        var root = new Node();

        root.RawSymbols.AddRange(symbols);

        return root;
    }

    /// <summary>
    /// Parses <c>#if</c> and <c>#elif</c> conditional compilation directives from C# source code.
    /// </summary>
    /// <param name="sourceCode">The source code to parse.</param>
    /// <param name="diagnosticMessages">
    /// The diagnostic messages produced while parsing, or <see langword="null"/> if none were produced.
    /// </param>
    /// <returns>The root node of the parsed conditional directive tree.</returns>
    /// <exception cref="FormatException">
    /// An <c>#if</c> or <c>#elif</c> condition evaluates to false without an identifier, or an
    /// <c>#elif</c> or <c>#endif</c> directive has no matching preceding <c>#if</c>.
    /// </exception>
    public static Node Parse(string sourceCode, out IEnumerable<string>? diagnosticMessages)
    {
        return Parse(sourceCode, out diagnosticMessages, filePath: "");
    }

    internal static Node Parse(
        string sourceCode,
        out IEnumerable<string>? diagnosticMessages,
        string filePath
    )
    {
        var tree = CSharpSyntaxTree.ParseText(sourceCode, path: filePath);
        var root = tree.GetRoot();

        var rootNode = new Node();
        var parentStack = new Stack<Node>(capacity: 16);

        List<string>? diagnostics = null;

        foreach (var trivia in root.DescendantTrivia())
        {
            if (trivia.GetStructure() is not DirectiveTriviaSyntax directiveStx)
            {
                continue;
            }

            if (directiveStx.Kind() is SyntaxKind.IfDirectiveTrivia or SyntaxKind.ElifDirectiveTrivia)
            {
                if (
                    directiveStx is ConditionalDirectiveTriviaSyntax conditionalStx
                    && !conditionalStx.ConditionValue
                )
                {
                    var hasIdentifier = false;
                    foreach (var syntax in directiveStx.DescendantNodesAndSelf())
                    {
                        if (syntax is IdentifierNameSyntax)
                        {
                            hasIdentifier = true;

                            break;
                        }
                    }

                    if (!hasIdentifier)
                    {
                        diagnostics ??= new();

                        var linePosition = directiveStx.GetLocation().GetLineSpan();
                        var line = linePosition.StartLinePosition;

                        diagnostics.Add(
                            $"{linePosition.Path}({line.Line + 1},{line.Character + 1}): "
                                + "Ignored a preprocessor directive that did not contain any symbols: "
                                + directiveStx
                        );
                    }
                }

                if (directiveStx.IsKind(SyntaxKind.ElifDirectiveTrivia))
                {
                    exit_current_parent(parentStack);
                }

                var parent = (parentStack.Count > 0) ? parentStack.Peek() : rootNode;

                Logger.Debug(
                    $"{(directiveStx.IsKind(SyntaxKind.IfDirectiveTrivia) ? "IF:" : "ELIF:"), -7}{directiveStx} (parent: {parent})"
                );

                var node = new Node() { Parent = parent };
                var nodeSymbols = node.RawSymbols;

                foreach (var syntax in directiveStx.DescendantNodesAndSelf())
                {
                    if (syntax is IdentifierNameSyntax identifier)
                    {
                        nodeSymbols.Add(identifier.Identifier.ValueText);
                    }
                }

                if (nodeSymbols.Count == 0)
                {
                    Logger.Debug($"[WARN] symbol not found: " + directiveStx);
                }

                parent.RawChildren.Add(node);

                parentStack.Push(node);
            }
            else if (directiveStx.IsKind(SyntaxKind.EndIfDirectiveTrivia))
            {
                Logger.Debug("ENDIF: " + directiveStx.ToString());

                exit_current_parent(parentStack);
            }

            static void exit_current_parent(Stack<Node> stack)
            {
                if (!stack.TryPop(out _))
                {
                    throw new FormatException("#if/#elif and #endif pair is not correct");
                }
            }
        }

        diagnosticMessages = diagnostics;

        return rootNode;
    }

    // based on the array size limit
    /// <summary>
    /// Gets the upper bound used to validate the number of symbols per combination.
    /// </summary>
    public const int MaxSymbolsPerCombo = (sizeof(int) * 8) - 1; // max array size is about int.MaxValue

    private static HashSet<SymbolCombo> BuildSymbolCombinations(Node rootNode)
    {
        var combinations = new HashSet<SymbolCombo>(capacity: 64)
        {
            new(""), // NOTE: always insert an empty combo
        };

        const int EstimatedSymbolCountPerCombo = 8;

        int cacheCapacity = rootNode.RawSymbols.Count;
        if (cacheCapacity < EstimatedSymbolCountPerCombo)
        {
            cacheCapacity = EstimatedSymbolCountPerCombo;
        }

        visit(rootNode, combinations, cache_symbolList: new(capacity: cacheCapacity));

        Debug.Assert(
            System.Linq.Enumerable.Count(combinations, static x => x.Count == 0) == 1 /* Why: empty combo must be 1 */
        );

        return combinations;

        /* =====  impl  ===== */

        static void visit(Node node, HashSet<SymbolCombo> combinations, List<string> cache_symbolList)
        {
            var children = node.RawChildren;

            // all possible symbol combinations can be built from tip node.
            if (children.Count == 0)
            {
                update(node, combinations, cache_symbolList);
            }
            else
            {
                for (int i = 0, count = children.Count; i < count; i++)
                {
                    var child = children[i];

                    visit(child, combinations, cache_symbolList);
                }
            }
        }

        // recall, max possible combinations of 8 elements is 256.
        // that is the same as combinations of bit flags, 0b_0000_0000 to 0b_1111_1111.
        // --> treat element index as bit index to build all possible combinations.
        static void update(Node tipNode, HashSet<SymbolCombo> combinations, List<string> cache_symbolList)
        {
            {
                cache_symbolList.Clear();

                var node = tipNode;
                do
                {
                    var symbols = node.RawSymbols;

                    for (int i = 0, count = symbols.Count; i < count; i++)
                    {
                        var symbol = symbols[i];

                        if (!string.IsNullOrWhiteSpace(symbol) && !cache_symbolList.Contains(symbol))
                        {
                            cache_symbolList.Add(symbol);
                        }
                    }
                } while ((node = node.Parent) != null);

                Debug.Assert(System.Linq.Enumerable.All(cache_symbolList, static x => x.Length != 0));
            }

            if (cache_symbolList.Count == 0)
            {
                return;
            }

            if (
                cache_symbolList.Count == 1 /* why: avoid allocating extra list */
            )
            {
                combinations.Add(new(cache_symbolList[0]));

                return;
            }

            if (cache_symbolList.Count > MaxSymbolsPerCombo)
            {
                throw new NotSupportedException(
                    $"max number of preprocessor symbols per combo is '{MaxSymbolsPerCombo}'"
                );
            }

            ReadOnlySpan<string> symbolsCache = CollectionsMarshal.AsSpan(cache_symbolList);
            int symbolsLength = symbolsCache.Length;

            int totalComboCount = (int)Math.Pow(2, symbolsLength);

            // NOTE: exclude 0 because empty combo is added already
            for (int comboIndex = 1; comboIndex < totalComboCount; comboIndex++)
            {
                var combo = new List<string>(capacity: symbolsLength);

                for (int bitIndex = 0; bitIndex < symbolsCache.Length; bitIndex++)
                {
                    if (((comboIndex >> bitIndex) & 1) != 0)
                    {
                        combo.Add(symbolsCache[bitIndex]);
                    }
                }

                Debug.Assert(combo.Count > 0);

                combinations.Add(new(ref combo));
            }
        }
    }
}
