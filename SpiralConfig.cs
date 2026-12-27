using System;
using System.Collections.Generic;
using System.Linq;

namespace ScrollGeneratorEffect;

/// <summary>
/// Mutable working configuration for a single tree build. This is the former static
/// <c>Configs</c> class made instance-based: each <see cref="ScrollShape"/> owns one instance
/// and hands it to every <see cref="SpiralNode"/> and <see cref="SpiralTree"/> it creates, so
/// builds never share mutable state through statics.
/// </summary>
internal sealed class SpiralConfig {
  // --- Constants (unchanged from the original generator) -------------------------------------
  public readonly float rootLift = 12f;
  public readonly float childProportion = 0.75f;
  public readonly float unscaledMinRadius = 20f;
  public readonly float unscaledInitRadius = 50f;
  public readonly int unscaledNodeBuffer = 5;        // pixel distance separating tree nodes
  public readonly int unscaledRootBuffer = 12;       // distance between twin root node radii
  public readonly float unchangedSproutAngle = 5f / 4f * (float)Math.PI;
  public readonly float unchangedSproutMaxAngle = 11f / 12f * (float)Math.PI;
  public readonly float scale = 1f;
  public const float nodeHalo = 0.05f;               // angle distance separating tree nodes, similar function to nodeBuffer
  public readonly int upperLim = 100;                // used by StyleOption 2 to create a smooth/gradual growth pattern
  public readonly int lowerLim = 20;

  // --- Settings copied from <see cref="SpiralSettings"/> ---------------------------------------
  public int maxNodes;
  public float twinRatio;
  public float sproutAdjustment;
  public float spreadFactor;
  public float shiftFactor;
  public int DIVOPTION;       // fraction collection (1..5)
  public bool TWIN;           // root curl
  public bool RANDTWIN;       // random twinRatio
  public bool RANDANG;        // root curl angle
  public bool RANDLRG;        // random large curl
  public bool RANDSZ;         // randomize all node sizes
  public bool RANDNUM;        // number of leaves per node
  public bool GRAD;           // graduated sizes
  public bool SMTOLG;         // small-to-large
  public bool GROWTINY;       // grow large leaves on too-small nodes

  // --- Computed working values, initialized by InitAll ----------------------------------------
  public float minRadius = 20f;
  public float initRadius = 50f;
  public float nodeBuffer = 5;    // pixel distance separating tree nodes
  public float rootBuffer = 12;   // distance between twin root node radii
  public int maxLeaves = 7;
  public float minRootBase = 0.01f; // more precise values initialized later
  public float startAt = 0.785f;    // more precise values initialized later
  public float endAt = 0.785f;      // more precise values initialized later
  public float rootAngle = 0f;
  private int availSlotSpaces = 6;  // number of option fractions adjusted to fit (only 6; LGMAX is not exposed)
  public float sproutAngle = 5f / 4f * (float)Math.PI;  // 1.25*PI, or approx. 225 degrees
  public float sproutMaxAngle = (float)Math.PI;

  // Mainly for graduated radius functionality; also helps spacing "sparse" leaf configurations.
  public List<int> useSlots = new();
  public List<float> slotSizes = new();
  public List<float> slotAngles = new();
  public List<float> slotRadMults = new();

  /// <summary>Creates the working configuration from the immutable user settings.</summary>
  public SpiralConfig(SpiralSettings settings) {
    maxNodes = settings.MaxNodes;
    maxLeaves = settings.MaxLeaves;
    RANDNUM = settings.RandomLeafCount;
    GRAD = settings.Graduated;
    SMTOLG = settings.SmallToLarge;
    DIVOPTION = settings.StyleOption;
    RANDLRG = settings.RandomLargeCurl;
    RANDSZ = settings.RandomizeAllSizes;
    TWIN = settings.Twin;
    twinRatio = settings.TwinRatio;
    RANDTWIN = settings.RandomTwin;
    RANDANG = settings.RandomAngle;
    rootAngle = settings.RootAngle;
    GROWTINY = settings.GrowTiny;
    sproutAdjustment = settings.SproutAdjustment;
    spreadFactor = settings.SpreadFactor;
    shiftFactor = settings.ShiftFactor;
  }

  public bool BigEnoughToGrow(float rad) {
    return rad >= 2 / 5 * minRadius || (GRAD && SMTOLG);
  }

  public bool RadTooSmall(float rad) {
    return rad <= minRadius / 3;
  }

  public bool CanDecreaseLeafArc(bool isTwin) {
    return (!isTwin || twinRatio == 1) && !RANDSZ && GRAD && SMTOLG && slotRadMults.Min() < 0.3;
  }

  public List<float> CreateFractions(List<int> nums, List<int> denoms, float numAdd = 0f) {
    List<float> floatNums = nums.Select(x => (float)x).ToList();
    return CreateFractions(floatNums, denoms, numAdd);
  }

  public List<float> CreateFractions(List<float> nums, List<int> denoms, float numAdd = 0f) {
    if (nums.Count != denoms.Count || nums.Count < 2) { return new List<float> { }; }

    int fractCnt = availSlotSpaces;
    if (DIVOPTION == 1) { fractCnt = availSlotSpaces + 1; }

    if (numAdd >= nums.Min()) { numAdd = 0; }

    List<float> fracts = new();

    for (int idx = 0; idx < fractCnt; idx++) {
      float adjNum = nums[idx] - numAdd;
      float adjFract = adjNum / denoms[idx];
      fracts.Add(adjFract);
    }
    return fracts;
  }

  public Tuple<List<float>, List<float>, List<float>> EvenSplit() {
    float baseFract = ((float)Math.Tau - endAt - ((float)Math.PI / 8f) - nodeHalo + spreadFactor) / availSlotSpaces;
    float radMult = (float)Math.Sin(baseFract / 2f) / (1 - (float)Math.Sin(baseFract / 2f));

    // Maximum number of these that can fit. Reducing the size looks worse;
    // adjusting slot start angles instead. (The LGMAX option is not exposed in the UI.)
    List<float> radMults = Enumerable.Repeat(radMult, availSlotSpaces - 1).ToList();
    float slotSize = 0.897f;  // experimentally determined
    List<float> slotSizes = Enumerable.Repeat(slotSize, 5).ToList();
    List<float> slotAngls = new() { 1.153f, 2.051f, 2.948f, 3.846f, 4.744f }; // experimentally determined

    if (spreadFactor != 0) {
      float sltTotl = slotAngls.Sum();
      float desiredTotl = sltTotl + spreadFactor;
      float adjustment = desiredTotl / sltTotl;

      slotAngls = slotAngls.Select(x => x * adjustment).ToList();
      slotSizes = slotSizes.Select(x => x * adjustment).ToList();
    }

    return Tuple.Create(radMults, slotSizes, slotAngls);
  }

  public int FindNextSlot(float tstAngl) {
    int leafSlot = 0;
    for (int idx = slotAngles.Count - 1; idx > 0; idx--) {
      float slotAngl = slotAngles[idx];

      if (tstAngl > slotAngl) {
        leafSlot = idx;
        break;
      }
    }
    return leafSlot;
  }

  public float GetGoodRandomRad(float parentRad, Random rnd) {
    int localMax = Math.Max(maxLeaves, 3);

    float rad = 0;
    float max = slotRadMults.Max();
    float min = slotRadMults.Min();
    for (int tr = 0; tr < localMax; tr++) {
      rad = parentRad * Random(min, max, rnd);
      if (Math.Round(rad) > minRadius / 2) { break; }
    }
    return rad;
  }

  public float GetGoodRandomRad(float parentRad, int slot, Random rnd) {
    bool goHigh = false;

    if (useSlots.Count == 2) {
      if (slot == useSlots.Min()) { goHigh = true; }
    }
    else if (useSlots.Count % 2 == 1) // odd number of slots in use
    {
      if (slot % 2 == 1) { goHigh = true; }
    }
    else {
      if (slot % 2 == 0) { goHigh = true; }
    }

    int end = 0;
    int mid = slotRadMults.Count / 2;
    if (goHigh) {
      end = slotRadMults.Count - 1;   // this is the important bit

      int coin = rnd.Next(1, 2);
      mid -= coin % 2;
      if (coin % 2 == 0) { parentRad = Math.Max(parentRad, initRadius); }
    }
    else {
      int coin = rnd.Next(1, 2);
      mid += coin % 2;
    }

    int sizeSlot = rnd.Next(Math.Min(end, mid), Math.Max(end, mid));
    float rad = parentRad * slotRadMults[sizeSlot];

    if (Math.Round(rad) < minRadius / 2) { return GetGoodRandomRad(parentRad, rnd); }
    // else:
    return rad;
  }

  public List<int> GetSlotList(int take) {
    int numSlots = slotSizes.Count;
    List<int> slotLst;

    if (take == 2) {
      if (!GRAD) { return new List<int> { 2, 4 }; }

      if (SMTOLG) { return new List<int> { 1, 3 }; }
      else { return DIVOPTION == 1 ? new List<int> { 3, 5 } : new List<int> { 2, 4 }; }
    }

    // If !GRAD, the maximum number of slots is 5, and take==2 case is already covered.
    if (!GRAD) { return Enumerable.Range(1, take).ToList(); }

    // For DIVOPTION != 1, aiming for the following pattern as the number of leaves decreases:
    // remove smallest slot, remove largest slot, remove smallest slot.
    // For DIVOPTION == 1, the pattern is to remove the smallest two slots first,
    // then the largest, then the smallest again, as the number of leaves decreases.
    if (!SMTOLG) { numSlots += 1; }
    if (DIVOPTION == 1) {
      // In effect, when DIVOPTION == 1 numSlots = 6 for SMTOLG, and numSlots = 9 for !SMTOLG.
      if (!SMTOLG) { numSlots += 1; }
      else { numSlots -= 1; }
    }
    int strt = (numSlots - take) / 2;
    slotLst = Enumerable.Range(strt, take).ToList();

    return slotLst;
  }

  /* initializers and initializer utility methods --------------------------------------------- */

  public void InitAll(Random rnd) {
    twinRatio = RANDTWIN || RANDSZ ? Random(0.6f, 1f, rnd) : twinRatio;

    availSlotSpaces = 6;

    sproutAngle = unchangedSproutAngle + sproutAdjustment;
    sproutMaxAngle = unchangedSproutMaxAngle + sproutAdjustment;

    minRadius = unscaledMinRadius * scale;
    initRadius = unscaledInitRadius * scale;
    nodeBuffer = unscaledNodeBuffer * scale;
    rootBuffer = unscaledRootBuffer * scale;

    endAt = (float)Math.PI / 4f;  // initialize global values for start and end arcs
    InitStartAt();

    if (RANDNUM) { maxLeaves = 8; } // establish independence of these options, regardless of interface
    if (maxLeaves < 2) { maxLeaves = 2; }    // otherwise no hope of growing much of a "tree"

    InitSegments();
  }

  public void InitSegments() {
    // fibNums 0, 1, 1, 2, 3, 5, 8, 13, 21, 34, 55, 89, 144, 233, 377
    // triangleNums 1, 3, 6, 10, 15, 21, 28, 36, 45, 55, 66, 78, 91, 105, 120, 136
    // primeQuads {5, 7, 11, 13}, {11, 13, 17, 19}
    List<int> triangleNums = new() { 10, 15, 21, 28, 36, 45, 55, 66 };
    List<int> fibNums = new() { 5, 8, 13, 21, 34, 55, 89, 144 };
    List<int> fibNums2 = new() { 13, 21, 34, 55, 89, 144, 233, 377 };

    List<float> fracts = new();

    if (DIVOPTION == 1) { fracts = CreateFractions(Enumerable.Range(5, 8).ToList(), triangleNums); }

    // "even" growth rate using upperLim & lowerLim - UnevenSplit() takes it from here
    if (DIVOPTION == 2) { fracts = ModeratedFractions(); }

    if (DIVOPTION == 3) { fracts = CreateFractions(Enumerable.Range(1, 8).ToList(), fibNums); }

    if (DIVOPTION == 4) {
      fracts = CreateFractions(Enumerable.Repeat(1, 8).ToList(),
                               Enumerable.Range(4, 8).ToList());
    }

    if (DIVOPTION == 5) {
      List<float> inverses = CreateFractions(fibNums, Enumerable.Range(3, 8).ToList());
      while (fibNums2.Count > inverses.Count) { fibNums2.RemoveAt(fibNums2.Count - 1); }
      fracts = CreateFractions(inverses, fibNums2);
    }

    Tuple<List<float>, List<float>, List<float>> results = !GRAD && !RANDSZ ? EvenSplit() : UnevenSplit(fracts);
    slotRadMults = results.Item1;
    slotSizes = results.Item2;
    slotAngles = results.Item3;

    slotRadMults.Sort();
    slotSizes.Sort();
    slotAngles.Sort();

    AdjustSlotAngles();

    if (GRAD && SMTOLG) {
      slotRadMults.Reverse();
      slotSizes.Reverse();
    }

    // Initialize list of slots to use when number of leaves varies.
    int maxSlots = slotSizes.Count;
    if (maxLeaves < maxSlots) { useSlots = GetSlotList(maxLeaves); }
    else { useSlots = Enumerable.Range(0, maxSlots).ToList(); } // initialize it to all available slots
    useSlots.Reverse();
  }

  public void AdjustSlotAngles() {
    if (!GRAD) { return; }

    float adjstr = (float)Math.Tau - slotAngles.Max();
    if (SMTOLG || !TWIN) {
      float minLeafArc = 0.1f + (float)Math.Asin(slotRadMults.Min() / (1 + slotRadMults.Min()));
      adjstr -= 1.5f * minLeafArc;
    }
    else { adjstr -= 1.5f * slotSizes.Min(); }
    slotAngles = slotAngles.Select(x => x + adjstr).ToList();
  }

  public void InitStartAt() {
    if (!TWIN) { startAt = 0.1f; }
    else {
      if (GRAD) {
        if (SMTOLG) { startAt = 0.1f; }
      }
      else { startAt = (float)Math.Tau / 6f; }
    }
  }

  public List<float> ModeratedFractions() {
    int localMax = availSlotSpaces;

    List<float> fracts = new();
    float baseFract = ((float)Math.Tau - (1.5f * endAt)) / localMax;
    float totlGrowth = Math.Abs(upperLim - lowerLim);
    float fractGrowth = 0.01f * totlGrowth / localMax;  // convert percent to fraction

    for (int idx = 0; idx < localMax; idx++) {
      fracts.Add(baseFract);
      baseFract += fractGrowth;
    }

    return fracts;
  }

  public float NextLeafRad(float parentRad, Random rnd, int leafSlot = -1) {
    if (leafSlot == -1) // leafSlot matters to options below
    {
      return RANDSZ ? GetGoodRandomRad(parentRad, rnd) : parentRad * childProportion;
    }

    if (RANDLRG) {
      int lrgSlot = rnd.Next(0, slotSizes.Count); // guess current slot
      int coin = 1;
      // Reduce the frequency of extra-large nodes when leaf number is large.
      if (slotSizes.Count > 3) { coin = rnd.Next(0, 2); }  // or flip a coin

      if (lrgSlot == leafSlot && coin > 0) { return Random(initRadius * 0.5f, initRadius * 0.9f, rnd); }
      // else: if didn't guess, proceed to other options as normally
    }

    if (RANDSZ) {
      return GRAD ? GetGoodRandomRad(parentRad, leafSlot, rnd) : GetGoodRandomRad(parentRad, rnd);
    }

    // else:
    return parentRad * slotRadMults[leafSlot];
  }

  // tree/node helper methods ------------------------------------------------------------------

  public int NumLeaves(Random rnd) // only used with RANDNUM
  {
    int maxSlots = availSlotSpaces;
    if (DIVOPTION == 1) { maxSlots = availSlotSpaces + 1; }
    return rnd.Next(2, maxSlots);
  }

  public List<float> ProportionFractions(List<float> fracts) {
    // Add up all fracts; take ratio of total to desired proportion of whole;
    // multiply each fract by INVERSE of this ratio.
    float frTotl = fracts.Sum();

    // 1.5 * Math.PI/4 = 1.178; Math.PI/4 + Math.PI/6 = 1.309
    // Math.PI/6 is greater than min root base in all cases
    float desiredTotl = (float)Math.Tau - endAt - (float)Math.PI / 6f;

    if (SMTOLG) {
      if (DIVOPTION == 1) { desiredTotl -= 0.15f; }
      if (DIVOPTION == 2) { desiredTotl -= 0.25f; }
      if (DIVOPTION == 3) { desiredTotl -= 0.35f; }
      if (DIVOPTION == 4) { desiredTotl -= 0.2f; }
      if (DIVOPTION == 5) { desiredTotl -= 0.075f; }
    }
    else {
      if (DIVOPTION == 1) { desiredTotl += 0.1f; }
      if (DIVOPTION == 2) { desiredTotl += 0.03f; }
      if (DIVOPTION == 3) { desiredTotl -= 0.23f; }
      if (DIVOPTION >= 4) { desiredTotl -= 0.125f; }
    }

    const int extra = 1;
    desiredTotl += spreadFactor;
    float adjustment = (desiredTotl - (fracts.Count * extra * nodeHalo)) / frTotl;

    return fracts.Select(x => x * adjustment).ToList();
  }

  public static float Random(float min = 0f, float max = 0f, Random? rnd = null) {
    rnd ??= new Random();
    float _max = (float)Math.Max(max, min);
    float _min = (float)Math.Min(max, min);
    return ((float)rnd.NextDouble() * (_max - _min)) + _min;
  }

  // also updates minRootBase
  public float RootBaseArc(int rootIdx, float rootDist) // returns relative arc angle
  {
    float rootBase = startAt;
    minRootBase = 0.01f;

    if (TWIN) {
      float otherRootRad = initRadius;
      if (rootIdx == 0) { otherRootRad = initRadius * twinRatio; }

      if (GRAD && !RANDSZ) {
        float minMult = slotRadMults.Min();
        float minLeaf = otherRootRad * minMult;
        minRootBase = (float)Math.Asin(otherRootRad / rootDist);
        if (SMTOLG) {
          float leafArc = (float)Math.Asin(minLeaf / (otherRootRad + minLeaf));
          rootBase += leafArc;
          minRootBase = rootBase;
        }
        else {
          if (minMult > 0.33) { minLeaf += nodeBuffer; }
          rootBase = (float)Math.Asin((otherRootRad + minLeaf) / rootDist);
        }
      }
    }

    minRootBase = 0.5f * minRootBase - 2 * nodeHalo;
    return rootBase;
  }

  public Tuple<List<float>, List<float>, List<float>> UnevenSplit(List<float> fracts) {
    if (fracts.Count < 2) { return Tuple.Create(new List<float> { }, new List<float> { }, new List<float> { }); }
    List<float> adjFracts = ProportionFractions(fracts);

    adjFracts.Sort();
    List<float> spreadFracts = new();
    List<float> radMults = new();
    foreach (float adjFract in adjFracts) {
      float radMult = (float)Math.Sin(adjFract / 2f) / (1f - (float)Math.Sin(adjFract / 2f));
      radMults.Add(radMult);
      spreadFracts.Add(adjFract + nodeHalo);
    }

    spreadFracts.Sort();
    adjFracts.Sort();

    if (SMTOLG) {
      spreadFracts.Reverse();
      adjFracts.Reverse();
    }

    List<float> fractAngls = new();
    float totl = 0;

    foreach (float adjFract in adjFracts) {
      totl += adjFract;
      fractAngls.Add(totl);
    }

    return Tuple.Create(radMults, spreadFracts, fractAngls);
  }
}
