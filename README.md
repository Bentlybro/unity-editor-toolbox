# Unity Tools Collection

A collection of custom Unity Editor tools and utilities I've built to streamline my development workflow. These tools are designed to save time on repetitive tasks and improve productivity.

## Current Tools

### Terrain Auto Fill

Located in `AutoFill/` - Tools for quickly populating terrain with details.

#### Grass Auto Fill (`AutoFill/Grass/TerrainGrassAutoFill.cs`)
Editor window for automatically filling terrains with grass details and flowers.

- Access via `Tools > Terrain Grass Auto Fill`
- Configurable density ranges (1-2000 for grass, 0-1000 for flowers)
- Separate controls for base grass and flower layers
- Clumping and coverage controls for natural distribution
- Quick presets: MEGA DENSE, Dense Clumps, MAXIMUM
- One-click fill or clear entire terrain

#### Tree Auto Fill (`AutoFill/Trees/TerrainTreeAutoFill.cs`)
Editor window for intelligently placing trees across terrain with spacing controls.

- Access via `Tools > Terrain Tree Auto Fill`
- Place 10-5000 trees with configurable spacing
- Random scale and rotation variation
- Slope-aware placement with adjustable angle limits
- Collision avoidance system
- Quick presets: Light Forest, Dense Forest, JUNGLE
- One-click fill or clear entire terrain

## Installation

1. Clone or download this repository
2. Copy desired tool folders into your Unity project's `Assets/Editor` directory
3. Unity will automatically compile the scripts
4. Access tools from the Unity menu bar under `Tools`

## Usage

Each tool includes its own interface with intuitive controls and help text. Open the tool from the `Tools` menu and follow the on-screen instructions.

## Requirements

- Unity 2019.4 or newer
- No external dependencies (uses built-in Unity Editor API)

## License

MIT License - Free to use in personal and commercial projects.

---

More tools will be added as I build them. Each tool is designed to be standalone and focused on solving a specific problem.
