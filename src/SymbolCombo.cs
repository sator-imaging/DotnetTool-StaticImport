// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace SatorImaging.DotnetTool.StaticImport;

/// <inheritdoc/>
[StructLayout(LayoutKind.Auto)]
public readonly struct SymbolCombo : IEquatable<SymbolCombo>, IEnumerable<string>
{
    private readonly object? stringOrList;
    private readonly int hash;

    /// <inheritdoc/>
    public override int GetHashCode() => hash;

    /// <inheritdoc/>
    public SymbolCombo(string symbol)
    {
        // keep empty state consistent with default ctor
        if (!string.IsNullOrWhiteSpace(symbol))
        {
            stringOrList = symbol;
            hash = symbol.GetHashCode();
        }
    }

    /// <inheritdoc/>
    public SymbolCombo([DisallowNull] [MaybeNull] ref List<string> symbols)
    {
        if (symbols.Count == 0)
        {
            // keep empty state consistent with default ctor
        }
        else if (
            symbols.Count == 1 /* why: take first item to make single combos equal */
        )
        {
            var first = symbols[0];

            // keep empty state consistent with default ctor
            if (!string.IsNullOrWhiteSpace(first))
            {
                stringOrList = first;
                hash = first.GetHashCode();
            }
        }
        else
        {
            stringOrList = symbols;
            hash = ComputeSymbolsHash(symbols);

            symbols = null; // don't allow keeping reference
        }
    }

    private static int ComputeSymbolsHash(List<string> symbols)
    {
        // NOTE: consider taking first, last and middle char from something like this: 'NET9_0_OR_GREATER'
        //       it will be N, R and R, the same with chars taking from 'NET8_0_OR_GREATER'.
        //       to make better hash, just do simple without tricks and then cache the result.
        int hash = 0;

        for (int i = 0, count = symbols.Count; i < count; i++)
        {
            var symbol = symbols[i];

            if (string.IsNullOrWhiteSpace(symbol))
            {
                throw new ArgumentException("A symbol must not be empty or whitespace");
            }

            hash ^= symbol.GetHashCode();
        }

        return hash;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is SymbolCombo combo && Equals(combo);

    /// <inheritdoc/>
    public static bool operator ==(SymbolCombo left, SymbolCombo right) => left.Equals(right);

    /// <inheritdoc/>
    public static bool operator !=(SymbolCombo left, SymbolCombo right) => !(left == right);

    /// <inheritdoc/>
    public bool Equals(SymbolCombo other)
    {
        if (
            this.stringOrList is not List<string> left
            || other.stringOrList is not List<string> right
        )
        {
            return (this.stringOrList is null && other.stringOrList is null)
                || (this.stringOrList is string x && other.stringOrList is string y && x == y);
        }
        else
        {
            if (left.Count != right.Count)
            {
                return false;
            }

            for (int i = 0, count = left.Count; i < count; i++)
            {
                var item = left[i];

                if (!right.Contains(item))
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <inheritdoc/>
    public int Count =>
        stringOrList is List<string> list ? list.Count
        : stringOrList is string ? 1
        : 0;

    IEnumerator<string> IEnumerable<string>.GetEnumerator() =>
        // Allow boxing
        GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator()
    {
        // Allow boxing
        return this.GetEnumerator();
    }

    /// <inheritdoc/>
    public List<string>.Enumerator GetEnumerator()
    {
        if (stringOrList is List<string> list)
        {
            return list.GetEnumerator();
        }
        else
        {
            var key = stringOrList is string str ? str : string.Empty;

            if (!cache_singleOrEmptyCombo.TryGetValue(key, out var cache))
            {
                cache = key.Length != 0 ? new(capacity: 1) { key } : new();

                cache_singleOrEmptyCombo.AddOrUpdate(key, cache);
            }

            return cache.GetEnumerator();
        }
    }

    private static readonly ConditionalWeakTable<string, List<string>> cache_singleOrEmptyCombo =
        new();
}
