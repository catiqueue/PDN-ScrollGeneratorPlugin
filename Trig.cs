using System;
using System.Drawing;

namespace ScrollGeneratorEffect;

/// <summary>
/// Pure trigonometry and geometry helpers used by the spiral generation math. All methods are
/// stateless so they can be shared freely between tree builds.
/// </summary>
internal static class Trig {
  /// <summary>
  /// Angle offset from the parent-to-edge direction at which a new leaf on the parent touches
  /// the polygon edge without overlapping it. Returns -100 when no valid angle exists.
  /// </summary>
  public static float EdgeFitArc(
      PointF edgePt, PointF parentCtr, float parentRad, float leafRad, float leafLift, float nodeBuffer) {
    // hypotenuse = parentRad + leafRad + leafLift
    // adjacent = distToEdge - leafRad - nodeBuffer
    // angle = Math.Acos(adjacent/hypotenuse)
    float hypotenuse = parentRad + leafRad + leafLift;
    float adjSide = PointDist(edgePt, parentCtr) - leafRad - nodeBuffer;
    if (hypotenuse < adjSide) { return -100; }
    if (adjSide / hypotenuse < 0.1) { return -100; } // produces a greater-than-90-degree angle, a problem in context
    return (float)Math.Acos(adjSide / hypotenuse);
  }

  /// <summary>
  /// Angle around the parent's center that moves a leaf clear of its nearest conflicting
  /// neighbor. Returns -100 when the neighbor is too close to fit around.
  /// </summary>
  public static float ClosestFitAngle(SpiralNode parent, SpiralNode leaf, SpiralNode neighbor, float nodeBuffer) {
    float prntNhbrDist = PointDist(neighbor.Ctr, parent.Ctr);
    float nhbrPrntSkinDist = SpiralNode.GetSurfaceDist(neighbor, parent);

    float adjacent;
    float hypotenuse = neighbor.Rad + leaf.Rad + nodeBuffer;    // desired distance from neighbor

    float nhbrToPrntAngl = AngleToPoint(neighbor.Ctr, parent.Ctr);
    if (nhbrPrntSkinDist > leaf.Rad) {
      float nhbrSurfcTwrdPrnt = neighbor.RadAtAngle(nhbrToPrntAngl);
      float halfNhbrPrntDist = (nhbrPrntSkinDist - leaf.Lift) / 2;
      adjacent = nhbrSurfcTwrdPrnt + halfNhbrPrntDist;
    }
    else { adjacent = prntNhbrDist / 2; }

    if (hypotenuse < adjacent) { return -100; }
    float adjustArc = (float)Math.Acos(adjacent / hypotenuse);
    return adjustArc;
  }

  /// <summary>Angle from <paramref name="start"/> to <paramref name="end"/> in radians, normalized to [0, 2*pi).</summary>
  public static float AngleToPoint(PointF start, PointF end) => AngleToPoint(start.X, start.Y, end.X, end.Y);

  /// <summary>Angle from (startCtrX, startCtrY) to (endCtrX, endCtrY) in radians, normalized to [0, 2*pi).</summary>
  public static float AngleToPoint(float startCtrX, float startCtrY, float endCtrX, float endCtrY) {
    float oppSide = endCtrY - startCtrY;
    float adjSide = endCtrX - startCtrX;
    return Mod2PI((float)Math.Atan2(oppSide, adjSide));
  }

  /// <summary>Normalizes an angle to [0, 2*pi].</summary>
  public static float Mod2PI(float angl) {
    if (angl < 0f) {
      int mult = Math.Max((int)Math.Ceiling(Math.Abs(angl) / (float)Math.Tau), 1);
      return (mult * (float)Math.Tau) + angl;
    }

    if (angl > (float)Math.Tau) {
      int mult = Math.Max((int)Math.Floor(angl / (float)Math.Tau), 1);
      return angl - (mult * (float)Math.Tau);
    }

    return angl;
  }

  /// <summary>
  /// Half of a leaf's angular projection onto its parent: the asin term used when reserving
  /// arc on the parent for a leaf of the given size.
  /// </summary>
  public static float CalcLeafArcSpan(float parentRad, float leafRad) {
    return (float)Math.Asin(leafRad / (parentRad + leafRad));   // [half of] node projection arc [onto another node]
  }

  /// <summary>Angle pointing in the opposite direction, normalized to [0, 2*pi).</summary>
  public static float ComplementAngle(float angl) {
    // resulting angle is collinear - continues in opposite direction
    return Mod2PI(angl - (float)Math.PI);
  }

  /// <summary>Euclidean distance between two points.</summary>
  public static float PointDist(PointF a, PointF b) => PointDist(a.X, a.Y, b.X, b.Y);

  /// <summary>Euclidean distance between two coordinates.</summary>
  public static float PointDist(float x1, float y1, float x2, float y2) {
    float sideA = Math.Abs(x1 - x2);
    float sideB = Math.Abs(y1 - y2);
    return sideA == 0 || sideB == 0 ? Math.Max(sideA, sideB) : Hypotenuse(sideA, sideB);
  }

  /// <summary>Hypotenuse of the two sides.</summary>
  public static float Hypotenuse(float sideA, float sideB) {
    return (float)Math.Sqrt(Math.Pow(sideA, 2) + Math.Pow(sideB, 2));
  }

  /// <summary>Ratio of the larger radius to the smaller, never below 1.</summary>
  public static float RadRatioMult(float Rad1, float Rad2) {
    float lgRad = Math.Max(Rad1, Rad2);
    float smRad = Math.Min(Rad1, Rad2);
    float radRatio = lgRad / smRad;
    return radRatio > 1 ? radRatio : 1;
  }
}
