# Contributing to Astonia 3 Map Editor

Thank you for your interest in contributing! This document provides guidelines for contributing to the project.

## Development Setup

### Prerequisites
1. Install [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
2. Install an IDE:
   - [Visual Studio 2022](https://visualstudio.microsoft.com/) (Windows)
   - [JetBrains Rider](https://www.jetbrains.com/rider/) (Cross-platform)
   - [VS Code](https://code.visualstudio.com/) with C# extension

### Getting Started
```bash
# Clone the repository
git clone https://github.com/YOUR_USERNAME/Astonia3MapEditor.git
cd Astonia3MapEditor

# Restore dependencies
dotnet restore

# Build the project
dotnet build

# Run the application
dotnet run --project src/Astonia3.Editor
```

### Project Structure
```
src/
├── Astonia3.Editor/           # Main application
│   ├── Views/                 # AXAML UI files
│   ├── ViewModels/            # MVVM ViewModels
│   ├── Assets/                # Resources, themes
│   └── App.axaml              # Application entry
│
└── Astonia3.Editor.Core/      # Core library (no UI dependencies)
    ├── Models/                # Data models
    ├── Services/              # Business logic
    ├── Commands/              # Undo/Redo commands
    ├── Tools/                 # Drawing tools
    └── Rendering/             # Map rendering
```

## Code Style

### General Guidelines
- Follow standard C# naming conventions
- Use meaningful variable and method names
- Keep methods focused and under 50 lines when possible
- Add XML documentation for public APIs

### Naming Conventions
```csharp
// Classes: PascalCase
public class MapDocument { }

// Interfaces: I prefix + PascalCase
public interface IEditorCommand { }

// Methods: PascalCase
public void LoadMap(string path) { }

// Private fields: _camelCase
private readonly MapDocument _document;

// Properties: PascalCase
public string FilePath { get; set; }

// Local variables: camelCase
var spriteId = GetSpriteId();
```

### MVVM Pattern
- ViewModels should inherit from `ViewModelBase`
- Use `[ObservableProperty]` for bindable properties
- Use `[RelayCommand]` for commands
- Keep Views code-behind minimal (UI logic only)

```csharp
public partial class ExampleViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _name = "";

    [RelayCommand]
    private void DoSomething()
    {
        // Command logic
    }
}
```

### File Organization
- One class per file (exceptions for small related types)
- Group related files in folders
- Use meaningful folder names matching namespaces

## Making Changes

### Branch Strategy
- `main` - Stable release branch
- `develop` - Integration branch for features
- `feature/*` - Feature branches
- `fix/*` - Bug fix branches

### Workflow
1. Create a branch from `main` or `develop`
   ```bash
   git checkout -b feature/my-feature
   ```

2. Make your changes with clear commits
   ```bash
   git commit -m "Add drag-and-drop for sprites"
   ```

3. Push your branch
   ```bash
   git push origin feature/my-feature
   ```

4. Open a Pull Request

### Commit Messages
Write clear, concise commit messages:
- Use present tense ("Add feature" not "Added feature")
- First line: summary (50 chars max)
- Optional body: detailed explanation

```
Add drag-and-drop sprite placement

- Implement DragDropService for managing drag state
- Add drop handling to MapCanvas
- Show preview during drag operation
```

## Pull Requests

### Before Submitting
- [ ] Code builds without errors
- [ ] No compiler warnings
- [ ] New features have been tested manually
- [ ] Code follows project style guidelines
- [ ] Commit messages are clear

### PR Description
Include:
- Summary of changes
- Screenshots for UI changes
- Any breaking changes
- Related issues (use "Fixes #123" to auto-close)

## Adding New Features

### New Tool
1. Create class in `Core/Tools/` implementing `ITool`
2. Register in `ToolManager.cs`
3. Add toolbar button in `MainWindow.axaml`
4. Add keyboard shortcut if appropriate

### New Command (Undo/Redo)
1. Create class in `Core/Commands/` implementing `IEditorCommand`
2. Implement `Execute()` and `Undo()` methods
3. Use via `CommandManager.Execute(command)`

### New Panel
1. Create ViewModel in `ViewModels/`
2. Create View in `Views/Panels/`
3. Add to `MainWindow.axaml` layout
4. Wire up in `MainWindowViewModel`

## Testing

### Manual Testing Checklist
- [ ] Load sprites from client folder
- [ ] Load and save map files
- [ ] All drawing tools work correctly
- [ ] Undo/redo functions properly
- [ ] Entity browser displays items
- [ ] Minimap navigation works
- [ ] Server connection works (if applicable)

### Test Maps
Use maps from the server `zones/` folder for testing:
- `zones/1/above1.map` - Large outdoor map
- `zones/1/below1.map` - Indoor/dungeon map

## Getting Help

- Open an issue for bugs or feature requests
- Check existing issues before creating new ones
- Provide reproduction steps for bugs
- Include screenshots for UI issues

## Code of Conduct

- Be respectful and constructive
- Welcome newcomers
- Focus on the code, not the person
- Assume good intentions

Thank you for contributing!
