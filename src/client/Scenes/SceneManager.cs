// <copyright file="SceneManager.cs" company="VoxelGame">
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
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime;
using Microsoft.Extensions.Logging;
using OpenTK.Mathematics;
using VoxelGame.Annotations.Attributes;
using VoxelGame.Client.Application.Components;
using VoxelGame.Client.Visuals;
using VoxelGame.Core.App;
using VoxelGame.Core.Profiling;
using VoxelGame.Core.Updates;
using VoxelGame.Core.Utilities;
using VoxelGame.Logging;

namespace VoxelGame.Client.Scenes;

/// <summary>
///     Manages scenes, switching between them.
/// </summary>
public partial class SceneManager : ApplicationComponent
{
    private Scene? current;
    private (Scene? scene, Action completion)? next;

    [Constructible]
    private SceneManager(Core.App.Application application) : base(application) {}

    /// <summary>
    ///     Whether a scene is currently loaded or is currently being loaded.
    /// </summary>
    public Boolean IsActive => current is not null || next is {scene: not null};

    /// <summary>
    ///     Begin loading a new scene, unloading the current one if necessary.
    ///     Actual loading and unloading will happen in the next update cycle.
    /// </summary>
    /// <param name="scene">The scene to load.</param>
    /// <returns>The operation that completes when the scene is loaded.</returns>
    public Operation BeginLoad(Scene scene)
    {
        Debug.Assert(next == null);

        LogSwitchingScene(logger, current, scene);

        Operation operation = Operations.CreatePending(out Action completion, Subject.GetRequiredComponent<GlobalUpdateDispatch>());

        next = (scene, completion);

        return operation;
    }

    private void Transition()
    {
        if (next is not {scene: var scene, completion: {} completion})
            return;

        Unload();

        if (scene != null)
            Load(scene);

        completion();
        next = null;
    }

    private void Load(Scene scene)
    {
        LogLoadingScene(logger, scene);

        current = scene;
        current.Load();

        current.Client.Keybinds.SetInputControl(current.InputControl);

        current.Client.Engine?.Configuration.IsSpaceRendered.Set(current.IsSpaceRendered());
    }

    private void Unload()
    {
        if (current == null) return;

        current.Client.Keybinds.SetInputControl(control: null);

        if (Subject.GetComponent<SceneUpdateDispatch>() is {} dispatch)
            CancelOrCompleteDispatch(dispatch);

        LogUnloadingScene(logger, current);

        Engine? engine = current.Client.Engine;

        current.Unload();
        current.Dispose();
        current = null;

        engine?.Configuration.Reset();
        engine?.Configuration.IsSpaceRendered.Set(false);

        Cleanup();
    }

    /// <summary>
    ///     Begin unloading the current scene, if any.
    ///     Actual unloading will happen in the next update cycle.
    /// </summary>
    /// <returns>The operation that completes when the scene is unloaded.</returns>
    public Operation BeginUnload()
    {
        LogStartingOfUnloadingScene(logger, current);

        Operation operation = Operations.CreatePending(out Action completion, Subject.GetRequiredComponent<GlobalUpdateDispatch>());

        next = (null, completion);

        return operation;
    }

    /// <summary>
    ///     Unload the current scene immediately, without waiting for the next update cycle.
    /// </summary>
    public void UnloadImmediately()
    {
        Unload();
    }

    private static void CancelOrCompleteDispatch(UpdateDispatch dispatch)
    {
        LogCompletingDispatch(logger);

        dispatch.CancelAndCompleteAll();

        LogCompletedDispatch(logger);
    }

    [SuppressMessage("Sonar", "S1215", Justification = "When unloading, many objects have just died.")]
    private static void Cleanup()
    {
        GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
    }

    /// <inheritdoc />
    public override void OnInputUpdate(Delta delta, Timer? timer)
    {
        current?.InputUpdate(delta, timer);
    }

    /// <inheritdoc />
    public override void OnLogicUpdate(Delta delta, Timer? timer)
    {
        Transition();

        current?.LogicUpdate(delta, timer);
    }

    /// <inheritdoc />
    public override void OnRenderUpdate(Delta delta, Timer? timer)
    {
        current?.RenderUpdate(delta, timer);
    }

    /// <summary>
    ///     Notify the current scene of the window being resized.
    /// </summary>
    /// <param name="size">The new window size.</param>
    public void OnResize(Vector2i size)
    {
        current?.Resize(size);
    }

    /// <summary>
    ///     Whether the current scene allows that the window is closed.
    /// </summary>
    public Boolean CanCloseWindow()
    {
        return current?.CanCloseWindow() ?? true;
    }

    #region DISPOSABLE

    /// <inheritdoc />
    protected override void Dispose(Boolean disposing)
    {
        base.Dispose(disposing);

        if (!disposing) return;

        Unload();
    }

    #endregion DISPOSABLE

    #region LOGGING

    private static readonly ILogger logger = LoggingHelper.CreateLogger<SceneManager>();

    [LoggerMessage(EventId = LogID.SceneManager + 0, Level = LogLevel.Debug, Message = "Initiating scene change from {OldScene} to {NewScene}")]
    private static partial void LogSwitchingScene(ILogger logger, Scene? oldScene, Scene? newScene);

    [LoggerMessage(EventId = LogID.SceneManager + 1, Level = LogLevel.Debug, Message = "Initiating unloading of {OldScene}")]
    private static partial void LogStartingOfUnloadingScene(ILogger logger, Scene? oldScene);

    [LoggerMessage(EventId = LogID.SceneManager + 2, Level = LogLevel.Information, Message = "Loading scene {Scene}")]
    private static partial void LogLoadingScene(ILogger logger, Scene? scene);

    [LoggerMessage(EventId = LogID.SceneManager + 3, Level = LogLevel.Information, Message = "Unloading scene {Scene}")]
    private static partial void LogUnloadingScene(ILogger logger, Scene? scene);

    [LoggerMessage(EventId = LogID.SceneManager + 4, Level = LogLevel.Debug, Message = "Cancelling and completing operations")]
    private static partial void LogCompletingDispatch(ILogger logger);

    [LoggerMessage(EventId = LogID.SceneManager + 5, Level = LogLevel.Debug, Message = "Cancelled and completed operations")]
    private static partial void LogCompletedDispatch(ILogger logger);

    #endregion LOGGING
}
