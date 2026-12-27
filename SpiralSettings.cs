using System;

namespace ScrollGeneratorEffect;

/// <summary>
/// The user-selected generator inputs, captured once per configuration change so that a tree
/// build is fully described by an immutable, comparable value. Two identical settings plus the
/// same document size and seed always produce the same pattern.
/// </summary>
/// <param name="MaxNodes">Maximum number of nodes in the grown tree.</param>
/// <param name="MaxLeaves">Maximum number of leaves per node (2..7).</param>
/// <param name="RandomLeafCount">Pick a random leaf count per node instead of using the maximum.</param>
/// <param name="Graduated">Graduate leaf sizes by slot position (non-uniform leaf size).</param>
/// <param name="SmallToLarge">When graduated, grow leaves from small to large instead of large to small.</param>
/// <param name="StyleOption">Style preset, 1..5, selecting the fraction collection.</param>
/// <param name="RandomLargeCurl">Occasionally promote a leaf to an extra-large curl.</param>
/// <param name="RandomizeAllSizes">Randomize every leaf radius instead of using slot multipliers.</param>
/// <param name="Twin">Grow a mirror-twin root curl.</param>
/// <param name="TwinRatio">Size ratio between the twin root and the main root (0.6..1).</param>
/// <param name="RandomTwin">Randomize the twin ratio.</param>
/// <param name="RandomAngle">Randomize the root curl angle.</param>
/// <param name="RootAngle">Root curl angle in radians.</param>
/// <param name="GrowTiny">Resprout large leaves from too-small nodes.</param>
/// <param name="SproutAdjustment">Angle adjustment applied to resprouted leaves, in radians.</param>
/// <param name="SpreadFactor">Angular spread adjustment in radians.</param>
/// <param name="ShiftFactor">Angular shift factor in radians.</param>
internal sealed record SpiralSettings(
    int MaxNodes,
    int MaxLeaves,
    bool RandomLeafCount,
    bool Graduated,
    bool SmallToLarge,
    int StyleOption,
    bool RandomLargeCurl,
    bool RandomizeAllSizes,
    bool Twin,
    float TwinRatio,
    bool RandomTwin,
    bool RandomAngle,
    float RootAngle,
    bool GrowTiny,
    float SproutAdjustment,
    float SpreadFactor,
    float ShiftFactor);
