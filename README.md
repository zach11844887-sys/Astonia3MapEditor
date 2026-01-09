# Astonia 3 Map Editor

A modern, cross-platform map editor for Astonia 3 built with AvaloniaUI (.NET 8).

## Features

### Current
- **Isometric Map Rendering** - Hardware-accelerated rendering with SkiaSharp
- **Drawing Tools** - Brush, Fill, Select, Pipette, Rectangle, Line, Ellipse, Eraser
- **Undo/Redo** - Full command pattern with unlimited undo history
- **Sprite Loading** - Load sprites from Astonia client `gx*.zip` files
- **Virtual Sprite Mapping** - Automatic mapping for 59xxx virtual sprites
- **Entity Browser** - Browse and place characters (.chr) and items (.itm)
- **Minimap Navigation** - Click-to-navigate overview
- **Flag Overlay** - Visual display of tile flags (MoveBlock, SightBlock, etc.)
- **SSH Server Integration** - Connect to server for live map reloading
- **Dark Theme UI** - Professional VS Code-inspired interface

### Planned
- Drag-and-drop sprite and prefab placement
- Local-first editing with Pull/Push server sync
- Prefab system with categories and thumbnails
- Custom sprite import
- Enhanced entity editing

## Getting Started

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Visual Studio 2022, JetBrains Rider, or VS Code

### Building
```bash
git clone https://github.com/YOUR_USERNAME/Astonia3MapEditor.git
cd Astonia3MapEditor
dotnet restore
dotnet build
```

### Running
```bash
dotnet run --project src/Astonia3.Editor
```

## Usage

### Loading Sprites
1. Go to **File > Open Sprites Folder**
2. Select your Astonia client `res` folder containing `gx*.zip` files
3. Wait for sprites to load (progress shown in status bar)

### Loading Maps
1. Go to **File > Open Map**
2. Select a `.map` file from the server `zones/` folder
3. The map will render in the main canvas

### Drawing Tools
| Tool | Shortcut | Description |
|------|----------|-------------|
| Brush | B | Paint tiles with selected sprite |
| Fill | F | Flood fill area with sprite |
| Select | S | Select rectangular area |
| Pipette | P | Sample sprite from tile |
| Rectangle | R | Draw rectangles |
| Line | L | Draw lines |
| Ellipse | E | Draw ellipses |
| Eraser | X | Clear tile data |

### Layers
Maps have 4 sprite layers:
- **Ground 1** - Base terrain
- **Ground 2** - Terrain details
- **Foreground 1** - Objects (walls, furniture)
- **Foreground 2** - Overlays (shadows, effects)

Use the layer selector in the toolbar to choose which layer to edit.

### Tile Flags
Toggle tile flags in the Inspector panel:
- `MF_MOVEBLOCK` - Blocks movement
- `MF_SIGHTBLOCK` - Blocks line of sight
- `MF_INDOORS` - Indoor area
- `MF_NOLIGHT` - No ambient light
- And more...

### Server Integration
1. Go to **Server > Connection Settings**
2. Enter SSH credentials for your Astonia server
3. After saving a map, click **Reload Map** to hot-reload on server

### Keyboard Shortcuts
| Action | Shortcut |
|--------|----------|
| New Map | Ctrl+N |
| Open Map | Ctrl+O |
| Save Map | Ctrl+S |
| Undo | Ctrl+Z |
| Redo | Ctrl+Y |
| Copy | Ctrl+C |
| Paste | Ctrl+V |
| Delete Selection | Delete |
| Zoom In | Ctrl++ or Mouse Wheel |
| Zoom Out | Ctrl+- or Mouse Wheel |
| Pan | Right-click drag or Arrow keys |

## File Formats

### Map Files (.map)
Text-based format with key-value pairs:
```
field="0,0"
gsprite=12345
fsprite=0
flag=MF_MOVEBLOCK
;
```

### Entity Files (.chr, .itm)
Semicolon-delimited entries:
```
city_guard:
name="Guard"
sprite=203
flag=CF_NOATTACK
V_HP=100
driver=7
;
```

## Project Structure
```
Astonia3MapEditor/
├── src/
│   ├── Astonia3.Editor/           # UI (Views, ViewModels)
│   │   ├── Views/
│   │   ├── ViewModels/
│   │   └── Assets/
│   └── Astonia3.Editor.Core/      # Core logic
│       ├── Models/                # Map, Sprite, Entity models
│       ├── Services/              # File I/O, Server connection
│       ├── Commands/              # Undo/Redo commands
│       ├── Tools/                 # Drawing tools
│       └── Rendering/             # Isometric renderer
```

## Contributing
See [CONTRIBUTING.md](CONTRIBUTING.md) for development guidelines.

## Roadmap
See [TODO.md](TODO.md) for planned features and known issues.

## License
MIT License - see [LICENSE](LICENSE) for details.

## Acknowledgments
- Original Astonia 3 by Intent Software
- [AvaloniaUI](https://avaloniaui.net/) - Cross-platform UI framework
- [SkiaSharp](https://github.com/mono/SkiaSharp) - 2D graphics library
- [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) - MVVM toolkit
