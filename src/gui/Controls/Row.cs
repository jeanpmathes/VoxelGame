// <copyright file="Row.cs" company="VoxelGame">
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

using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Utilities;

namespace VoxelGame.GUI.Controls;

/// <summary>
///     Defines a single row of a <see cref="Grid" /> control.
/// </summary>
[GenerateHostedPropertyAccessors]
public sealed partial class Row : Section
{
    #region PROPERTIES

    /// <summary>
    ///     The height of the row.
    /// </summary>
    private static readonly Property<Length, Row> heightProperty = Property.Declare<Length, Row>(nameof(Height), Length.Auto);

    #endregion PROPERTIES

    internal override Length GetLength()
    {
        return Height.Value;
    }
}
