// <copyright file="Control.cs" company="VoxelGame">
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
using System.Diagnostics.CodeAnalysis;
using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Controls.Templates;
using VoxelGame.GUI.Drawing.Brushes;
using VoxelGame.GUI.Input;
using VoxelGame.GUI.Rendering;
using VoxelGame.GUI.Styles;
using VoxelGame.GUI.Themes;
using VoxelGame.GUI.Utilities;
using VoxelGame.GUI.Visuals;
using VoxelGame.Toolkit.Collections;
using VoxelGame.Toolkit.Observable;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.GUI.Controls;

/// <summary>
///     The property interface of <see cref="Control" />.
/// </summary>
[GeneratePropertyInterface(typeof(Control))]
public partial interface IControl;

/// <summary>
///     The base class of all controls, meaning logical controls.
/// </summary>
[GenerateHostedPropertyAccessors]
[Observable]
public abstract partial class Control : PropertyHost, IControl
{
    private readonly ObservableList<Control> children = [];

    /// <summary>
    ///     Creates a new instance of the <see cref="Control" /> class.
    /// </summary>
    protected Control() {}

    #region ENABLEMENT

    /// <summary>
    ///     The highest enablement this control allows itself, for example because it cannot do anything in its current
    ///     state. Override it to disable a control based on its own state. The enablement updates when an observable
    ///     value read by the override changes.
    /// </summary>
    protected virtual Enablement EnablementConstraint => GUI.Enablement.Enabled;

    #endregion ENABLEMENT

    #region STYLE

    /// <summary>
    ///     Invalidates styling on this control.
    /// </summary>
    protected abstract void InvalidateStyling();

    #endregion STYLE

    #region HIERARCHY

    /// <summary>
    ///     Whether this control is attached to a tree with a root control.
    /// </summary>
    protected Boolean IsAttached { get; private set; }

    /// <summary>
    ///     Whether this control is the root control of the tree.
    /// </summary>
    private protected Boolean IsRoot { get; set; }

    private protected void SetAsRoot(IRenderer uiRenderer)
    {
        renderer = uiRenderer;
        IsRoot = true;
        Attach();
    }

    /// <summary>
    ///     The parent of this control.
    /// </summary>
    public partial Control? Parent { get; private protected set; }

    /// <summary>
    ///     The children of this control.
    /// </summary>
    public IReadOnlyList<Control> Children => children;

    /// <inheritdoc />
    internal override Boolean TryGetRelationHeldBy(PropertyID property, out Relation relation, [NotNullWhen(true)] out IObservable? target)
    {
        if (property == parentPropertyID && Parent is {} parent)
        {
            relation = Relation.Parent;
            target = parent;

            return true;
        }

        if (property == visualizationPropertyID && Visualization is {} visualization)
        {
            relation = Relation.Visualization;
            target = visualization;

            return true;
        }

        return base.TryGetRelationHeldBy(property, out relation, out target);
    }

    /// <inheritdoc />
    internal override void CollectDependingHosts(PooledList<(PropertyHost Host, Relation Relation)> hosts)
    {
        foreach (Control child in children)
            hosts.Add((child, Relation.Parent));

        if (Visualization != null)
            CollectTemplateVisuals(Visualization, hosts);
    }

    private void CollectTemplateVisuals(Visual visual, PooledList<(PropertyHost Host, Relation Relation)> hosts)
    {
        if (!ReferenceEquals(visual.TemplateOwner, this))
            return;

        hosts.Add((visual, Relation.TemplateOwner));

        foreach (Visual child in visual.Children)
            CollectTemplateVisuals(child, hosts);
    }

    /// <summary>
    ///     Sets the single child of this control, replacing existing children.
    /// </summary>
    protected void SetChild(Control? child)
    {
        if (child?.Parent == this && children.Count == 1)
            return;

        child?.Parent?.RemoveChild(child, isReparenting: true);

        if (children.Count > 0)
        {
            using PooledList<Control> oldChildren = PooledList<Control>.Rent(children.Count);
            oldChildren.AddRange(children);
            children.Clear();

            foreach (Control oldChild in oldChildren)
            {
                oldChild.Parent = null;
                OnChildRemoved(oldChild, index: 0);
                oldChild.Detach(isReparenting: false);
            }
        }

        if (child == null)
            return;

        children.Add(child);
        child.Parent = this;

        if (IsAttached)
            child.Attach();

        OnChildAdded(child, index: 0);
    }

    /// <summary>
    ///     Adds a child to this control.
    /// </summary>
    protected void AddChild(Control child)
    {
        InsertChild(children.Count, child);
    }

    /// <summary>
    ///     Inserts a child into this control at the specified index.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <paramref name="index" /> is negative or greater than the
    ///     number of children.
    /// </exception>
    protected void InsertChild(Int32 index, Control child)
    {
        if (child.Parent == this)
            return;

        if (index < 0 || index > children.Count)
            throw Exceptions.ArgumentOutOfRange(nameof(index), index);

        child.Parent?.RemoveChild(child, isReparenting: true);

        children.Insert(index, child);
        child.Parent = this;

        if (IsAttached)
            child.Attach();

        OnChildAdded(child, index);
    }

    /// <summary>
    ///     Removes a child from this control.
    /// </summary>
    protected void RemoveChild(Control child)
    {
        RemoveChild(child, isReparenting: false);
    }

    /// <summary>
    ///     Removes a child at the specified index from this control.
    /// </summary>
    /// <param name="index">The index. It must be within bounds of the children collection.</param>
    protected void RemoveChildAt(Int32 index)
    {
        if (index < 0 || index >= children.Count)
            throw Exceptions.ArgumentOutOfRange(nameof(index), index);

        RemoveChildAt(index, isReparenting: false);
    }

    private void RemoveChild(Control child, Boolean isReparenting)
    {
        if (child.Parent != this)
            return;

        Int32 index = children.IndexOf(child);

        if (index < 0)
            return;

        RemoveChildAt(index, isReparenting);
    }

    private void RemoveChildAt(Int32 index, Boolean isReparenting)
    {
        Control child = children[index];

        children.RemoveAt(index);
        child.Parent = null;

        OnChildRemoved(child, index);
        child.Detach(isReparenting);
    }

    private void OnChildAdded(Control child, Int32 index)
    {
        ChildAdded?.Invoke(this, new ChildAddedEventArgs(child, index));
    }

    /// <summary>
    ///     Invoked when a child is added to this control.
    /// </summary>
    public event EventHandler<ChildAddedEventArgs>? ChildAdded;

    private void OnChildRemoved(Control child, Int32 index)
    {
        ChildRemoved?.Invoke(this, new ChildRemovedEventArgs(child, index));
    }

    /// <summary>
    ///     Invoked when a child is removed from this control.
    /// </summary>
    public event EventHandler<ChildRemovedEventArgs>? ChildRemoved;

    private void Attach()
    {
        if (IsAttached)
            return;

        IsAttached = true;

        // Styling is applied before activation, so that the first styled values are not reported as changes.
        UpdateCachedContext();
        InvalidateStyling();

        ActivateProperties();

        OnInvalidateContext();
        OnAttach();
        AttachedToRoot?.Invoke(this, EventArgs.Empty);

        foreach (Control child in children)
            child.Attach();
    }

    /// <summary>
    ///     Called when attached to a tree with a root control.
    /// </summary>
    public virtual void OnAttach() {}

    /// <summary>
    ///     Invoked when this control is attached to a root.
    /// </summary>
    public event EventHandler? AttachedToRoot;

    private void Detach(Boolean isReparenting)
    {
        if (!IsAttached)
            return;

        IsAttached = IsRoot;

        if (IsAttached)
            return;

        DeactivateProperties();

        InvalidateContext();
        OnDetach(isReparenting);
        DetachedFromRoot?.Invoke(this, EventArgs.Empty);

        foreach (Control child in children)
            child.Detach(isReparenting);
    }

    /// <summary>
    ///     Called when detached from a root.
    /// </summary>
    public virtual void OnDetach(Boolean isReparenting) {}

    /// <summary>
    ///     Invoked when this control is detached from a root.
    /// </summary>
    public event EventHandler? DetachedFromRoot;

    #endregion HIERARCHY

    #region CONTEXT

    private readonly Context? localContext;
    private Context? cachedContext;

    private void InvalidateContext()
    {
        UpdateCachedContext();
        InvalidateStyling();
        OnInvalidateContext();
    }

    /// <summary>
    ///     Called when the context changes.
    /// </summary>
    protected virtual void OnInvalidateContext() {}

    [MemberNotNull(nameof(cachedContext))]
    private void UpdateCachedContext()
    {
        Context parentContext = Parent?.Context ?? Context.Default;

        cachedContext = localContext == null
            ? parentContext
            : new Context(localContext, parentContext);
    }

    /// <summary>
    ///     The context of this control.
    /// </summary>
    public Context Context
    {
        get
        {
            if (cachedContext != null)
                return cachedContext;

            UpdateCachedContext();

            return cachedContext;
        }
        init
        {
            localContext = value;
            UpdateCachedContext();
        }
    }

    #endregion CONTEXT

    #region VISUALIZATION / TEMPLATING

    private protected IRenderer? renderer;

    internal abstract Visual Visualize();

    /// <summary>
    ///     The visual tree representing this control, or <see langword="null" /> if not yet visualized.
    /// </summary>
    public partial Visual? Visualization { get; private protected set; }

    #endregion VISUALIZATION / TEMPLATING

    #region INPUT

    /// <summary>
    ///     Whether the pointer is currently hovering over this control's anchor visual.
    /// </summary>
    public abstract Boolean IsHovered { get; }

    /// <summary>
    ///     Whether this control currently has keyboard focus.
    /// </summary>
    public abstract Boolean IsKeyboardFocused { get; }

    /// <summary>
    ///     Whether this control currently has pointer focus.
    /// </summary>
    public abstract Boolean IsPointerFocused { get; }

    /// <summary>
    ///     Called when an input event tunnels down towards the target visual.
    /// </summary>
    public virtual void OnInputPreview(InputEvent inputEvent) {}

    /// <summary>
    ///     Called when an input event bubbles up from the target visual.
    /// </summary>
    public virtual void OnInput(InputEvent inputEvent) {}

    #endregion INPUT

    #region PROPERTIES

    /// <summary>
    ///     The preferred foreground brush of the control.
    ///     Inherits the parent control's foreground brush if available; otherwise falls back to the theme default.
    /// </summary>
    protected static readonly Property<Brush, Control> ForegroundProperty = Property.Declare<Brush, Control>(
        nameof(Foreground),
        static self => self.Parent?.Foreground.Value ?? Defaults.ForegroundBrush,
        alwaysCache: true);

    /// <summary>
    ///     The preferred background brush of the control.
    ///     Defaults to transparent.
    /// </summary>
    protected static readonly Property<Brush, Control> BackgroundProperty = Property.Declare<Brush, Control>(
        nameof(Background),
        Brush.Transparent);

    /// <summary>
    ///     The opacity of the control, where 0.0 is completely transparent and 1.0 is fully opaque.
    ///     Defaults to 1.0.
    /// </summary>
    protected static readonly Property<Single, Control> OpacityProperty = Property.Declare<Single, Control>(
        nameof(Opacity),
        defaultValue: 1.0f);

    /// <summary>
    ///     The minimum width of this control.
    ///     Defaults to 1.0.
    /// </summary>
    protected static readonly Property<Single, Control> MinimumWidthProperty = Property.Declare<Single, Control>(
        nameof(MinimumWidth),
        defaultValue: 1.0f);

    /// <summary>
    ///     The minimum height of this control.
    ///     Defaults to 1.0.
    /// </summary>
    protected static readonly Property<Single, Control> MinimumHeightProperty = Property.Declare<Single, Control>(
        nameof(MinimumHeight),
        defaultValue: 1.0f);

    /// <summary>
    ///     The maximum width of this control.
    ///     Defaults to positive infinity (unconstrained).
    /// </summary>
    protected static readonly Property<Single, Control> MaximumWidthProperty = Property.Declare<Single, Control>(
        nameof(MaximumWidth),
        Single.PositiveInfinity);

    /// <summary>
    ///     The maximum height of this control.
    ///     Defaults to positive infinity (unconstrained).
    /// </summary>
    protected static readonly Property<Single, Control> MaximumHeightProperty = Property.Declare<Single, Control>(
        nameof(MaximumHeight),
        Single.PositiveInfinity);

    /// <summary>
    ///     The outer margin around this control, specifying the spacing between this control and adjacent elements.
    ///     Defaults to zero thickness.
    /// </summary>
    protected static readonly Property<Thickness, Control> MarginProperty = Property.Declare<Thickness, Control>(
        nameof(Margin),
        Thickness.Zero);

    /// <summary>
    ///     The inner padding of this control, specifying the spacing between this control's bounds and its content.
    ///     Defaults to zero thickness.
    /// </summary>
    protected static readonly Property<Thickness, Control> PaddingProperty = Property.Declare<Thickness, Control>(
        nameof(Padding),
        Thickness.Zero);

    /// <summary>
    ///     The horizontal alignment of this control within its allocated layout slot.
    ///     Defaults to <see cref="HorizontalAlignment.Stretch" />.
    /// </summary>
    protected static readonly Property<HorizontalAlignment, Control> HorizontalAlignmentProperty = Property.Declare<HorizontalAlignment, Control>(
        nameof(HorizontalAlignment),
        GUI.HorizontalAlignment.Stretch);

    /// <summary>
    ///     The vertical alignment of this control within its allocated layout slot.
    ///     Defaults to <see cref="VerticalAlignment.Stretch" />.
    /// </summary>
    protected static readonly Property<VerticalAlignment, Control> VerticalAlignmentProperty = Property.Declare<VerticalAlignment, Control>(
        nameof(VerticalAlignment),
        GUI.VerticalAlignment.Stretch);

    /// <summary>
    ///     Indicates whether this control allows keyboard focus and tab navigation.
    ///     Defaults to <see langword="false" />.
    /// </summary>
    protected static readonly Property<Boolean, Control> IsNavigableProperty = Property.Declare<Boolean, Control>(
        nameof(IsNavigable),
        defaultValue: false);

    /// <summary>
    ///     The visibility of this control.
    ///     Inherits the parent's visibility and is coerced so a child cannot be more visible than its parent.
    ///     Defaults to <see cref="Visibility.Visible" />.
    /// </summary>
    protected static readonly Property<Visibility, Control> VisibilityProperty = Property.Declare<Visibility, Control>(
        nameof(Visibility),
        static self => self.Parent?.Visibility.Value ?? GUI.Visibility.Visible,
        static (self, val) => Visibilities.Lower(val, self.Parent?.Visibility.Value ?? GUI.Visibility.Visible),
        alwaysCache: true);

    /// <summary>
    ///     The enablement of this control, determining whether it can interact with user input.
    ///     Inherits the parent's enablement. A control cannot be more enabled than its parent or its
    ///     <see cref="EnablementConstraint" />.
    ///     Defaults to <see cref="Enablement.Enabled" />.
    /// </summary>
    protected static readonly Property<Enablement, Control> EnablementProperty = Property.Declare<Enablement, Control>(
        nameof(Enablement),
        static self => self.Parent?.Enablement.Value ?? GUI.Enablement.Enabled,
        static (self, value) => Enablements.Lower(
            Enablements.Lower(value, self.Parent?.Enablement.Value ?? GUI.Enablement.Enabled),
            self.EnablementConstraint),
        alwaysCache: true);

    #endregion PROPERTIES
}

/// <summary>
///     The generic base class of all controls, meaning logical controls.
///     The generic variant is needed for templating.
/// </summary>
/// <typeparam name="TSelf">The type of the control itself.</typeparam>
[GenerateHostedPropertyAccessors]
public abstract partial class Control<TSelf> : Control where TSelf : Control<TSelf>
{
    private static ControlTemplate<TSelf>? defaultTemplate;

    private ControlStyles<TSelf> styles;

    /// <summary>
    ///     Gets this control as its concrete derived type.
    /// </summary>
    protected TSelf Self => (TSelf) this;

    /// <inheritdoc />
    public override Boolean IsHovered => Visualization?.IsHovered ?? false;

    /// <inheritdoc />
    public override Boolean IsKeyboardFocused => Visualization?.IsKeyboardFocused ?? false;

    /// <inheritdoc />
    public override Boolean IsPointerFocused => Visualization?.IsPointerFocused ?? false;

    internal override Visual Visualize()
    {
        UnanchorVisualization();

        ApplyStyling();

        Visual currentVisualization = Template.Value.Apply(Self);
        Visualization = currentVisualization;

        AnchorVisualization();

        return currentVisualization;
    }

    private void AnchorVisualization()
    {
        Visualization?.SetAsAnchor(this);

        if (IsRoot && Visualization != null)
            Visualization.SetAsRoot(renderer!);
    }

    private void UnanchorVisualization()
    {
        if (Visualization is not {} currentVisualization)
            return;

        if (IsRoot)
            currentVisualization.UnsetAsRoot();

        currentVisualization.UnsetAsAnchor();
        Visualization = null;
    }

    /// <summary>
    ///     Creates the default template for this control. It is called once per control type, and all controls of the
    ///     type use the same template, so the template must not depend on the control instance it is created on.
    /// </summary>
    protected abstract ControlTemplate<TSelf> CreateDefaultTemplate();

    private ControlTemplate<TSelf> GetDefaultTemplate()
    {
        return defaultTemplate ??= CreateDefaultTemplate();
    }

    /// <inheritdoc />
    protected sealed override void InvalidateStyling()
    {
        ApplyStyling();
    }

    private void ApplyStyling()
    {
        if (!IsAttached)
            return;

        styles.Update(Self, Context.GetStyling<TSelf>(), Style.Value);
    }

    /// <inheritdoc />
    internal override Boolean TryGetStyledValue<T>(Property<T> property, [MaybeNullWhen(false)] out T value)
    {
        return styles.TryGetValue(Self, property, out value);
    }

    #region PROPERTIES

    /// <summary>
    ///     The template used to visualize this control.
    /// </summary>
    protected static readonly Property<ControlTemplate<TSelf>, Control<TSelf>> TemplateProperty =
        Property.Declare<ControlTemplate<TSelf>, Control<TSelf>>(
            nameof(Template),
            static self => self.GetDefaultTemplate(),
            onChanged: static (self, _, _) =>
            {
                if (self.Visualization != null)
                    self.Visualize();
            });

    /// <summary>
    ///     The local <see cref="IStyle{T}">style</see> of this control, or <see langword="null" /> if none is set.
    ///     It takes precedence over styles from <see cref="Control.Context" />.
    /// </summary>
    protected static readonly Property<IStyle<TSelf>?, Control<TSelf>> StyleProperty =
        Property.Declare<IStyle<TSelf>?, Control<TSelf>>(
            nameof(Style),
            (IStyle<TSelf>?) null,
            onChanged: static (self, _, _) => self.InvalidateStyling());

    #endregion PROPERTIES
}

/// <summary>
///     Event arguments for the <see cref="Control.ChildAdded" /> event.
/// </summary>
/// <param name="child">The child that was added.</param>
/// <param name="index">The index at which the child was added.</param>
public class ChildAddedEventArgs(Control child, Int32 index) : EventArgs
{
    /// <summary>
    ///     The child that was added to this control.
    /// </summary>
    public Control Child { get; } = child;

    /// <summary>
    ///     The index at which the child was added.
    /// </summary>
    public Int32 Index { get; } = index;
}

/// <summary>
///     Event arguments for the <see cref="Control.ChildRemoved" /> event.
/// </summary>
/// <param name="child">The child that was removed.</param>
/// <param name="index">The index the child had before it was removed.</param>
public class ChildRemovedEventArgs(Control child, Int32 index) : EventArgs
{
    /// <summary>
    ///     The child that was removed from this control.
    /// </summary>
    public Control Child { get; } = child;

    /// <summary>
    ///     The index the child had before it was removed.
    /// </summary>
    public Int32 Index { get; } = index;
}
