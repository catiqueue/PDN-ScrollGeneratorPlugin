using catiqueue.PaintDotNet.Toolkit.Plugins;
using PaintDotNet.Effects;

namespace ScrollGeneratorEffect;

/// <summary>
/// Plugin metadata for the Scroll Ornament generator: display name, author, description, and the
/// embedded icon shown in Paint.NET's Effects menu and plugin list.
/// </summary>
public sealed class Info : PluginInfoBase {
  /// <summary>
  /// Base64 encoding of <c>scroll_icon_r.png</c>, the plugin's 16x16 icon. Embedding it here rather
  /// than reading it at startup keeps metadata construction independent of resource lookup.
  /// </summary>
  private const string IconBase64 =
      "iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAYAAAAf8/9hAAAACXBIWXMAAARLAAAESwFvMfYKAAAAGXRFWHRTb2Z0d2FyZQB3d3cuaW5r" +
      "c2NhcGUub3Jnm+48GgAAAexJREFUOI2F0s1rlGcUBfDffTPEb+lCQUEptas2dlPqUquCf4BVAm4qJPPOBBeWaOm6KboRFdpGcDLi" +
      "B3Wl1I0LUVBEkC6yEK02riwlWHAhSkFMY2euC5NMvqgHns19zjn33sONzDSDGCp4ugv78QlaZOINcYe8IJtjZiFmDKK6mThFPKQY" +
      "ofHA9GfUl9PeTgziES8Py0stkJlS/YtUHU31TzPT/z61w6m8nL4vMlMh+jfRbtD6Sp7+w/uQjRPkGH9/CwVdP1PU5dnx94pnsOE" +
      "Hco+or4lU+0w2fl/AiVoPSvQQT4gf50wY9f1YXywuLvfiNMVVKr20L9I+K2pbOqTiGrltkZD6P0zlb2lw2dx69aNU3ppXGy0W7hc" +
      "DxBF58vXc8Jp/YsU8bquyiME2JodmZfENE2dYthqT89mVqUA+xg5aDygq8tzErNbjLL377iKLAx3jvo1Unkeq7iSOkheJL7Gb7nV" +
      "y+HmH3Ns1c3mdyQ6RLyKVt8h9svlsapph8r4caS5cb1p8cDX/3mbJ9gpWyuYzUZ4nPqC7n8nronpDnvlrEfESJn7BUfnTPwVxT5" +
      "Rf898A1vCqRbukuCJqvWKoE3SUW5m4SVyVI79CpL5VVI7T/pzigmwMT4W0lsp378LVRhdxH8dk4/G051ugA/BnYk54gQAAAABJR" +
      "U5ErkJggg==";

  /// <summary>Effect name shown in the Paint.NET Effects menu.</summary>
  public override string DisplayName => "Scroll Ornament";

  /// <summary>Plugin author shown in Paint.NET's plugin list.</summary>
  public override string Author => "Anna Yudovin";

  /// <summary>Version string; the project uses a fixed informational version.</summary>
  public override string VersionString => "1.0.0";

  /// <summary>One-line description shown in the plugin list and dialog help text.</summary>
  public override string? Description => "Generate a scroll ornament pattern (branching spirals)";

  /// <summary>Submenu path; the effect appears under Effects &gt; Render.</summary>
  public override string? SubMenu => SubmenuNames.Render;

  /// <summary>Legacy Paint.NET plugin redirect page.</summary>
  public override string? WebsiteUriString => "https://www.getpaint.net/redirect/plugins.html";

  /// <summary>Copyright line shown in the plugin list and dialog help text.</summary>
  public override string? Copyright => "Copyright (c) 2023 Anna Yudovin";

  /// <summary>Base64 PNG icon (16x16 RGBA).</summary>
  public override string? Base64Image => IconBase64;
}
