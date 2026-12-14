// <copyright file="Visual.cs" company="VoxelGame">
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
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Controls;
using VoxelGame.GUI.Drawing.Brushes;
using VoxelGame.GUI.Input;
using VoxelGame.GUI.Rendering;
using VoxelGame.GUI.Utilities;
using VoxelGame.Toolkit.Collections;
using VoxelGame.Toolkit.Observable;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.GUI.Visuals;

/// <summary>
///     The abstract base class for all visuals in the visual tree.
///     A visual can be measured, arranged, and rendered.
/// </summary>
[GenerateHostedPropertyAccessors]
[Observable]
public abstract partial class Visual : PropertyHost
{
    /// <summary>
    ///     Creates a new instance of the <see cref="Visual" /> class.
    /// </summary>
    protected Visual()
    {
        InvalidateMeasure();
    }

    #region HIERARCHY

    /// <inheritdoc />
    internal override Boolean TryGetRelationHeldBy(PropertyID property, out Relation relation, [NotNullWhen(true)] out IObservable? target)
    {
        if (property == parentPropertyID && Parent is {} parent)
        {
            relation = Relation.Parent;
            target = parent;

            return true;
        }

        if (property == templateOwnerPropertyID && TemplateOwner is {} owner)
        {
            relation = Relation.TemplateOwner;
            target = owner;

            return true;
        }

        return base.TryGetRelationHeldBy(property, out relation, out target);
    }

    /// <summary>
    ///     Adds the template owner. The template that creates a visual can reach the owner through a captured reference,
    ///     and the owner does not change while the visual is attached.
    /// </summary>
    /// <param name="targets">The targets to add to.</param>
    internal override void AddFixedRelationTargets(ref RelationTargets targets)
    {
        if (TemplateOwner is {} owner)
            targets.Add(Relation.TemplateOwner, owner);
    }

    /// <inheritdoc />
    internal override void CollectDependingHosts(PooledList<(PropertyHost Host, Relation Relation)> hosts)
    {
        foreach (Visual child in children)
            hosts.Add((child, Relation.Parent));

        if (IsAnchor && TemplateOwner is {} owner && ReferenceEquals(owner.Visualization, this))
            hosts.Add((owner, Relation.Visualization));
    }

    /// <inheritdoc />
    internal override void OnPropertyChanged(PropertyID propertyID)
    {
        if (TypeMetadata.GetProperty(propertyID) is IVisualProperty property)
            Invalidate(property.Invalidation);
    }

    private void Invalidate(Invalidation invalidation)
    {
        switch (invalidation)
        {
            case Invalidation.Measure:
                InvalidateMeasure();
                break;
            case Invalidation.Arrange:
                InvalidateArrange();
                break;
            case Invalidation.Render:
                InvalidateRender();
                break;

            case Invalidation.None:
            default:
                break;
        }
    }

    /// <summary>
    ///     Whether this visual is attached to the visual root.
    /// </summary>
    [MemberNotNullWhen(returnValue: true, nameof(TemplateOwner))]
    protected Boolean IsAttached { get; private set; }

    /// <summary>
    ///     Whether this visual is the root visual of the tree.
    /// </summary>
    private protected Boolean IsRoot { get; set; }

    /// <summary>
    ///     Sets this visual as the root of a tree.
    ///     May only be called by the code within <see cref="Control" />.
    /// </summary>
    /// <param name="uiRenderer">The renderer to use for this visual and its subtree.</param>
    internal void SetAsRoot(IRenderer uiRenderer)
    {
        renderer = uiRenderer;

        IsRoot = true;

        if (!IsAnchor)
            throw Exceptions.InvalidOperation("Only the anchor of a control template can be set as root.");

        Attach(TemplateOwner);
    }

    /// <summary>
    ///     Unsets this visual as the root of a tree, if it is a root.
    ///     May only be called by the code within <see cref="Control" />.
    /// </summary>
    internal void UnsetAsRoot()
    {
        renderer = null;

        IsRoot = false;

        Detach(isReparenting: false);
    }

    /// <summary>
    ///     Sets this visual as the anchor of a control template.
    /// </summary>
    /// <param name="control">The template owner control.</param>
    internal void SetAsAnchor(Control control)
    {
        IsAnchor = true;
        TemplateOwner = control;
    }

    /// <summary>
    ///     Unsets this visual as the anchor of a control template, if it is an anchor.
    /// </summary>
    internal void UnsetAsAnchor()
    {
        IsAnchor = false;

        if (!IsAttached)
            TemplateOwner = null;
    }

    /// <summary>
    ///     The control owning the template this visual is part of, or <see langword="null" /> if this visual is not part of a
    ///     control template.
    /// </summary>
    public partial Control? TemplateOwner { get; private protected set; }

    /// <summary>
    ///     Whether this visual is the anchor of a control template, i.e. the first visual in the template.
    /// </summary>
    [MemberNotNullWhen(returnValue: true, nameof(TemplateOwner))]
    public partial Boolean IsAnchor { get; private protected set; }

    private readonly List<Visual> children = [];

    /// <summary>
    ///     The parent of this visual.
    /// </summary>
    public partial Visual? Parent { get; private set; }

    /// <summary>
    ///     The children of this visual.
    /// </summary>
    public IReadOnlyList<Visual> Children => children;

    /// <summary>
    ///     Sets the child of this visual.
    ///     Replaces any existing children.
    /// </summary>
    /// <param name="child">
    ///     The child to set. Will be removed from its previous parent if any.
    ///     If <see langword="null" />, all existing children will be removed.
    /// </param>
    protected void SetChild(Visual? child)
    {
        if (child?.Parent == this && children.Count == 1) return;

        child?.Parent?.RemoveChild(child, isReparenting: true);

        if (children.Count > 0)
        {
            using PooledList<Visual> oldChildren = PooledList<Visual>.Rent(children.Count);
            oldChildren.AddRange(children);
            children.Clear();

            foreach (Visual oldChild in oldChildren)
            {
                oldChild.Parent = null;

                HandleChildRemoved(oldChild);
                oldChild.Detach(isReparenting: false);
            }
        }

        if (child == null) return;

        children.Add(child);
        child.Parent = this;

        if (IsAttached)
            child.Attach(TemplateOwner);

        HandleChildAdded(child);
    }

    /// <summary>
    ///     Adds a child to this visual.
    /// </summary>
    /// <param name="child">The child to add. Will be removed from its previous parent if any.</param>
    protected void AddChild(Visual child)
    {
        InsertChild(children.Count, child);
    }

    /// <summary>
    ///     Inserts a child into this visual at the specified index.
    ///     If the specified child is already a child of this visual, nothing happens.
    /// </summary>
    /// <param name="index">The index at which to insert the child.</param>
    /// <param name="child">The child to insert. It is removed from its previous parent, if any.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <paramref name="index" /> is negative or greater than the
    ///     number of children.
    /// </exception>
    protected void InsertChild(Int32 index, Visual child)
    {
        if (child.Parent == this) return;

        if (index < 0 || index > children.Count)
            throw Exceptions.ArgumentOutOfRange(nameof(index), index);

        child.Parent?.RemoveChild(child, isReparenting: true);

        children.Insert(index, child);
        child.Parent = this;

        if (IsAttached)
            child.Attach(TemplateOwner);

        HandleChildAdded(child);
    }

    /// <summary>
    ///     Replaces a child of this visual with another visual at the same position.
    ///     If the old child is not a child of this visual, or the new child already is, nothing happens.
    /// </summary>
    /// <param name="oldChild">The child to replace.</param>
    /// <param name="newChild">The visual to put in its place. It is removed from its previous parent, if any.</param>
    protected void ReplaceChild(Visual oldChild, Visual newChild)
    {
        if (oldChild.Parent != this || newChild.Parent == this) return;

        Int32 index = children.IndexOf(oldChild);

        RemoveChildAt(index, isReparenting: false);
        InsertChild(index, newChild);
    }

    /// <summary>
    ///     Removes a child from this visual.
    ///     If the specified child is not a child of this visual, nothing happens.
    /// </summary>
    /// <param name="child">The child to remove.</param>
    protected void RemoveChild(Visual child)
    {
        RemoveChild(child, isReparenting: false);
    }

    /// <summary>
    ///     Removes a child visual from this visual, optionally preserving resources for reparenting.
    /// </summary>
    /// <param name="child">The child visual to remove.</param>
    /// <param name="isReparenting">Whether the child is being removed as part of reparenting.</param>
    private void RemoveChild(Visual child, Boolean isReparenting)
    {
        if (child.Parent != this) return;

        Int32 index = children.IndexOf(child);
        if (index < 0) return;

        RemoveChildAt(index, isReparenting);
    }

    private void RemoveChildAt(Int32 index, Boolean isReparenting)
    {
        Visual child = children[index];

        children.RemoveAt(index);
        child.Parent = null;

        HandleChildRemoved(child);
        child.Detach(isReparenting);
    }

    /// <summary>
    ///     Handles common operations that should happen whenever a child visual is added.
    /// </summary>
    /// <param name="child">The child visual that was added.</param>
    private void HandleChildAdded(Visual child)
    {
        child.UpdateDrawDebugOutlinesEffectiveValue();

        InvalidateMeasure();
        OnChildAdded(child);
    }

    /// <summary>
    ///     Handles common operations that should happen whenever a child visual is removed.
    /// </summary>
    /// <param name="child">The child visual that was removed.</param>
    private void HandleChildRemoved(Visual child)
    {
        child.UpdateDrawDebugOutlinesEffectiveValue();

        InvalidateMeasure();
        OnChildRemoved(child);
    }

    /// <summary>
    ///     Called after a child visual has been added to this visual.
    /// </summary>
    /// <param name="child">The child visual that was added.</param>
    private protected virtual void OnChildAdded(Visual child) {}

    /// <summary>
    ///     Called after a child visual has been removed from this visual.
    /// </summary>
    /// <param name="child">The child visual that was removed.</param>
    private protected virtual void OnChildRemoved(Visual child) {}

    /// <summary>
    ///     Attaches this visual and its subtree to a template owner.
    /// </summary>
    /// <param name="newOwner">The control that owns the template for this visual subtree.</param>
    private void Attach(Control newOwner)
    {
        if (IsAttached) return;
        IsAttached = true;

        if (IsAnchor)
            newOwner = TemplateOwner;

        TemplateOwner = newOwner;
        renderer ??= Parent?.renderer;

        ActivateProperties();

        OnAttach();
        AttachedToRoot?.Invoke(this, EventArgs.Empty);

        foreach (Visual child in children)
        {
            child.Attach(newOwner);
        }
    }

    /// <summary>
    ///     Called when the visual is attached to a tree with a root visual.
    ///     Note that for example giving this visual a parent does not necessarily
    ///     attach it to a root visual, as the parent itself may not be attached to a root.
    /// </summary>
    public virtual void OnAttach() {}

    /// <summary>
    ///     Invoked when this visual is attached to a tree with a root visual.
    /// </summary>
    public event EventHandler? AttachedToRoot;

    /// <summary>
    ///     Detaches this visual and its subtree from the current template owner.
    /// </summary>
    /// <param name="isReparenting">Whether detaching happens as part of reparenting.</param>
    private void Detach(Boolean isReparenting)
    {
        if (!IsAttached) return;
        IsAttached = IsRoot;
        if (IsAttached) return;

        DeactivateProperties();

        OnDetach(isReparenting);
        DetachedFromRoot?.Invoke(this, EventArgs.Empty);

        if (!IsAnchor)
            TemplateOwner = null;

        renderer = null;

        foreach (Visual child in children)
        {
            child.Detach(isReparenting);
        }
    }

    /// <summary>
    ///     Called when the visual is detached from a tree with a root visual.
    ///     Note that being detached in most cases does not mean losing the parent,
    ///     as it may simply be that the parent or one of its ancestors was detached.
    /// </summary>
    /// <remarks>
    ///     Generally, disposable resources must be disposed when being detached,
    ///     unless the visual is being reparented.
    /// </remarks>
    /// <param name="isReparenting">
    ///     Indicates whether the visual is being detached because it is being reparented.
    /// </param>
    public virtual void OnDetach(Boolean isReparenting) {}

    /// <summary>
    ///     Invoked when this visual is detached from a tree with a root visual.
    /// </summary>
    public event EventHandler? DetachedFromRoot;

    /// <summary>
    ///     Gets the child visual after the specified child visual, or <see langword="null" /> if no such child exists.
    /// </summary>
    /// <param name="child">
    ///     The child visual to get the next sibling of. If this is not a child of this visual, the result is
    ///     also <see langword="null" />.
    /// </param>
    /// <returns>The child visual after the specified child visual, or <see langword="null" /> if no such child exists.</returns>
    public Visual? GetChildAfter(Visual child)
    {
        Int32 index = children.IndexOf(child);
        if (index == -1 || index == children.Count - 1) return null;
        return children[index + 1];
    }

    /// <summary>
    ///     Gets the child visual before the specified child visual, or <see langword="null" /> if no such child exists.
    /// </summary>
    /// <param name="child">
    ///     The child visual to get the previous sibling of. If this is not a child of this visual, the result
    ///     is also <see langword="null" />.
    /// </param>
    /// <returns>The child visual before the specified child visual, or <see langword="null" /> if no such child exists.</returns>
    public Visual? GetChildBefore(Visual child)
    {
        Int32 index = children.IndexOf(child);
        if (index <= 0) return null;
        return children[index - 1];
    }

    #endregion HIERARCHY

    #region LAYOUTING

    private Size MinimumSize => new(MinimumWidth.Value, MinimumHeight.Value);
    private Size MaximumSize => new(MaximumWidth.Value, MaximumHeight.Value);

    private Boolean isMeasureValid;
    private Boolean isArrangeValid;

    /// <summary>
    ///     The size this visual measured itself to be during the last measure pass, including its margins.
    ///     This represents the total space this visual requires for layout, i.e. the minimum area that
    ///     must be reserved by its parent so it can render itself properly.
    /// </summary>
    public Size MeasuredSize { get; private set; } = Size.Empty;

    /// <summary>
    ///     Whether the parent of this visual has excluded it from the arranged layout.
    /// </summary>
    public partial Boolean IsExcluded { get; private set; }

    private Size lastAvailableSize = Size.Empty;

    /// <summary>
    ///     The bounds of this visual, excluding margins, relative to the parent visual.
    ///     This means that the bounds are in the coordinate system of the parent.
    /// </summary>
    public Rectangle Bounds { get; private set; }

    /// <summary>
    ///     The bounds with negative offset applied, zeroing them to (0,0).
    ///     This means that these bounds are in the local coordinate system.
    ///     Use these for rendering.
    /// </summary>
    protected internal Rectangle LocalBounds => new(Point.Empty, Bounds.Size);

    private Rectangle lastFinalRectangle = Rectangle.Empty;

    /// <summary>
    ///     Offset from this visual to the root visual.
    ///     Applying this to a root position transforms it into the child coordinate space of this visual, not the local
    ///     coordinate space.
    /// </summary>
    private Point offsetToRoot = Point.Empty;

    /// <summary>
    ///     Measures the desired size of this visual given the available size.
    /// </summary>
    /// <param name="availableSize">The available size. The visual does not have to use all of this size.</param>
    /// <returns>The desired size required by this visual, might be larger than the available size.</returns>
    public Size Measure(Size availableSize)
    {
        if (isMeasureValid && lastAvailableSize == availableSize)
            return MeasuredSize;

        lastAvailableSize = availableSize;

        if (Visibility.Value.IsLayouted)
        {
            Size usableSize = availableSize - Margin.Value;

            usableSize = Size.MaxComponents(Size.Empty, usableSize);

            Size measuredSize = OnMeasure(usableSize);

            measuredSize = Size.ClampComponents(measuredSize, MinimumSize, MaximumSize);

            MeasuredSize = measuredSize + Margin.Value;
        }
        else
        {
            MeasuredSize = Size.Empty;
        }

        isMeasureValid = true;
        isArrangeValid = false;

        return MeasuredSize;
    }

    /// <summary>
    ///     Override to define custom measuring logic. See <see cref="Measure(Size)" />.
    ///     If you override this, you will likely need to override <see cref="OnArrange(Rectangle)" /> as well and vice versa.
    /// </summary>
    /// <param name="availableSize">The available size. The visual does not have to use all of this size.</param>
    /// <returns>
    ///     The desired size required by this visual, might be larger than the available size.
    ///     Must never return an infinite size.
    /// </returns>
    public virtual Size OnMeasure(Size availableSize)
    {
        if (children.Count == 0)
            return Size.Empty;

        Size usableSize = availableSize;

        usableSize -= Padding.Value;

        Size desiredSize = Size.Empty;

        foreach (Visual child in children)
        {
            Size childDesiredSize = child.Measure(usableSize);

            desiredSize = new Size
            {
                Width = Math.Max(desiredSize.Width, childDesiredSize.Width),
                Height = Math.Max(desiredSize.Height, childDesiredSize.Height)
            };
        }

        desiredSize += Padding.Value;

        return desiredSize;
    }

    /// <summary>
    ///     Arranges this visual within the given final rectangle.
    ///     This will set the <see cref="Bounds" /> of this visual and include the visual in the layout.
    ///     As such, this is the counterpart to <see cref="Exclude()" />.
    /// </summary>
    /// <param name="finalRectangle">
    ///     The final rectangle to arrange this visual in, in the coordinate space of the parent
    ///     visual.
    /// </param>
    public void Arrange(Rectangle finalRectangle)
    {
        if (isArrangeValid && lastFinalRectangle == finalRectangle && !IsExcluded)
            return;

        lastFinalRectangle = finalRectangle;

        IsExcluded = false;

        if (!isMeasureValid)
            Measure(finalRectangle.Size);

        finalRectangle -= Margin.Value;

        if (!Visibility.Value.IsLayouted)
        {
            SetBounds(Rectangle.Empty);
        }
        else if (finalRectangle.IsEmpty)
        {
            ArrangeEmpty();
        }
        else
        {
            Size finalSize = finalRectangle.Size;

            if (HorizontalAlignment.Value != GUI.HorizontalAlignment.Stretch)
                finalSize = finalSize with {Width = Math.Min(finalRectangle.Width, MeasuredSize.Width - Margin.Value.Width)};

            if (VerticalAlignment.Value != GUI.VerticalAlignment.Stretch)
                finalSize = finalSize with {Height = Math.Min(finalRectangle.Height, MeasuredSize.Height - Margin.Value.Height)};

            finalSize = Size.ClampComponents(finalSize, MinimumSize, MaximumSize);

            Single offsetX;
            Single offsetY;

            if (HorizontalAlignment.Value == GUI.HorizontalAlignment.Center)
                offsetX = (finalRectangle.Width - finalSize.Width) / 2;
            else if (HorizontalAlignment.Value == GUI.HorizontalAlignment.Right)
                offsetX = finalRectangle.Width - finalSize.Width;
            else
                offsetX = 0;

            if (VerticalAlignment.Value == GUI.VerticalAlignment.Center)
                offsetY = (finalRectangle.Height - finalSize.Height) / 2;
            else if (VerticalAlignment.Value == GUI.VerticalAlignment.Bottom)
                offsetY = finalRectangle.Height - finalSize.Height;
            else
                offsetY = 0;

            finalRectangle = finalRectangle.Moved(offsetX, offsetY) with {Size = finalSize};

            if (finalRectangle.IsEmpty)
            {
                ArrangeEmpty();
            }
            else
            {
                SetBounds(finalRectangle);

                OnArrange(new Rectangle(Point.Empty, finalSize));
            }
        }

        // SetBounds might invalidate something, so we set everything to valid again.

        isArrangeValid = true;
        isMeasureValid = true;
    }

    private void ArrangeEmpty()
    {
        SetBounds(Rectangle.Empty);

        foreach (Visual child in children)
            child.Arrange(Rectangle.Empty);
    }

    /// <summary>
    ///     Exclude a control from the layout, which means it has not been positioned anywhere.
    ///     All children of the control will also be excluded.
    ///     This is a counterpart to <see cref="Arrange(Rectangle)" />; parents should call either one during their arrangement
    ///     pass.
    /// </summary>
    public void Exclude()
    {
        SetBounds(Rectangle.Empty);

        IsExcluded = true;

        foreach (Visual child in children)
            child.Exclude();

        isArrangeValid = true;
        isMeasureValid = true;
    }

    /// <summary>
    ///     Override to define custom arranging logic. See <see cref="Arrange(Rectangle)" />.
    ///     If you have overridden <see cref="OnMeasure(Size)" />, you will likely need to override this as well and vice
    ///     versa.
    /// </summary>
    /// <param name="finalRectangle">The final rectangle to arrange this visual in, in the coordinate space of this visual.</param>
    public virtual void OnArrange(Rectangle finalRectangle)
    {
        if (children.Count == 0)
            return;

        finalRectangle -= Padding.Value;

        if (finalRectangle.IsEmpty)
            return;

        foreach (Visual child in children)
            child.Arrange(finalRectangle);
    }

    /// <summary>
    ///     Invalidates the measurement of this visual, causing a re-measure and re-arrange.
    /// </summary>
    public void InvalidateMeasure()
    {
        if (!isMeasureValid) return;

        isMeasureValid = false;
        isArrangeValid = false;

        Parent?.InvalidateMeasure();
    }

    /// <summary>
    ///     Invalidates the arrangement of this visual, causing a re-arrange.
    /// </summary>
    public void InvalidateArrange()
    {
        if (!isArrangeValid) return;

        isArrangeValid = false;

        Parent?.InvalidateArrange();
    }

    /// <summary>
    ///     Sets the size of the visual.
    /// </summary>
    /// <param name="size">New size.</param>
    /// <returns><see langword="true" /> if bounds changed; otherwise, <see langword="false" />.</returns>
    /// <remarks>Bounds are reset after the next layout pass.</remarks>
    public Boolean SetSize(Size size)
    {
        return SetBounds(Bounds with {Size = size});
    }

    /// <summary>
    ///     Sets the visual bounds, relative to the parent visual.
    /// </summary>
    /// <param name="newBounds">New bounds.</param>
    /// <returns><see langword="true" /> if bounds changed; otherwise, <see langword="false" />.</returns>
    /// <remarks>Bounds are reset after the next layout pass.</remarks>
    public virtual Boolean SetBounds(Rectangle newBounds)
    {
        if (Bounds == newBounds) return false;

        Rectangle oldBounds = Bounds;
        Bounds = newBounds;

        UpdateOffsetToRoot();

        OnBoundsChanged(oldBounds, newBounds);

        InvalidateRender();

        return true;
    }

    /// <summary>
    ///     Called when the bounds of this visual have changed.
    /// </summary>
    /// <param name="oldBounds">The old bounds.</param>
    /// <param name="newBounds">The new bounds.</param>
    public virtual void OnBoundsChanged(Rectangle oldBounds, Rectangle newBounds) {}

    private void UpdateOffsetToRoot()
    {
        Point newOffset = Parent != null
            ? new Point(Parent.offsetToRoot.X + Bounds.X, Parent.offsetToRoot.Y + Bounds.Y)
            : Bounds.Location;

        if (offsetToRoot == newOffset) return;

        offsetToRoot = newOffset;

        foreach (Visual child in children)
            child.UpdateOffsetToRoot();
    }

    /// <summary>
    ///     Transforms a point from the local coordinate space of this visual to the coordinate space of the root visual.
    /// </summary>
    /// <param name="localPoint">The point in the local coordinate space of this visual.</param>
    /// <returns>The point transformed to the coordinate space of the root visual.</returns>
    public Point LocalPointToRoot(Point localPoint)
    {
        return new Point(localPoint.X + offsetToRoot.X, localPoint.Y + offsetToRoot.Y);
    }

    /// <summary>
    ///     Transforms a point from the coordinate space of the root visual to the local coordinate space of this visual.
    /// </summary>
    /// <param name="rootPoint">The point in the coordinate space of the root visual.</param>
    /// <returns>The point transformed to the local coordinate space of this visual.</returns>
    public Point RootPointToLocal(Point rootPoint)
    {
        return new Point(rootPoint.X - offsetToRoot.X, rootPoint.Y - offsetToRoot.Y);
    }

    #endregion LAYOUTING

    #region RENDERING

    private IRenderer? renderer;

    private Boolean isRenderValid;

    /// <summary>
    ///     Whether this visual and its subtree are valid in any way that they could be valid or invalid.
    /// </summary>
    protected Boolean IsTreeValid => isMeasureValid && isArrangeValid && isRenderValid;

    /// <summary>
    ///     Renders this visual using the specified renderer.
    ///     For custom rendering, generally override <see cref="OnRender()" /> instead of this method, as this method handles
    ///     important setup and teardown logic.
    /// </summary>
    /// <param name="clip">The intersected rendering clip in root coordinate space.</param>
    public virtual void Render(Rectangle clip)
    {
        if (renderer == null) return;

        PrepareRender();

        if (!Visibility.Value.IsVisible)
            return;

        clip = Rectangle.Intersect(clip, new Rectangle(LocalPointToRoot(Point.Empty), Bounds.Size));

        if (!clip.IsEmpty)
        {
            using (renderer.Push(Bounds.Location, LocalBounds, Opacity.Value))
            {
                OnRender();

                foreach (Visual child in children)
                    child.Render(clip);
            }
        }

        isRenderValid = true;

        if (drawDebugOutlinesEffective)
            DoDrawDebugOutlines();
    }

    /// <summary>
    ///     Ensures measure and arrange are valid before rendering this visual.
    /// </summary>
    private void PrepareRender()
    {
        // Generally, measure and arrange bubble up to the root, which means the measure and arrange
        // is performed at most once for the entire visual tree.
        // However, layout boundaries would prevent bubbling up beyond them, so they must also ensure
        // that measure and arrange are valid before rendering.

        if (!isMeasureValid)
            Measure(Bounds.Size);

        if (!isArrangeValid)
            Arrange(Bounds);
    }

    private void DoDrawDebugOutlines()
    {
        Debug.Assert(renderer != null);

        Thickness margin = Margin.Value;
        Thickness padding = Padding.Value;

        if (margin != Thickness.Zero)
            renderer.DrawLinedRectangle(Bounds + margin, Brush.DebugMargin);

        renderer.DrawLinedRectangle(Bounds, Brush.DebugBounds);

        if (padding != Thickness.Zero)
            renderer.DrawLinedRectangle(Bounds - padding, Brush.DebugPadding);
    }

    /// <summary>
    ///     Gets the renderer to render this visual with.
    ///     Is guaranteed to be non-null in <see cref="OnRender" /> and when attached.
    /// </summary>
    protected IRenderer Renderer => renderer ?? throw Exceptions.InvalidOperation("The renderer is only available while the visual is attached.");

    /// <summary>
    ///     Called when this visual should render itself.
    ///     Override this to implement custom rendering logic.
    /// </summary>
    protected virtual void OnRender()
    {
        Renderer.DrawFilledRectangle(LocalBounds, Background.Value);
    }

    /// <summary>
    ///     Invalidates the rendering of this visual, causing a re-render.
    /// </summary>
    public void InvalidateRender()
    {
        if (!isRenderValid) return;
        isRenderValid = false;

        Parent?.InvalidateRender();
    }

    #endregion RENDERING

    #region INPUT

    /// <summary>
    ///     Whether the pointer (mouse) is currently hovering over this visual.
    /// </summary>
    public partial Boolean IsHovered { get; private protected set; }

    /// <summary>
    ///     Whether this visual currently has keyboard focus.
    /// </summary>
    public partial Boolean IsKeyboardFocused { get; private protected set; }

    /// <summary>
    ///     Whether this visual currently has pointer (mouse) focus.
    /// </summary>
    public partial Boolean IsPointerFocused { get; private protected set; }

    /// <summary>
    ///     Handles an input event that is tunneling.
    /// </summary>
    /// <param name="inputEvent">The input event.</param>
    internal void HandleInputPreview(InputEvent inputEvent)
    {
        OnInputPreview(inputEvent);

        if (IsAnchor)
            TemplateOwner?.OnInputPreview(inputEvent);
    }

    /// <summary>
    ///     Called when an input event tunnels down the visual tree towards the target visual.
    ///     Use this to intercept input events before they reach the target visual.
    /// </summary>
    /// <param name="inputEvent">The input event.</param>
    public virtual void OnInputPreview(InputEvent inputEvent) {}

    /// <summary>
    ///     Handles an input event that is bubbling.
    /// </summary>
    /// <param name="inputEvent">The input event.</param>
    internal void HandleInput(InputEvent inputEvent)
    {
        OnInput(inputEvent);

        if (IsAnchor)
            TemplateOwner?.OnInput(inputEvent);
    }

    /// <summary>
    ///     Called when an input event bubbles up the visual tree from the target visual.
    ///     Use this to handle inputs.
    /// </summary>
    /// <param name="inputEvent">The input event.</param>
    public virtual void OnInput(InputEvent inputEvent) {}

    internal void HandlePointerEnter()
    {
        IsHovered = true;

        OnPointerEnter();
    }

    /// <summary>
    ///     Called when the pointer enters the bounds of this visual.
    /// </summary>
    public virtual void OnPointerEnter() {}

    internal void HandlePointerLeave()
    {
        IsHovered = false;

        OnPointerLeave();
    }

    /// <summary>
    ///     Called when the pointer leaves the bounds of this visual.
    /// </summary>
    public virtual void OnPointerLeave() {}

    internal void HandleKeyboardFocusGained()
    {
        IsKeyboardFocused = true;
    }

    internal void HandleKeyboardFocusLost()
    {
        IsKeyboardFocused = false;
    }

    internal void HandlePointerFocusGained()
    {
        IsPointerFocused = true;
    }

    internal void HandlePointerFocusLost()
    {
        IsPointerFocused = false;
    }

    #endregion INPUT

    #region DEBUG

    private Boolean drawDebugOutlinesLocal;
    private Boolean drawDebugOutlinesEffective;

    /// <summary>
    ///     Whether this visual should render debug outlines.
    ///     The value is inherited downwards the visual tree, i.e. if this is set to <see langword="true" />, all descendants
    ///     of this visual will also render debug outlines.
    /// </summary>
    internal Boolean DrawDebugOutlines
    {
        get => drawDebugOutlinesEffective;
        set
        {
            if (drawDebugOutlinesLocal == value) return;

            drawDebugOutlinesLocal = value;
            UpdateDrawDebugOutlinesEffectiveValue();
        }
    }

    /// <summary>
    ///     Updates the effective debug-outline flag and propagates to children if needed.
    /// </summary>
    private void UpdateDrawDebugOutlinesEffectiveValue()
    {
        Boolean newValue = drawDebugOutlinesLocal || Parent?.drawDebugOutlinesEffective == true;
        if (drawDebugOutlinesEffective == newValue) return;

        drawDebugOutlinesEffective = newValue;

        InvalidateRender();

        foreach (Visual child in children)
        {
            child.UpdateDrawDebugOutlinesEffectiveValue();
        }
    }

    #endregion DEBUG

    #region PROPERTIES

    /// <summary>
    ///     The minimum width of this visual.
    /// </summary>
    protected static readonly VisualProperty<Single, Visual> MinimumWidthProperty = VisualProperty.Declare<Single, Visual>(
        nameof(MinimumWidth),
        static self => self is {IsAnchor: true} ? self.TemplateOwner.MinimumWidth.Value : 1.0f,
        Invalidation.Measure);

    /// <summary>
    ///     The minimum height of this visual.
    /// </summary>
    protected static readonly VisualProperty<Single, Visual> MinimumHeightProperty = VisualProperty.Declare<Single, Visual>(
        nameof(MinimumHeight),
        static self => self is {IsAnchor: true} ? self.TemplateOwner.MinimumHeight.Value : 1.0f,
        Invalidation.Measure);

    /// <summary>
    ///     The maximum width of this visual.
    /// </summary>
    protected static readonly VisualProperty<Single, Visual> MaximumWidthProperty = VisualProperty.Declare<Single, Visual>(
        nameof(MaximumWidth),
        static self => self is {IsAnchor: true} ? self.TemplateOwner.MaximumWidth.Value : Single.PositiveInfinity,
        Invalidation.Measure);

    /// <summary>
    ///     The maximum height of this visual.
    /// </summary>
    protected static readonly VisualProperty<Single, Visual> MaximumHeightProperty = VisualProperty.Declare<Single, Visual>(
        nameof(MaximumHeight),
        static self => self is {IsAnchor: true} ? self.TemplateOwner.MaximumHeight.Value : Single.PositiveInfinity,
        Invalidation.Measure);

    /// <summary>
    ///     The outer margin around this visual.
    /// </summary>
    protected static readonly VisualProperty<Thickness, Visual> MarginProperty = VisualProperty.Declare<Thickness, Visual>(
        nameof(Margin),
        static self => self is {IsAnchor: true} ? self.TemplateOwner.Margin.Value : Thickness.Zero,
        Invalidation.Measure);

    /// <summary>
    ///     The inner padding between the bounds of this visual and its content.
    /// </summary>
    protected static readonly VisualProperty<Thickness, Visual> PaddingProperty = VisualProperty.Declare<Thickness, Visual>(
        nameof(Padding),
        static self => self is {IsAnchor: true} ? self.TemplateOwner.Padding.Value : Thickness.Zero,
        Invalidation.Measure);

    /// <summary>
    ///     The horizontal alignment of this visual within its layout slot.
    /// </summary>
    protected static readonly VisualProperty<HorizontalAlignment, Visual> HorizontalAlignmentProperty = VisualProperty.Declare<HorizontalAlignment, Visual>(
        nameof(HorizontalAlignment),
        static self => self is {IsAnchor: true} ? self.TemplateOwner.HorizontalAlignment.Value : GUI.HorizontalAlignment.Stretch,
        Invalidation.Arrange);

    /// <summary>
    ///     The vertical alignment of this visual within its layout slot.
    /// </summary>
    protected static readonly VisualProperty<VerticalAlignment, Visual> VerticalAlignmentProperty = VisualProperty.Declare<VerticalAlignment, Visual>(
        nameof(VerticalAlignment),
        static self => self is {IsAnchor: true} ? self.TemplateOwner.VerticalAlignment.Value : GUI.VerticalAlignment.Stretch,
        Invalidation.Arrange);

    /// <summary>
    ///     The brush used to draw the background of this visual.
    /// </summary>
    protected static readonly VisualProperty<Brush, Visual> BackgroundProperty = VisualProperty.Declare<Brush, Visual>(
        nameof(Background),
        static self => self is {IsAnchor: true} ? self.TemplateOwner.Background.Value : Brush.Transparent,
        Invalidation.Render);

    /// <summary>
    ///     The opacity of this visual, where 0.0 is completely transparent and 1.0 is fully opaque.
    /// </summary>
    protected static readonly VisualProperty<Single, Visual> OpacityProperty = VisualProperty.Declare<Single, Visual>(
        nameof(Opacity),
        static self => self is {IsAnchor: true} ? self.TemplateOwner.Opacity.Value : 1.0f,
        Invalidation.Render);

    /// <summary>
    ///     Whether this visual allows keyboard focus and tab navigation.
    /// </summary>
    protected static readonly VisualProperty<Boolean, Visual> IsNavigableProperty = VisualProperty.Declare<Boolean, Visual>(
        nameof(IsNavigable),
        static self => self is {IsAnchor: true, TemplateOwner.IsNavigable.Value: true});

    /// <summary>
    ///     The visibility of this visual.
    /// </summary>
    protected static readonly VisualProperty<Visibility, Visual> VisibilityProperty = VisualProperty.Declare<Visibility, Visual>(
        nameof(Visibility),
        static self => self.TemplateOwner?.Visibility.Value ?? GUI.Visibility.Visible,
        Invalidation.Measure);

    /// <summary>
    ///     The enablement of this visual.
    /// </summary>
    protected static readonly VisualProperty<Enablement, Visual> EnablementProperty = VisualProperty.Declare<Enablement, Visual>(
        nameof(Enablement),
        static self => self.TemplateOwner?.Enablement.Value ?? GUI.Enablement.Enabled);

    #endregion PROPERTIES
}
