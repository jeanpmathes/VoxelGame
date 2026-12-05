// <copyright file="ResourceCollection.cs" company="VoxelGame">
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
using VoxelGame.Core.Resources;
using VoxelGame.Core.Tests.Visuals;
using VoxelGame.Core.Utilities.Resources;
using VoxelGame.Core.Visuals;
using Xunit;

namespace VoxelGame.Core.Tests;

[UsedImplicitly]
public sealed class ResourceFixture : DispatcherFixture
{
    private readonly IResourceContext resources;

    public ResourceFixture()
    {
        ResourceCatalogLoader loader = new()
        {
            FailFast = true
        };

        loader.AddToEnvironment(new MockTextureIndexProvider());
        loader.AddToEnvironment(new MockDominantColorProvider());
        loader.AddToEnvironment(new MockModelProvider());
        loader.AddToEnvironment(new VisualConfiguration());

        (resources, Report) = loader.Load(new CoreContent(), timer: null);
    }

    /// <summary>
    ///     Gets the report of issues that occurred while loading the core content,
    ///     or <see langword="null" /> if no issues occurred.
    /// </summary>
    public ResourceLoadingIssueReport? Report { get; }

    protected override void Dispose(Boolean disposing)
    {
        if (disposing)
            resources.Dispose();

        base.Dispose(disposing);
    }
}

[CollectionDefinition(Name)]
public class ResourceCollection : ICollectionFixture<ResourceFixture>
{
    public const String Name = "RequireResources";
}
