// <copyright file="CoreContentTests.cs" company="VoxelGame">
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

using System.Globalization;
using JetBrains.Annotations;
using VoxelGame.Core.Collections.Properties;
using VoxelGame.Core.Resources;
using Xunit;

namespace VoxelGame.Core.Tests.Resources;

[Collection(ResourceCollection.Name)]
[TestSubject(typeof(CoreContent))]
public class CoreContentTests(ResourceFixture fixture)
{
    [Fact]
    public void CoreContent_ShouldLoadWithoutIssues()
    {
        if (fixture.Report is {} report)
            Assert.Fail(PropertyPrinter.Print(report.Report, CultureInfo.InvariantCulture));
    }
}
