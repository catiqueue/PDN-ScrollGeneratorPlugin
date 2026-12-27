namespace ScrollGeneratorEffect;

/// <summary>
/// Origin angle mode selected by the "Origin Angle" tool selector: either a fixed angle from the
/// angle chooser, or a random angle chosen while growing the tree.
/// </summary>
/// <param name="Randomized">True when the origin angle is randomized.</param>
/// <param name="Degrees">The fixed origin angle in degrees (-180..180), used when <paramref name="Randomized"/> is false.</param>
public sealed record OriginAngleMode(bool Randomized, double Degrees) {
  /// <summary>Randomize the origin angle.</summary>
  public static OriginAngleMode Random { get; } = new(true, 0);

  /// <summary>Use a fixed origin angle in degrees.</summary>
  public static OriginAngleMode Fixed(double degrees) => new(false, degrees);
}
