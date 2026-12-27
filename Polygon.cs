using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace ScrollGeneratorEffect;

/// <summary>
/// A convex boundary polygon used to contain the spiral tree. Vertices are supplied in order;
/// the centroid and area come from the shoelace formula. Polygons with more than eight edges are
/// reduced to a circumscribed circle around the centroid so repeated edge-distance checks stay
/// cheap while the tree grows.
/// </summary>
internal sealed class Polygon {
  /// <summary>One straight edge of the polygon with precomputed shoelace terms.</summary>
  public class FlEdge {
    public PointF A { get; }
    public PointF B { get; }
    public float CrossProd { get; } = 0;
    public float PartialX { get; } = 0;
    public float PartialY { get; } = 0;

    public FlEdge(PointF A, PointF B) {
      this.A = A;
      this.B = B;
      float crossP = EdgeCrossProduct(A, B);
      CrossProd = crossP;
      PartialX = EdgePartialX(crossP, A, B);
      PartialY = EdgePartialY(crossP, A, B);
    }

    // Shoelace formula terms for the centroid (and, coincidentally, the area).
    private static float EdgePartialX(float crossProd, PointF p1, PointF p2) { return crossProd * (p1.X + p2.X); }
    private static float EdgePartialY(float crossProd, PointF p1, PointF p2) { return crossProd * (p1.Y + p2.Y); }
    private static float EdgeCrossProduct(PointF p1, PointF p2) { return (p1.X * p2.Y) - (p2.X * p1.Y); }

    /// <summary>Distance from a leaf center to this edge and the closest point on the edge.</summary>
    public virtual Tuple<float, PointF> DistanceToEdge(PointF leafCtr) => MinDistance(A, B, leafCtr);

    /// <summary>True when the segment from <paramref name="prntCtr"/> to <paramref name="leafCtr"/> crosses this edge.</summary>
    public virtual bool CrossEdge(PointF prntCtr, PointF leafCtr) => Polygon.CrossEdge(A, B, prntCtr, leafCtr);
  }

  /// <summary>Circular replacement edge used after <see cref="BecomeCircular"/>.</summary>
  public sealed class CircularEdge : FlEdge {
    public PointF Ctr { get; }
    public float Rad { get; } = 0;

    public CircularEdge(PointF pt, float dist) : base(pt, pt) {
      Ctr = pt;
      Rad = dist;
    }

    public override Tuple<float, PointF> DistanceToEdge(PointF leafCtr) => DistToCircumference(Ctr, Rad, leafCtr);

    public override bool CrossEdge(PointF prntCtr, PointF leafCtr) => CrossCircularEdge(Ctr, Rad, prntCtr, leafCtr);
  }

  /// <summary>The polygon's original vertices in input order.</summary>
  public List<PointF> Vertices { get; } = new();

  /// <summary>The active edges: either the polygon's edges or a single circular edge.</summary>
  public List<FlEdge> Edges { get; } = new();

  /// <summary>The polygon centroid computed from the shoelace formula.</summary>
  public PointF Centroid { get; }

  /// <summary>The polygon area (absolute magnitude of the shoelace sum divided by two).</summary>
  public float Area { get; } = 0f;

  /// <summary>Radius of the circle when the polygon was reduced to one, otherwise zero.</summary>
  public float radius = 0f;

  /// <summary>
  /// Creates the polygon from a closed vertex list. Fewer than three vertices produces an empty
  /// polygon. More than eight edges triggers <see cref="BecomeCircular"/>.
  /// </summary>
  public Polygon(IEnumerable<PointF> vertexList) {
    List<PointF> vertices = vertexList.ToList();
    if (vertices.Count > 2) {
      float partialX = 0; // sum is shoelace formula for centroid (w/area-derived coefficient)
      float partialY = 0; // sum is shoelace formula for centroid (w/area-derived coefficient)
      Area = 0f;      // sum is shoelace formula for area

      PointF lastVrtx = vertices[^1];
      foreach (PointF vrtx in vertices) {
        Vertices.Add(vrtx);

        FlEdge newEdge = new(lastVrtx, vrtx);
        Area += newEdge.CrossProd;
        partialX += newEdge.PartialX;
        partialY += newEdge.PartialY;
        Edges.Add(newEdge);

        lastVrtx = vrtx;
      }
      Area = 0.5f * Area; // finishing shoelace formula for area
      float areaRatio = 1f / (6f * Area); // coefficient for shoelace formula for centroid
      Centroid = new PointF(areaRatio * partialX, areaRatio * partialY); // finishing shoelace formula for centroid

      // Too many edge checks will slow down tree building considerably.
      // Convert to a circle around the centroid.
      if (Edges.Count > 8) { BecomeCircular(); }
    }
    else {
      Centroid = new PointF(0, 0);
    }
  }

  /// <summary>
  /// Replaces the straight edges with a single circular edge centered on the centroid whose
  /// radius is the distance from the centroid to the nearest vertex.
  /// </summary>
  public void BecomeCircular() {
    // Find vertex closest to centroid - distance will be our radius.
    List<float> ctrDists = new();
    foreach (PointF vrtx in Vertices) { ctrDists.Add(Trig.PointDist(Centroid, vrtx)); }
    radius = ctrDists.Min();

    // Remove all "normal" edges, substitute "circular" one.
    Edges.Clear();
    Edges.Add(new CircularEdge(Centroid, radius));
  }

  /// <summary>Distance from a point to the circumference of the circle and the point on the circumference along that ray.</summary>
  public static Tuple<float, PointF> DistToCircumference(PointF ctr, float rad, PointF leafCtr) {
    PointF circumpoint = GetCircumpoint(ctr, rad, leafCtr);
    float distToPt = Trig.PointDist(leafCtr, circumpoint);
    return Tuple.Create(distToPt, circumpoint);
  }

  private static PointF GetCircumpoint(PointF ctr, float rad, PointF nodeCtr) {
    float angleFromCtr = Trig.AngleToPoint(ctr, nodeCtr);

    float circumpointX = ctr.X + ((float)Math.Cos(angleFromCtr) * rad);
    float circumpointY = ctr.Y + ((float)Math.Sin(angleFromCtr) * rad);
    return new PointF(circumpointX, circumpointY);
  }

  /// <summary>True when either point lies on or outside the circular boundary.</summary>
  public static bool CrossCircularEdge(PointF polyCtr, float rad, PointF Ctr1, PointF Ctr2) {
    float distTo1 = Trig.PointDist(polyCtr, Ctr1);
    float distTo2 = Trig.PointDist(polyCtr, Ctr2);
    return distTo1 >= rad || distTo2 >= rad;
  }

  // Adapted from https://www.geeksforgeeks.org/check-if-two-given-line-segments-intersect/
  // Checks if line segments 'E1-E2' and 'Ctr1-Ctr2' intersect.
  /// <summary>True when the two open segments properly cross each other.</summary>
  public static bool CrossEdge(PointF E1, PointF E2, PointF Ctr1, PointF Ctr2) {
    // Find the four orientations needed for general case.
    int o1 = Orientation(E1, E2, Ctr1);
    int o2 = Orientation(E1, E2, Ctr2);
    int o3 = Orientation(Ctr1, Ctr2, E1);
    int o4 = Orientation(Ctr1, Ctr2, E2);

    // Find orientation of ordered triplet (P, Q, R).
    static int Orientation(PointF P, PointF Q, PointF R) {
      float orVal = ((Q.Y - P.Y) * (R.X - Q.X)) - ((Q.X - P.X) * (R.Y - Q.Y));

      if (orVal == 0) {
        return 0; // collinear
      }

      return orVal > 0 ? 1 : -1; // clock or counterclock wise
    }

    // General case - these two segments WILL NOT be collinear.
    return o1 != o2 && o3 != o4;
  }

  /// <summary>Minimum distance from point <paramref name="E"/> to segment AB and the closest point on the segment.</summary>
  public static Tuple<float, PointF> MinDistance(PointF A, PointF B, PointF E) {
    float dotProdAB_BE = FPointVectr.VectrDotProduct(A, B, B, E);
    float dotProdAB_AE = FPointVectr.VectrDotProduct(A, B, A, E);
    PointF closestPt;

    float minDist;
    // Case 1: The nearest point from point E on segment AB is B itself if dot(AB, BE) is positive.
    if (dotProdAB_BE > 0) {
      minDist = Trig.PointDist(E, B);
      closestPt = B;
    }
    // Case 2: The nearest point from point E on segment AB is A itself if dot(AB, AE) is negative.
    else if (dotProdAB_AE < 0) {
      minDist = Trig.PointDist(E, A);
      closestPt = A;
    }
    // Case 3: The perpendicular projection of E falls on the segment.
    else {
      float ABdist = Trig.PointDist(A, B);
      minDist = FPointVectr.VectrCrossProduct(A, B, A, E) / ABdist;
      closestPt = FindPoint(A, B, E, minDist);
    }

    return Tuple.Create(minDist, closestPt);
  }

  /// <summary>The point on segment AB at the perpendicular foot from E, given the E-to-segment distance.</summary>
  public static PointF FindPoint(PointF A, PointF B, PointF E, float distEtoF) {
    // xF = (1 - t) * xA + t * xB
    // yF = (1 - t) * yA + t * yB
    // the distance from (xA,yA) to (xF,yF) is t times the distance from (xA,yA) to (xB,yB).
    float distAtoB = Trig.PointDist(A.X, A.Y, B.X, B.Y);
    float distEtoA = Trig.PointDist(A.X, A.Y, E.X, E.Y);
    float anglAEF = (float)Math.Acos(distEtoF / distEtoA);
    float distAtoF = distEtoA * (float)Math.Sin(anglAEF);
    float xF = ((1 - (distAtoF / distAtoB)) * A.X) + (distAtoF / distAtoB * B.X);
    float yF = ((1 - (distAtoF / distAtoB)) * A.Y) + (distAtoF / distAtoB * B.Y);
    return new PointF(xF, yF);
  }

  private sealed class FPointVectr {
    private float X { get; }
    private float Y { get; }

    private FPointVectr(PointF A, PointF B) {
      X = B.X - A.X;
      Y = B.Y - A.Y;
    }

    public static float VectrDotProduct(PointF v1strt, PointF v1end, PointF v2strt, PointF v2end) {
      FPointVectr v1 = new(v1strt, v1end);
      FPointVectr v2 = new(v2strt, v2end);

      return (v1.X * v2.X) + (v1.Y * v2.Y);
    }

    public static float VectrCrossProduct(PointF v1strt, PointF v1end, PointF v2strt, PointF v2end) {
      FPointVectr v1 = new(v1strt, v1end);
      FPointVectr v2 = new(v2strt, v2end);

      return (v1.X * v2.Y) - (v2.X * v1.Y);
    }
  }
}
