namespace ScrollGeneratorEffect;

/// <summary>
/// Twin curl size ratio mode selected by the "Curl Size Ratio" tool selector: either a fixed
/// ratio from the slider, or a random ratio chosen while growing the tree.
/// </summary>
/// <param name="Randomized">True when the twin ratio is randomized.</param>
/// <param name="Ratio">The fixed twin curl size ratio (0.6..1), used when <paramref name="Randomized"/> is false.</param>
public sealed record TwinRatioMode(bool Randomized, double Ratio) {
  /// <summary>Randomize the twin curl size ratio.</summary>
  public static TwinRatioMode Random { get; } = new(true, 1);

  /// <summary>Use a fixed twin curl size ratio.</summary>
  public static TwinRatioMode Fixed(double ratio) => new(false, ratio);
}
