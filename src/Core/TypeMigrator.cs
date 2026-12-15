// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SatorImaging.DotnetTool.StaticImport.Core;

internal class TypeMigrator : IContentTransformer
{
    private static readonly UTF8Encoding Encoder = new(encoderShouldEmitUTF8Identifier: false);

    private readonly string? _newNamespace;
    private readonly bool _makeTypeInternal;

    private static bool HasAncestor<TNode>(SyntaxNode node)
        where TNode : SyntaxNode
    {
        bool found = false;
        foreach (var ancestor in node.Ancestors())
        {
            if (ancestor is TNode)
            {
                found = true;

                break;
            }
        }

        return found;
    }

    public TypeMigrator(string? newNamespace, bool makeTypeInternal)
    {
        _newNamespace = newNamespace;
        _makeTypeInternal = makeTypeInternal;
    }

    public byte[] Transform(byte[] content)
    {
        var sourceCode = Encoder.GetString(content);
        var transformedCode = Migrate(sourceCode, _newNamespace, _makeTypeInternal);

        return Encoder.GetBytes(transformedCode);
    }

    private string Migrate(string content, string? newNamespace, bool makeTypeInternal)
    {
        NamespaceRewriter? namespaceRewriter = null;
        if (!string.IsNullOrWhiteSpace(newNamespace))
        {
            namespaceRewriter = new NamespaceRewriter(newNamespace);
        }

        TypeModifierRewriter? visibilityRewriter = null;
        if (makeTypeInternal)
        {
            visibilityRewriter = new TypeModifierRewriter(
                SyntaxKind.PublicKeyword,
                SyntaxKind.InternalKeyword
            );
        }

        // when preprocessor symbol is used in C# source code, all combinations must be enabled to process file correctly.
        // --> C# parser will skip creating syntax tree enclosed by directive that condition is not met.
        foreach (var symbols in ConditionalDirectiveTree.Parse(content, out _).ToSymbolCombinations())
        {
            var options =
                symbols.Count == 0
                    ? CSharpParseOptions.Default
                    : CSharpParseOptions.Default.WithPreprocessorSymbols(
                        // Allow boxing
                        symbols
                    );

            var tree = CSharpSyntaxTree.ParseText(content, options);
            var root = tree.GetCompilationUnitRoot();

            Logger.Debug(
                $"# {(symbols.Count == 0 ? "No Symbol" : "Symbols: " + string.Join(", ",
                // Allow boxing
                symbols))}"
            );

            content = rewrite(root, namespaceRewriter, visibilityRewriter);
        }

        return content;

        //nest
        static string rewrite(
            SyntaxNode root,
            NamespaceRewriter? namespaceRewriter,
            TypeModifierRewriter? visibilityRewriter
        )
        {
            const string PREFIX = "\n- ";

            if (namespaceRewriter != null)
            {
                root = namespaceRewriter.Visit(root);

                var changes = namespaceRewriter.ChangeLog;
                if (changes.Count > 0)
                {
                    Logger.Debug(
                        $"## {nameof(NamespaceRewriter)}: {changes.Count} change(s){PREFIX}{string.Join(PREFIX, changes)}"
                    );

                    changes.Clear();
                }
            }

            if (visibilityRewriter != null)
            {
                root = visibilityRewriter.Visit(root);

                var changes = visibilityRewriter.ChangeLog;
                if (changes.Count > 0)
                {
                    Logger.Debug(
                        $"## {nameof(TypeModifierRewriter)}: {changes.Count} change(s){PREFIX}{string.Join(PREFIX, changes)}"
                    );

                    changes.Clear();
                }
            }

            return root.ToFullString();
        }
    }

    internal class TypeModifierRewriter : CSharpSyntaxRewriter
    {
        public readonly List<string> ChangeLog = new(SR.DefaultListCapacity);

        private readonly SyntaxKind targetVisibility;
        private readonly SyntaxKind newVisibility;

        public TypeModifierRewriter(SyntaxKind targetVisibility, SyntaxKind newVisibility)
        {
            this.targetVisibility = targetVisibility;
            this.newVisibility = newVisibility;
        }

        public override SyntaxNode? VisitClassDeclaration(ClassDeclarationSyntax n) =>
            Visit(n) ?? base.VisitClassDeclaration(n);

        public override SyntaxNode? VisitEnumDeclaration(EnumDeclarationSyntax n) =>
            Visit(n) ?? base.VisitEnumDeclaration(n);

        public override SyntaxNode? VisitInterfaceDeclaration(InterfaceDeclarationSyntax n) =>
            Visit(n) ?? base.VisitInterfaceDeclaration(n);

        public override SyntaxNode? VisitRecordDeclaration(RecordDeclarationSyntax n) =>
            Visit(n) ?? base.VisitRecordDeclaration(n);

        public override SyntaxNode? VisitStructDeclaration(StructDeclarationSyntax n) =>
            Visit(n) ?? base.VisitStructDeclaration(n);

        private BaseTypeDeclarationSyntax? Visit(BaseTypeDeclarationSyntax node)
        {
            // don't change nested type visibility!!
            if (HasAncestor<BaseTypeDeclarationSyntax>(node))
            {
                return null;
            }

            SyntaxToken targetModifier = default;
            foreach (var modifier in node.Modifiers)
            {
                if (modifier.IsKind(targetVisibility))
                {
                    targetModifier = modifier;

                    break;
                }
            }

            if (targetModifier == default)
            {
                return null;
            }

            ChangeLog.Add(node.Identifier.ToString());

            var internalModifier = SyntaxFactory
                .Token(newVisibility)
                .WithLeadingTrivia(targetModifier.LeadingTrivia)
                .WithTrailingTrivia(targetModifier.TrailingTrivia);

            var newModifiers = node.Modifiers.Replace(targetModifier, internalModifier);

            return node.WithModifiers(newModifiers);
        }
    }

    internal class NamespaceRewriter : CSharpSyntaxRewriter
    {
        public readonly List<(string from, string to)> ChangeLog = new(SR.DefaultListCapacity);

        private readonly string newNamespace;
        private readonly bool isPrependMode;

        public NamespaceRewriter(string newNamespace)
        {
            this.newNamespace = newNamespace;
            this.isPrependMode = newNamespace.EndsWith('.');
        }

        public override SyntaxNode? VisitNamespaceDeclaration(NamespaceDeclarationSyntax node)
        {
            // ignore nested declaration
            if (HasAncestor<NamespaceDeclarationSyntax>(node))
            {
                return base.VisitNamespaceDeclaration(node);
            }

            var oldNamespace = node.Name.ToString();
            var newNamespace = this.newNamespace;

            if (isPrependMode)
            {
                if (oldNamespace.StartsWith(newNamespace, StringComparison.Ordinal))
                {
                    return base.VisitNamespaceDeclaration(node);
                }

                newNamespace += oldNamespace;
            }
            else
            {
                if (oldNamespace == newNamespace)
                {
                    return base.VisitNamespaceDeclaration(node);
                }
            }

            ChangeLog.Add((oldNamespace, newNamespace));

            var nameStx = SyntaxFactory
                .IdentifierName(newNamespace)
                .WithLeadingTrivia(node.Name.GetLeadingTrivia())
                .WithTrailingTrivia(node.Name.GetTrailingTrivia());

            return node.WithName(nameStx);
        }

        public override SyntaxNode? VisitFileScopedNamespaceDeclaration(
            FileScopedNamespaceDeclarationSyntax node
        )
        {
            var oldNamespace = node.Name.ToString();
            var newNamespace = this.newNamespace;

            if (isPrependMode)
            {
                if (oldNamespace.StartsWith(newNamespace, StringComparison.Ordinal))
                {
                    return base.VisitFileScopedNamespaceDeclaration(node);
                }

                newNamespace += oldNamespace;
            }
            else
            {
                if (oldNamespace == newNamespace)
                {
                    return base.VisitFileScopedNamespaceDeclaration(node);
                }
            }

            ChangeLog.Add((oldNamespace, newNamespace));

            var nameStx = SyntaxFactory
                .IdentifierName(newNamespace)
                .WithLeadingTrivia(node.Name.GetLeadingTrivia())
                .WithTrailingTrivia(node.Name.GetTrailingTrivia());

            return node.WithName(nameStx);
        }
    }
}
