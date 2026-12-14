// <copyright file="MockVisual.cs" company="VoxelGame">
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
using VoxelGame.GUI.Input;
using VoxelGame.GUI.Utilities;
using VoxelGame.GUI.Visuals;

namespace VoxelGame.GUI.Tests.Visuals;

public class MockVisual(String tag = "") : Visual
{
    public String Tag { get; } = tag;

    public Action<InputEvent>? OnInputPreviewHandler { get; set; }
    public Action<InputEvent>? OnInputHandler { get; set; }

    public Int32 MeasureCalls { get; private set; }
    public Int32 ArrangeCalls { get; private set; }

    public Size LastAvailableSize { get; private set; }

    public override String ToString()
    {
        return String.IsNullOrEmpty(Tag) ? $"{nameof(MockVisual)}()" : $"{nameof(MockVisual)}(\"{Tag}\")";
    }

    public new void SetChild(Visual? child)
    {
        base.SetChild(child);
    }

    public new void AddChild(Visual child)
    {
        base.AddChild(child);
    }

    public new void InsertChild(Int32 index, Visual child)
    {
        base.InsertChild(index, child);
    }

    public new void ReplaceChild(Visual oldChild, Visual newChild)
    {
        base.ReplaceChild(oldChild, newChild);
    }

    public MockVisual CreateDeepChildHierarchy(Int32 depth, Action<MockVisual, Int32> initializer)
    {
        MockVisual current = this;

        for (Int32 currentDepth = 0; currentDepth < depth; currentDepth++)
        {
            MockVisual next = new();

            current.AddChild(next);
            current = next;

            initializer(current, currentDepth);
        }

        return current;
    }

    public MockVisual CreateDeepChildHierarchy(Int32 depth)
    {
        return CreateDeepChildHierarchy(depth, (_, _) => {});
    }

    public void CreateWideChildHierarchy(Int32 width, Action<MockVisual, Int32> initializer)
    {
        for (Int32 index = 0; index < width; index++)
        {
            MockVisual next = new();

            AddChild(next);
            initializer(next, index);
        }
    }

    public void CreateWideChildHierarchy(Int32 width)
    {
        CreateWideChildHierarchy(width, (_, _) => {});
    }

    public override void OnInputPreview(InputEvent inputEvent)
    {
        OnInputPreviewHandler?.Invoke(inputEvent);
    }

    public override void OnInput(InputEvent inputEvent)
    {
        OnInputHandler?.Invoke(inputEvent);
    }

    public override Size OnMeasure(Size availableSize)
    {
        MeasureCalls += 1;
        LastAvailableSize = availableSize;

        return base.OnMeasure(availableSize);
    }

    public override void OnArrange(Rectangle finalRectangle)
    {
        ArrangeCalls += 1;

        base.OnArrange(finalRectangle);
    }
}
