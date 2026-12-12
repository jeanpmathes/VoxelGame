// <copyright file="LinearLayout.cs" company="VoxelGame">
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
using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Utilities;

namespace VoxelGame.GUI.Visuals;

/// <summary>
///     A linear layout arranges its children in a single line, either horizontally or vertically.
/// </summary>
/// <seealso cref="Controls.LinearLayout" />
[GenerateHostedPropertyAccessors]
public partial class LinearLayout : Layout
{
    /// <inheritdoc />
    public override Size OnMeasure(Size availableSize)
    {
        Orientation orientation = Orientation.Value;

        Size usableSize = availableSize - Padding.Value;
        Size childAvailableSize = Size.Oriented(orientation, Single.PositiveInfinity, usableSize.Across(orientation));

        Single desiredAlong = 0;
        Single desiredAcross = 0;

        Int32 layoutedChildren = 0;

        foreach (Visual child in Children)
        {
            Size childDesiredSize = child.Measure(childAvailableSize);

            desiredAlong += childDesiredSize.Along(orientation);
            desiredAcross = Math.Max(desiredAcross, childDesiredSize.Across(orientation));

            if (child.Visibility.Value.IsLayouted)
                layoutedChildren++;
        }

        desiredAlong += Math.Max(layoutedChildren - 1, val2: 0) * Spacing.Value;

        return Size.Oriented(orientation, desiredAlong, desiredAcross) + Padding.Value;
    }

    /// <inheritdoc />
    public override void OnArrange(Rectangle finalRectangle)
    {
        Orientation orientation = Orientation.Value;

        finalRectangle -= Padding.Value;

        if (finalRectangle.IsEmpty)
            return;

        Single spacing = Spacing.Value;
        Single offset = 0;

        foreach (Visual child in Children)
        {
            Single childAlong = child.MeasuredSize.Along(orientation);

            Point childLocation = finalRectangle.Location + Size.Oriented(orientation, offset, across: 0);
            Size childSize = Size.Oriented(orientation, childAlong, finalRectangle.Size.Across(orientation));

            child.Arrange(new Rectangle(childLocation, childSize));

            if (child.Visibility.Value.IsLayouted)
                offset += childAlong + spacing;
        }
    }

    #region PROPERTIES

    /// <summary>
    ///     The orientation in which children are arranged (horizontal or vertical).
    ///     Invalidates measurement when changed.
    /// </summary>
    protected static readonly VisualProperty<Orientation, LinearLayout> OrientationProperty = VisualProperty.Declare<Orientation, LinearLayout>(
        nameof(Orientation),
        GUI.Orientation.Horizontal,
        Invalidation.Measure);

    /// <summary>
    ///     The space between adjacent children.
    ///     <see cref="Visibility.Collapsed" /> children do not add spacing.
    ///     Invalidates measurement when changed.
    /// </summary>
    protected static readonly VisualProperty<Single, LinearLayout> SpacingProperty = VisualProperty.Declare<Single, LinearLayout>(
        nameof(Spacing),
        defaultValue: 0f,
        Invalidation.Measure);

    #endregion PROPERTIES
}
