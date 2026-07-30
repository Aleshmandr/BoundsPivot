# Bounds Pivot

Bounds Pivot is an editor-only transform tool for Unity. It adds a combined Move, Rotate, and Scale handle to the Scene view and lets you place its virtual pivot relative to the selected object's rendered bounds.

The tool does not modify meshes, create wrapper GameObjects, or add runtime components. Once an edit is complete, the scene contains only ordinary Transform values.

![Bounds Pivot tool in the Unity Scene view](Documentation~/Images/BoundsPivot.png)

## Requirements

- Unity 6000.0 or newer

## Installation

In Unity, open **Window > Package Management > Package Manager**, choose **Install package from git URL**, and enter:

```text
https://github.com/Aleshmandr/BoundsPivot.git#master
```

You can also add the dependency directly to your project's `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.aleshmandr.bounds-pivot": "https://github.com/Aleshmandr/BoundsPivot.git#master"
  }
}
```

## Usage

1. Select one GameObject with an active Renderer on it or below it.
2. Activate **Bounds Pivot** in the Scene view Tools overlay.
3. The settings overlay appears automatically while the tool is active.
4. Set **Bounds Pivot** in the tool overlay. `(0, 0, 0)` is the lower bounds corner, `(1, 1, 1)` is the upper corner, and values outside that range are supported.
5. Use **Position** to place the virtual pivot in parent-local coordinates, or world coordinates when the object has no parent.
6. Use **Rotation** and **Scale**, or the combined transform handle, to transform the object around that pivot.

New objects use `(0.5, 0, 0.5)`, the center of the lower bounds face. Each saved scene object keeps its own last bounds-pivot setting in the project's `Library` cache.

## Limitations

- Only one scene GameObject can be edited at a time.
- Bounds are calculated from active and enabled child Renderers.
- The pivot is virtual and editor-only. Unity's built-in tools and runtime code continue to use the GameObject's actual Transform origin.
- Deleting the project's `Library` folder clears saved per-object pivot settings.

## License

Bounds Pivot is available under the [MIT License](LICENSE.md).
