namespace ScrollGeneratorEffect;

/// <summary>
/// Origin mode selected by the "Origin" tool selector: either a single root curl or a twin
/// root curl whose size ratio comes from a nested "Curl Size Ratio" tool selector.
/// </summary>
/// <param name="TwinCurl">True when a twin root curl is grown.</param>
/// <param name="Ratio">How the twin curl size ratio is chosen.</param>
public sealed record TwinMode(bool TwinCurl, TwinRatioMode Ratio) {
  /// <summary>A single root curl (no twin).</summary>
  public static TwinMode Single { get; } = new(false, TwinRatioMode.Fixed(1));

  /// <summary>A twin root curl with the supplied size ratio mode.</summary>
  public static TwinMode Twin(TwinRatioMode ratio) => new(true, ratio);
}
