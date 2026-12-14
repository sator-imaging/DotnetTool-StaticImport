// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace SatorImaging.DotnetTool.StaticImport;

/// <summary>
/// Represents a combination of preprocessor symbols.
/// </summary>
[StructLayout(LayoutKind.Auto)]
public readonly struct SymbolCombo : IEquatable<SymbolCombo>, IEnumerable<string>
{
    private readonly object? stringOrList;
    private readonly int hash;

    /// <inheritdoc/>
    public override int GetHashCode() => hash;

    /// <summary>
    /// Creates a combination containing the specified symbol.
    /// </summary>
    /// <param name="symbol">
    /// The symbol to include. An empty or whitespace value creates an empty combination.
    /// </param>
    public SymbolCombo(string symbol)
    {
        // keep empty state consistent with default ctor
        if (!string.IsNullOrWhiteSpace(symbol))
        {
            stringOrList = symbol;
            hash = symbol.GetHashCode();
        }
    }

    /// <summary>
    /// Creates a combination from a list of symbols.
    /// </summary>
    /// <param name="symbols">
    /// The symbols to include. An empty list or a single empty or whitespace value creates an empty
    /// combination. When the list contains multiple values, each value must be non-empty and
    /// non-whitespace; if retained, the list reference is set to <see langword="null"/>.
    /// </param>
    /// <exception cref="ArgumentException">
    /// The list contains multiple values and at least one is empty or whitespace.
    /// </exception>
    public SymbolCombo([DisallowNull, MaybeNull] ref List<string> symbols)
    {
        if (symbols.Count == 0)
        {
            // keep empty state consistent with default ctor
        }
        else if (
            symbols.Count == 1 /* why: take only first item to make single combos equal */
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

    /// <summary>
    /// Determines whether this combination is equal to another combination.
    /// </summary>
    public bool Equals(SymbolCombo other)
    {
        if (
            this.stringOrList is not List<string> left
            || other.stringOrList is not List<string> right
        )
        {
            return this.stringOrList is string x && other.stringOrList is string y
                ? x == y
                : this.stringOrList is null && other.stringOrList is null;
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

    /// <summary>
    /// Gets the number of symbols in this combination.
    /// </summary>
    public int Count =>
        stringOrList is List<string> list ? list.Count
        : stringOrList is string ? 1
        : 0;

    IEnumerator<string> IEnumerable<string>.GetEnumerator()
    {
        // Allow boxing
        return GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        // Don't dispose
        IEnumerator boxed =
            // Allow boxing
            this.GetEnumerator();

        return boxed;
    }

    /// <summary>
    /// Returns an enumerator over the symbols in this combination.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public List<string>.Enumerator GetEnumerator()
    {
        return ToListInternal().GetEnumerator();
    }

    /// <summary>
    /// Returns symbol names.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEnumerable<string> ToSymbolNames()
    {
        return ToListInternal();
    }

    private static readonly ConditionalWeakTable<string, List<string>> cache_singleOrEmptyCombo =
        new();

    private List<string> ToListInternal()
    {
        if (stringOrList is List<string> list)
        {
            return list;
        }
        else
        {
            var key = stringOrList is string str ? str : string.Empty;

            if (!cache_singleOrEmptyCombo.TryGetValue(key, out var cache))
            {
                cache = key.Length != 0 ? new(capacity: 1) { key } : new();

                cache_singleOrEmptyCombo.AddOrUpdate(key, cache);
            }

            return cache;
        }
    }
}
