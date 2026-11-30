// <copyright file="BindingTests.cs" company="VoxelGame">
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
using JetBrains.Annotations;
using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Bindings;
using VoxelGame.Toolkit.Observable;
using Xunit;

namespace VoxelGame.GUI.Tests.Bindings;

[TestSubject(typeof(Binding))]
public partial class BindingTests
{
    private readonly List<(Int32 OldValue, Int32 NewValue)> changes = [];

    [Fact]
    public void Binding_Constant_ShouldReturnConstantValueAndNotNotify()
    {
        Binding<Int32> binding = Binding.Constant(42);

        Assert.Equal(expected: 42, binding.GetValue());
        Assert.False(binding.CanWrite);

        using IDisposable subscription = Subscribe(binding);

        Assert.Empty(changes);
    }

    [Fact]
    public void Binding_ToString_ShouldFormatValueWithoutTrackingDependencies()
    {
        MockState state = new() {A = 7};
        Binding<Int32> binding = Binding.Observe(state, static s => s.A);

        using Tracker.Scope scope = Tracker.Begin();

        Assert.Equal("{7}", binding.ToString());
        Assert.Equal(expected: 0, scope.Dependencies.Length);
    }

    [Fact]
    public void Binding_ShouldSupportCovariantReadOnlyInterface()
    {
        Binding<String> binding = Binding.Constant("hello");
        IBinding<Object> covariant = binding;

        Assert.Equal("hello", covariant.GetValue());
    }

    [Fact]
    public void Binding_SetValue_ShouldThrowWhenBindingIsReadOnly()
    {
        Binding<Int32> binding = Binding.Constant(42);

        Assert.Throws<InvalidOperationException>(() => binding.SetValue(1));
    }

    [Fact]
    public void Binding_Observe_ShouldComputeFromCurrentState()
    {
        MockState state = new() {A = 3, B = 4};
        Binding<Int32> binding = Binding.Observe(state, static s => s.A * s.B);

        Assert.Equal(expected: 12, binding.GetValue());

        state.A = 5;

        Assert.Equal(expected: 20, binding.GetValue());
    }

    [Fact]
    public void Binding_Subscribe_ShouldCallCallbackWithOldAndNewValue()
    {
        MockState state = new() {A = 10};
        using IDisposable subscription = Subscribe(Binding.Observe(state, static s => s.A));

        state.A = 25;

        Assert.Equal([(10, 25)], changes);
    }

    [Fact]
    public void Binding_Subscribe_ShouldNotCallCallbackWhenValueDidNotChange()
    {
        MockState state = new() {A = 5, B = 5};
        using IDisposable subscription = Subscribe(Binding.Observe(state, static s => (s.A + s.B) % 2));

        state.A = 7;
        state.B = 3;

        Assert.Empty(changes);
    }

    [Fact]
    public void Binding_Subscribe_ShouldOnlyReactToPropertiesReadInLatestEvaluation()
    {
        MockState state = new() {UseA = true, A = 10, B = 20};
        using IDisposable subscription = Subscribe(Binding.Observe(state, static s => s.UseA ? s.A : s.B));

        state.B = 30;

        Assert.Empty(changes);

        state.UseA = false;
        state.A = 50;
        state.B = 99;

        Assert.Equal([(10, 30), (30, 99)], changes);
    }

    [Fact]
    public void Binding_Subscribe_ShouldCallCallbackOnceAfterTransaction()
    {
        MockState state = new() {A = 1};
        using IDisposable subscription = Subscribe(Binding.Observe(state, static s => s.A));

        using (ObservableTransaction.Begin())
        {
            state.A = 2;
            state.A = 3;

            Assert.Empty(changes);
        }

        Assert.Equal([(1, 3)], changes);
    }

    [Fact]
    public void Binding_Subscribe_ShouldNotCallCallbackWhenTransactionRestoresValue()
    {
        MockState state = new() {A = 1};
        using IDisposable subscription = Subscribe(Binding.Observe(state, static s => s.A));

        using (ObservableTransaction.Begin())
        {
            state.A = 2;
            state.A = 1;
        }

        Assert.Empty(changes);
    }

    [Fact]
    public void Binding_Subscribe_ShouldNotCallCallbackAfterDispose()
    {
        MockState state = new() {A = 1};
        IDisposable subscription = Subscribe(Binding.Observe(state, static s => s.A));

        subscription.Dispose();
        state.A = 2;

        Assert.Empty(changes);
    }

    [Fact]
    public void Binding_Subscribe_ShouldNotCallCallbackWhenDisposedBeforeTransactionEnds()
    {
        MockState state = new() {A = 1};
        IDisposable subscription = Subscribe(Binding.Observe(state, static s => s.A));

        using (ObservableTransaction.Begin())
        {
            state.A = 2;
            subscription.Dispose();
        }

        Assert.Empty(changes);
    }

    [Fact]
    public void Binding_Subscribe_ShouldSubscribeToSourceOnlyWhileSubscriptionIsNotDisposed()
    {
        MockCountingObservable observable = new();
        Binding<Int32> binding = Binding.Observe(observable, static o => o.Value);

        binding.GetValue();

        Assert.Equal(expected: 0, observable.SubscriptionCount);

        IDisposable subscription = Subscribe(binding);

        Assert.Equal(expected: 1, observable.SubscriptionCount);

        subscription.Dispose();

        Assert.Equal(expected: 0, observable.SubscriptionCount);
    }

    [Fact]
    public void Binding_Access_ShouldReadAndWriteProperty()
    {
        MockTarget target = new() {Nested = new MockNestedTarget {Counter = 1}};
        Binding<Int32> binding = Binding.Access(target, static t => t.Nested.Counter);

        Assert.True(binding.CanWrite);
        Assert.Equal(expected: 1, binding.GetValue());

        binding.SetValue(5);

        Assert.Equal(expected: 5, target.Nested.Counter);
    }

    [Fact]
    public void Binding_Access_ShouldUseExplicitSetter()
    {
        MockTarget target = new() {Nested = new MockNestedTarget {Counter = 1}};
        Binding<Int32> binding = Binding.Access(target, static t => t.Nested.Counter, static (t, value) => t.Nested.Counter = value * 2);

        Assert.True(binding.CanWrite);
        Assert.Equal(expected: 1, binding.GetValue());

        binding.SetValue(5);

        Assert.Equal(expected: 10, target.Nested.Counter);
    }

    [Fact]
    public void Binding_ShouldWriteThroughPrivateGetterAndSetter()
    {
        MockHiddenTarget target = new();
        Binding<Int32> binding = target.CreateBinding();

        binding.SetValue(5);

        Assert.Equal(expected: 5, target.Counter);
    }

    private IDisposable Subscribe(Binding<Int32> binding)
    {
        return binding.Subscribe(changes, static (list, oldValue, newValue) => list.Add((oldValue, newValue)));
    }

    [Observable]
    public partial class MockState
    {
        public partial Int32 A { get; set; }
        public partial Int32 B { get; set; }
        public partial Boolean UseA { get; set; }
    }

    public class MockTarget
    {
        public MockNestedTarget Nested { get; set; } = new();
    }

    public class MockNestedTarget
    {
        public Int32 Counter { get; set; }
    }

    public class MockHiddenTarget
    {
        public Int32 Counter => Hidden.Value;

        private MockHiddenNestedTarget Hidden { get; } = new();

        public Binding<Int32> CreateBinding()
        {
            return Binding.Access(this, static t => t.Hidden.Value);
        }
    }

    public class MockHiddenNestedTarget
    {
        public Int32 Value
        {
            get;
            [UsedImplicitly]
            private set;
        }
    }

    private sealed class MockCountingObservable : IObservable
    {
        private static readonly PropertyID valueProperty = PropertyRegistry.Register<MockCountingObservable>(nameof(Value));

        public Int32 SubscriptionCount { get; private set; }

        public Int32 Value
        {
            get
            {
                Tracker.Track(this, valueProperty);

                return 0;
            }
        }

        public void Subscribe(PropertyID property, IObserver observer)
        {
            SubscriptionCount += 1;
        }

        public void Unsubscribe(PropertyID property, IObserver observer)
        {
            SubscriptionCount -= 1;
        }
    }
}
