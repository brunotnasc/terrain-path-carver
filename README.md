# Terrain Path Carver

A Unity research prototype for shaping virtual terrain along roads, railways, and river channels. Given a heightmap and a 3D path, it cuts into high ground and fills low ground so the terrain surface follows the path cleanly.

> **Project status:** Originally developed in 2019–2020 for my M.Sc. research in Computer Science at UFSM and updated to Unity 6.3 (`6000.3.23f1`, Built-in Render Pipeline) for preservation. Kept online as a reference prototype; no active feature development is planned.

## How It Works

C# converts input polylines into 3D Bézier splines and indexes the curve segments in a spatial hash. An HLSL compute shader evaluates nearby segments for each heightmap texel and writes a non-destructive displacement map, using adjustable flat-bed width (*w*), smoothing falloff (*λ*), and curvature-based lateral banking.

![Input heightmap and displacement map above two views of the same hillside before and after a winding path is carved.](docs/images/terrain-path-carving.jpg)

*(a) Input heightmap. (b) Displacement map showing cuts in dark tones and fills in light tones. (c–d) Terrain before and after carving. Adapted from Nascimento (2020) and Nascimento, Pozzer & Franzin (2019).*

### 2020 M.Sc. Upgrade & GPU Benchmarks

My [SBGames 2019 paper (PDF)](https://www.sbgames.org/sbgames2019/files/papers/ComputacaoFull/198326.pdf) evaluated curves via discrete LUT samples in a GPU spatial hash (~3–8 ms at `2048×2048`). In my [2020 M.Sc. dissertation (UFSM, Portuguese PDF)](https://repositorio.ufsm.br/bitstream/handle/1/22448/DIS_PPGCC_2020_NASCIMENTO_BRUNO.pdf), I redesigned the pipeline for analytical GPU evaluation:

- **Cubic-to-quadratic reduction:** 3D cubic splines are split at XZ inflection points and approximated with quadratic Bézier segments, enabling closed-form analytical point-to-curve distance on the GPU without discrete sampling error.
- **Compact AABB spatial hash:** Indexing expanded analytical curve bounding boxes reduced auxiliary VRAM usage to ~13 KiB for 84 curves.
- **Sub-millisecond baking:** Reached **~0.68 ms** for a `2048×2048` heightmap (84 curves on an NVIDIA GTX 1070), an **8×–12× speedup** over the 2019 LUT method, benchmarked across `2×2`, `8×8`, and `32×32` thread groups for clustered and dispersed paths.

## Visual Results

[![Watch Bruno Nascimento's terrain carving demo on YouTube](https://i.ytimg.com/vi/p_NPN3WVPjk/hqdefault.jpg)](https://www.youtube.com/watch?v=p_NPN3WVPjk)

[Watch the prototype in action on YouTube](https://www.youtube.com/watch?v=p_NPN3WVPjk).

<a href="docs/images/road-rail-river.jpg"><img src="docs/images/road-rail-river.jpg" alt="Roads cut into a snowy mountainside, a locomotive on a graded track, and a river channel crossing a valley." width="640"></a>

*Mountain roads, a graded railway bed, and a river channel shaped with the same GPU carving pipeline.*

<a href="docs/images/path-carving.jpg"><img src="docs/images/path-carving.jpg" alt="Three views of a hillside showing red input points, the carved path, and a close-up of a cut through a ridge." width="640"></a>

*Input control points (red), the fitted 3D spline carved into the hillside, and a close-up cut through a ridge.*

<a href="docs/images/path-profile.jpg"><img src="docs/images/path-profile.jpg" alt="Four cross-sections of the same path with different widths and smoothing distances." width="640"></a>

*Cross-sections illustrating how flat-bed width (w) and smoothing falloff (λ) control slope blending.*

## Where to Look in the Code

- [`Assets/Shaders/Compute/Resources/PathBaker.compute`](Assets/Shaders/Compute/Resources/PathBaker.compute): 24-variant GPU compute pipeline for baking path displacement maps and A/B kernel benchmarking.
- [`Assets/Shaders/ProceduralTerrain/VectorFeatures.cginc`](Assets/Shaders/ProceduralTerrain/VectorFeatures.cginc): Analytical quadratic Bézier distance, iterative baselines, and smooth blending functions.
- [`Assets/Scripts/Bezier/BezierCurve3D.cs`](Assets/Scripts/Bezier/BezierCurve3D.cs): Cubic-to-quadratic reduction, inflection splitting, and iterative handle height smoothing.
- [`Assets/Scripts/Path/PathHash.cs`](Assets/Scripts/Path/PathHash.cs) & [`PathBaker.cs`](Assets/Scripts/Path/PathBaker.cs): Curve AABB spatial hash construction and compute buffer dispatch.
- [`Assets/Scripts/Terrain/TerrainQuadtree.cs`](Assets/Scripts/Terrain/TerrainQuadtree.cs) & [`TerrainRenderer.cs`](Assets/Scripts/Terrain/TerrainRenderer.cs): Pooled quadtree LOD and `DrawMeshInstancedIndirect` terrain rendering.

## Running the Prototype

1. Ensure [Git LFS](https://git-lfs.com/) is installed (`git lfs pull`) so the source PSD heightmaps are fetched.
2. Open the project in **Unity `6000.3.23f1`** (Built-in Render Pipeline) and load `Assets/Scenes/NewTerrainScene.unity`.
3. Enter **Play Mode** to create/edit splines interactively or benchmark path presets from `SavedPaths/` (copy any preset to `Paths_Export.json` in the target load directory and click **Load Paths** in the in-app GUI).

*Scope note: Built as a single-heightmap research prototype for interactive Editor benchmarking; `TerrainErosion.compute` is an unimplemented stub.*

## Publications & Credits

- **Paper:** Bruno Torres do Nascimento, Cesar Tadeu Pozzer, and Flavio Paulus Franzin, *"Procedural Editing of Virtual Terrains Using 3D Bézier Curves,"* SBGames 2019. [PDF](https://www.sbgames.org/sbgames2019/files/papers/ComputacaoFull/198326.pdf)
- **M.Sc. Dissertation:** Bruno Torres do Nascimento, *"Edição Procedimental de Terrenos Virtuais Utilizando Curvas de Bézier 3D de Baixo Grau em GPU,"* UFSM, 2020. [PDF (Portuguese)](https://repositorio.ufsm.br/bitstream/handle/1/22448/DIS_PPGCC_2020_NASCIMENTO_BRUNO.pdf)
- **Third-Party Assets:** Skyboxes from [AllSky Free: 10 Sky / Skybox Set](https://assetstore.unity.com/packages/2d/textures-materials/sky/allsky-free-10-sky-skybox-set-146014) by Richard Whitelock; water shaders from Unity Standard Assets; JSON serialization via Json.NET for Unity. Original project source code is licensed under [MIT](LICENSE).
