namespace HazeBuster.Upgrades
{
    /// <summary>
    /// Enumeration of all in-run roguelike upgrade options.
    /// </summary>
    public enum UpgradeType
    {
        // Water Gun Primary Weapon
        WaterGunFireRate,
        WaterGunDamage,
        WaterGunMultishot,
        WaterGunSize,
        WaterGunPierce,

        // Vision & Haze Light
        VisionRadius,

        // Utility & Stats
        PickupRange,       // Expands Morning Dew magnet absorption radius
        PlayerSpeed,       // Increases Scientist movement speed
        MaxHealth,         // Increases Suit Max Integrity

        // Secondary Weapon: Peat Sprinkler
        UnlockSprinkler,
        SprinklerFireRate,
        SprinklerDamage,
        SprinklerNozzles,

        // Secondary Weapon: Foam Bomb Mortar
        UnlockFoamBomb,
        FoamBombFireRate,
        FoamBombDamage,
        FoamBombRadius,

        // Dash Abilities & Evolutions
        DashHydroTrail,
        DashSteamBurst,
        DashExtraCharge,
        DashCooldown,

        // Emergency Maintenance
        SuitHeal,

        // Haze event protection
        RespiratorMask,

        // Ultimate weapon versions (keep new values at the END: saved assets store these as numbers)
        UltimateWaterGun,
        UltimateSprinkler,
        UltimateFoamBomb,

        // A weapon card: one step of a weapon's 5 upgrades + Ultimate ladder (see WeaponProgression)
        WeaponCard
    }

    /// <summary>Which weapon a card belongs to. None = an ordinary stat card.</summary>
    public enum WeaponKind
    {
        None,
        WaterGun,
        Sprinkler,
        FoamBomb
    }
}
