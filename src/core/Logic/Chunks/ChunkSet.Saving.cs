// <copyright file="ChunkSet.Saving.cs" company="VoxelGame">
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

namespace VoxelGame.Core.Logic.Chunks;

public sealed partial class ChunkSet
{
    private sealed class SaveBatch : IDisposable
    {
        private readonly ChunkSet owner;
        private readonly HashSet<Chunk> pendingChunks;
        private readonly Action onComplete;

        /// <summary>
        ///     Creates a save batch.
        /// </summary>
        /// <param name="owner">The owning chunk set.</param>
        /// <param name="chunks">The chunks to save.</param>
        /// <param name="onComplete">The completion callback.</param>
        public SaveBatch(ChunkSet owner, IEnumerable<Chunk> chunks, Action onComplete)
        {
            this.owner = owner;
            this.onComplete = onComplete;

            pendingChunks = new HashSet<Chunk>(chunks, ReferenceEqualityComparer.Instance);
        }

        #region DISPOSABLE

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (Chunk chunk in pendingChunks)
                chunk.StateTransition -= OnStateTransition;

            pendingChunks.Clear();
        }

        #endregion DISPOSABLE

        /// <summary>
        ///     Starts saving the batch.
        /// </summary>
        public void Start()
        {
            foreach (Chunk chunk in pendingChunks)
            {
                chunk.BeginSaving();
                chunk.StateTransition += OnStateTransition;
            }

            if (pendingChunks.Count == 0) Complete();
        }

        private void OnStateTransition(Object? sender, StateTransitionEventArgs e)
        {
            if (e.OldState is not Chunk.Saving) return;

            Chunk chunk = (Chunk) sender!;

            if (!pendingChunks.Remove(chunk)) return;

            chunk.StateTransition -= OnStateTransition;

            if (pendingChunks.Count == 0) Complete();
        }

        private void Complete()
        {
            owner.saves.Remove(this);
            onComplete();
        }
    }
}
