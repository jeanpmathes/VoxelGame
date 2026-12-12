// <copyright file="VisualPropertyTests.cs" company="VoxelGame">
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
using JetBrains.Annotations;
using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Tests.Visuals;
using VoxelGame.GUI.Utilities;
using VoxelGame.GUI.Visuals;
using Xunit;

namespace VoxelGame.GUI.Tests.Bindings;

[TestSubject(typeof(VisualProperty))]
public partial class VisualPropertyTests
{
    private readonly MockInvalidatingVisual visual = new();

    [Fact]
    public void VisualProperty_ShouldInvalidateMeasureWhenConfigured()
    {
        visual.Measure(new Size(Width: 100, Height: 100));
        Int32 firstCount = visual.MeasureCalls;

        visual.MeasureTest = 2.0f;
        visual.Measure(new Size(Width: 100, Height: 100));

        Assert.Equal(firstCount + 1, visual.MeasureCalls);
    }

    [Fact]
    public void VisualProperty_ShouldInvalidateArrangeWhenConfigured()
    {
        visual.Measure(new Size(Width: 100, Height: 100));
        visual.Arrange(new Rectangle(X: 0, Y: 0, Width: 100, Height: 100));
        Int32 firstCount = visual.ArrangeCalls;

        visual.ArrangeTest = 2.0f;
        visual.Arrange(new Rectangle(X: 0, Y: 0, Width: 100, Height: 100));

        Assert.Equal(firstCount + 1, visual.ArrangeCalls);
    }

    [Fact]
    public void VisualProperty_ShouldNotInvalidateWhenSetToSameLocalConstant()
    {
        visual.MeasureTest = 2.0f;
        visual.Measure(new Size(Width: 100, Height: 100));
        Int32 firstCount = visual.MeasureCalls;

        visual.MeasureTest = 2.0f;
        visual.Measure(new Size(Width: 100, Height: 100));

        Assert.Equal(firstCount, visual.MeasureCalls);
    }

    [GenerateHostedPropertyAccessors]
    private sealed partial class MockInvalidatingVisual : MockVisual
    {
        /// <summary>
        ///     A value whose change invalidates the measure.
        /// </summary>
        private static readonly VisualProperty<Single, MockInvalidatingVisual> measureTestProperty = VisualProperty.Declare<Single, MockInvalidatingVisual>(
            nameof(MeasureTest),
            defaultValue: 1.0f,
            Invalidation.Measure);

        /// <summary>
        ///     A value whose change invalidates the arrangement.
        /// </summary>
        private static readonly VisualProperty<Single, MockInvalidatingVisual> arrangeTestProperty = VisualProperty.Declare<Single, MockInvalidatingVisual>(
            nameof(ArrangeTest),
            defaultValue: 1.0f,
            Invalidation.Arrange);
    }
}
