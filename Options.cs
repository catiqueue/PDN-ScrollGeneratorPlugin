using System;
using catiqueue.PaintDotNet.Toolkit.Plugins;
using PaintDotNet.Imaging;

namespace ScrollGeneratorEffect;

/// <summary>
/// Runtime options for the Scroll Ornament generator. Each tool selector binds its produced mode
/// value directly (leaf size, colors, line width, resprout, origin, origin angle) and each
/// slider binds its number; <see cref="Settings"/> and <see cref="RenderStyle"/> are combined
/// from those values with derived bindings; and <see cref="Shape"/> is the pixel-queryable
/// ornament model built whenever any of those, the document size, or the seed changes. Standalone
/// options have an unbound shape until the model is applied.
/// </summary>
public sealed class Options : PluginOptions<Options> {
  private ScrollShape? shape;

  /// <summary>Selected configuration tab.</summary>
  public ScrollTab Tab { get; internal set; } = ScrollTab.Style;

  /// <summary>Maximum number of nodes in the grown tree (0..1000).</summary>
  public int MaxNodes { get; internal set; } = 200;

  /// <summary>Style preset selecting the fraction collection, 1..5.</summary>
  public int StyleOption { get; internal set; } = 3;

  /// <summary>Maximum number of leaves per node (2..7).</summary>
  public int LeafCount { get; internal set; } = 7;

  /// <summary>Leaf size randomness: 0 = none, 1 = some (large curl), 2 = lots (all sizes).</summary>
  public int LeafSizeRandomness { get; internal set; }

  /// <summary>Look adjustment: angular shift (-100..100).</summary>
  public int ShiftFactor { get; internal set; }

  /// <summary>Look adjustment: angular spread (-100..100).</summary>
  public int SpreadFactor { get; internal set; }

  /// <summary>Whether leaf counts per node are randomized.</summary>
  public bool RandomLeafCount { get; internal set; }

  /// <summary>Reseed button counter; each click produces a new pattern for the same settings.</summary>
  public int Reseed { get; internal set; }

  /// <summary>Leaf size mode (uniform or graduated and its direction).</summary>
  public LeafSizeMode LeafSize { get; internal set; } = LeafSizeMode.Graduated(false);

  /// <summary>Selected or random-complement colors.</summary>
  public ColorChoice Colors { get; internal set; } = ColorChoice.Selected(
    ColorBgra32.FromBgra(255, 255, 255, 255),
    ColorBgra32.FromBgra(0, 0, 0, 255));

  /// <summary>Ornament stroke width in pixels.</summary>
  public float LineWidth { get; internal set; } = ScrollShape.NormalPenWidth;

  /// <summary>Resprout mode and its angle adjustment.</summary>
  public ResproutMode Resprout { get; internal set; } = ResproutMode.Off;

  /// <summary>Origin mode (single curl or twin curl and its ratio mode).</summary>
  public TwinMode Twin { get; internal set; } = TwinMode.Twin(TwinRatioMode.Fixed(1));

  /// <summary>Origin angle mode (fixed angle or random).</summary>
  public OriginAngleMode OriginAngle { get; internal set; } = OriginAngleMode.Fixed(0);

  /// <summary>Generator settings combined from the style, random, and more controls.</summary>
  internal SpiralSettings? Settings { get; set; }

  /// <summary>Rendering style combined from the colors and line-width tool selectors.</summary>
  internal RenderStyle? RenderStyle { get; set; }

  /// <summary>
  /// The pixel-queryable ornament model for the current settings, document size, and seed.
  /// </summary>
  /// <exception cref="InvalidOperationException">
  /// The model bindings have not populated the shape yet.
  /// </exception>
  internal ScrollShape Shape {
    get => shape ?? throw new InvalidOperationException(
      "Options.Shape has not been bound. Apply the plugin model before rendering.");
    set => shape = value ?? throw new ArgumentNullException(nameof(value));
  }
}
