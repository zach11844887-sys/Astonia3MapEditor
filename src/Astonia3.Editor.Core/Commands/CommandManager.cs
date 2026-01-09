namespace Astonia3.Editor.Core.Commands;

/// <summary>
/// Manages the undo/redo stack for editor commands.
/// Supports command merging for continuous operations like brush strokes.
/// </summary>
public class CommandManager
{
    private readonly Stack<IEditorCommand> _undoStack = new();
    private readonly Stack<IEditorCommand> _redoStack = new();
    private readonly int _maxUndoLevels;

    /// <summary>Fired when the undo/redo stack changes</summary>
    public event EventHandler? StackChanged;

    /// <summary>Fired when a command is executed</summary>
    public event EventHandler<IEditorCommand>? CommandExecuted;

    /// <summary>Whether there are commands to undo</summary>
    public bool CanUndo => _undoStack.Count > 0;

    /// <summary>Whether there are commands to redo</summary>
    public bool CanRedo => _redoStack.Count > 0;

    /// <summary>Number of commands in the undo stack</summary>
    public int UndoCount => _undoStack.Count;

    /// <summary>Number of commands in the redo stack</summary>
    public int RedoCount => _redoStack.Count;

    /// <summary>Description of the next undo command</summary>
    public string? UndoDescription => _undoStack.TryPeek(out var cmd) ? cmd.Description : null;

    /// <summary>Description of the next redo command</summary>
    public string? RedoDescription => _redoStack.TryPeek(out var cmd) ? cmd.Description : null;

    public CommandManager(int maxUndoLevels = 100)
    {
        _maxUndoLevels = maxUndoLevels;
    }

    /// <summary>
    /// Execute a command and add it to the undo stack.
    /// Clears the redo stack.
    /// </summary>
    public void Execute(IEditorCommand command)
    {
        command.Execute();

        // Try to merge with previous command
        if (_undoStack.TryPeek(out var previous) && previous.CanMergeWith(command))
        {
            previous.MergeWith(command);
        }
        else
        {
            _undoStack.Push(command);

            // Limit undo stack size
            if (_undoStack.Count > _maxUndoLevels)
            {
                // Convert to list, remove oldest, convert back
                var list = _undoStack.ToList();
                list.RemoveAt(list.Count - 1);
                _undoStack.Clear();
                foreach (var cmd in list.AsEnumerable().Reverse())
                {
                    _undoStack.Push(cmd);
                }
            }
        }

        // Clear redo stack when new command is executed
        _redoStack.Clear();

        CommandExecuted?.Invoke(this, command);
        StackChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Undo the last command.
    /// </summary>
    /// <returns>True if a command was undone</returns>
    public bool Undo()
    {
        if (!CanUndo) return false;

        var command = _undoStack.Pop();
        command.Undo();
        _redoStack.Push(command);

        StackChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Redo the last undone command.
    /// </summary>
    /// <returns>True if a command was redone</returns>
    public bool Redo()
    {
        if (!CanRedo) return false;

        var command = _redoStack.Pop();
        command.Execute();
        _undoStack.Push(command);

        StackChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Clear all undo/redo history.
    /// </summary>
    public void Clear()
    {
        _undoStack.Clear();
        _redoStack.Clear();
        StackChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Begin a compound command that groups multiple commands into one undo step.
    /// </summary>
    public CompoundCommandBuilder BeginCompound(string description)
    {
        return new CompoundCommandBuilder(this, description);
    }

    /// <summary>
    /// Internal method to push a compound command directly to the undo stack.
    /// Used by CompoundCommandBuilder.
    /// </summary>
    internal void PushCompoundToUndoStack(IEditorCommand compound)
    {
        _undoStack.Push(compound);
        _redoStack.Clear();
        StackChanged?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>
/// Builder for creating compound commands that group multiple operations.
/// </summary>
public class CompoundCommandBuilder : IDisposable
{
    private readonly CommandManager _manager;
    private readonly CompoundCommand _compound;
    private bool _committed = false;

    internal CompoundCommandBuilder(CommandManager manager, string description)
    {
        _manager = manager;
        _compound = new CompoundCommand(description);
    }

    /// <summary>Add a command to the compound (executes immediately)</summary>
    public void Add(IEditorCommand command)
    {
        command.Execute();
        _compound.Add(command);
    }

    /// <summary>Commit the compound command to the undo stack</summary>
    public void Commit()
    {
        if (_committed || _compound.Count == 0) return;

        _committed = true;
        // Don't execute - commands were already executed when added
        _manager.PushCompoundToUndoStack(_compound);
    }

    /// <summary>Cancel and undo all commands in the compound</summary>
    public void Cancel()
    {
        if (_committed) return;
        _compound.Undo();
    }

    public void Dispose()
    {
        if (!_committed)
        {
            Commit();
        }
    }
}

/// <summary>
/// A command that groups multiple commands into a single undo step.
/// </summary>
internal class CompoundCommand : IEditorCommand
{
    private readonly List<IEditorCommand> _commands = new();

    public string Description { get; }
    public int Count => _commands.Count;

    public CompoundCommand(string description)
    {
        Description = description;
    }

    public void Add(IEditorCommand command)
    {
        _commands.Add(command);
    }

    public void Execute()
    {
        foreach (var command in _commands)
        {
            command.Execute();
        }
    }

    public void Undo()
    {
        // Undo in reverse order
        for (int i = _commands.Count - 1; i >= 0; i--)
        {
            _commands[i].Undo();
        }
    }
}
