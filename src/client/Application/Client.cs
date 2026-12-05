// <copyright file="Client.cs" company="VoxelGame">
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
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using OpenTK.Mathematics;
using VoxelGame.Client.Application.Components;
using VoxelGame.Client.Application.Settings;
using VoxelGame.Client.Inputs;
using VoxelGame.Client.Logic;
using VoxelGame.Client.Resources;
using VoxelGame.Client.Scenes;
using VoxelGame.Client.Visuals;
using VoxelGame.Client.Visuals.Textures;
using VoxelGame.Core.Logic.Voxels;
using VoxelGame.Core.Profiling;
using VoxelGame.Core.Utilities;
using VoxelGame.Core.Utilities.Resources;
using VoxelGame.Graphics.Core;
using VoxelGame.Logging;
using VoxelGame.Presentation.Legacy.Resources;
using VoxelGame.Toolkit.Interop;

namespace VoxelGame.Client.Application;

/// <summary>
///     The game window and also the class that represents the running game instance.
/// </summary>
public sealed partial class Client : Graphics.Core.Client
{
    private readonly GameParameters parameters;

    private readonly SceneFactory sceneFactory;

    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed", Justification = "Is only borrowed by this class.")]
    private readonly SceneManager sceneManager;

    private Boolean isExitingToOS;

    /// <summary>
    ///     Create a new client instance.
    /// </summary>
    /// <param name="windowSettings">The window settings.</param>
    /// <param name="graphicsSettings">The graphics settings.</param>
    /// <param name="generalSettings">The general settings.</param>
    /// <param name="parameters">The parameters, passed from the command line.</param>
    /// <param name="version">The version of the client.</param>
    internal Client(WindowSettings windowSettings, GraphicsSettings graphicsSettings, GeneralSettings generalSettings, GameParameters parameters, Version version) : base(windowSettings, version)
    {
        this.parameters = parameters;

        sceneManager = AddComponent<SceneManager>();
        sceneFactory = new SceneFactory(this);

        AddComponent<SceneUpdateDispatch>();
        AddComponent<GlobalUpdateDispatch>();

        Settings = generalSettings;
        Graphics = graphicsSettings;

        Graphics.CreateSettings(this);

        Keybinds = new KeybindManager(this);

        SizeChanged += OnSizeChanged;
    }

    /// <summary>
    ///     Get the keybinds bound for the game.
    /// </summary>
    internal KeybindManager Keybinds { get; }

    internal GeneralSettings Settings { get; }
    internal GraphicsSettings Graphics { get; }

    private IResourceContext? UIResources { get; set; }
    private IResourceContext? MainResources { get; set; }

    /// <summary>
    ///     Gets the graphics engine, if its resource was loaded successfully.
    /// </summary>
    internal Engine? Engine => MainResources?.Get<Engine>();

    /// <inheritdoc />
    protected override void OnInitialization(Timer? timer)
    {
        AddComponent<FullscreenToggle, Client>();
        AddComponent<CycleTracker>();

        ResourceCatalogLoader loader = new();

        loader.AddToEnvironment(this);
        loader.AddToEnvironment(Graphics.VisualConfiguration);

        (UIResources, ResourceLoadingIssueReport? uiIssues) = loader.Load(new UserInterfaceRequirements(), timer);

        if (uiIssues is {AnyErrors: true})
        {
            LogFailedToLoadUIResources(logger);

            ExitToOS();

            return;
        }

        loader.AddToEnvironment(UIResources);

        (MainResources, ResourceLoadingIssueReport? mainIssues) = loader.Load(new ClientContent(), timer);
        ResourceLoadingIssueReport? issueReport = ResourceLoadingIssueReport.Merge("Resources", uiIssues, mainIssues);

        sceneFactory.InitializeResources(MainResources);

        if (MainResources.Get<TextureBundle>(Textures.BlockID) is {} blockTextures)
            LogTextureBlockRatio(logger, blockTextures.Count / (Double) Blocks.Instance.Count);

        Scene? startScene = sceneFactory.CreateStartScene(issueReport, parameters.DirectlyLoadedWorldIndex);

        if (startScene != null)
        {
            sceneManager.BeginLoad(startScene);
        }

        LogFinishedOnLoad(logger);

        // Optional generation of manual.
        ManualBuilder.EmitManual(this);
    }

    /// <inheritdoc />
    protected override void OnInputUpdate(Delta delta, Timer? timer)
    {
        Keybinds.ProcessApplicationInput();
    }

    /// <inheritdoc />
    protected override void OnLogicUpdate(Delta delta, Timer? timer)
    {
        Keybinds.ProcessGameInput();

        if (sceneManager.IsActive)
            return;

        ExitToOS();
    }

    /// <inheritdoc />
    protected override void OnDestroy(Timer? timer)
    {
        sceneManager.UnloadImmediately();

        UIResources?.Dispose();
        MainResources?.Dispose();
    }

    /// <inheritdoc />
    protected override Bool CanClose()
    {
        return sceneManager.CanCloseWindow();
    }

    /// <summary>
    ///     Start a session in the given world. A session can only be started when no other session is running.
    /// </summary>
    /// <param name="world">The world to start the session in.</param>
    internal void StartSession(World world)
    {
        Scene? gameScene = sceneFactory.CreateSessionScene(world);

        if (gameScene != null)
            sceneManager.BeginLoad(gameScene);
    }

    /// <summary>
    ///     Exit the current session.
    /// </summary>
    /// <param name="exitToOS">Whether to exit the complete application or just to the start scene.</param>
    internal void ExitGame(Boolean exitToOS)
    {
        Scene? scene = null;

        if (!exitToOS)
            scene = sceneFactory.CreateStartScene(resourceLoadingIssueReport: null, loadWorldDirectly: null);

        if (scene != null)
            sceneManager.BeginLoad(scene);
        else
            sceneManager.BeginUnload();
    }

    private void ExitToOS()
    {
        if (isExitingToOS)
            return;

        LogExitingToOS(logger);

        isExitingToOS = true;

        Close();
    }

    private void OnSizeChanged(Object? sender, SizeChangeEventArgs e)
    {
        LogWindowResized(logger, Size);

        sceneManager.OnResize(Size);
    }

    #region LOGGING

    private static readonly ILogger logger = LoggingHelper.CreateLogger<Client>();

    [LoggerMessage(EventId = LogID.Client + 0, Level = LogLevel.Information, Message = "Finished client loading")]
    private static partial void LogFinishedOnLoad(ILogger logger);

    [LoggerMessage(EventId = LogID.Client + 1, Level = LogLevel.Information, Message = "Exiting to OS")]
    private static partial void LogExitingToOS(ILogger logger);

    [LoggerMessage(EventId = LogID.Client + 2, Level = LogLevel.Debug, Message = "Window has been resized to: {Size}")]
    private static partial void LogWindowResized(ILogger logger, Vector2i size);

    [LoggerMessage(EventId = LogID.Client + 3, Level = LogLevel.Debug, Message = "Texture/Block ratio: {Ratio:F02}")]
    private static partial void LogTextureBlockRatio(ILogger logger, Double ratio);

    [LoggerMessage(EventId = LogID.Client + 4, Level = LogLevel.Critical, Message = "Failed to load required UI resources, exiting")]
    private static partial void LogFailedToLoadUIResources(ILogger logger);

    #endregion LOGGING

    #region DISPOSABLE

    private Boolean disposed;

    /// <inheritdoc />
    protected override void Dispose(Boolean disposing)
    {
        if (disposed) return;

        if (disposing)
        {
            SizeChanged -= OnSizeChanged;

            Keybinds.Dispose();
        }

        base.Dispose(disposing);

        disposed = true;
    }

    #endregion DISPOSABLE
}
