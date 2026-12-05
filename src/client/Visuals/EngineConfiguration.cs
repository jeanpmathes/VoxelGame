// <copyright file="EngineConfiguration.cs" company="VoxelGame">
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
using Microsoft.Extensions.Logging;
using VoxelGame.Core.Visuals;
using VoxelGame.Core.Visuals.Colors;
using VoxelGame.Graphics.Core;
using VoxelGame.Graphics.Objects;
using VoxelGame.Logging;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.Client.Visuals;

/// <summary>
///     Controls rendering parameters and quality settings of the <see cref="Engine" />.
/// </summary>
public sealed partial class EngineConfiguration
{
    private readonly ShaderBuffer<Engine.PostProcessingData> postProcessingBuffer;
    private readonly ShaderBuffer<Engine.RaytracingData> raytracingDataBuffer;

    private readonly List<Action> resets = [];

    internal EngineConfiguration(Space space, ShaderBuffer<Engine.RaytracingData> raytracingDataBuffer, ShaderBuffer<Engine.PostProcessingData> postProcessingBuffer)
    {
        this.raytracingDataBuffer = raytracingDataBuffer;
        this.postProcessingBuffer = postProcessingBuffer;

        IsSpaceRendered = Add(defaultValue: true, isRendered => space.IsRendered = isRendered);

        Wireframe = Add(defaultValue: false, enable => raytracingDataBuffer.Modify((ref data) => data.wireframe = enable));

        SamplingDisplay = Add(defaultValue: false, enable => raytracingDataBuffer.Modify((ref data) => data.antiAliasing.showSamplingRate = enable));

        FogOverlap = Add((size: 0.0, color: ColorS.Black),
            overlap => raytracingDataBuffer.Modify((ref data) =>
            {
                data.fogOverlapSize = (Single) overlap.size;
                data.fogOverlapColor = overlap.color.ToVector4().Xyz;
            }));
    }

    /// <summary>
    ///     Gets the parameter that controls whether the 3D space is rendered.
    ///     The default value is <see langword="true" />.
    /// </summary>
    public EngineParameter<Boolean> IsSpaceRendered { get; }

    /// <summary>
    ///     Gets the parameter that controls whether wireframe rendering is enabled.
    ///     The default value is <see langword="false" />.
    /// </summary>
    public EngineParameter<Boolean> Wireframe { get; }

    /// <summary>
    ///     Gets the parameter that controls whether the sampling rate of the raytracing antialiasing algorithm is displayed.
    ///     The default value is <see langword="false" />.
    /// </summary>
    public EngineParameter<Boolean> SamplingDisplay { get; }

    /// <summary>
    ///     Gets the parameter that describes the overlap between a fog volume and the view plane.
    ///     Fog overlap is needed when the view plane is inside a fog volume.
    ///     The <c>size</c> element specifies the size of the overlap in relative height.
    ///     Positive values start from the bottom, and negative values start from the top.
    ///     When the view plane is not inside a fog volume, <c>size</c> must be 0.0.
    ///     The <c>color</c> element specifies the color of the fog.
    ///     The default value has a <c>size</c> of 0.0 and a <c>color</c> of <see cref="ColorS.Black" />.
    /// </summary>
    public EngineParameter<(Double size, ColorS color)> FogOverlap { get; }

    private EngineParameter<T> Add<T>(T defaultValue, Action<T> apply)
    {
        EngineParameter<T> parameter = new(defaultValue, apply);
        resets.Add(parameter.Reset);

        return parameter;
    }

    /// <summary>
    ///     Resets all parameters to their default values.
    ///     This does not reset quality settings.
    /// </summary>
    public void Reset()
    {
        foreach (Action reset in resets)
            reset();

        LogEngineReset(logger);
    }

    /// <summary>
    ///     Set the time of day used for the sky rendering.
    /// </summary>
    /// <param name="timeOfDay">The time of day in the range [0.0, 1.0).</param>
    public void SetTimeOfDay(Double timeOfDay)
    {
        raytracingDataBuffer.Modify((ref data) =>
        {
            data.timeOfDay = (Single) timeOfDay;
        });
    }

    private void SetRaytracingAntiAliasingConfiguration(Boolean enabled, Int32 min, Int32 max, Single variance, Single depth)
    {
        raytracingDataBuffer.Modify((ref data) =>
        {
            data.antiAliasing.isEnabled = enabled;
            data.antiAliasing.minGridSize = min;
            data.antiAliasing.maxGridSize = max;
            data.antiAliasing.varianceThreshold = variance;
            data.antiAliasing.depthThreshold = depth;
        });
    }

    private static (Boolean enabled, Int32 min, Int32 max, Single variance, Single depth) GetRaytracingAntiAliasingConfiguration(Quality quality)
    {
        return quality switch
        {
            Quality.Low => (false, 1, 1, 0.0f, 0.0f),
            Quality.Medium => (true, 2, 3, 0.016f, 0.0025f),
            Quality.High => (true, 2, 4, 0.008f, 0.0015f),
            Quality.Ultra => (true, 3, 5, 0.004f, 0.0010f),
            _ => throw Exceptions.UnsupportedEnumValue(quality)
        };
    }

    private void SetPostProcessingAntiAliasingConfiguration(
        Boolean enabled,
        Single contrastThreshold, Single relativeThreshold,
        Single subpixelBlending,
        Int32 edgeStepCount, Int32 edgeStep, Single edgeGuess)
    {
        postProcessingBuffer.Modify((ref data) =>
        {
            data.fxaa.isEnabled = enabled;
            data.fxaa.contrastThreshold = contrastThreshold;
            data.fxaa.relativeThreshold = relativeThreshold;
            data.fxaa.subpixelBlending = subpixelBlending;
            data.fxaa.edgeStepCount = edgeStepCount;
            data.fxaa.edgeStep = edgeStep;
            data.fxaa.edgeGuess = edgeGuess;
        });
    }

    private static (Boolean, Single, Single, Single, Int32, Int32, Single) GetPostProcessingAntiAliasingConfiguration(Quality quality)
    {
        return quality switch
        {
            Quality.Low => (false, 0.0f, 0.0f, 0.0f, 0, 0, 0.0f),
            Quality.Medium => (true, 0.0833f, 0.333f, 0.50f, 4, 2, 12.0f),
            Quality.High => (true, 0.0625f, 0.166f, 0.75f, 8, 2, 8.0f),
            Quality.Ultra => (true, 0.0312f, 0.063f, 1.00f, 12, 1, 8.0f),
            _ => throw Exceptions.UnsupportedEnumValue(quality)
        };
    }

    /// <summary>
    ///     Apply a quality preset to the ray generation antialiasing algorithm.
    /// </summary>
    /// <param name="quality">The selected quality preset.</param>
    public void ApplyRenderingAntiAliasingQuality(Quality quality)
    {
        (Boolean enabled, Int32 initial, Int32 max, Single variance, Single depth) configuration = GetRaytracingAntiAliasingConfiguration(quality);
        SetRaytracingAntiAliasingConfiguration(configuration.enabled, configuration.initial, configuration.max, configuration.variance, configuration.depth);
    }

    /// <summary>
    ///     Apply a quality preset to the post-processing antialiasing pass.
    /// </summary>
    /// <param name="quality">The selected quality preset.</param>
    public void ApplyPostProcessingAntiAliasingQuality(Quality quality)
    {
        (Boolean enabled, Single contrastThreshold, Single relativeThreshold, Single subpixelBlending, Int32 edgeStepCount, Int32 edgeStep, Single edgeGuess)
            configuration = GetPostProcessingAntiAliasingConfiguration(quality);

        SetPostProcessingAntiAliasingConfiguration(
            configuration.enabled,
            configuration.contrastThreshold,
            configuration.relativeThreshold,
            configuration.subpixelBlending,
            configuration.edgeStepCount,
            configuration.edgeStep,
            configuration.edgeGuess);
    }

    #region LOGGING

    private static readonly ILogger logger = LoggingHelper.CreateLogger<EngineConfiguration>();

    [LoggerMessage(EventId = LogID.EngineConfiguration + 0, Level = LogLevel.Debug, Message = "Engine configuration reset to default state")]
    private static partial void LogEngineReset(ILogger logger);

    #endregion LOGGING
}
