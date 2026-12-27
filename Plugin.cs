using System;
using catiqueue.PaintDotNet.Toolkit.Binding;
using catiqueue.PaintDotNet.Toolkit.Math;
using catiqueue.PaintDotNet.Toolkit.Plugins;
using catiqueue.PaintDotNet.Toolkit.Plugins.Rendering;
using catiqueue.PaintDotNet.Toolkit.UI.Builders;
using PaintDotNet.Imaging;

namespace ScrollGeneratorEffect;

/// <summary>
/// Scroll Ornament: generates a scroll ornament pattern of branching spirals.
/// <para>
/// The dialog is a root panel (maximum node count) over a four-page tab set (Style, Random,
/// Color, More). Numeric choices use integer sliders with explicit defaults. Every boolean rule
/// from the classic dialog is expressed as a tool selector instead of paired checkboxes: the
/// selected tab is the rule's outcome and produces the option value (e.g. "Graduated" vs
/// "Uniform" leaf sizes, "Fixed" vs "Random" options, "Selected Colors" vs "Random Complement",
/// "Twin Curl" vs "Single Curl"). Tool selectors bind their mode values directly to
/// <see cref="Options"/>; the values are combined into an immutable <see cref="SpiralSettings"/>
/// and <see cref="RenderStyle"/>, and a derived binding builds the <see cref="ScrollShape"/>
/// (the grown tree flattened into grid-indexed stroke segments) once per settings/style/seed/
/// document-size change. Each output pixel is then rendered in <see cref="OnPixelRender"/> by
/// querying the shape for the stroke coverage at that pixel and blending the ornament color over
/// the background.
/// </para>
/// </summary>
public sealed partial class ScrollGeneratorEffectPlugin() : CpuPluginBase<Options>(new Info()) {
  /// <summary>
  /// Seed offset captured when the plugin is created so each Paint.NET session starts from a
  /// different pattern, like the original time-seeded generator. The "Re-Seed" button adds to it.
  /// </summary>
  private readonly int _instanceSeed = unchecked((int)DateTime.Now.Ticks);

  /// <summary>
  /// Per-pixel render: asks the ornament shape how much of this pixel is covered by the stroke
  /// and writes the blended background/ornament color. The shape is shared and read-only, so
  /// tiles can be rendered in parallel.
  /// </summary>
  protected override void OnPixelRender(IRenderingContext<ColorBgra32> ctx, Options opts, Vector2<int> pos) {
    ctx.Draw(pos, opts.Shape.ColorAt(pos.X, pos.Y));
  }

  /// <summary>
  /// Builds the configuration UI and binds its controls to <see cref="Options"/>.
  /// </summary>
  protected override PluginModel<Options> OnModelCreating() {
    var ui = new UiBuilder();
    var root = ui.Panel();

    var maxNodes = root.Int("MaxNodes", 200, 0, 1000).Display("Maximum Number of Nodes:");

    var tabs = root.Tabset<ScrollTab>("Tabs");

    // --- Style tab ---------------------------------------------------------------------------
    var styleTab = tabs.Page("Style").Display("Style");
    var styleOption = styleTab.Int("StyleOption", 3, 1, 5).Display("Style Options (1-5):");
    var leafCount = styleTab.Int("LeafCount", 7, 2, 7).Display("Maximum Number of Leaves (2-7):");
    // Leaf size rule: graduated (with a nested direction tool selector) or uniform.
    var leafSize = styleTab.ToolSelect<LeafSizeMode>("LeafSize");
    var graduatedTab = leafSize.Tool("Graduated").Display("Graduated");
    var direction = graduatedTab.ToolSelect<bool>("Direction");
    direction.ConstantTool("LargeToSmall", false).Display("Large-To-Small");
    direction.ConstantTool("SmallToLarge", true).Display("Small-To-Large");
    graduatedTab.Value(direction, smallToLarge => LeafSizeMode.Graduated(smallToLarge));
    leafSize.ConstantTool("Uniform", LeafSizeMode.Uniform).Display("Uniform");
    var shiftFactor = styleTab.Int("ShiftFactor", 0, -100, 100).Display("Adjust Look: Shift");
    var spreadFactor = styleTab.Int("SpreadFactor", 0, -100, 100).Display("Adjust Look: Spread");

    // --- Random tab --------------------------------------------------------------------------
    var randomTab = tabs.Page("Random").Display("Random");
    var leafSizeRandomness = randomTab.Int("LeafSizeRandomness", 0, 0, 2)
      .Display("Leaf Size Randomness (0=None, 1=Some, 2=Lots):");
    // Leaf count rule: fixed count from the Style tab or random counts.
    var randomLeafCount = randomTab.ToolSelect<bool>("RandomLeafCount");
    randomLeafCount.ConstantTool("Fixed", false).Display("Fixed");
    randomLeafCount.ConstantTool("Random", true).Display("Random");
    var reseed = randomTab.Seed("Reseed").Display("Re-Seed");

    // --- Color tab ---------------------------------------------------------------------------
    var colorTab = tabs.Page("Color").Display("Color");
    var (defaultScrollColor, defaultBackgroundColor) = DefaultColors();
    // Color rule: two color wheels or a random complementary pair.
    var colors = colorTab.ToolSelect<ColorChoice>("Colors");
    var selectedColorsTab = colors.Tool("Selected").Display("Selected Colors");
    var backgroundColor = selectedColorsTab.Colorwheel("BackgroundColor", defaultBackgroundColor).Display("Background Color");
    var scrollColor = selectedColorsTab.Colorwheel("ScrollColor", defaultScrollColor).Display("Ornament Color");
    selectedColorsTab.Value(backgroundColor, scrollColor,
      (bg, fg) => ColorChoice.Selected(ToOpaquePixel(bg), ToOpaquePixel(fg)));
    colors.ConstantTool("Random", ColorChoice.Random).Display("Random Complement");
    // Line rule: normal or thicker stroke.
    var lineWidth = colorTab.ToolSelect<float>("LineWidth");
    lineWidth.ConstantTool("Normal", ScrollShape.NormalPenWidth).Display("Normal Line");
    lineWidth.ConstantTool("Thicker", ScrollShape.ThickerPenWidth).Display("Thicker Line");

    // --- More tab ----------------------------------------------------------------------------
    var moreTab = tabs.Page("More").Display("More");
    // Resprout rule: off, or on with an angle adjustment.
    var resprout = moreTab.ToolSelect<ResproutMode>("Resprout");
    resprout.ConstantTool("Off", ResproutMode.Off).Display("Off");
    var resproutOnTab = resprout.Tool("On").Display("On");
    var resproutAngle = resproutOnTab.AddNode<AngleNode, double>("ResproutAngle",
      (key, display) => new AngleNode(key, 0, new InclusiveRange<double>(-25, 25), display))
      .Display("Adjust Resprout Angle:");
    resproutOnTab.Value(resproutAngle, angle => ResproutMode.On(angle));
    // Origin rule: twin curl (with its own ratio rule) or single curl.
    var twin = moreTab.ToolSelect<TwinMode>("Origin");
    var twinTab = twin.Tool("Twin").Display("Twin Curl");
    var twinRatio = twinTab.ToolSelect<TwinRatioMode>("TwinRatio");
    var twinRatioFixedTab = twinRatio.Tool("Fixed").Display("Fixed");
    var twinRatioSlider = twinRatioFixedTab.Double("TwinRatioValue", 1, 0.6, 1).Display("Curl Size Ratio:");
    twinRatioFixedTab.Value(twinRatioSlider, ratio => TwinRatioMode.Fixed(ratio));
    twinRatio.ConstantTool("Random", TwinRatioMode.Random).Display("Random");
    twinTab.Value(twinRatio, ratio => TwinMode.Twin(ratio));
    twin.ConstantTool("Single", TwinMode.Single).Display("Single Curl");
    // Origin angle rule: fixed angle from the chooser or random.
    var originAngle = moreTab.ToolSelect<OriginAngleMode>("OriginAngle");
    var originAngleFixedTab = originAngle.Tool("Fixed").Display("Fixed Angle");
    var originAngleChooser = originAngleFixedTab.AddNode<AngleNode, double>("OriginAngleValue",
      (key, display) => new AngleNode(key, 0, new InclusiveRange<double>(-180, 180), display))
      .Display("Origin Angle:");
    originAngleFixedTab.Value(originAngleChooser, angle => OriginAngleMode.Fixed(angle));
    originAngle.ConstantTool("Random", OriginAngleMode.Random).Display("Random Angle");

    // --- Bindings ----------------------------------------------------------------------------
    var model = new PluginModelBuilder<Options>(ui);

    model.Bind(tabs, o => o.Tab);
    model.Bind(maxNodes, o => o.MaxNodes);
    model.Bind(styleOption, o => o.StyleOption);
    model.Bind(leafCount, o => o.LeafCount);
    model.Bind(leafSize, o => o.LeafSize);
    model.Bind(shiftFactor, o => o.ShiftFactor);
    model.Bind(spreadFactor, o => o.SpreadFactor);
    model.Bind(leafSizeRandomness, o => o.LeafSizeRandomness);
    model.Bind(randomLeafCount, o => o.RandomLeafCount);
    model.Bind(reseed, o => o.Reseed);
    model.Bind(colors, o => o.Colors);
    model.Bind(lineWidth, o => o.LineWidth);
    model.Bind(resprout, o => o.Resprout);
    model.Bind(twin, o => o.Twin);
    model.Bind(originAngle, o => o.OriginAngle);

    // Derived generator settings. Sources are grouped to stay within the generated 5-arity
    // overloads; each derived node memoizes its output until one of its inputs changes.
    var styleInputs = BindSourceGroup.FromProviders(maxNodes, styleOption, leafCount, leafSize, shiftFactor)
      .Map((maxNodesValue, styleValue, leafCountValue, leafSizeValue, shiftValue) =>
        new StyleInputs(maxNodesValue, styleValue, leafCountValue, leafSizeValue, shiftValue, 0));
    var styleWithSpread = BindSourceGroup.FromProviders(styleInputs, spreadFactor)
      .Map((style, spread) => style with { SpreadFactor = spread });

    var randomInputs = BindSourceGroup.FromProviders(leafSizeRandomness, randomLeafCount)
      .Map((randomness, randLeaves) => new RandomInputs(randomness, randLeaves));

    var moreInputs = BindSourceGroup.FromProviders(resprout, twin, originAngle)
      .Map((resproutMode, twinMode, originAngleMode) => new MoreInputs(resproutMode, twinMode, originAngleMode));

    var settingsSource = BindSourceGroup.FromProviders(styleWithSpread, randomInputs, moreInputs)
      .Map((style, random, more) => BuildSettings(style, random, more));
    model.Bind(settingsSource, o => o.Settings);

    // Derived colors and stroke width from the Colors and Line tool selectors.
    var renderStyleSource = BindSourceGroup.FromProviders(colors, lineWidth)
      .Map((colorChoice, width) => new RenderStyle(colorChoice, width));
    model.Bind(renderStyleSource, o => o.RenderStyle);

    // The ornament shape depends on the settings, colors, seed, and document size. The
    // document-size getter is refreshed for every render tile; the other leaves reuse their
    // last token-applied values, so the shape is rebuilt only when one of them changes.
    var documentSize = BindSource.From("DocumentSize", GetDocumentSize);
    var seedSource = reseed.Map(r => unchecked(_instanceSeed + r));
    model.BindDerived(
      settingsSource,
      renderStyleSource,
      seedSource,
      documentSize,
      (settings, renderStyle, seed, size) => ScrollShape.Create(settings, renderStyle, seed, size),
      o => o.Shape);

    return model.Build();
  }

  /// <summary>Combines the grouped option values into the immutable generator settings.</summary>
  private static SpiralSettings BuildSettings(StyleInputs style, RandomInputs random, MoreInputs more) {
    return new SpiralSettings(
      MaxNodes: style.MaxNodes,
      MaxLeaves: style.LeafCount,
      RandomLeafCount: random.RandomLeafCount,
      Graduated: style.LeafSize.NonUniform,
      SmallToLarge: style.LeafSize.NonUniform && style.LeafSize.SmallToLarge,
      StyleOption: style.StyleOption,
      RandomLargeCurl: random.LeafSizeRandomness >= 1,
      RandomizeAllSizes: random.LeafSizeRandomness >= 2,
      Twin: more.Twin.TwinCurl,
      TwinRatio: more.Twin.Ratio.Randomized ? 1f : (float)more.Twin.Ratio.Ratio,
      RandomTwin: more.Twin.Ratio.Randomized,
      RandomAngle: more.OriginAngle.Randomized,
      RootAngle: (float)(more.OriginAngle.Degrees * Math.PI) / 180f,
      GrowTiny: more.Resprout.Enabled,
      SproutAdjustment: (float)(more.Resprout.AngleDegrees * Math.PI) / 180f,
      SpreadFactor: style.SpreadFactor * SpiralConfig.nodeHalo / 2f,
      ShiftFactor: style.ShiftFactor / 100f);
  }

  /// <summary>Converts a UI-managed color to an opaque sRGB pixel at the rendering boundary.</summary>
  private static ColorBgra32 ToOpaquePixel(ManagedColor color) {
    ColorBgra32 pixel = color.GetSrgb();
    return ColorBgra32.FromBgra(pixel.B, pixel.G, pixel.R, 255);
  }

  /// <summary>
  /// Reads Paint.NET's primary and secondary colors as the default ornament and background
  /// colors. The effect environment is not set yet while the base constructor builds the UI
  /// model, so a failure falls back to the original black-on-white CodeLab defaults.
  /// </summary>
  private (ManagedColor Primary, ManagedColor Secondary) DefaultColors() {
    try {
      var env = Environment;
      return (env.PrimaryColor, env.SecondaryColor);
    }
    catch {
      return (ManagedColor.Create(SrgbColors.Black), ManagedColor.Create(SrgbColors.White));
    }
  }

  /// <summary>Grouped slider values from the Style tab.</summary>
  private sealed record StyleInputs(
      int MaxNodes,
      int StyleOption,
      int LeafCount,
      LeafSizeMode LeafSize,
      int ShiftFactor,
      int SpreadFactor);

  /// <summary>Grouped values from the Random tab.</summary>
  private sealed record RandomInputs(int LeafSizeRandomness, bool RandomLeafCount);

  /// <summary>Grouped tool-selector results from the More tab.</summary>
  private sealed record MoreInputs(ResproutMode Resprout, TwinMode Twin, OriginAngleMode OriginAngle);
}
