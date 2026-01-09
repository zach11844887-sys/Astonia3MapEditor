# Astonia 3 Map Editor - TODO

## High Priority

### Drag-and-Drop Editing
- [x] Implement DragDropService for sprite dragging
- [x] Add drag initiation from sprite browser
- [x] Add drop handling on map canvas
- [x] Show sprite preview during drag
- [ ] Support drag-and-drop for entities (characters, items)

### Local-First Server Sync
- [x] Create ProjectSettings model for local projects
- [x] Implement SFTP pull (download from server)
- [x] Implement SFTP push (upload to server)
- [x] Add sync status indicators (synced, modified, conflict)
- [x] Create Sync Panel UI with Pull/Push buttons

### Prefab System
- [x] Design prefab storage format (JSON + thumbnails)
- [x] Create "Save as Prefab" from selection
- [x] Implement Prefab Browser panel with categories
- [x] Add prefab drag-and-drop placement
- [x] Generate thumbnail previews for prefabs
- [x] Support prefab search and filtering

### Documentation
- [x] Create README.md
- [x] Create CONTRIBUTING.md
- [x] Create TODO.md
- [x] Add LICENSE file
- [ ] Add screenshots to README

## Medium Priority

### Entity Editing
- [ ] Enhanced entity inspector with all properties
- [ ] Entity drag-and-drop from browser to map
- [ ] Create/edit entity definitions
- [ ] Entity search and filtering
- [ ] Preview entity sprites in browser

### Sprite Designer
- [ ] Import custom PNG sprites
- [ ] Auto-assign sprite IDs (100000+)
- [ ] Adjust sprite offsets with preview
- [ ] Save custom sprite library
- [ ] Isometric preview on sample tile

### UI Improvements
- [ ] Multi-select with Shift+Click
- [ ] Layer visibility toggles in toolbar
- [ ] Recent files menu (File > Recent)
- [ ] Auto-save with recovery
- [ ] Customizable keyboard shortcuts
- [ ] Status bar with cursor position and selection info

### Performance
- [ ] Sprite cache optimization
- [ ] Lazy loading for large maps
- [ ] Background thread for sprite loading
- [ ] Render culling for off-screen tiles

## Low Priority

### Advanced Features
- [ ] Import presets from original .pre files
- [ ] Export map as image (PNG)
- [ ] Batch operations on selections
- [ ] Find and replace sprites
- [ ] Map comparison/diff tool
- [ ] Template maps for quick start

### Customization
- [ ] Theme customization (colors)
- [ ] Toolbar customization
- [ ] Panel layout persistence
- [ ] Plugin system for custom tools

### Quality of Life
- [ ] Tooltip previews for sprites
- [ ] Grid snapping options
- [ ] Measurement tool
- [ ] Copy tile properties (flags only, sprites only)
- [ ] Quick flag toggles in context menu

## Completed

### Core Features
- [x] Isometric map rendering with SkiaSharp
- [x] Load/save Astonia 3 .map file format
- [x] Sprite loading from gx*.zip archives
- [x] Virtual sprite mapping (59xxx range)
- [x] Drawing tools (Brush, Fill, Select, Pipette, Rect, Line, Ellipse, Eraser)
- [x] Undo/redo with command pattern
- [x] Entity browser for characters and items
- [x] Minimap with click-to-navigate
- [x] Flag overlay visualization
- [x] SSH server integration for map reloading
- [x] Dark theme UI
- [x] Zoom and pan controls
- [x] 4-layer sprite system
- [x] Tile inspector panel

### Drag-and-Drop (New)
- [x] DragDropService for cross-component drag management
- [x] Sprite drag from browser with threshold detection
- [x] Drop handling with sprite placement commands
- [x] Drag preview rendering on canvas

### Server Sync (New)
- [x] ProjectSettings model for local project configuration
- [x] SFTP-based Pull/Push operations
- [x] Sync status indicators
- [x] Sync Panel UI in right sidebar

### Prefab System (New)
- [x] JSON-based prefab storage format
- [x] PrefabService for CRUD operations
- [x] PrefabBrowserView with categories
- [x] Prefab drag-and-drop placement
- [x] PlacePrefabCommand with undo support

## Known Issues

### Rendering
- [ ] Some 59xxx sprites may not map correctly (need to verify all mappings)
- [ ] Large maps (256x256) may have slight lag during full render

### File Handling
- [ ] Entity references not validated on load
- [ ] No warning for unsaved changes on close

### UI
- [ ] Sprite browser pagination could be smoother
- [ ] Minimap doesn't update during editing (refresh required)

## Future Ideas

These are ideas for future consideration, not committed plans:

- **Collaborative editing** - Multiple users editing same map
- **Version control integration** - Git-like history for maps
- **Scripting support** - Lua/Python for automated editing
- **3D preview mode** - Alternative view for visualization
- **Asset manager** - Centralized sprite/entity management
- **Map validator** - Check for common issues (unreachable areas, etc.)
