// Licensed under the MIT License
// https://github.com/sator-imaging/DotnetTool-StaticImport

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace SatorImaging.DotnetTool.StaticImport;

/// <summary>
/// Represents a combination of preprocessor symbols.
/// </summary>
[StructLayout(LayoutKind.Auto)]
public readonly struct SymbolCombo : IEquatable<SymbolCombo>
{
    private readonly object? stringOrArray;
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
            stringOrArray = symbol;
            hash = symbol.GetHashCode();
        }
    }

    /// <summary>
    /// Creates a combination from an array of symbols.
    /// </summary>
    /// <param name="symbols">
    /// The symbols to include. An empty array or a single empty or whitespace value creates an empty
    /// combination. When the array contains multiple values, each value must be non-empty and
    /// non-whitespace; if retained, the array reference is set to <see langword="null"/>.
    /// </param>
    /// <exception cref="ArgumentException">
    /// The array contains multiple values and at least one is empty or whitespace.
    /// </exception>
    public SymbolCombo([DisallowNull, MaybeNull] ref string[] symbols)
    {
        if (symbols.Length == 0)
        {
            // keep empty state consistent with default ctor
        }
        else if (
            symbols.Length == 1 /* why: take only first item to make single combos equal */
        )
        {
            var first = symbols[0];

            // keep empty state consistent with default ctor
            if (!string.IsNullOrWhiteSpace(first))
            {
                stringOrArray = first;
                hash = first.GetHashCode();
            }
        }
        else
        {
            stringOrArray = symbols;
            hash = ComputeSymbolsHash(symbols);

            symbols = null; // don't allow keeping reference
        }
    }

    private static int ComputeSymbolsHash(string[] symbols)
    {
        // NOTE: consider taking first, last and middle char from something like this: 'NET9_0_OR_GREATER'
        //       it will be N, R and R, the same with chars taking from 'NET8_0_OR_GREATER'.
        //       to make better hash, just do simple without tricks and then cache the result.
        int hash = 0;

        for (int i = 0, count = symbols.Length; i < count; i++)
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
        if (this.hash != other.hash)
        {
            return false;
        }

        if (this.stringOrArray is not string[] left || other.stringOrArray is not string[] right)
        {
            return this.stringOrArray is string x && other.stringOrArray is string y
                ? x == y
                : this.stringOrArray is null && other.stringOrArray is null;
        }
        else
        {
            if (left.Length != right.Length)
            {
                return false;
            }

            for (int i = 0, count = left.Length; i < count; i++)
            {
                var item = left[i];

                if (Array.IndexOf(right, item) < 0)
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
        stringOrArray is string[] array ? array.Length
        : stringOrArray is string ? 1
        : 0;

    /// <summary>
    /// Returns symbol names.
    /// </summary>
    public IEnumerable<string> ToSymbolNames()
    {
        if (stringOrArray is string[] array)
        {
            return array;
        }
        else
        {
            var key = stringOrArray is string str ? str : string.Empty;

            if (!cache_singleOrEmptyCombo.TryGetValue(key, out var cache))
            {
                cache = key.Length != 0 ? new[] { key } : Array.Empty<string>();

                cache_singleOrEmptyCombo.AddOrUpdate(key, cache);
            }

            return cache;
        }
    }

    private static readonly ConditionalWeakTable<string, string[]> cache_singleOrEmptyCombo = new();
}
