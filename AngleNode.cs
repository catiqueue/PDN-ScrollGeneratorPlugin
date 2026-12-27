using System;
using catiqueue.PaintDotNet.Toolkit.Math;
using catiqueue.PaintDotNet.Toolkit.UI;
using catiqueue.PaintDotNet.Toolkit.UI.Nodes.Base;
using PaintDotNet.IndirectUI;
using PaintDotNet.PropertySystem;

namespace ScrollGeneratorEffect;

/// <summary>
/// A double value node rendered as Paint.NET's angle chooser control instead of the default
/// slider, with a fixed number of decimal places. It extends the toolkit's value-node base the
/// same way the toolkit's seed node switches its control type to an increment button: the
/// control type is changed first, then control properties from the new type's bag are set.
/// </summary>
internal sealed class AngleNode : UiValueNodeBase<double> {
  /// <summary>Number of decimal places shown by the angle chooser.</summary>
  public int DecimalPlaces { get; }

  /// <summary>
  /// Creates an angle chooser node with its key, default angle, inclusive degree range, optional
  /// display name, and decimal places.
  /// </summary>
  /// <exception cref="ArgumentOutOfRangeException">
  /// <paramref name="defaultValue"/> is outside <paramref name="valueRange"/>.
  /// </exception>
  public AngleNode(
      UiKey key,
      double defaultValue,
      InclusiveRange<double> valueRange,
      string? displayName = null,
      int decimalPlaces = 3)
      : base(key, defaultValue, displayName) {
    if (!valueRange.Contains(defaultValue))
      throw new ArgumentOutOfRangeException(
        nameof(defaultValue), defaultValue, $"The default value must be within the range [{valueRange.Min}, {valueRange.Max}].");
    DecimalPlaces = decimalPlaces;
    Property = new DoubleProperty(key.Value, defaultValue, valueRange.Min, valueRange.Max);
    // Runs after the base DisplayName config (registered first). Switching the control type
    // replaces the control-properties bag, so DisplayName and DecimalPlaces are set afterwards.
    controlCustomizer.AddConfig("AngleChooser", control => {
      if (!Equals(control.ControlType.Value, PropertyControlType.AngleChooser))
        control.ControlType.Value = PropertyControlType.AngleChooser;
      RequireControlProperty(control, ControlInfoPropertyNames.DecimalPlaces).Value = decimalPlaces;
      if (displayName is not null)
        RequireControlProperty(control, ControlInfoPropertyNames.DisplayName).Value = displayName;
    });
  }

  /// <inheritdoc />
  public override Property Property { get; }
}
