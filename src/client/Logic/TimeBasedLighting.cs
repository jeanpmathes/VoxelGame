// <copyright file="TimeBasedLighting.cs" company="VoxelGame">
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
using OpenTK.Mathematics;
using VoxelGame.Annotations.Attributes;
using VoxelGame.Client.Visuals;
using VoxelGame.Core.Logic;
using VoxelGame.Core.Profiling;
using VoxelGame.Core.Utilities;
using VoxelGame.Core.Visuals.Colors;

namespace VoxelGame.Client.Logic;

/// <summary>
///     Sets the light based on the time of day.
/// </summary>
public partial class TimeBasedLighting : WorldComponent
{
    private readonly Engine engine;

    private readonly Double rotation = MathHelper.DegreesToRadians(degrees: 40);

    [Constructible]
    private TimeBasedLighting(Core.Logic.World subject, Engine engine) : base(subject)
    {
        this.engine = engine;
        World = subject.Cast();

        World.Space.Light.Direction = GetLightDirection(World.DateAndTime.Time.TimeOfDay);
    }

    private World World { get; }

    /// <inheritdoc />
    public override void OnLogicUpdateInActiveState(Delta delta, Timer? updateTimer)
    {
        Double timeOfDay = Subject.DateAndTime.Time.TimeOfDay;
        Boolean isDay = timeOfDay < 0.5;
        engine.Configuration.SetTimeOfDay(timeOfDay);

        Double scale = isDay ? 1.0 : 0.6;
        Double intensity = 1.0 - Math.Pow(Math.Cos(2.0 * Math.PI * timeOfDay), y: 32.0);
        World.Space.Light.Intensity = (Single) (intensity * scale);

        World.Space.Light.Color = isDay
            ? ColorS.FromRGB(red: 0.97f, green: 0.97f, blue: 0.94f)
            : ColorS.FromRGB(red: 0.95f, green: 0.96f, blue: 0.98f);

        World.Space.Light.Direction = GetLightDirection(timeOfDay);
    }

    private Vector3d GetLightDirection(Double timeOfDay)
    {
        // Both sun and moon shine down from above.
        if (timeOfDay >= 0.5) timeOfDay -= 0.5;

        Double angle = timeOfDay * Math.Tau;
        Double y = -Math.Sin(angle);
        Double h = Math.Cos(angle);

        return Vector3d.Normalize(new Vector3d(h * Math.Cos(rotation), y, h * Math.Sin(rotation)));
    }
}
