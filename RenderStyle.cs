namespace ScrollGeneratorEffect;

/// <summary>
/// The rendering colors and stroke width for one ornament shape, combined from the "Colors" and
/// "Line" tool selectors. When <see cref="Colors"/> selects the random complement the color
/// wheels are ignored and a random complementary pair is generated for each shape instead.
/// </summary>
/// <param name="Colors">Selected or random-complement color choice.</param>
/// <param name="PenWidth">Ornament stroke width in pixels.</param>
internal sealed record RenderStyle(ColorChoice Colors, float PenWidth);
