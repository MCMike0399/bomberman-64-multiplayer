
namespace Bomber.Game.Matches;

/// <summary>Device-resolved intent. <paramref name="AimTarget"/> is an optional arena X/Z landing point from
/// a pointer; it steers a carried bomb without planting the carrier. <paramref name="Aim"/> is the legacy planted-aim command.
/// The mouse sends an absolute point and the right stick sends a carrier-relative offset.
/// <paramref name="LatchedBombCarry"/> opts into primary-to-throw when the stage advertises support.</summary>
public readonly record struct PlayerInput(float X, float Z, bool A = false, bool B = false, bool R = false, bool Aim = false, bool Stop = false,
    System.Numerics.Vector2? AimTarget = null, bool AimRelative = false, bool LatchedBombCarry = false);
