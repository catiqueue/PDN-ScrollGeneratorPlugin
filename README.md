# PDN-ScrollGeneratorPlugin

Scroll Ornament Generator plugin for Paint.NET.

From wikipedia, under Scroll (art): "The scroll in art is an element of ornament and graphic design featuring spirals and rolling incomplete circle motifs, some of which resemble the edge-on view of a book or document in scroll form, though many types are plant-scrolls, which loosely represent plant forms such as vines, with leaves or flowers attached. Scrollwork is a term for some forms of decoration dominated by spiralling scrolls, today used in popular language for two-dimensional decorative flourishes and arabesques of all kinds, especially those with circular or spiralling shapes."

The scroll motif is ubiquitous in the decorative traditions all over the world. Unfortunately, it's a pain to draw by hand, and the more complex of a design you want, the harder it is to plan out where and how to place the next swirl to keep it from looking stunted or artificial. I felt like the process could be improved with a bit of computation, and decided to give it a try with this plugin for Paint.NET (there's also a standalone app version to be found at https://github.com/annayudovin/ScrollPatternGen)

## Building

The plugin targets **.NET 11** (`net11.0-windows`) and is written against the
[`catiqueue.PaintDotNet.Toolkit`](https://www.nuget.org/packages/catiqueue.PaintDotNet.Toolkit) NuGet
package and the `Paint.NET.Plugin.SDK` reference assemblies.

```powershell
dotnet build -c Release
```

The Release build trims and merges the toolkit into a single `ScrollGenerator.dll` (in
`bin\Release\net11.0-windows`) that can be copied into Paint.NET's `Effects` folder. After that, the
plugin shows up in the Effects menu under Render > Scroll Ornament.

A Debug build produces `ScrollGenerator.dll` plus the toolkit DLL beside it, which is what the
included `Properties\launchSettings.json` F5 profile launches Paint.NET with.

## Deploying

`deploy-release.ps1` (or the `deploy-release.bat` wrapper) builds the Release single-DLL output,
locates Paint.NET with `scripts\Find-PaintDotNet.ps1`, stops any running Paint.NET, copies
`ScrollGenerator.dll` into Paint.NET's `Effects` folder (requesting UAC elevation only for the copy),
and launches Paint.NET:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\deploy-release.ps1
```

Options: `-PaintDotNetDir <path>` to point at a specific Paint.NET installation, and `-NoLaunch` to
skip starting Paint.NET after the copy. The finder script also honours the `PaintDotNetRuntimeDir`
and `PAINTDOTNET_DIR` environment variables.

## Project layout

- `Plugin.cs` - the `CpuPluginBase<Options>` plugin: UI tree built with `UiBuilder`, bindings, and
  row rendering.
- `Options.cs` - bound options model (`PluginOptions<Options>`).
- `Info.cs` - plugin metadata (`PluginInfoBase`): name, author, icon, submenu.
- `ScrollTab.cs` - the four configuration tabs (Style, Random, Color, More).
- `LeafSizeMode.cs`, `ColorChoice.cs`, `ResproutMode.cs`, `TwinMode.cs`, `TwinRatioMode.cs`,
  `OriginAngleMode.cs` - immutable mode values produced by the tool selectors.
- `AngleNode.cs` - custom value node extending the toolkit's value-node base to render Paint.NET's
  angle chooser control with 3 decimal places.
- `SpiralSettings.cs`, `RenderStyle.cs`, `ScrollShape.cs` - immutable generator settings, colors and
  stroke style, and the pixel-queryable ornament model (grown tree flattened into grid-indexed
  stroke segments, with `Coverage(x, y)` and `ColorAt(x, y)` queries).
- `SpiralConfig.cs`, `SpiralTree.cs`, `SpiralNode.cs`, `Polygon.cs`, `Trig.cs` - the spiral tree
  generator (formerly static `Configs` state, now an instance configuration owned by each shape).
- `scripts\Find-PaintDotNet.ps1` - Paint.NET installation discovery script (copied from the
  PaintDotNet.Toolkit repository), used by `deploy-release.ps1`.

## How the toolkit rewrite is structured

- The dialog is a root panel (`Maximum Number of Nodes`) over a four-page tab set: **Style**,
  **Random**, **Color**, and **More**, built with `UiBuilder` / `Tabset<ScrollTab>`.
- Numeric choices are integer sliders with explicit defaults: **Style Options** (1-5, default 3),
  **Maximum Number of Leaves** (2-7, default 7), **Leaf Size Randomness** (0=None, 1=Some, 2=Lots),
  **Shift** and **Spread**.
- Every boolean rule from the classic dialog is a tool selector (`ToolSelect<T>`) instead of paired
  checkboxes; the selected tab is the rule's outcome and produces the option value:
  - **Style**: *Leaf Size* - `Graduated` (with a nested *Direction* selector: `Large-To-Small` /
    `Small-To-Large`) or `Uniform`.
  - **Random**: *Maximum Number of Leaves* - `Fixed` / `Random`; *Re-Seed* button.
  - **Color**: *Colors* - `Selected Colors` (background + ornament color wheels) or `Random
    Complement`; *Line* - `Normal Line` / `Thicker Line`.
  - **More**: *Resprout* - `Off` / `On` (angle chooser); *Origin* - `Twin Curl` (with a nested
    *Curl Size Ratio* selector: `Fixed` slider / `Random`) or `Single Curl`; *Origin Angle* -
    `Fixed Angle` (angle chooser) / `Random Angle`.
- Tool selectors and sliders bind their values directly to `Options` (`model.Bind(...)`); the
  generator settings are combined from them with `BindSourceGroup.FromProviders(...).Map(...)`, and
  the color wheels (`ManagedColor`) are converted to sRGB `ColorBgra32` when the `ColorChoice` is
  built.
- A derived binding creates the `ScrollShape` from `(settings, render style, seed, document size)`.
  The shape is memoized, so it is rebuilt only when the configuration, the seed ("Re-Seed"), or
  the document size changes. It holds the flattened stroke segments in a uniform grid; every
  output pixel is rendered in `OnPixelRender` by asking the shape for the stroke coverage at that
  pixel (`ColorAt`) and blending the ornament color over the background.
- `ManagedColor` is used at the UI boundary; the random-complement color option pulls its color
  pair from the same seeded generator RNG so the pattern is reproducible for a given seed.

## Screenshots

These screenshots are of the **original version** of the plugin
([annayudovin/PDN-ScrollGeneratorPlugin](https://github.com/annayudovin/PDN-ScrollGeneratorPlugin));
the current toolkit-based rewrite has a different dialog layout.

<img width="525" alt="demo" src="https://github.com/annayudovin/PDN-ScrollGeneratorPlugin/assets/104697144/c8ceffa7-cb79-4b0d-87a0-e047f8af916d">
<img width="480" alt="style" src="https://github.com/annayudovin/PDN-ScrollGeneratorPlugin/assets/104697144/3c14edc8-9c03-4506-9d15-7a60709ace75">
<img width="524" alt="style2" src="https://github.com/annayudovin/PDN-ScrollGeneratorPlugin/assets/104697144/267aaad1-5ead-4539-a1c8-723306a7ff3b">
<img width="525" alt="random" src="https://github.com/annayudovin/PDN-ScrollGeneratorPlugin/assets/104697144/d398c3b7-12f0-4afb-8c42-322af63f909b">
<img width="525" alt="color" src="https://github.com/annayudovin/PDN-ScrollGeneratorPlugin/assets/104697144/f9048f26-00f8-4798-b0b5-f326984d35e3">
<img width="525" alt="more" src="https://github.com/annayudovin/PDN-ScrollGeneratorPlugin/assets/104697144/8c416147-1048-4f59-8ddd-c8aa6df9f914">
