namespace ScrollGeneratorEffect;

/// <summary>
/// Resprout mode selected by the "Resprout" tool selector: either off, or on with an angle
/// adjustment in degrees applied to resprouted leaves.
/// </summary>
/// <param name="Enabled">True when resprouting is enabled.</param>
/// <param name="AngleDegrees">Angle adjustment applied to resprouted leaves, in degrees (-25..25).</param>
public sealed record ResproutMode(bool Enabled, double AngleDegrees) {
  /// <summary>Resprouting disabled.</summary>
  public static ResproutMode Off { get; } = new(false, 0);

  /// <summary>Resprouting enabled with the supplied angle adjustment in degrees.</summary>
  public static ResproutMode On(double angleDegrees) => new(true, angleDegrees);
}
