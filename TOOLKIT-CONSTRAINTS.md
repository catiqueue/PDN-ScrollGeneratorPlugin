# Paint.NET Toolkit Notes

Things that have no direct equivalent in `catiqueue.PaintDotNet.Toolkit` when porting a classic
`PropertyBasedEffect`, and how they were handled here.

## 1. No property rules (`ReadOnlyBoundToBooleanRule`, `SetTargetWhenSourceEqualsAnyValueRule`)

Boolean rules ("X enables/disables Y", "A and B are opposites") are expressed as **tool selectors**
instead of paired checkboxes. The selected tab *is* the rule's outcome and produces the option value.

```csharp
// Leaf size: Graduated (with nested direction selector) or Uniform.
var leafSize = styleTab.ToolSelect<LeafSizeMode>("LeafSize");
var graduatedTab = leafSize.Tool("Graduated").Display("Graduated");
var direction = graduatedTab.ToolSelect<bool>("Direction");
direction.ConstantTool("LargeToSmall", false).Display("Large-To-Small");
direction.ConstantTool("SmallToLarge", true).Display("Small-To-Large");
graduatedTab.Value(direction, smallToLarge => LeafSizeMode.Graduated(smallToLarge));
leafSize.ConstantTool("Uniform", LeafSizeMode.Uniform).Display("Uniform");

// Fixed vs Random.
var randomLeafCount = randomTab.ToolSelect<bool>("RandomLeafCount");
randomLeafCount.ConstantTool("Fixed", false).Display("Fixed");
randomLeafCount.ConstantTool("Random", true).Display("Random");
```

A tool tab may be empty (a constant tool) — the tab still binds a value.

## 2. No radio-button / enum choice controls

Numeric choices became **integer sliders with explicit defaults**:

```csharp
var styleOption = styleTab.Int("StyleOption", 3, 1, 5).Display("Style Options (1-5):");
var leafCount = styleTab.Int("LeafCount", 7, 2, 7).Display("Maximum Number of Leaves (2-7):");
var leafSizeRandomness = randomTab.Int("LeafSizeRandomness", 0, 0, 2)
  .Display("Leaf Size Randomness (0=None, 1=Some, 2=Lots):");
```

Two-way choices (large-to-small / small-to-large, selected / random complement, normal / thicker
line, fixed / random) are two-tab tool selectors, e.g.:

```csharp
var colors = colorTab.ToolSelect<ColorChoice>("Colors");
var selectedColorsTab = colors.Tool("Selected").Display("Selected Colors");
var backgroundColor = selectedColorsTab.Colorwheel("BackgroundColor", defaultBackgroundColor);
var scrollColor = selectedColorsTab.Colorwheel("ScrollColor", defaultScrollColor);
selectedColorsTab.Value(backgroundColor, scrollColor,
  (bg, fg) => ColorChoice.Selected(ToOpaquePixel(bg), ToOpaquePixel(fg)));
colors.ConstantTool("Random", ColorChoice.Random).Display("Random Complement");
```

## 3. No angle-chooser control node

The toolkit's value-node base is public, so a small custom node switches its control type the same
way the toolkit's own `UiSeedNode` switches to an increment button:

```csharp
internal sealed class AngleNode : UiValueNodeBase<double> {
  public AngleNode(UiKey key, double defaultValue, InclusiveRange<double> valueRange, string? displayName = null, int decimalPlaces = 3)
      : base(key, defaultValue, displayName) {
    Property = new DoubleProperty(key.Value, defaultValue, valueRange.Min, valueRange.Max);
    controlCustomizer.AddConfig("AngleChooser", control => {
      if (!Equals(control.ControlType.Value, PropertyControlType.AngleChooser))
        control.ControlType.Value = PropertyControlType.AngleChooser;
      RequireControlProperty(control, ControlInfoPropertyNames.DecimalPlaces).Value = decimalPlaces;
      if (displayName is not null)
        RequireControlProperty(control, ControlInfoPropertyNames.DisplayName).Value = displayName;
    });
  }
  public override Property Property { get; }
}
```

Used through `AddNode` inside the tool tab that needs an angle:

```csharp
var resproutAngle = resproutOnTab.AddNode<AngleNode, double>("ResproutAngle",
  (key, display) => new AngleNode(key, 0, new InclusiveRange<double>(-25, 25), display))
  .Display("Adjust Resprout Angle:");
```

## 4. No per-control property settings (`SliderLargeChange`, `DecimalPlaces`, `ShowHeaderLine`, ...)

Custom value nodes can use the protected `controlCustomizer` / `PropertyControlInfo` to set any
`ControlInfoPropertyNames` value (the same mechanism as the `AngleNode` above). Built-in nodes only
expose `Display(...)`.

## 5. Sealed window/dialog customization

`CpuPluginBase` seals `OnCustomizeConfigUIWindowProperties`; only `Info.HelpString` is available, so
the custom window title cannot be set.

## 6. Sealed `OnCreateConfigUI` / `OnCreatePropertyCollection`

The UI tree is built declaratively with `UiBuilder` / `Tabset<T>` / `ToolSelect<T>` and bound with
`PluginModelBuilder<Options>`; there is no hook to inject arbitrary Paint.NET controls or rules.

## 7. Color wheels use `ManagedColor`

Converted to opaque sRGB pixels at the boundary where the `ColorChoice` value is built:

```csharp
private static ColorBgra32 ToOpaquePixel(ManagedColor color) {
  ColorBgra32 pixel = color.GetSrgb();
  return ColorBgra32.FromBgra(pixel.B, pixel.G, pixel.R, 255);
}
```

## 8. No per-dialog capture of Paint.NET primary/secondary colors

The model is built once in the plugin constructor, before the effect `Environment` is reliably
populated; a guarded read falls back to black/white:

```csharp
private (ManagedColor Primary, ManagedColor Secondary) DefaultColors() {
  try { var env = Environment; return (env.PrimaryColor, env.SecondaryColor); }
  catch { return (ManagedColor.Create(SrgbColors.Black), ManagedColor.Create(SrgbColors.White)); }
}
```

## 9. No pre-render / set-render-info setup hook

Per-configuration setup is a derived binding that is memoized and rebuilt only when its inputs
change:

```csharp
model.BindDerived(settingsSource, renderStyleSource, seedSource, documentSize,
  (settings, renderStyle, seed, size) => ScrollShape.Create(settings, renderStyle, seed, size),
  o => o.Shape);
```

## 10. Render callback gives only a destination span

`OnRowRender` receives a destination `Span<TPixel>` (no source surface, GDI+ drawing, or per-pixel
cancellation flag). The ornament is instead modelled as a pixel-queryable `ScrollShape` (grown
tree flattened into grid-indexed stroke segments), and `OnPixelRender` queries the stroke coverage
at each pixel and blends the ornament color over the background; the base class handles
cancellation between row segments.

```csharp
protected override void OnPixelRender(IRenderingContext<ColorBgra32> ctx, Options opts, Vector2<int> pos) {
  ctx.Draw(pos, opts.Shape.ColorAt(pos.X, pos.Y));
}
```

`ScrollShape.ColorAt(x, y)` finds the segments in the pixel's grid cell (empty cells are background
immediately), computes the anti-aliased line coverage `clamp(halfWidth + 0.5 - distance, 0, 1)` to
the nearest segment, and blends `background -> ornament` by that coverage. The curve flattening
matches GDI+ `DrawCurve` (cardinal spline, tension 0.5, i.e. tangent scale 1/6), and pixels are
sampled at integer coordinates like GDI+.

## 11. Legacy `EnvironmentParameters` replaced by `Environment`

`PropertyBasedBitmapEffect` derives from `EffectBase`, which exposes `Environment`
(`IBitmapEffectEnvironment` / `IEffectEnvironment2`) with `PrimaryColor` / `SecondaryColor` as
`ManagedColor`.

## 12. Options and defaults follow the binding model

Values come from node constructor defaults and are bound with `Bind` (direct) or
`BindSourceGroup.FromProviders(...).Map(...)` (derived). The original `OnSetRenderInfo` logic is
expressed as grouped derived bindings producing `SpiralSettings` and `RenderStyle`.

## 13. No seed plumbing or random-color helper

The `Seed` node is an integer counter; the seed and random complement are wired manually:

```csharp
private readonly int _instanceSeed = unchecked((int)DateTime.Now.Ticks);
var seedSource = reseed.Map(r => unchecked(_instanceSeed + r));
```

The random complement color pair is pulled from the tree's seeded RNG inside `ScrollShape.Create`.
