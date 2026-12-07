// <copyright file="ObservableGeneratorTests.cs" company="VoxelGame">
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
using Microsoft.CodeAnalysis;
using VoxelGame.Annotations.Attributes;
using VoxelGame.SourceGenerators.Generators;
using VoxelGame.SourceGenerators.Tests.Utilities;
using Xunit;

namespace VoxelGame.SourceGenerators.Tests.Generators;

[TestSubject(typeof(ObservableGenerator))]
public class ObservableGeneratorTests
{
    private const String ToolkitStub = """
                                       namespace VoxelGame.Toolkit.Observable
                                       {
                                           /// <summary>Test property identifier.</summary>
                                           /// <param name="ID">The identifier value.</param>
                                           public readonly record struct PropertyID(System.UInt32 ID);

                                           /// <summary>Test observer.</summary>
                                           public interface IObserver
                                           {
                                               /// <summary>Handles a change.</summary>
                                               void OnChanged(IObservable source, PropertyID property);
                                           }

                                           /// <summary>Test observable.</summary>
                                           public interface IObservable
                                           {
                                               /// <summary>Subscribes an observer.</summary>
                                               void Subscribe(PropertyID property, IObserver observer);

                                               /// <summary>Unsubscribes an observer.</summary>
                                               void Unsubscribe(PropertyID property, IObserver observer);
                                           }

                                           /// <summary>Test observable state.</summary>
                                           public sealed class ObservableState
                                           {
                                               /// <summary>Subscribes an observer.</summary>
                                               public static void Subscribe(ref ObservableState? state, PropertyID property, IObserver observer) {}

                                               /// <summary>Unsubscribes an observer.</summary>
                                               public static void Unsubscribe(ref ObservableState? state, PropertyID property, IObserver observer) {}

                                               /// <summary>Notifies observers.</summary>
                                               public void Notify(IObservable source, PropertyID property) {}
                                           }

                                           /// <summary>Test transaction.</summary>
                                           public static class ObservableTransaction
                                           {
                                               /// <summary>Begins a transaction.</summary>
                                               public static Scope Begin() => default;

                                               /// <summary>Test transaction scope.</summary>
                                               public readonly ref struct Scope
                                               {
                                                   /// <summary>Ends the scope.</summary>
                                                   public void Dispose() {}
                                               }
                                           }

                                           /// <summary>Test property registry.</summary>
                                           public static class PropertyRegistry
                                           {
                                               /// <summary>Registers a property.</summary>
                                               public static PropertyID Register<TOwner>(System.String name) where TOwner : class, IObservable => default;
                                           }

                                           /// <summary>Test dependency tracker.</summary>
                                           public static class Tracker
                                           {
                                               /// <summary>Tracks a property read.</summary>
                                               public static void Track(IObservable source, PropertyID property) {}

                                               /// <summary>Throws if evaluating.</summary>
                                               public static void ThrowIfEvaluating() {}
                                           }
                                       }

                                       """;

    private static String RunGenerator(String source, String fileSuffix = "_Observable.g.cs")
    {
        return TestTools.RunGenerator<ObservableGenerator>([ToolkitStub, source], fileSuffix, typeof(ObservableAttribute));
    }

    private static void AssertCompiles(String source)
    {
        IReadOnlyList<Diagnostic> problems = TestTools.RunGeneratorAndCompileWithWarnings<ObservableGenerator>([ToolkitStub, source], typeof(ObservableAttribute));

        Assert.Empty(problems);
    }

    private static void AssertGenerated(String expected, String actual)
    {
        Assert.Equal(expected.ReplaceLineEndings(), actual.TrimEnd().ReplaceLineEndings());
    }

    [Fact]
    public void ObservableGenerator_ShouldGenerateTrackedPropertiesAndImplementObservable()
    {
        const String source = """
                              using System;
                              using VoxelGame.Annotations.Attributes;

                              namespace TestNamespace;

                              /// <summary>Test model.</summary>
                              [Observable]
                              public partial class TestModel
                              {
                                  /// <summary>Test counter.</summary>
                                  public partial Int32 Counter { get; set; }
                              }
                              """;

        const String expected = """
                                // <auto-generated />
                                // by ObservableGenerator

                                #nullable enable

                                namespace TestNamespace;

                                public partial class TestModel : global::VoxelGame.Toolkit.Observable.IObservable
                                {
                                    private static readonly global::VoxelGame.Toolkit.Observable.PropertyID @counterPropertyID = global::VoxelGame.Toolkit.Observable.PropertyRegistry.Register<global::TestNamespace.TestModel>(nameof(Counter));

                                    public partial global::System.Int32 Counter
                                    {
                                        get
                                        {
                                            global::VoxelGame.Toolkit.Observable.Tracker.Track(this, @counterPropertyID);

                                            return field;
                                        }

                                        set
                                        {
                                            global::VoxelGame.Toolkit.Observable.Tracker.ThrowIfEvaluating();

                                            if (global::System.Collections.Generic.EqualityComparer<global::System.Int32>.Default.Equals(field, value))
                                                return;

                                            global::System.Int32 oldValue = field;
                                            field = value;

                                            using global::VoxelGame.Toolkit.Observable.ObservableTransaction.Scope transaction = global::VoxelGame.Toolkit.Observable.ObservableTransaction.Begin();

                                            OnCounterChanged(oldValue, value);
                                            NotifyProperty(@counterPropertyID);
                                        }
                                    }

                                    partial void OnCounterChanged(global::System.Int32 oldValue, global::System.Int32 newValue);

                                    private global::VoxelGame.Toolkit.Observable.ObservableState? @observableState;

                                    /// <inheritdoc />
                                    public void Subscribe(global::VoxelGame.Toolkit.Observable.PropertyID property, global::VoxelGame.Toolkit.Observable.IObserver observer)
                                    {
                                        global::VoxelGame.Toolkit.Observable.ObservableState.Subscribe(ref @observableState, property, observer);
                                    }

                                    /// <inheritdoc />
                                    public void Unsubscribe(global::VoxelGame.Toolkit.Observable.PropertyID property, global::VoxelGame.Toolkit.Observable.IObserver observer)
                                    {
                                        global::VoxelGame.Toolkit.Observable.ObservableState.Unsubscribe(ref @observableState, property, observer);
                                    }

                                    /// <summary>
                                    ///     Notifies observers that an observable property has changed.
                                    /// </summary>
                                    /// <param name="propertyID">The property identifier.</param>
                                    protected void NotifyProperty(global::VoxelGame.Toolkit.Observable.PropertyID propertyID)
                                    {
                                        @observableState?.Notify(this, propertyID);
                                    }
                                }
                                """;

        AssertGenerated(expected, RunGenerator(source));
        AssertCompiles(source);
    }

    [Fact]
    public void ObservableGenerator_ShouldUseBaseImplementationWhenBaseImplementsObservable()
    {
        const String source = """
                              namespace TestNamespace
                              {
                                  using System;
                                  using VoxelGame.Annotations.Attributes;
                                  using VoxelGame.Toolkit.Observable;

                                  /// <summary>Test base.</summary>
                                  public abstract class Base : IObservable
                                  {
                                      /// <inheritdoc />
                                      public void Subscribe(PropertyID property, IObserver observer) {}

                                      /// <inheritdoc />
                                      public void Unsubscribe(PropertyID property, IObserver observer) {}

                                      /// <summary>Notifies observers.</summary>
                                      protected void NotifyProperty(PropertyID property) {}
                                  }

                                  /// <summary>Test class.</summary>
                                  [Observable]
                                  public sealed partial class TestClass : Base
                                  {
                                      /// <summary>Test name.</summary>
                                      public partial String? Name { get; private set; }
                                  }
                              }
                              """;

        const String expected = """
                                // <auto-generated />
                                // by ObservableGenerator

                                #nullable enable

                                namespace TestNamespace;

                                public partial class TestClass
                                {
                                    private static readonly global::VoxelGame.Toolkit.Observable.PropertyID @namePropertyID = global::VoxelGame.Toolkit.Observable.PropertyRegistry.Register<global::TestNamespace.TestClass>(nameof(Name));

                                    public partial global::System.String? Name
                                    {
                                        get
                                        {
                                            global::VoxelGame.Toolkit.Observable.Tracker.Track(this, @namePropertyID);

                                            return field;
                                        }

                                        private set
                                        {
                                            global::VoxelGame.Toolkit.Observable.Tracker.ThrowIfEvaluating();

                                            if (global::System.Collections.Generic.EqualityComparer<global::System.String?>.Default.Equals(field, value))
                                                return;

                                            global::System.String? oldValue = field;
                                            field = value;

                                            using global::VoxelGame.Toolkit.Observable.ObservableTransaction.Scope transaction = global::VoxelGame.Toolkit.Observable.ObservableTransaction.Begin();

                                            OnNameChanged(oldValue, value);
                                            NotifyProperty(@namePropertyID);
                                        }
                                    }

                                    partial void OnNameChanged(global::System.String? oldValue, global::System.String? newValue);
                                }
                                """;

        AssertGenerated(expected, RunGenerator(source));
        AssertCompiles(source);
    }

    [Fact]
    public void ObservableGenerator_ShouldUseGeneratedImplementationOfObservableBase()
    {
        const String source = """
                              namespace TestNamespace
                              {
                                  using System;
                                  using VoxelGame.Annotations.Attributes;

                                  /// <summary>Test base.</summary>
                                  [Observable]
                                  public partial class Base
                                  {
                                      /// <summary>Test first property.</summary>
                                      public partial Int32 First { get; set; }
                                  }

                                  /// <summary>Test derived.</summary>
                                  [Observable]
                                  public sealed partial class Derived : Base
                                  {
                                      /// <summary>Test second property.</summary>
                                      public partial Int32 Second { get; set; }
                                  }
                              }
                              """;

        const String expectedDerived = """
                                       // <auto-generated />
                                       // by ObservableGenerator

                                       #nullable enable

                                       namespace TestNamespace;

                                       public partial class Derived
                                       {
                                           private static readonly global::VoxelGame.Toolkit.Observable.PropertyID @secondPropertyID = global::VoxelGame.Toolkit.Observable.PropertyRegistry.Register<global::TestNamespace.Derived>(nameof(Second));

                                           public partial global::System.Int32 Second
                                           {
                                               get
                                               {
                                                   global::VoxelGame.Toolkit.Observable.Tracker.Track(this, @secondPropertyID);

                                                   return field;
                                               }

                                               set
                                               {
                                                   global::VoxelGame.Toolkit.Observable.Tracker.ThrowIfEvaluating();

                                                   if (global::System.Collections.Generic.EqualityComparer<global::System.Int32>.Default.Equals(field, value))
                                                       return;

                                                   global::System.Int32 oldValue = field;
                                                   field = value;

                                                   using global::VoxelGame.Toolkit.Observable.ObservableTransaction.Scope transaction = global::VoxelGame.Toolkit.Observable.ObservableTransaction.Begin();

                                                   OnSecondChanged(oldValue, value);
                                                   NotifyProperty(@secondPropertyID);
                                               }
                                           }

                                           partial void OnSecondChanged(global::System.Int32 oldValue, global::System.Int32 newValue);
                                       }
                                       """;

        AssertGenerated(expectedDerived, RunGenerator(source, "Derived_Observable.g.cs"));
        AssertCompiles(source);
    }

    [Fact]
    public void ObservableGenerator_ShouldImplementObservableForClassWithoutProperties()
    {
        const String source = """
                              namespace TestNamespace
                              {
                                  using System;
                                  using VoxelGame.Annotations.Attributes;

                                  /// <summary>Test base.</summary>
                                  [Observable]
                                  public partial class Base;

                                  /// <summary>Test derived.</summary>
                                  [Observable]
                                  public sealed partial class Derived : Base
                                  {
                                      /// <summary>Test value.</summary>
                                      public partial Int32 Value { get; set; }
                                  }
                              }
                              """;

        const String expectedBase = """
                                    // <auto-generated />
                                    // by ObservableGenerator

                                    #nullable enable

                                    namespace TestNamespace;

                                    public partial class Base : global::VoxelGame.Toolkit.Observable.IObservable
                                    {
                                        private global::VoxelGame.Toolkit.Observable.ObservableState? @observableState;

                                        /// <inheritdoc />
                                        public void Subscribe(global::VoxelGame.Toolkit.Observable.PropertyID property, global::VoxelGame.Toolkit.Observable.IObserver observer)
                                        {
                                            global::VoxelGame.Toolkit.Observable.ObservableState.Subscribe(ref @observableState, property, observer);
                                        }

                                        /// <inheritdoc />
                                        public void Unsubscribe(global::VoxelGame.Toolkit.Observable.PropertyID property, global::VoxelGame.Toolkit.Observable.IObserver observer)
                                        {
                                            global::VoxelGame.Toolkit.Observable.ObservableState.Unsubscribe(ref @observableState, property, observer);
                                        }

                                        /// <summary>
                                        ///     Notifies observers that an observable property has changed.
                                        /// </summary>
                                        /// <param name="propertyID">The property identifier.</param>
                                        protected void NotifyProperty(global::VoxelGame.Toolkit.Observable.PropertyID propertyID)
                                        {
                                            @observableState?.Notify(this, propertyID);
                                        }
                                    }
                                    """;

        AssertGenerated(expectedBase, RunGenerator(source, "Base_Observable.g.cs"));
        AssertCompiles(source);
    }

    [Fact]
    public void ObservableGenerator_ShouldGenerateAllPropertiesWithChangeHooksAndPrivateNotifyWhenSealed()
    {
        const String source = """
                              namespace TestNamespace
                              {
                                  using System;
                                  using VoxelGame.Annotations.Attributes;

                                  /// <summary>Test class.</summary>
                                  [Observable]
                                  public sealed partial class TestClass
                                  {
                                      /// <summary>Test first property.</summary>
                                      public partial Int32 First { get; set; }

                                      /// <summary>Test second property.</summary>
                                      public partial Int32 Second { get; init; }

                                      partial void OnFirstChanged(Int32 oldValue, Int32 newValue) {}
                                  }
                              }
                              """;

        const String expected = """
                                // <auto-generated />
                                // by ObservableGenerator

                                #nullable enable

                                namespace TestNamespace;

                                public partial class TestClass : global::VoxelGame.Toolkit.Observable.IObservable
                                {
                                    private static readonly global::VoxelGame.Toolkit.Observable.PropertyID @firstPropertyID = global::VoxelGame.Toolkit.Observable.PropertyRegistry.Register<global::TestNamespace.TestClass>(nameof(First));
                                    private static readonly global::VoxelGame.Toolkit.Observable.PropertyID @secondPropertyID = global::VoxelGame.Toolkit.Observable.PropertyRegistry.Register<global::TestNamespace.TestClass>(nameof(Second));

                                    public partial global::System.Int32 First
                                    {
                                        get
                                        {
                                            global::VoxelGame.Toolkit.Observable.Tracker.Track(this, @firstPropertyID);

                                            return field;
                                        }

                                        set
                                        {
                                            global::VoxelGame.Toolkit.Observable.Tracker.ThrowIfEvaluating();

                                            if (global::System.Collections.Generic.EqualityComparer<global::System.Int32>.Default.Equals(field, value))
                                                return;

                                            global::System.Int32 oldValue = field;
                                            field = value;

                                            using global::VoxelGame.Toolkit.Observable.ObservableTransaction.Scope transaction = global::VoxelGame.Toolkit.Observable.ObservableTransaction.Begin();

                                            OnFirstChanged(oldValue, value);
                                            NotifyProperty(@firstPropertyID);
                                        }
                                    }

                                    partial void OnFirstChanged(global::System.Int32 oldValue, global::System.Int32 newValue);

                                    public partial global::System.Int32 Second
                                    {
                                        get
                                        {
                                            global::VoxelGame.Toolkit.Observable.Tracker.Track(this, @secondPropertyID);

                                            return field;
                                        }

                                        init
                                        {
                                            global::VoxelGame.Toolkit.Observable.Tracker.ThrowIfEvaluating();

                                            if (global::System.Collections.Generic.EqualityComparer<global::System.Int32>.Default.Equals(field, value))
                                                return;

                                            global::System.Int32 oldValue = field;
                                            field = value;

                                            using global::VoxelGame.Toolkit.Observable.ObservableTransaction.Scope transaction = global::VoxelGame.Toolkit.Observable.ObservableTransaction.Begin();

                                            OnSecondChanged(oldValue, value);
                                            NotifyProperty(@secondPropertyID);
                                        }
                                    }

                                    partial void OnSecondChanged(global::System.Int32 oldValue, global::System.Int32 newValue);

                                    private global::VoxelGame.Toolkit.Observable.ObservableState? @observableState;

                                    /// <inheritdoc />
                                    public void Subscribe(global::VoxelGame.Toolkit.Observable.PropertyID property, global::VoxelGame.Toolkit.Observable.IObserver observer)
                                    {
                                        global::VoxelGame.Toolkit.Observable.ObservableState.Subscribe(ref @observableState, property, observer);
                                    }

                                    /// <inheritdoc />
                                    public void Unsubscribe(global::VoxelGame.Toolkit.Observable.PropertyID property, global::VoxelGame.Toolkit.Observable.IObserver observer)
                                    {
                                        global::VoxelGame.Toolkit.Observable.ObservableState.Unsubscribe(ref @observableState, property, observer);
                                    }

                                    /// <summary>
                                    ///     Notifies observers that an observable property has changed.
                                    /// </summary>
                                    /// <param name="propertyID">The property identifier.</param>
                                    private void NotifyProperty(global::VoxelGame.Toolkit.Observable.PropertyID propertyID)
                                    {
                                        @observableState?.Notify(this, propertyID);
                                    }
                                }
                                """;

        AssertGenerated(expected, RunGenerator(source));
        AssertCompiles(source);
    }

    [Fact]
    public void ObservableGenerator_ShouldSkipUnsupportedAndAlreadyImplementedPartialProperties()
    {
        const String source = """
                              namespace TestNamespace
                              {
                                  using System;
                                  using VoxelGame.Annotations.Attributes;

                                  /// <summary>Test explicit interface.</summary>
                                  public interface IExplicit
                                  {
                                      /// <summary>Test explicit value.</summary>
                                      Int32 ExplicitValue { get; set; }
                                  }

                                  /// <summary>Test class.</summary>
                                  [Observable]
                                  public sealed partial class TestClass : IExplicit
                                  {
                                      partial Int32 Observed { get; set; }

                                      /// <summary>Test static property.</summary>
                                      public static partial Int32 StaticValue { get; set; }

                                      public static partial Int32 StaticValue { get => 0; set {} }

                                      /// <summary>Test indexer.</summary>
                                      public partial Int32 this[Int32 index] { get; set; }

                                      public partial Int32 this[Int32 index] { get => 0; set {} }

                                      /// <summary>Test constant.</summary>
                                      public partial Int32 Constant { get; }

                                      public partial Int32 Constant => 1;

                                      /// <summary>Test manual property.</summary>
                                      public partial Int32 Manual { get; set; }

                                      public partial Int32 Manual { get => 0; set {} }

                                      Int32 IExplicit.ExplicitValue { get => 0; set {} }
                                  }
                              }
                              """;

        const String expected = """
                                // <auto-generated />
                                // by ObservableGenerator

                                #nullable enable

                                namespace TestNamespace;

                                public partial class TestClass : global::VoxelGame.Toolkit.Observable.IObservable
                                {
                                    private static readonly global::VoxelGame.Toolkit.Observable.PropertyID @observedPropertyID = global::VoxelGame.Toolkit.Observable.PropertyRegistry.Register<global::TestNamespace.TestClass>(nameof(Observed));

                                    partial global::System.Int32 Observed
                                    {
                                        get
                                        {
                                            global::VoxelGame.Toolkit.Observable.Tracker.Track(this, @observedPropertyID);

                                            return field;
                                        }

                                        set
                                        {
                                            global::VoxelGame.Toolkit.Observable.Tracker.ThrowIfEvaluating();

                                            if (global::System.Collections.Generic.EqualityComparer<global::System.Int32>.Default.Equals(field, value))
                                                return;

                                            global::System.Int32 oldValue = field;
                                            field = value;

                                            using global::VoxelGame.Toolkit.Observable.ObservableTransaction.Scope transaction = global::VoxelGame.Toolkit.Observable.ObservableTransaction.Begin();

                                            OnObservedChanged(oldValue, value);
                                            NotifyProperty(@observedPropertyID);
                                        }
                                    }

                                    partial void OnObservedChanged(global::System.Int32 oldValue, global::System.Int32 newValue);

                                    private global::VoxelGame.Toolkit.Observable.ObservableState? @observableState;

                                    /// <inheritdoc />
                                    public void Subscribe(global::VoxelGame.Toolkit.Observable.PropertyID property, global::VoxelGame.Toolkit.Observable.IObserver observer)
                                    {
                                        global::VoxelGame.Toolkit.Observable.ObservableState.Subscribe(ref @observableState, property, observer);
                                    }

                                    /// <inheritdoc />
                                    public void Unsubscribe(global::VoxelGame.Toolkit.Observable.PropertyID property, global::VoxelGame.Toolkit.Observable.IObserver observer)
                                    {
                                        global::VoxelGame.Toolkit.Observable.ObservableState.Unsubscribe(ref @observableState, property, observer);
                                    }

                                    /// <summary>
                                    ///     Notifies observers that an observable property has changed.
                                    /// </summary>
                                    /// <param name="propertyID">The property identifier.</param>
                                    private void NotifyProperty(global::VoxelGame.Toolkit.Observable.PropertyID propertyID)
                                    {
                                        @observableState?.Notify(this, propertyID);
                                    }
                                }
                                """;

        AssertGenerated(expected, RunGenerator(source));
        AssertCompiles(source);
    }

    [Fact]
    public void ObservableGenerator_ShouldSupportGenericAndNestedTypes()
    {
        const String source = """
                              namespace TestNamespace
                              {
                                  using System;
                                  using VoxelGame.Annotations.Attributes;

                                  /// <summary>Test outer class.</summary>
                                  public partial class Outer
                                  {
                                      /// <summary>Test inner class.</summary>
                                      [Observable]
                                      public partial class Inner<T> where T : class
                                      {
                                          /// <summary>Test value.</summary>
                                          public partial T? Value { get; set; }
                                      }
                                  }
                              }
                              """;

        const String expected = """
                                // <auto-generated />
                                // by ObservableGenerator

                                #nullable enable

                                namespace TestNamespace;

                                public partial class Outer
                                {
                                    public partial class Inner<T> : global::VoxelGame.Toolkit.Observable.IObservable where T : class
                                    {
                                        private static readonly global::VoxelGame.Toolkit.Observable.PropertyID @valuePropertyID = global::VoxelGame.Toolkit.Observable.PropertyRegistry.Register<global::TestNamespace.Outer.Inner<T>>(nameof(Value));

                                        public partial T? Value
                                        {
                                            get
                                            {
                                                global::VoxelGame.Toolkit.Observable.Tracker.Track(this, @valuePropertyID);

                                                return field;
                                            }

                                            set
                                            {
                                                global::VoxelGame.Toolkit.Observable.Tracker.ThrowIfEvaluating();

                                                if (global::System.Collections.Generic.EqualityComparer<T?>.Default.Equals(field, value))
                                                    return;

                                                T? oldValue = field;
                                                field = value;

                                                using global::VoxelGame.Toolkit.Observable.ObservableTransaction.Scope transaction = global::VoxelGame.Toolkit.Observable.ObservableTransaction.Begin();

                                                OnValueChanged(oldValue, value);
                                                NotifyProperty(@valuePropertyID);
                                            }
                                        }

                                        partial void OnValueChanged(T? oldValue, T? newValue);

                                        private global::VoxelGame.Toolkit.Observable.ObservableState? @observableState;

                                        /// <inheritdoc />
                                        public void Subscribe(global::VoxelGame.Toolkit.Observable.PropertyID property, global::VoxelGame.Toolkit.Observable.IObserver observer)
                                        {
                                            global::VoxelGame.Toolkit.Observable.ObservableState.Subscribe(ref @observableState, property, observer);
                                        }

                                        /// <inheritdoc />
                                        public void Unsubscribe(global::VoxelGame.Toolkit.Observable.PropertyID property, global::VoxelGame.Toolkit.Observable.IObserver observer)
                                        {
                                            global::VoxelGame.Toolkit.Observable.ObservableState.Unsubscribe(ref @observableState, property, observer);
                                        }

                                        /// <summary>
                                        ///     Notifies observers that an observable property has changed.
                                        /// </summary>
                                        /// <param name="propertyID">The property identifier.</param>
                                        protected void NotifyProperty(global::VoxelGame.Toolkit.Observable.PropertyID propertyID)
                                        {
                                            @observableState?.Notify(this, propertyID);
                                        }
                                    }
                                }
                                """;

        AssertGenerated(expected, RunGenerator(source));
        AssertCompiles(source);
    }

    [Fact]
    public void ObservableGenerator_ShouldKeepEscapedIdentifiers()
    {
        const String source = """
                              namespace TestNamespace
                              {
                                  using System;
                                  using VoxelGame.Annotations.Attributes;

                                  /// <summary>Test class.</summary>
                                  [Observable]
                                  public sealed partial class TestClass
                                  {
                                      /// <summary>Test event property.</summary>
                                      public partial Int32 @event { get; set; }
                                  }
                              }
                              """;

        const String expected = """
                                // <auto-generated />
                                // by ObservableGenerator

                                #nullable enable

                                namespace TestNamespace;

                                public partial class TestClass : global::VoxelGame.Toolkit.Observable.IObservable
                                {
                                    private static readonly global::VoxelGame.Toolkit.Observable.PropertyID @eventPropertyID = global::VoxelGame.Toolkit.Observable.PropertyRegistry.Register<global::TestNamespace.TestClass>(nameof(@event));

                                    public partial global::System.Int32 @event
                                    {
                                        get
                                        {
                                            global::VoxelGame.Toolkit.Observable.Tracker.Track(this, @eventPropertyID);

                                            return field;
                                        }

                                        set
                                        {
                                            global::VoxelGame.Toolkit.Observable.Tracker.ThrowIfEvaluating();

                                            if (global::System.Collections.Generic.EqualityComparer<global::System.Int32>.Default.Equals(field, value))
                                                return;

                                            global::System.Int32 oldValue = field;
                                            field = value;

                                            using global::VoxelGame.Toolkit.Observable.ObservableTransaction.Scope transaction = global::VoxelGame.Toolkit.Observable.ObservableTransaction.Begin();

                                            OneventChanged(oldValue, value);
                                            NotifyProperty(@eventPropertyID);
                                        }
                                    }

                                    partial void OneventChanged(global::System.Int32 oldValue, global::System.Int32 newValue);

                                    private global::VoxelGame.Toolkit.Observable.ObservableState? @observableState;

                                    /// <inheritdoc />
                                    public void Subscribe(global::VoxelGame.Toolkit.Observable.PropertyID property, global::VoxelGame.Toolkit.Observable.IObserver observer)
                                    {
                                        global::VoxelGame.Toolkit.Observable.ObservableState.Subscribe(ref @observableState, property, observer);
                                    }

                                    /// <inheritdoc />
                                    public void Unsubscribe(global::VoxelGame.Toolkit.Observable.PropertyID property, global::VoxelGame.Toolkit.Observable.IObserver observer)
                                    {
                                        global::VoxelGame.Toolkit.Observable.ObservableState.Unsubscribe(ref @observableState, property, observer);
                                    }

                                    /// <summary>
                                    ///     Notifies observers that an observable property has changed.
                                    /// </summary>
                                    /// <param name="propertyID">The property identifier.</param>
                                    private void NotifyProperty(global::VoxelGame.Toolkit.Observable.PropertyID propertyID)
                                    {
                                        @observableState?.Notify(this, propertyID);
                                    }
                                }
                                """;

        AssertGenerated(expected, RunGenerator(source));
        AssertCompiles(source);
    }

    [Fact]
    public void ObservableGenerator_ShouldCacheOutputAfterUnrelatedEdit()
    {
        const String source = """
                              using System;
                              using VoxelGame.Annotations.Attributes;

                              namespace TestNamespace;

                              [Observable]
                              public partial class TestModel
                              {
                                  public partial Int32 Counter { get; set; }
                              }
                              """;

        TestTools.AssertCachedAfterUnrelatedEdit<ObservableGenerator>(source, typeof(ObservableAttribute));
    }
}
