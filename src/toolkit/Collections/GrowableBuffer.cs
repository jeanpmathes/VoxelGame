// <copyright file="GrowableBuffer.cs" company="VoxelGame">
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
using System.Buffers;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace VoxelGame.Toolkit.Collections;

/// <summary>
///     A resizable array backed by <see cref="ArrayPool{T}.Shared" />, meant to be stored as a field inside a
///     collection or owner type. Call <see cref="Release" /> to return the backing array to the pool when it is no
///     longer needed. Not calling <see cref="Release" /> is acceptable: the pool does not track rented arrays, so an
///     unreleased array is collected by the garbage collector like any other array.
///     Do not copy a buffer by value, because both copies would share the same backing array.
/// </summary>
/// <typeparam name="T">The type of the elements.</typeparam>
public struct GrowableBuffer<T> : IEquatable<GrowableBuffer<T>>
{
    private const Int32 DefaultCapacity = 4;

    private static readonly Boolean containsReferences = RuntimeHelpers.IsReferenceOrContainsReferences<T>();

    private T[]? items;

    /// <summary>
    ///     Gets the number of elements.
    /// </summary>
    public Int32 Count { get; private set; }

    /// <summary>
    ///     Gets the number of elements the buffer can hold before renting a larger array.
    /// </summary>
    public readonly Int32 Capacity => items?.Length ?? 0;

    /// <summary>
    ///     Gets a span over the elements. The span is valid until the buffer is modified.
    /// </summary>
    /// <returns>A span over the elements.</returns>
    public readonly Span<T> AsSpan()
    {
        return items.AsSpan(start: 0, Count);
    }

    /// <summary>
    ///     Gets the index of the first element equal to the given item.
    /// </summary>
    /// <param name="item">The item to locate.</param>
    /// <returns>The index, or <c>-1</c> if no element is equal to the item.</returns>
    public readonly Int32 IndexOf(T item)
    {
        return items != null ? Array.IndexOf(items, item, startIndex: 0, Count) : -1;
    }

    /// <summary>
    ///     Adds an element at the end.
    /// </summary>
    /// <param name="item">The element to add.</param>
    public void Add(T item)
    {
        EnsureCapacity(Count + 1);

        items[Count] = item;
        Count += 1;
    }

    /// <summary>
    ///     Inserts an element at the given index.
    /// </summary>
    /// <param name="index">The index, from zero to <see cref="Count" />.</param>
    /// <param name="item">The element to insert.</param>
    public void Insert(Int32 index, T item)
    {
        Debug.Assert(index >= 0 && index <= Count);

        EnsureCapacity(Count + 1);

        if (index < Count)
            Array.Copy(items, index, items, index + 1, Count - index);

        items[index] = item;
        Count += 1;
    }

    /// <summary>
    ///     Adds the elements of a span at the end.
    /// </summary>
    /// <param name="span">The elements to add. Must not overlap this buffer.</param>
    public void AddRange(ReadOnlySpan<T> span)
    {
        if (span.IsEmpty)
            return;

        Debug.Assert(!items.AsSpan().Overlaps(span));

        EnsureCapacity(Count + span.Length);

        span.CopyTo(items.AsSpan(Count));
        Count += span.Length;
    }

    /// <summary>
    ///     Removes the element at the given index.
    /// </summary>
    /// <param name="index">The index of the element to remove.</param>
    public void RemoveAt(Int32 index)
    {
        Debug.Assert(index >= 0 && index < Count);

        Count -= 1;

        if (index < Count)
            Array.Copy(items!, index + 1, items!, index, Count - index);

        items![Count] = default!;
    }

    /// <summary>
    ///     Removes all elements while keeping the backing array.
    /// </summary>
    public void Clear()
    {
        if (containsReferences && items != null)
            Array.Clear(items, index: 0, Count);

        Count = 0;
    }

    /// <summary>
    ///     Removes all elements and returns the backing array to the pool.
    /// </summary>
    public void Release()
    {
        if (items is {Length: > 0})
            ArrayPool<T>.Shared.Return(items, containsReferences);

        items = null;
        Count = 0;
    }

    /// <summary>
    ///     Ensures the buffer can hold at least <paramref name="minimumCapacity" /> elements before renting a larger array.
    /// </summary>
    /// <param name="minimumCapacity">The minimum number of elements.</param>
    [MemberNotNull(nameof(items))]
    public void EnsureCapacity(Int32 minimumCapacity)
    {
        Debug.Assert(minimumCapacity >= 0);

        if (items != null && items.Length >= minimumCapacity)
            return;

        Int32 newCapacity = Capacity == 0 ? DefaultCapacity : Capacity * 2;

        if ((UInt32) newCapacity > (UInt32) Array.MaxLength)
            newCapacity = Array.MaxLength;

        if (newCapacity < minimumCapacity)
            newCapacity = minimumCapacity;

        T[] larger = ArrayPool<T>.Shared.Rent(newCapacity);

        if (items != null && Count > 0)
            Array.Copy(items, larger, Count);

        if (items is {Length: > 0})
            ArrayPool<T>.Shared.Return(items, containsReferences);

        items = larger;
    }

    #region EQUALITY

    /// <inheritdoc />
    public readonly Boolean Equals(GrowableBuffer<T> other)
    {
        return ReferenceEquals(items, other.items) && Count == other.Count;
    }

    /// <inheritdoc />
    public override readonly Boolean Equals(Object? obj)
    {
        return obj is GrowableBuffer<T> other && Equals(other);
    }

    /// <inheritdoc />
    public override readonly Int32 GetHashCode()
    {
        return HashCode.Combine(items, Count);
    }

    /// <summary>
    ///     Tests for equality.
    /// </summary>
    public static Boolean operator ==(GrowableBuffer<T> left, GrowableBuffer<T> right)
    {
        return left.Equals(right);
    }

    /// <summary>
    ///     Tests for inequality.
    /// </summary>
    public static Boolean operator !=(GrowableBuffer<T> left, GrowableBuffer<T> right)
    {
        return !left.Equals(right);
    }

    #endregion EQUALITY
}
