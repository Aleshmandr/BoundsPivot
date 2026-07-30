# Changelog

All notable changes to this package are documented in this file.

## [1.0.1] - 2026-07-30

### Fixed

- Keep zero Position and Rotation values stable instead of exposing floating-point residuals.
- Calculate bounds and pivot placement in local space to avoid world-matrix precision loss.

## [1.0.0] - 2026-07-30

### Changed

- Promote Bounds Pivot to its first stable release.

### Fixed

- Draw Scene view bounds helpers only during repaint events to prevent transient editor artifacts.

## [0.1.1] - 2026-07-30

### Changed

- Show the settings overlay automatically only while the Bounds Pivot tool is active.
- Use immediate Transform-style vector fields for pivot, position, rotation, and scale.
- Apply rotation and scale around the configured virtual pivot.

## [0.1.0] - 2026-07-30

### Added

- Combined Move, Rotate, and Scale Scene view tool.
- Unbounded bounds-relative virtual pivot.
- Parent-local and world-space pivot positioning.
- Per-object pivot cache stored in the project's Library folder.
- Light and dark Unity toolbar icons.
