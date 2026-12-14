// <copyright file="GridBase.cs" company="VoxelGame">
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
using VoxelGame.GUI.Themes;
using VoxelGame.GUI.Utilities;
using VoxelGame.Toolkit.Observable;

namespace VoxelGame.GUI.Controls.Bases;

/// <summary>
///     Abstract base class for grid layout controls, which arrange their children along defined rows and columns.
///     To use the grid, a layout definition needs to be provided, otherwise the grid does not lay out its children.
///     A layout definition can be provided by setting <see cref="Rows" />, <see cref="RowCount" />, <see cref="Columns" /> or <see cref="ColumnCount" />.
///     If no rows are defined, auto-sized rows will be added as needed implicitly, and for columns it works in the respective way.
///     All children are then distributed across the defined rows and columns in writing order (left to right, top to bottom).
/// </summary>
/// <typeparam name="TControl">The concrete type of the control.</typeparam>
[GenerateHostedPropertyAccessors]
public abstract partial class GridBase<TControl> : LayoutBase<TControl> where TControl : GridBase<TControl>
{
    private readonly ObservableList<Row> rows = [];
    private readonly ObservableList<Column> columns = [];

    /// <summary>
    ///     The rows of the grid, which can be set to define the layout of the children, or an empty list if not set.
    ///     This takes precedence over <see cref="RowCount" />.
    /// </summary>
    public IList<Row> Rows
    {
        get => rows;
        init => rows = value as ObservableList<Row> ?? [.. value];
    }

    /// <summary>
    ///     The columns of the grid, which can be set to define the layout of the children, or an empty list if not set.
    ///     This takes precedence over <see cref="ColumnCount" />.
    /// </summary>
    public IList<Column> Columns
    {
        get => columns;
        init => columns = value as ObservableList<Column> ?? [.. value];
    }

    private static void OnSectionsChanged<TSection>(Object? sender, CollectionChangedEventArgs<TSection> args) where TSection : Section
    {
        // Because CalculateLengthsForSections enumerates the sections collection, an observer is automatically notified, and we do not have to do anything here.

        if (args.Action is CollectionChangeAction.Move or CollectionChangeAction.Reorder)
            return;

        foreach (TSection section in args.OldItems)
            section.Deactivate();

        foreach (TSection section in args.NewItems)
            section.Activate();
    }

    /// <inheritdoc />
    public override void OnAttach()
    {
        rows.CollectionChanged += OnSectionsChanged;
        columns.CollectionChanged += OnSectionsChanged;

        foreach (Row row in rows)
            row.Activate();

        foreach (Column column in columns)
            column.Activate();
    }

    /// <inheritdoc />
    public override void OnDetach(Boolean isReparenting)
    {
        rows.CollectionChanged -= OnSectionsChanged;
        columns.CollectionChanged -= OnSectionsChanged;

        foreach (Row row in rows)
            row.Deactivate();

        foreach (Column column in columns)
            column.Deactivate();
    }

    internal IReadOnlyList<Length> CalculateRowLengths()
    {
        return CalculateLengthsForSections(rows, RowCount.Value, GetDefinedSectionCount(columns, ColumnCount.Value));
    }

    internal IReadOnlyList<Length> CalculateColumnLengths()
    {
        return CalculateLengthsForSections(columns, ColumnCount.Value, GetDefinedSectionCount(rows, RowCount.Value));
    }

    private static Int32? GetDefinedSectionCount<TSection>(ObservableList<TSection> sections, Int32? explicitAutoSectionCount) where TSection : Section
    {
        return sections.Count > 0 ? sections.Count : explicitAutoSectionCount;
    }

    private List<Length> CalculateLengthsForSections<TSection>(ObservableList<TSection> sections, Int32? explicitAutoSectionCount, Int32? otherAxisSectionCount) where TSection : Section
    {
        if (sections.Count > 0)
        {
            List<Length> sectionLengths = new(sections.Count);

            foreach (TSection section in sections)
                sectionLengths.Add(section.GetLength());

            return sectionLengths;
        }

        Int32 autoSectionCount = explicitAutoSectionCount ?? 0;

        if (explicitAutoSectionCount == null && otherAxisSectionCount is > 0)
        {
            Int32 childCount = Children.Count;

            autoSectionCount = childCount == 0 ? 0 : (childCount - 1) / otherAxisSectionCount.Value + 1;
        }

        autoSectionCount = Math.Max(autoSectionCount, val2: 0);

        List<Length> autoLengths = new(autoSectionCount);

        for (Int32 sectionIndex = 0; sectionIndex < autoSectionCount; sectionIndex++)
            autoLengths.Add(Length.Auto);

        return autoLengths;
    }

    #region PROPERTIES

    /// <summary>
    ///     The number of columns in the grid, which can be set to define the layout of the children, or
    ///     <see langword="null" /> if not set.
    ///     This is essentially equivalent to adding this many <see cref="Column" />s with length <see cref="Utilities.Length.Auto" /> to <see cref="Columns" />.
    ///     If <see cref="Columns" /> is set, this property is ignored.
    /// </summary>
    protected static readonly Property<Int32?, GridBase<TControl>> ColumnCountProperty =
        Property.Declare<Int32?, GridBase<TControl>>(nameof(ColumnCount), defaultValue: null);

    /// <summary>
    ///     The number of rows in the grid, which can be set to define the layout of the children, or <see langword="null" />
    ///     if not set.
    ///     This is essentially equivalent to adding this many <see cref="Row" />s with length <see cref="Utilities.Length.Auto" /> to <see cref="Rows" />.
    ///     If <see cref="Rows" /> is set, this property is ignored.
    /// </summary>
    protected static readonly Property<Int32?, GridBase<TControl>> RowCountProperty =
        Property.Declare<Int32?, GridBase<TControl>>(nameof(RowCount), defaultValue: null);

    /// <summary>
    ///     The space between adjacent rows.
    /// </summary>
    protected static readonly Property<Single, GridBase<TControl>> RowSpacingProperty =
        Property.Declare<Single, GridBase<TControl>>(nameof(RowSpacing), Defaults.Spacing);

    /// <summary>
    ///     The space between adjacent columns.
    /// </summary>
    protected static readonly Property<Single, GridBase<TControl>> ColumnSpacingProperty =
        Property.Declare<Single, GridBase<TControl>>(nameof(ColumnSpacing), Defaults.Spacing);

    #endregion PROPERTIES
}
