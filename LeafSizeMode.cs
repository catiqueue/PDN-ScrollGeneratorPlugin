namespace ScrollGeneratorEffect;

/// <summary>
/// Leaf size mode selected by the "Leaf Size" tool selector: either uniform leaf sizes or
/// graduated (non-uniform) sizes that change in a chosen direction along the spiral.
/// </summary>
/// <param name="NonUniform">True when leaf sizes are graduated (non-uniform).</param>
/// <param name="SmallToLarge">When graduated, true grows leaves from small to large instead of large to small.</param>
public sealed record LeafSizeMode(bool NonUniform, bool SmallToLarge) {
  /// <summary>Uniform leaf sizes (no graduation).</summary>
  public static LeafSizeMode Uniform { get; } = new(false, false);

  /// <summary>Graduated leaf sizes in the supplied direction.</summary>
  /// <param name="smallToLarge">True for small-to-large, false for large-to-small.</param>
  public static LeafSizeMode Graduated(bool smallToLarge) => new(true, smallToLarge);
}
