// <copyright file="PooledList.cs" company="VoxelGame">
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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.Toolkit.Collections;

/// <summary>
///     A list that is reused to avoid allocating short-lived collections. Rent a list with <see cref="Rent()" /> and
///     dispose it when it is no longer needed. Disposing returns the list and its storage for reuse. A disposed list
///     must not be used, because it might already be in use elsewhere.
/// </summary>
/// <typeparam name="T">The type of the elements.</typeparam>
[DebuggerDisplay("Count = {" + nameof(Count) + "}")]
public sealed class PooledList<T> : IList<T>, IDisposable
{
    private static readonly ConcurrentBag<PooledList<T>> pool = [];

    private GrowableBuffer<T> buffer;
    private Boolean disposed;

    private PooledList() {}

    /// <summary>
    ///     Gets the number of elements the list can hold without resizing.
    /// </summary>
    public Int32 Capacity
    {
        get
        {
            ExceptionTools.ThrowIfDisposed(disposed);

            return buffer.Capacity;
        }
    }

    /// <inheritdoc />
    public Boolean Remove(T item)
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        Int32 index = IndexOf(item);

        if (index < 0) return false;

        RemoveAt(index);

        return true;
    }

    /// <summary>
    ///     Gets the number of elements in the list.
    /// </summary>
    public Int32 Count => buffer.Count;

    /// <inheritdoc />
    public Boolean IsReadOnly => false;

    /// <summary>
    ///     Gets or sets the element at the specified index.
    /// </summary>
    /// <param name="index">The zero-based index of the element.</param>
    public T this[Int32 index]
    {
        get
        {
            ExceptionTools.ThrowIfDisposed(disposed);

            Debug.Assert(index >= 0 && index < Count);

            return buffer.AsSpan()[index];
        }

        set
        {
            ExceptionTools.ThrowIfDisposed(disposed);

            Debug.Assert(index >= 0 && index < Count);

            buffer.AsSpan()[index] = value;
        }
    }

    /// <summary>
    ///     Adds an element to the end of the list.
    /// </summary>
    /// <param name="item">The element to add.</param>
    public void Add(T item)
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        buffer.Add(item);
    }

    /// <inheritdoc />
    public Int32 IndexOf(T item)
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        return buffer.IndexOf(item);
    }

    /// <inheritdoc />
    public void Insert(Int32 index, T item)
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        buffer.Insert(index, item);
    }

    /// <summary>
    ///     Removes the element at the specified index.
    /// </summary>
    /// <param name="index">The index of the element to remove.</param>
    public void RemoveAt(Int32 index)
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        buffer.RemoveAt(index);
    }

    /// <summary>
    ///     Removes all elements.
    /// </summary>
    public void Clear()
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        buffer.Clear();
    }

    /// <inheritdoc />
    public Boolean Contains(T item)
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        return IndexOf(item) >= 0;
    }

    /// <inheritdoc />
    public void CopyTo(T[] array, Int32 arrayIndex)
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        buffer.AsSpan().CopyTo(array.AsSpan(arrayIndex));
    }

    /// <summary>
    ///     Gets an empty list, reusing a disposed one if possible.
    /// </summary>
    /// <returns>The list, which must be disposed when no longer needed.</returns>
    public static PooledList<T> Rent()
    {
        if (!pool.TryTake(out PooledList<T>? list))
            return new PooledList<T>();

        list.disposed = false;

        return list;
    }

    /// <summary>
    ///     Gets an empty list that can hold at least the specified number of elements without resizing.
    /// </summary>
    /// <param name="capacity">The minimum capacity.</param>
    /// <returns>The list, which must be disposed when no longer needed.</returns>
    public static PooledList<T> Rent(Int32 capacity)
    {
        Debug.Assert(capacity >= 0);

        PooledList<T> list = Rent();
        list.EnsureCapacity(capacity);

        return list;
    }

    /// <summary>
    ///     Adds the elements of a collection to the end of the list.
    /// </summary>
    /// <param name="collection">The collection to add, which must not be this list.</param>
    public void AddRange(ICollection<T> collection)
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        Debug.Assert(!ReferenceEquals(collection, this));

        if (collection.Count > 0)
            buffer.EnsureCapacity(buffer.Count + collection.Count);

        foreach (T item in collection)
            buffer.Add(item);
    }

    /// <summary>
    ///     Adds the elements of a span to the end of the list.
    /// </summary>
    /// <param name="span">The span to add. Must not overlap this list.</param>
    public void AddRange(ReadOnlySpan<T> span)
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        buffer.AddRange(span);
    }

    /// <summary>
    ///     Adds the elements of another list to the end of this list.
    /// </summary>
    /// <param name="other">The list to add, which must not be this list.</param>
    public void AddRange(PooledList<T> other)
    {
        Debug.Assert(other != this);

        AddRange(other.AsSpan());
    }

    /// <summary>
    ///     Ensures that the list can hold at least <paramref name="minimumCapacity" /> elements without resizing.
    /// </summary>
    /// <param name="minimumCapacity">The minimum capacity.</param>
    public void EnsureCapacity(Int32 minimumCapacity)
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        buffer.EnsureCapacity(minimumCapacity);
    }

    /// <summary>
    ///     Gets a span over the elements of the list. The span is valid until the list is modified or disposed.
    /// </summary>
    /// <returns>A span over the elements.</returns>
    public Span<T> AsSpan()
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        return buffer.AsSpan();
    }

    #region ENUMERABLE

    /// <summary>
    ///     Enumerates the elements of a <see cref="PooledList{T}" />.
    /// </summary>
    public struct Enumerator : IEnumerator<T>, IEquatable<Enumerator>
    {
        private readonly PooledList<T> self;

        private Int32 index;

        /// <summary>
        ///     Creates a new enumerator for the given list.
        /// </summary>
        /// <param name="self">The list to enumerate.</param>
        public Enumerator(PooledList<T> self)
        {
            this.self = self;

            index = -1;
        }

        /// <inheritdoc />
        public T Current => self.buffer.AsSpan()[index];

        Object? IEnumerator.Current => Current;

        /// <inheritdoc />
        public Boolean MoveNext()
        {
            index += 1;

            return index < self.Count;
        }

        /// <inheritdoc />
        public void Reset()
        {
            index = -1;
        }

        /// <inheritdoc />
        public void Dispose() {}

        #region EQUALITY

        /// <inheritdoc />
        public Boolean Equals(Enumerator other)
        {
            return ReferenceEquals(self, other.self) && index == other.index;
        }

        /// <inheritdoc />
        public override Boolean Equals(Object? obj)
        {
            return obj is Enumerator other && Equals(other);
        }

        /// <inheritdoc />
        public override Int32 GetHashCode()
        {
            return HashCode.Combine(self, index);
        }

        /// <summary>
        ///     Tests for equality.
        /// </summary>
        public static Boolean operator ==(Enumerator left, Enumerator right)
        {
            return left.Equals(right);
        }

        /// <summary>
        ///     Tests for inequality.
        /// </summary>
        public static Boolean operator !=(Enumerator left, Enumerator right)
        {
            return !left.Equals(right);
        }

        #endregion EQUALITY
    }

    /// <summary>
    ///     Gets an enumerator for the list.
    /// </summary>
    /// <returns>An enumerator for the list.</returns>
    public Enumerator GetEnumerator()
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        return new Enumerator(this);
    }

    IEnumerator<T> IEnumerable<T>.GetEnumerator()
    {
        return GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    #endregion ENUMERABLE

    #region DISPOSABLE

    /// <summary>
    ///     Returns the list and its storage for reuse.
    /// </summary>
    [SuppressMessage("Major Code Smell", "S3881", Justification = "The pool keeps the list reachable, so the finalizer does not run while the list is pooled.")]
    [SuppressMessage("Major Code Smell", "CA1816", Justification = "The pool keeps the list reachable, so the finalizer does not run while the list is pooled.")]
    public void Dispose()
    {
        if (disposed) return;

        buffer.Release();

        disposed = true;

        pool.Add(this);
    }

    /// <summary>
    ///     Finalizer.
    /// </summary>
    ~PooledList()
    {
        if (disposed) return;

        ExceptionTools.ThrowForMissedDispose(this);
    }

    #endregion DISPOSABLE
}
