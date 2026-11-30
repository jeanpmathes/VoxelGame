// <copyright file="EquatableArray.cs" company="VoxelGame">
//     VoxelGame - a voxel-based video game.
//     Copyright (C) 2026 Jean Patrick Mathes
//
//     This program is free software: you can redistribute it and/or modify
//     it under the terms of the GNU General Public License as published by
//     the Free Software Foundation, either version 3 of the License, or
//     (at your option) any later version.
//
//     This program is distributed in the hope that it will be useful,
//     but WITHOUT ANY WARRANTY; without even the implied warranty of
//     MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//     GNU General Public License for more details.
//
//     You should have received a copy of the GNU General Public License
//     along with this program.  If not, see <https://www.gnu.org/licenses/>.
// </copyright>
// <author>jeanpmathes</author>

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;

namespace VoxelGame.SourceGenerators.Utilities;

/// <summary>
///     An immutable array with value equality of its elements. In the models of incremental generators, use it instead
///     of <see cref="ImmutableArray{T}" />. A generator can only reuse its outputs if its models have value equality.
/// </summary>
/// <typeparam name="T">The type of the elements.</typeparam>
[CollectionBuilder(typeof(EquatableArray), nameof(EquatableArray.Create))]
public readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>, IReadOnlyList<T> where T : IEquatable<T>
{
    /// <summary>
    ///     Creates an array with the given elements.
    /// </summary>
    /// <param name="items">The elements.</param>
    public EquatableArray(ImmutableArray<T> items)
    {
        Items = items;
    }

    private ImmutableArray<T> Items => field.IsDefault ? ImmutableArray<T>.Empty : field;

    /// <summary>
    ///     The number of elements.
    /// </summary>
    public Int32 Length => Items.Length;

    /// <inheritdoc />
    Int32 IReadOnlyCollection<T>.Count => Length;

    /// <inheritdoc />
    public T this[Int32 index] => Items[index];

    #region ENUMERABLE

    /// <summary>
    ///     Gets an enumerator over the elements.
    /// </summary>
    /// <returns>An enumerator over the elements.</returns>
    public ImmutableArray<T>.Enumerator GetEnumerator()
    {
        return Items.GetEnumerator();
    }

    /// <inheritdoc />
    IEnumerator<T> IEnumerable<T>.GetEnumerator()
    {
        return ((IEnumerable<T>) Items).GetEnumerator();
    }

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable) Items).GetEnumerator();
    }

    #endregion ENUMERABLE

    #region EQUALITY

    /// <inheritdoc />
    public Boolean Equals(EquatableArray<T> other)
    {
        ImmutableArray<T> self = Items;
        ImmutableArray<T> others = other.Items;

        if (self == others)
            return true;

        if (self.Length != others.Length)
            return false;

        for (Int32 index = 0; index < self.Length; index++)
            if (!EqualityComparer<T>.Default.Equals(self[index], others[index]))
                return false;

        return true;
    }

    /// <inheritdoc />
    public override Boolean Equals(Object? obj)
    {
        return obj is EquatableArray<T> other && Equals(other);
    }

    /// <inheritdoc />
    public override Int32 GetHashCode()
    {
        unchecked
        {
            Int32 hashCode = 0;

            foreach (T item in Items)
                hashCode = hashCode * 397 ^ EqualityComparer<T>.Default.GetHashCode(item);

            return hashCode;
        }
    }

    /// <summary>
    ///     Checks whether two arrays contain equal elements in the same order.
    /// </summary>
    public static Boolean operator ==(EquatableArray<T> left, EquatableArray<T> right)
    {
        return left.Equals(right);
    }

    /// <summary>
    ///     Checks whether two arrays differ in their elements or the order of them.
    /// </summary>
    public static Boolean operator !=(EquatableArray<T> left, EquatableArray<T> right)
    {
        return !left.Equals(right);
    }

    #endregion EQUALITY
}

/// <summary>
///     Creates <see cref="EquatableArray{T}" /> instances.
/// </summary>
public static class EquatableArray
{
    /// <summary>
    ///     Creates an equatable array with the given elements for collection expressions.
    /// </summary>
    /// <param name="items">The elements.</param>
    /// <typeparam name="T">The type of the elements.</typeparam>
    /// <returns>The array.</returns>
    public static EquatableArray<T> Create<T>(ReadOnlySpan<T> items) where T : IEquatable<T>
    {
        return new EquatableArray<T>(ImmutableArray.Create(items));
    }

    /// <summary>
    ///     Creates an equatable array with the elements of a sequence.
    /// </summary>
    /// <param name="items">The elements.</param>
    /// <typeparam name="T">The type of the elements.</typeparam>
    /// <returns>The array.</returns>
    public static EquatableArray<T> ToEquatableArray<T>(this IEnumerable<T> items) where T : IEquatable<T>
    {
        return new EquatableArray<T>([.. items]);
    }
}
