// <copyright file="ChunkSet.cs" company="VoxelGame">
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
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using VoxelGame.Core.Actors;
using VoxelGame.Core.App;
using VoxelGame.Core.Collections;
using VoxelGame.Core.Updates;
using VoxelGame.Logging;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.Core.Logic.Chunks;

/// <summary>
///     Stores all chunks currently handled by the game.
///     Handles requesting and releasing of chunks.
/// </summary>
public sealed partial class ChunkSet : IDisposable
{
    private readonly Bag<Chunk> active = new(null!);
    private readonly Dictionary<ChunkPosition, Chunk> chunks = new();
    private readonly Bag<Chunk> complete = new(null!);
    private readonly ChunkContext context;
    private readonly HashSet<Request> pendingReleases = [];

    private readonly HashSet<Request> pendingRequests = [];

    private readonly RequestAlgorithm requests;

    private readonly HashSet<SaveBatch> saves = [];

    private readonly World world;

    /// <summary>
    ///     Creates a new chunk set.
    /// </summary>
    /// <param name="world">The world in which the chunks exist.</param>
    /// <param name="context">The context in which to create chunks.</param>
    public ChunkSet(World world, ChunkContext context)
    {
        this.world = world;
        this.context = context;

        requests = new RequestAlgorithm(
            position => Get(position)?.Requests,
            position => GetOrCreate(position).Requests
        );
    }

    /// <summary>
    ///     Gets all currently existing chunks.
    /// </summary>
    public IEnumerable<Chunk> All => chunks.Values;

    /// <summary>
    ///     Gets whether there are no chunks, neither active nor inactive.
    /// </summary>
    public Boolean IsEmpty => chunks.Count == 0;

    /// <summary>
    ///     Requests that a position has an active chunk.
    ///     This will spread out to the neighbors.
    /// </summary>
    /// <param name="position">The position to request.</param>
    /// <param name="requester">The actor requesting the chunk.</param>
    public Request? Request(ChunkPosition position, Actor requester)
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        Debug.Assert(World.IsInLimits(position));

        Request request = new(position, requester);

        if (pendingRequests.Add(request))
            return request;

        LogDuplicateChunkRequest(logger, position, requester);

        return null;
    }

    /// <summary>
    ///     Releases a previously made request.
    ///     All chunks that were requested by this request may be released as well.
    /// </summary>
    /// <param name="request">The request to release.</param>
    public void Release(Request request)
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        if (pendingRequests.Remove(request))
            return;

        pendingReleases.Add(request);
    }

    /// <summary>
    ///     Processes all requests.
    /// </summary>
    public void ProcessRequests()
    {
        requests.Process(pendingRequests, pendingReleases);

        pendingRequests.Clear();
        pendingReleases.Clear();
    }

    /// <summary>
    ///     Gets a chunk. If the chunk does not exist, null is returned.
    /// </summary>
    /// <param name="position">The position of the chunk to get.</param>
    /// <returns>The chunk, or null if it does not exist.</returns>
    private Chunk? Get(ChunkPosition position)
    {
        ExceptionTools.ThrowIfDisposed(disposed);
        Application.ThrowIfNotOnMainThread(this);

        return chunks.GetValueOrDefault(position);
    }

    private Chunk GetOrCreate(ChunkPosition position)
    {
        Chunk? chunk = Get(position);

        if (chunk != null)
            return chunk;

        Debug.Assert(World.IsInLimits(position));

        chunk = context.GetObject(world, position);

        chunks[position] = chunk;

        return chunk;
    }

    /// <summary>
    ///     Gets an active chunk. This request may only be called from the main thread, and the chunk is only safe to use during
    ///     the current update.
    ///     All operations are allowed on the chunk, assume that read and write access is available on all resources.
    /// </summary>
    /// <param name="position">The position of the chunk to get.</param>
    /// <returns>The chunk, or null if it does not exist or is not active.</returns>
    public Chunk? GetActive(ChunkPosition position)
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        Chunk? chunk = Get(position);

        return chunk?.IsActive == true ? chunk : null;
    }

    /// <summary>
    ///     Gets a chunk. This request may only be called from the main thread.
    ///     No operations should be performed on the chunk without acquiring the necessary resources first.
    /// </summary>
    /// <param name="position">The position of the chunk to get.</param>
    /// <returns>The chunk, or null if it does not exist.</returns>
    public Chunk? GetAny(ChunkPosition position)
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        return Get(position);
    }

    /// <summary>
    ///     Unloads a chunk.
    /// </summary>
    /// <param name="chunk">The chunk to unload.</param>
    public void Unload(Chunk chunk)
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        Debug.Assert(!chunk.IsActive);
        Debug.Assert(!chunk.IsRequestedToLoad);

        chunks.Remove(chunk.Position);
        context.ReturnObject(chunk);
    }

    /// <summary>
    ///     Begins saving all chunks currently in the set.
    /// </summary>
    /// <returns>An <see cref="Operation" /> that completes when every chunk in the set at the time of the call has finished saving.</returns>
    public Operation BeginSaving()
    {
        ExceptionTools.ThrowIfDisposed(disposed);

        Operation operation = Operations.CreatePending(out Action completion);

        SaveBatch batch = new(this, chunks.Values, completion);
        saves.Add(batch);
        batch.Start();

        return operation;
    }

    /// <summary>
    ///     Performs an action on all active chunks.
    /// </summary>
    /// <param name="action">The action to perform.</param>
    public void ForEachActive(Action<Chunk> action)
    {
        foreach (Chunk chunk in active)
            action(chunk);
    }

    /// <summary>
    ///     Performs an action on all complete chunks.
    ///     A complete chunk is a chunk that has been activated at least once.
    ///     It may not be active at the moment.
    /// </summary>
    /// <param name="action">The action to perform.</param>
    public void ForEachComplete(Action<Chunk> action)
    {
        foreach (Chunk chunk in complete)
            action(chunk);
    }

    /// <summary>
    ///     Checks whether every <see cref="Chunk" /> currently in the set that is requested to be simulated is active.
    ///     Chunks whose <see cref="Chunk.IsRequestedToSimulate" /> is <see langword="false" />, including those
    ///     requested only to load or activate, do not affect the result.
    /// </summary>
    /// <returns>
    ///     <see langword="true" /> if <see cref="Chunk.IsActive" /> is <see langword="true" /> for every chunk
    ///     requested to be simulated, or if no chunk is requested to be simulated; otherwise, <see langword="false" />.
    /// </returns>
    public Boolean IsEveryChunkToSimulateActive()
    {
        foreach (Chunk chunk in chunks.Values)
        {
            if (!chunk.IsRequestedToSimulate)
                continue;

            if (!chunk.IsActive)
                return false;
        }

        return true;
    }

    /// <summary>
    ///     Registers a chunk as active.
    ///     This will add it to the active list.
    ///     May only be called once before unregistering.
    /// </summary>
    /// <param name="chunk">The chunk to register as active.</param>
    /// <returns>The index of the chunk in the active list.</returns>
    internal Int32 RegisterActive(Chunk chunk)
    {
        return active.Add(chunk);
    }

    /// <summary>
    ///     Unregisters a chunk as active.
    ///     This will remove it from the active list.
    ///     Can only be called once per registration.
    /// </summary>
    /// <param name="index">The index of the chunk in the active list.</param>
    internal void UnregisterActive(Int32 index)
    {
        active.RemoveAt(index);
    }

    /// <summary>
    ///     Registers a chunk as complete.
    ///     This will add it to the complete list.
    ///     May only be called once before unregistering.
    /// </summary>
    /// <param name="chunk">The chunk to register as complete.</param>
    /// <returns>The index of the chunk in the complete list.</returns>
    internal Int32 RegisterComplete(Chunk chunk)
    {
        return complete.Add(chunk);
    }

    /// <summary>
    ///     Unregisters a chunk as complete.
    ///     This will remove it from the complete list.
    ///     Can only be called once per registration.
    /// </summary>
    /// <param name="index">The index of the chunk in the complete list.</param>
    internal void UnregisterComplete(Int32 index)
    {
        complete.RemoveAt(index);
    }

    #region DISPOSABLE

    private Boolean disposed;

    /// <summary>
    ///     Disposes of the chunks.
    /// </summary>
    /// <param name="disposing">True when disposing intentionally.</param>
    private void Dispose(Boolean disposing)
    {
        if (disposed) return;

        Debug.Assert(chunks.Count == 0);

        if (disposing)
        {
            foreach (SaveBatch batch in saves)
                batch.Dispose();

            saves.Clear();

            foreach (Chunk chunk in chunks.Values)
                chunk.Dispose();
        }

        disposed = true;
    }

    /// <summary>
    ///     Finalizer.
    /// </summary>
    ~ChunkSet()
    {
        Dispose(disposing: false);
    }

    /// <summary>
    ///     Disposes of the chunks.
    /// </summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    #endregion DISPOSABLE

    #region LOGGING

    private static readonly ILogger logger = LoggingHelper.CreateLogger<ChunkSet>();

    [LoggerMessage(EventId = LogID.ChunkSet + 0, Level = LogLevel.Warning, Message = "Chunk {Chunk} already requested by {Actor}, ignoring")]
    private static partial void LogDuplicateChunkRequest(ILogger logger, ChunkPosition chunk, Actor actor);

    #endregion LOGGING
}
