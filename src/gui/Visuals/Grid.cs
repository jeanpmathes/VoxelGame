// <copyright file="Grid.cs" company="VoxelGame">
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
using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Utilities;

namespace VoxelGame.GUI.Visuals;

/// <summary>
///     A grid layout arranges its children according to the defined <see cref="Length" />s of the rows and columns.
/// </summary>
/// <remarks>
///     Each row and column, which are both a kind of sections, is sized in one of three ways.
///     A fixed section has the size its length gives.
///     A section sized by content has the size of its largest child.
///     A leftover section receives a share of the size that the other sections leave, in proportion to its weight.
///     The way a section is sized depends on its length and on whether the available size of its axis is finite.
///     <list type="table">
///         <listheader>
///             <term>Length</term>
///             <description>Finite available size</description>
///             <description>Infinite available size</description>
///         </listheader>
///         <item>
///             <term><see cref="Length.Absolute(float)" /></term>
///             <description>Fixed.</description>
///             <description>Fixed.</description>
///         </item>
///         <item>
///             <term><see cref="Length.Percentage(float)" /></term>
///             <description>Fixed.</description>
///             <description>Sized by content.</description>
///         </item>
///         <item>
///             <term><see cref="Length.Auto" /></term>
///             <description>Sized by content.</description>
///             <description>Sized by content.</description>
///         </item>
///         <item>
///             <term><see cref="Length.Relative(float)" /></term>
///             <description>Leftover.</description>
///             <description>Sized by content.</description>
///         </item>
///     </list>
/// </remarks>
/// <seealso cref="Controls.Grid" />
[GenerateHostedPropertyAccessors]
public partial class Grid : Layout
{
    private readonly Axis columns;
    private readonly Axis rows;

    /// <summary>
    ///     Initializes a new instance of the <see cref="Grid" /> class.
    /// </summary>
    public Grid()
    {
        columns = new Axis(() => Columns.Value);
        rows = new Axis(() => Rows.Value);
    }

    /// <inheritdoc />
    public override Size OnMeasure(Size availableSize)
    {
        Size usableSize = Size.MaxComponents(Size.Empty, availableSize - Padding.Value);

        columns.BeginMeasure(usableSize.Width, ColumnSpacing.Value);
        rows.BeginMeasure(usableSize.Height, RowSpacing.Value);

        MeasureCellsThatAreFixedSizedOrByContent();
        MeasureCellsInByContentColumnsAndLeftoverRows();

        columns.ShareLeftoverAndFinalizeSizes();

        MeasureCellsInLeftoverColumnsAndFixedSizedOrByContentRows();

        rows.ShareLeftoverAndFinalizeSizes();

        MeasureCellsInLeftoverRows();

        return new Size(columns.GetTotalSize(), rows.GetTotalSize()) + Padding.Value;
    }

    private void MeasureCellsThatAreFixedSizedOrByContent()
    {
        MeasureCells(static (column, row) => column != Sizing.Leftover && row != Sizing.Leftover);
    }

    private void MeasureCellsInByContentColumnsAndLeftoverRows()
    {
        MeasureCells(static (column, row) => column == Sizing.ByContent && row == Sizing.Leftover);
    }

    private void MeasureCellsInLeftoverColumnsAndFixedSizedOrByContentRows()
    {
        MeasureCells(static (column, row) => column == Sizing.Leftover && row != Sizing.Leftover);
    }

    private void MeasureCellsInLeftoverRows()
    {
        MeasureCells(static (_, row) => row == Sizing.Leftover);
    }

    private void MeasureCells(Func<Sizing, Sizing, Boolean> isIncluded)
    {
        Int32 childIndex = 0;

        for (Int32 rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        for (Int32 columnIndex = 0; columnIndex < columns.Count; columnIndex++)
        {
            if (childIndex == Children.Count)
                return;

            Visual child = Children[childIndex++];

            if (!isIncluded(columns.GetSizing(columnIndex), rows.GetSizing(rowIndex)))
                continue;

            Size childSize = child.Measure(new Size(columns.GetAvailableSizeForChild(columnIndex), rows.GetAvailableSizeForChild(rowIndex)));

            columns.OnChildMeasured(columnIndex, childSize.Width);
            rows.OnChildMeasured(rowIndex, childSize.Height);
        }
    }

    /// <inheritdoc />
    public override void OnArrange(Rectangle finalRectangle)
    {
        finalRectangle -= Padding.Value;

        if (finalRectangle.IsEmpty)
        {
            Int32 cellCount = Math.Min(rows.Count * columns.Count, Children.Count);

            for (Int32 cellIndex = 0; cellIndex < cellCount; cellIndex++)
                Children[cellIndex].Arrange(Rectangle.Empty);

            ExcludeRemainingChildren(cellCount);

            return;
        }

        Int32 childIndex = 0;

        columns.BeginArrange(finalRectangle.Width);
        rows.BeginArrange(finalRectangle.Height);

        Single y = finalRectangle.Y;

        for (Int32 rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            Single height = rows.GetArrangedSize(rowIndex);
            Single x = finalRectangle.X;

            for (Int32 columnIndex = 0; columnIndex < columns.Count; columnIndex++)
            {
                if (childIndex == Children.Count)
                    return;

                Single width = columns.GetArrangedSize(columnIndex);

                Children[childIndex++].Arrange(new Rectangle(x, y, width, height));

                x += width + columns.Spacing;
            }

            y += height + rows.Spacing;
        }

        ExcludeRemainingChildren(childIndex);
    }

    private void ExcludeRemainingChildren(Int32 firstChildIndex)
    {
        for (Int32 childIndex = firstChildIndex; childIndex < Children.Count; childIndex++)
            Children[childIndex].Exclude();
    }

    private sealed class Axis(Func<IReadOnlyList<Length>> getLengths)
    {
        private readonly List<Section> sections = [];

        private Single availableSize;
        private Boolean areSizesFinal;

        private Single extraSizePerWeight;

        public Single Spacing { get; private set; }

        public Int32 Count => sections.Count;

        public void BeginMeasure(Single newAvailableSize, Single spacing)
        {
            IReadOnlyList<Length> lengths = getLengths();

            availableSize = newAvailableSize;
            Spacing = spacing;
            areSizesFinal = false;

            sections.Clear();
            sections.EnsureCapacity(lengths.Count);

            foreach (Length length in lengths)
                sections.Add(CreateSection(length));
        }

        private Section CreateSection(Length length)
        {
            if (length.IsRelative && Single.IsFinite(availableSize))
                return new Section(length, Sizing.Leftover, Size: 0f);

            if (length.GetFixedSize(availableSize) is {} fixedSize)
                return new Section(length, Sizing.Fixed, fixedSize);

            return new Section(length, Sizing.ByContent, Size: 0f);
        }

        public Sizing GetSizing(Int32 sectionIndex)
        {
            return sections[sectionIndex].Sizing;
        }

        public Single GetAvailableSizeForChild(Int32 sectionIndex)
        {
            Section section = sections[sectionIndex];

            return areSizesFinal || section.Sizing == Sizing.Fixed ? section.Size : Single.PositiveInfinity;
        }

        public void OnChildMeasured(Int32 sectionIndex, Single childSize)
        {
            Section section = sections[sectionIndex];

            if (areSizesFinal || section.Sizing != Sizing.ByContent)
                return;

            sections[sectionIndex] = section with {Size = Math.Max(section.Size, childSize)};
        }

        public void ShareLeftoverAndFinalizeSizes()
        {
            Single usedSize = GetTotalSpacing();
            Single totalWeight = 0f;

            foreach (Section section in sections)
            {
                if (section.Sizing == Sizing.Leftover)
                    totalWeight += section.Length.Value;
                else
                    usedSize += section.Size;
            }

            Single leftoverSize = Math.Max(availableSize - usedSize, val2: 0f);

            for (Int32 sectionIndex = 0; sectionIndex < sections.Count; sectionIndex++)
            {
                Section section = sections[sectionIndex];

                if (section.Sizing == Sizing.Leftover)
                    sections[sectionIndex] = section with {Size = leftoverSize * section.Length.Value / totalWeight};
            }

            areSizesFinal = true;
        }

        private Single GetTotalSpacing()
        {
            return Math.Max(sections.Count - 1, val2: 0) * Spacing;
        }

        public Single GetTotalSize()
        {
            Single totalSize = GetTotalSpacing();

            foreach (Section section in sections)
                totalSize += section.Size;

            return totalSize;
        }

        public void BeginArrange(Single finalSize)
        {
            Single totalWeight = 0f;

            foreach (Section section in sections)
            {
                if (section.Length.IsRelative)
                    totalWeight += section.Length.Value;
            }

            extraSizePerWeight = totalWeight > 0f ? (finalSize - GetTotalSize()) / totalWeight : 0f;
        }

        public Single GetArrangedSize(Int32 sectionIndex)
        {
            Section section = sections[sectionIndex];

            return section.Length.IsRelative
                ? Math.Max(section.Size + extraSizePerWeight * section.Length.Value, val2: 0f)
                : section.Size;
        }

        private readonly record struct Section(Length Length, Sizing Sizing, Single Size);
    }

    private enum Sizing
    {
        Fixed,
        ByContent,
        Leftover
    }

    #region PROPERTIES

    /// <summary>
    /// The <seealso cref="Length"/>s of the rows of the grid layout.
    /// </summary>
    protected static readonly VisualProperty<IReadOnlyList<Length>, Grid> RowsProperty = VisualProperty.Declare<IReadOnlyList<Length>, Grid>(
        nameof(Rows),
        [],
        Invalidation.Measure);

    /// <summary>
    /// The <seealso cref="Length"/>s of the columns of the grid layout.
    /// </summary>
    protected static readonly VisualProperty<IReadOnlyList<Length>, Grid> ColumnsProperty = VisualProperty.Declare<IReadOnlyList<Length>, Grid>(
        nameof(Columns),
        [],
        Invalidation.Measure);

    /// <summary>
    /// The space between adjacent rows.
    /// </summary>
    protected static readonly VisualProperty<Single, Grid> RowSpacingProperty = VisualProperty.Declare<Single, Grid>(
        nameof(RowSpacing),
        defaultValue: 0f,
        Invalidation.Measure);

    /// <summary>
    ///     The space between adjacent columns.
    /// </summary>
    protected static readonly VisualProperty<Single, Grid> ColumnSpacingProperty = VisualProperty.Declare<Single, Grid>(
        nameof(ColumnSpacing),
        defaultValue: 0f,
        Invalidation.Measure);

    #endregion PROPERTIES
}
