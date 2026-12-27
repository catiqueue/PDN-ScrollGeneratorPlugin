using PaintDotNet.Imaging;

namespace ScrollGeneratorEffect;

/// <summary>
/// The ornament/background color choice produced by the "Colors" tool selector: either a pair
/// of colors picked from color wheels, or a random complementary color pair generated for each
/// ornament shape. Colors are converted from the UI's <see cref="ManagedColor"/> values to opaque
/// sRGB pixels at the boundary where this record is built.
/// </summary>
/// <param name="RandomComplement">True to ignore the selected colors and generate a random complement pair.</param>
/// <param name="Background">Opaque background fill color (used when <paramref name="RandomComplement"/> is false).</param>
/// <param name="ScrollColor">Opaque ornament stroke color (used when <paramref name="RandomComplement"/> is false).</param>
public sealed record ColorChoice(bool RandomComplement, ColorBgra32 Background, ColorBgra32 ScrollColor) {
  /// <summary>Use a random complementary color pair instead of selected colors.</summary>
  public static ColorChoice Random { get; } = new(true, default, default);

  /// <summary>Use the supplied background and ornament colors.</summary>
  public static ColorChoice Selected(ColorBgra32 background, ColorBgra32 scrollColor) => new(false, background, scrollColor);
}
