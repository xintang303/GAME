# AGENTS.md - AI Coding Agent Guide

## Project Overview

This is a **Godot 4.6 C# game project** (项目名称: "新建游戏项目" / New Game Project). It is currently a fresh project with minimal content - essentially a project template waiting for implementation.

### Key Facts
- **Engine**: Godot 4.6.1 (Mono/C# version)
- **Language**: C# (with Godot C# API)
- **Renderer**: Forward Plus with D3D12 driver on Windows
- **Physics**: Jolt Physics (for 3D)
- **Project Status**: New/Empty - no scripts or scenes created yet

## Technology Stack

| Component | Technology |
|-----------|------------|
| Game Engine | Godot 4.6 |
| Programming Language | C# (.NET) |
| Rendering API | D3D12 (Windows) |
| Physics Engine | Jolt Physics |
| Version Control | Git |

## Project Structure

```
新建游戏项目11/
├── .godot/              # Godot editor cache (ignored by git)
├── .git/                # Git repository
├── 1/                   # Subdirectory (appears to contain nested git repo - possibly legacy)
├── icon.svg             # Project icon
├── icon.svg.import      # Godot import file for icon
├── project.godot        # Main Godot project configuration
├── .editorconfig        # Editor configuration (UTF-8 charset)
├── .gitattributes       # Git attributes
├── .gitignore           # Git ignore rules
├── PROJECT_STRUCTURE.md # (Empty - for future documentation)
├── README_AI.md         # Brief AI coding guidelines
└── TASKS.md             # (Empty - for future task tracking)
```

## Intended Architecture (Planned)

Based on `README_AI.md`, the following core systems are planned:

### Autoload Singletons (Auto-loaded Global Systems)
- **GameState**: Manages global game flags and state
- **GameClock**: Countdown timer system affecting gameplay

### Core Managers
- **MissionManager**: Controls mission flow and objectives
- **EndingManager**: Handles game ending resolution based on player actions and timer

### Gameplay Mechanics (Planned)
- Player can collect items: key or explosive
- Multiple ways to complete objectives
- Timer affects game outcome

## Development Conventions

### Coding Rules (MUST FOLLOW)
1. **Use Godot C# API only** - Do NOT use Unity API
2. **Keep scripts small and modular** - Avoid large monolithic classes
3. **Follow Godot naming conventions** for C# scripts

### File Naming
- C# scripts: PascalCase (e.g., `GameState.cs`, `MissionManager.cs`)
- Scene files: snake_case (e.g., `main_menu.tscn`, `player_character.tscn`)
- Resources: snake_case preferred

### Editor Configuration
- **Charset**: UTF-8 (enforced by `.editorconfig`)
- Root editor config is set at project root

## Build and Run Commands

### Opening the Project
1. Open Godot 4.6.1 (Mono version)
2. Select `project.godot` or import the project folder

### Building C# Code
- From Godot Editor: Click "Build" button or press F5
- From CLI: Use `dotnet build` (requires .NET SDK)

### Running the Project
- From Godot Editor: F5 (Play) or F6 (Play Scene)
- From CLI: Use Godot CLI with `--path` argument

## Git Branches

| Branch | Purpose |
|--------|---------|
| `main` | Main development branch |
| `system` | System/feature development branch (currently active) |
| `origin/main` | Remote main branch |
| `origin/system` | Remote system branch |

Current active branch: `system`

## Testing Strategy

Currently undefined - no test framework or tests exist yet. Consider:
- Godot's built-in testing tools (GUT - Godot Unit Testing)
- Manual testing through scene playback

## Security Considerations

- `.godot/` folder is git-ignored (contains editor cache, not source code)
- `android/` folder is git-ignored (for Android build exports)
- No sensitive credentials should be committed to the repository

## Useful References

- Godot 4 C# Documentation: https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/
- Godot C# API: Use Godot namespace classes (Node, SceneTree, etc.)

## Notes for AI Agents

1. This is a **new/empty project** - most game systems need to be built from scratch
2. Follow the planned architecture in README_AI.md when implementing features
3. Always use Godot C# API, never Unity API
4. Keep code modular and well-organized
5. Chinese is the primary language for project name and documentation context
