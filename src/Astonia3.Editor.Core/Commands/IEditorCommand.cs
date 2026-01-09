namespace Astonia3.Editor.Core.Commands;

/// <summary>
/// Interface for undoable/redoable editor commands.
/// Implements the Command pattern for map editing operations.
/// </summary>
public interface IEditorCommand
{
    /// <summary>Human-readable description of the command for UI display</summary>
    string Description { get; }

    /// <summary>Execute the command (do the action)</summary>
    void Execute();

    /// <summary>Undo the command (reverse the action)</summary>
    void Undo();

    /// <summary>Whether this command can be merged with another command of the same type</summary>
    bool CanMergeWith(IEditorCommand other) => false;

    /// <summary>Merge another command into this one (for continuous brush strokes, etc.)</summary>
    void MergeWith(IEditorCommand other) { }
}
