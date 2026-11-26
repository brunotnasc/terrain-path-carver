# Terrain Path Carver

A Unity research prototype for shaping terrain along roads, railways, and river channels. Given a heightmap and a path, it cuts into high ground and fills low ground so the terrain follows the path’s elevation.

## How it works

C# converts input polylines into 3D Bézier splines and indexes the curve segments in a spatial hash. An HLSL compute shader checks nearby segments for each heightmap sample and writes a displacement map. Adjustable width and falloff control how the path blends into the surrounding terrain.

![Input heightmap and displacement map above two views of the same hillside before and after a winding path is carved.](docs/images/terrain-path-carving.jpg)

*(a) Input heightmap. (b) Displacement map showing cuts in dark tones and fills in light tones. (c–d) Terrain before and after carving. [Nascimento (2020), fig. 9.6](https://repositorio.ufsm.br/bitstream/handle/1/22448/DIS_PPGCC_2020_NASCIMENTO_BRUNO.pdf#page=48), adapted from [Nascimento, Pozzer & Franzin (2019), fig. 11](https://www.sbgames.org/sbgames2019/files/papers/ComputacaoFull/198326.pdf#page=7).*

## Visual results

[Watch the prototype in action on YouTube](https://www.youtube.com/watch?v=p_NPN3WVPjk). The figures below are from the [SBGames 2019 paper](https://www.sbgames.org/sbgames2019/files/papers/ComputacaoFull/198326.pdf).

<a href="docs/images/road-rail-river.jpg"><img src="docs/images/road-rail-river.jpg" alt="Roads cut into a snowy mountainside, a locomotive on a graded track, and a river channel crossing a valley." width="520"></a>

**Figure 14.** The same carving method shapes the ground for mountain roads, a railway bed, and a river channel.

<a href="docs/images/path-carving.jpg"><img src="docs/images/path-carving.jpg" alt="Three views of a hillside showing red input points, the carved path, and a close-up of a cut through a ridge." width="440"></a>

**Figure 13.** The red points mark the input path. The middle view shows the fitted curve carved into the hillside, and the close-up shows where it cuts through a ridge.

<a href="docs/images/path-profile.jpg"><img src="docs/images/path-profile.jpg" alt="Four cross-sections of the same path with different widths and smoothing distances." width="720"></a>

**Figure 9.** Path width (*w*) sets the width of the flat bed. Smoothing distance (*λ*) controls how gradually its edges meet the surrounding slope.

## Research

The prototype was developed for *Procedural Editing of Virtual Terrains Using 3D Bézier Curves* by Bruno Torres do Nascimento, Cesar Tadeu Pozzer, and Flavio Paulus Franzin, published at SBGames 2019. [Read the paper (PDF)](https://www.sbgames.org/sbgames2019/files/papers/ComputacaoFull/198326.pdf).

In his [2020 master’s dissertation (UFSM, PDF)](https://repositorio.ufsm.br/bitstream/handle/1/22448/DIS_PPGCC_2020_NASCIMENTO_BRUNO.pdf), Nascimento used the prototype to validate a revised method that approximates cubic Bézier curves with quadratic segments so the GPU can compute point-to-curve distances analytically.
