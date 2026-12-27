using System;
using System.Collections.Generic;
using System.Drawing;
using catiqueue.PaintDotNet.Toolkit.Math;
using PaintDotNet.Imaging;

namespace ScrollGeneratorEffect;

/// <summary>
/// The pixel-queryable model of one rendered scroll ornament: the spiral tree grown for the
/// configuration, its curves flattened into stroke segments, and a uniform grid indexing those
/// segments so any pixel can be answered with how much of it is covered by the ornament stroke.
/// <para>
/// Rendering uses <see cref="ColorAt"/> (or <see cref="Coverage"/>) per pixel: the coverage of
/// the pixel by the stroke is the largest anti-aliased line coverage over the segments in the
/// pixel's grid cell, and the pixel is the background color blended toward the ornament color by
/// that coverage. Pixels in empty grid cells are background without any per-segment work.
/// </para>
/// </summary>
internal sealed class ScrollShape {
  /// <summary>Anti-aliased line width in pixels for the normal ornament stroke.</summary>
  public const float NormalPenWidth = 1.7f;

  /// <summary>Anti-aliased line width in pixels when the "Thicker Line" option is enabled.</summary>
  public const float ThickerPenWidth = 2.7f;

  /// <summary>Grid cell edge length in pixels.</summary>
  private const int CellSize = 16;

  /// <summary>Longest flattened spline span, in pixels; longer spans are subdivided further.</summary>
  private const float MaxSpanLength = 1f;

  private readonly StrokeSegment[] _segments;
  private readonly int[] _cellStart;
  private readonly int[] _cellItems;
  private readonly int _gridCols;
  private readonly int _gridRows;
  private readonly ColorBgra32 _scrollColor;
  private readonly ColorBgra32 _backgroundColor;
  private readonly float _coverageRadius;

  /// <summary>The document width the shape was built for, in pixels.</summary>
  public int Width { get; }

  /// <summary>The document height the shape was built for, in pixels.</summary>
  public int Height { get; }

  /// <summary>The number of spiral nodes generated for this shape (diagnostics/tests).</summary>
  public int NodeCount { get; }

  /// <summary>The number of flattened stroke segments in the shape (diagnostics/tests).</summary>
  public int SegmentCount => _segments.Length;

  private ScrollShape(
      int width,
      int height,
      int nodeCount,
      StrokeSegment[] segments,
      int gridCols,
      int gridRows,
      int[] cellStart,
      int[] cellItems,
      ColorBgra32 scrollColor,
      ColorBgra32 backgroundColor,
      float penWidth) {
    Width = width;
    Height = height;
    NodeCount = nodeCount;
    _segments = segments;
    _gridCols = gridCols;
    _gridRows = gridRows;
    _cellStart = cellStart;
    _cellItems = cellItems;
    _scrollColor = scrollColor;
    _backgroundColor = backgroundColor;
    _coverageRadius = penWidth / 2f + 0.5f;
  }

  /// <summary>
  /// Builds the tree with the supplied settings, seed, and document size, flattens the spiral
  /// curves into stroke segments, and indexes them in a uniform grid.
  /// </summary>
  /// <param name="settings">Generator settings derived from the configuration UI.</param>
  /// <param name="style">Colors and stroke width for the ornament and background.</param>
  /// <param name="seed">Seed for the tree's random decisions; equal seeds give equal patterns.</param>
  /// <param name="documentSize">Document size in pixels.</param>
  public static ScrollShape Create(SpiralSettings settings, RenderStyle style, int seed, Size<int> documentSize) {
    ArgumentNullException.ThrowIfNull(settings);
    ArgumentNullException.ThrowIfNull(style);

    int width = documentSize.Width;
    int height = documentSize.Height;
    if (width <= 0 || height <= 0) {
      return new ScrollShape(0, 0, 0, [], 0, 0, [0], [], default, default, style.PenWidth);
    }

    var rnd = new Random(seed);
    var config = new SpiralConfig(settings);
    var boundary = new Polygon([
      new PointF(0f, 0f),
      new PointF(0f, height),
      new PointF(width, height),
      new PointF(width, 0f)
    ]);
    var tree = new SpiralTree(boundary, config, rnd);
    tree.Grow();
    var curves = tree.PlotSpiralTreePoints();

    ColorBgra32 scrollColor = style.Colors.ScrollColor;
    ColorBgra32 backgroundColor = style.Colors.Background;
    if (style.Colors.RandomComplement) {
      // The original pulled a random-complement pair from the tree's RNG on the next config apply.
      var pair = tree.GetRGBRandomComplement();
      scrollColor = FromRgb(pair[0]);
      backgroundColor = FromRgb(pair[1]);
    }

    var segments = FlattenCurves(curves);
    var gridCols = (width + CellSize - 1) / CellSize;
    var gridRows = (height + CellSize - 1) / CellSize;
    var (cellStart, cellItems) = BuildGrid(segments, gridCols, gridRows, style.PenWidth / 2f + 0.5f);

    return new ScrollShape(
      width, height, tree.Count, segments, gridCols, gridRows, cellStart, cellItems,
      scrollColor, backgroundColor, style.PenWidth);
  }

  /// <summary>
  /// Returns the anti-aliased coverage of the ornament stroke at the supplied pixel, from 0 (no
  /// ornament) to 1 (fully ornament). GDI+ samples pixels at integer coordinates, so the pixel
  /// center is <c>(x, y)</c>.
  /// </summary>
  public float Coverage(int x, int y) {
    if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) {
      return 0f;
    }

    int cell = (y / CellSize) * _gridCols + x / CellSize;
    return CoverageInCell(cell, x, y);
  }

  /// <summary>
  /// Returns the color of the supplied pixel: the background color blended toward the ornament
  /// color by the stroke's coverage at that pixel.
  /// </summary>
  public ColorBgra32 ColorAt(int x, int y) {
    if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) {
      return _backgroundColor;
    }

    int cell = (y / CellSize) * _gridCols + x / CellSize;
    return Blend(CoverageInCell(cell, x, y));
  }

  /// <summary>
  /// Computes the stroke coverage at a sample point using only the segments indexed in the
  /// sample's grid cell (segments are registered in every cell their stroke radius touches).
  /// </summary>
  private float CoverageInCell(int cell, float px, float py) {
    int start = _cellStart[cell];
    int end = _cellStart[cell + 1];
    if (start == end) {
      return 0f;
    }

    float radius = _coverageRadius;
    float best = 0f;
    for (int index = start; index < end; index++) {
      float coverage = radius - DistanceToSegment(in _segments[_cellItems[index]], px, py);
      if (coverage > best) {
        best = coverage;
        if (best >= 1f) {
          return 1f;
        }
      }
    }
    return best;
  }

  /// <summary>Blends the background color toward the ornament color by the supplied coverage.</summary>
  private ColorBgra32 Blend(float coverage) {
    if (coverage <= 0f) {
      return _backgroundColor;
    }
    if (coverage >= 1f) {
      return _scrollColor;
    }

    return ColorBgra32.FromBgra(
      BlendChannel(_backgroundColor.B, _scrollColor.B, coverage),
      BlendChannel(_backgroundColor.G, _scrollColor.G, coverage),
      BlendChannel(_backgroundColor.R, _scrollColor.R, coverage),
      255);
  }

  private static byte BlendChannel(byte background, byte scroll, float coverage) {
    int value = background + (int)MathF.Round((scroll - background) * coverage);
    return (byte)Math.Clamp(value, 0, 255);
  }

  /// <summary>Distance from a point to the nearest point on a segment.</summary>
  private static float DistanceToSegment(in StrokeSegment segment, float px, float py) {
    float dx = segment.X2 - segment.X1;
    float dy = segment.Y2 - segment.Y1;
    float lengthSquared = dx * dx + dy * dy;
    float t = 0f;
    if (lengthSquared > 0f) {
      t = ((px - segment.X1) * dx + (py - segment.Y1) * dy) / lengthSquared;
      t = Math.Clamp(t, 0f, 1f);
    }
    float cx = segment.X1 + t * dx - px;
    float cy = segment.Y1 + t * dy - py;
    return MathF.Sqrt(cx * cx + cy * cy);
  }

  /// <summary>
  /// Flattens every GDI+ curve into short stroke segments. GDI+ <c>DrawCurve</c> with the default
  /// tension 0.5 builds a cardinal spline converted to cubic Bézier spans: the tangent scale is
  /// <c>tension * 1/3</c> (1/6), interior control points are
  /// <c>P[i] + t*(P[i+1] - P[i-1])</c> and <c>P[i+1] - t*(P[i+2] - P[i])</c>, and the first/last
  /// control points are rounded to integer coordinates.
  /// </summary>
  private static StrokeSegment[] FlattenCurves(List<PointF[]> curves) {
    const float t = 0.5f * 0.333333333f;
    var segments = new List<StrokeSegment>();
    foreach (PointF[] points in curves) {
      int count = points.Length;
      if (count < 2) {
        continue;
      }

      for (int i = 0; i < count - 1; i++) {
        PointF p1 = points[i];
        PointF p2 = points[i + 1];
        float c1x, c1y, c2x, c2y;
        if (i == 0) {
          c1x = MathF.Round(p1.X + t * (p2.X - p1.X));
          c1y = MathF.Round(p1.Y + t * (p2.Y - p1.Y));
        }
        else {
          PointF p0 = points[i - 1];
          c1x = p1.X + t * (p2.X - p0.X);
          c1y = p1.Y + t * (p2.Y - p0.Y);
        }
        if (i == count - 2) {
          c2x = MathF.Round(p2.X + t * (p1.X - p2.X));
          c2y = MathF.Round(p2.Y + t * (p1.Y - p2.Y));
        }
        else {
          PointF p3 = points[i + 2];
          c2x = p2.X - t * (p3.X - p1.X);
          c2y = p2.Y - t * (p3.Y - p1.Y);
        }

        // Subdivide the cubic Bézier into chords no longer than MaxSpanLength.
        float chord = MathF.Sqrt((p2.X - p1.X) * (p2.X - p1.X) + (p2.Y - p1.Y) * (p2.Y - p1.Y));
        int subdivisions = Math.Clamp((int)MathF.Ceiling(chord / MaxSpanLength), 1, 32);

        float prevX = p1.X, prevY = p1.Y;
        for (int step = 1; step <= subdivisions; step++) {
          float s = (float)step / subdivisions;
          float s2 = s * s;
          float s3 = s2 * s;
          float b0 = (1f - s) * (1f - s) * (1f - s);
          float b1 = 3f * (1f - s) * (1f - s) * s;
          float b2 = 3f * (1f - s) * s2;
          float b3 = s3;
          float x = b0 * p1.X + b1 * c1x + b2 * c2x + b3 * p2.X;
          float y = b0 * p1.Y + b1 * c1y + b2 * c2y + b3 * p2.Y;
          segments.Add(new StrokeSegment(prevX, prevY, x, y));
          prevX = x;
          prevY = y;
        }
      }
    }
    return segments.ToArray();
  }

  /// <summary>
  /// Builds a compressed-row (CSR) grid: <paramref name="cellStart"/> holds the start offset of
  /// each cell's segment list in <paramref name="cellItems"/> (length cellCount + 1). A segment is
  /// registered in every cell its expanded bounding box (by the coverage radius) touches.
  /// </summary>
  private static (int[] CellStart, int[] CellItems) BuildGrid(
      StrokeSegment[] segments, int gridCols, int gridRows, float radius) {
    int cellCount = gridCols * gridRows;
    var counts = new int[cellCount];
    for (int i = 0; i < segments.Length; i++) {
      ForEachTouchedCell(in segments[i], gridCols, gridRows, radius, cell => counts[cell]++);
    }

    var cellStart = new int[cellCount + 1];
    for (int cell = 0; cell < cellCount; cell++) {
      cellStart[cell + 1] = cellStart[cell] + counts[cell];
    }

    var cellItems = new int[cellStart[cellCount]];
    var cursors = new int[cellCount];
    Array.Copy(cellStart, cursors, cellCount);
    for (int i = 0; i < segments.Length; i++) {
      ForEachTouchedCell(in segments[i], gridCols, gridRows, radius, cell => cellItems[cursors[cell]++] = i);
    }

    return (cellStart, cellItems);
  }

  /// <summary>Invokes the callback for every grid cell within <paramref name="radius"/> of a segment.</summary>
  private static void ForEachTouchedCell(
      in StrokeSegment segment, int gridCols, int gridRows, float radius, Action<int> cellCallback) {
    int minCol = Math.Max((int)MathF.Floor((MathF.Min(segment.X1, segment.X2) - radius) / CellSize), 0);
    int maxCol = Math.Min((int)MathF.Floor((MathF.Max(segment.X1, segment.X2) + radius) / CellSize), gridCols - 1);
    int minRow = Math.Max((int)MathF.Floor((MathF.Min(segment.Y1, segment.Y2) - radius) / CellSize), 0);
    int maxRow = Math.Min((int)MathF.Floor((MathF.Max(segment.Y1, segment.Y2) + radius) / CellSize), gridRows - 1);
    for (int row = minRow; row <= maxRow; row++) {
      int rowBase = row * gridCols;
      for (int col = minCol; col <= maxCol; col++) {
        cellCallback(rowBase + col);
      }
    }
  }

  /// <summary>Converts an int RGB triple (r, g, b in 0..255) to an opaque pixel.</summary>
  private static ColorBgra32 FromRgb(int[] rgb) {
    return ColorBgra32.FromBgra((byte)rgb[2], (byte)rgb[1], (byte)rgb[0], 255);
  }

  /// <summary>One flattened stroke segment of a spiral curve.</summary>
  private readonly record struct StrokeSegment(float X1, float Y1, float X2, float Y2);
}
