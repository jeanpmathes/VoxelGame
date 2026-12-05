// <copyright file="BindingSubscription.cs" company="VoxelGame">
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
using System.Collections.Generic;
using VoxelGame.Toolkit.Observable;

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     A subscription to a binding, created by <see cref="Binding{T}.Subscribe{TState}" />. It calls a callback when the
///     value of the binding changes. To detect the changes, it subscribes to the dependencies of the binding.
/// </summary>
internal sealed class BindingSubscription<TState, T> : ICachingObserver, IDisposable
{
    private readonly Binding<T> binding;
    private readonly TState state;

    private readonly Action<TState, T, T> onChanged;

    private DependencySubscriptions subscriptions;
    private T value;
    private Boolean isPending;

    public BindingSubscription(Binding<T> binding, TState state, Action<TState, T, T> onChanged)
    {
        this.binding = binding;
        this.state = state;
        this.onChanged = onChanged;

        value = Evaluate();
    }

    public void OnChanged(IObservable source, PropertyID property)
    {
        if (isPending || disposed)
            return;

        isPending = true;
        ObservableTransaction.ScheduleUpdate(this);
    }

    public void Update()
    {
        if (!isPending || disposed)
            return;

        isPending = false;

        T newValue = Evaluate();

        if (EqualityComparer<T>.Default.Equals(value, newValue))
            return;

        T oldValue = value;
        value = newValue;

        onChanged(state, oldValue, newValue);
    }

    private T Evaluate()
    {
        using Evaluation.Scope evaluation = Evaluation.Begin();

        T result = binding.GetValue();

        subscriptions.Update(evaluation.Dependencies, this);

        return result;
    }

    #region DISPOSABLE

    private Boolean disposed;

    public void Dispose()
    {
        if (disposed)
            return;

        disposed = true;

        subscriptions.Clear(this);
    }

    #endregion DISPOSABLE
}
