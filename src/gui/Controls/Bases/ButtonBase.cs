// <copyright file="ButtonBase.cs" company="VoxelGame">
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
using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Commands;
using VoxelGame.GUI.Input;

namespace VoxelGame.GUI.Controls.Bases;

/// <summary>
///     Abstract base class for a button control, which is a control that can be clicked to perform an action.
/// </summary>
/// <typeparam name="TContent">The type of the content displayed on the button.</typeparam>
/// <typeparam name="TControl">The concrete type of the control.</typeparam>
[GeneratePropertyAccessors]
[Observable]
public abstract partial class ButtonBase<TContent, TControl> : ContentControlBase<TContent, TControl>
    where TContent : class
    where TControl : ButtonBase<TContent, TControl>
{
    private Observation<ICommandExecution>? currentExecution;

    /// <summary>
    ///     Creates a new instance of the <see cref="ButtonBase{TContent, TControl}" /> class.
    /// </summary>
    protected ButtonBase() {}

    /// <inheritdoc />
    protected override Enablement EnablementConstraint =>
        Command.Value is {} command && Content.Value is {} content && command.CanExecute(content)
            ? GUI.Enablement.Enabled
            : GUI.Enablement.Disabled;

    /// <summary>
    ///     Whether the button is currently pressed.
    /// </summary>
    public partial Boolean IsPressed { get; private set; }

    private Boolean IsExecuting => currentExecution?.Target is {Status: Status.Running};

    /// <inheritdoc />
    public override void OnInput(InputEvent inputEvent)
    {
        switch (inputEvent)
        {
            case PointerButtonEvent {Button: PointerButton.Left, IsDown: true} when !IsExecuting:
            {
                IsPressed = true;

                Context.PointerFocus.Set(this);

                break;
            }

            case KeyEvent {Key: Key.Enter, IsDown: true} when !IsExecuting:
            {
                IsPressed = true;

                ExecuteCommand();

                break;
            }

            case PointerButtonEvent {Button: PointerButton.Left, IsDown: false} pointerButtonEvent:
            {
                if (IsPressed)
                {
                    Boolean executing = false;

                    if (!pointerButtonEvent.IsSynthetic && pointerButtonEvent.Hits(this))
                    {
                        executing = ExecuteCommand();
                    }

                    if (!executing)
                        IsPressed = false;
                }

                Context.PointerFocus.Unset(this);

                break;
            }

            default:
                return;
        }

        inputEvent.Handled = true;
    }

    private Boolean ExecuteCommand()
    {
        if (IsExecuting) return true;

        if (Content.Value is not {} content) return false;

        ICommandExecution? execution = Command.Value?.Execute(content);

        if (execution == null) return false;

        currentExecution = execution.Observe(static e => e.Status, OnCurrentExecutionStatusChanged);

        // Execution might have already completed, e.g. when the command completes synchronously.
        if (execution.Status != Status.Running)
            EndCurrentExecution();

        return true;
    }

    private void OnCurrentExecutionStatusChanged(Status oldStatus, Status newStatus)
    {
        if (newStatus != Status.Running)
            EndCurrentExecution();
    }

    private void EndCurrentExecution()
    {
        if (currentExecution == null) return;

        IsPressed = false;

        ICommandExecution execution = currentExecution.Target;
        currentExecution.Dispose();
        currentExecution = null;
        execution.Dispose();
    }

    #region PROPERTIES

    /// <summary>
    ///     The command to execute when the button is clicked.
    /// </summary>
    protected static readonly Property<ICommand<TContent>?, ButtonBase<TContent, TControl>> CommandProperty =
        Property.Declare<ICommand<TContent>?, ButtonBase<TContent, TControl>>(
            nameof(Command),
            (ICommand<TContent>?) null);

    static ButtonBase()
    {
        ContentProperty.AddChangeCallback<ButtonBase<TContent, TControl>>(static (self, _, _) =>
        {
            if (!self.IsExecuting)
                self.IsPressed = false;
        });
    }

    #endregion PROPERTIES
}
