# Player assets

- `index.html` — standalone animation preview page for Rio.
- `assets/character/rio.png` — transparent 40×48 idle character image.
- `assets/animations/` — horizontal PNG sprite sheets for seven motions in four directions.
- `animation-manifest.json` — frame sizes, frame rates, directions, and sheet paths.
- `tools/export-sprites.mjs` — regenerates the PNG sheets from the renderer in the project `index.html`.

## Unity import

Import a sheet as a Sprite, set **Sprite Mode** to **Multiple**, **Filter Mode** to **Point (no filter)**, and **Compression** to **None**. Slice each sheet on a 40×48 grid. Use the frame rate listed in `animation-manifest.json`.

To open the preview locally, open `index.html` in a browser or serve the `Player` folder with a local HTTP server.
