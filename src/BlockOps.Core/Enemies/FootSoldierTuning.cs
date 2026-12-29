using BlockOps.Core.Movement;

namespace BlockOps.Core.Enemies;

/// <summary>
/// Starting values of the enemies on foot, in pixels and seconds: those that they all share, then those that set each
/// kind apart.
/// </summary>
public sealed record FootSoldierTuning
{
    /// <summary>Walking speed on patrol: a slow walk, under a quarter of the player's running speed.</summary>
    public const float PatrolSpeed = 20f;

    /// <summary>How far it spots the player, ahead or behind: half the 384-pixel screen.</summary>
    public const float SightRange = 192f;

    /// <summary>How long it shows the alert once it spots the player, before it aims.</summary>
    public const float AlertTime = 0.5f;

    /// <summary>
    /// Falling speed under a parachute: about 3 s from the top of the screen to the ground, in which the player can
    /// shoot the Paratrooper down.
    /// </summary>
    public const float DescentSpeed = 60f;

    /// <summary>
    /// The Rifleman, the basic foot soldier. It keeps its distance, but comes nearer after each shot, until it is just
    /// out of reach of the player's knife. The player outruns it.
    /// </summary>
    public static readonly FootSoldierTuning Rifleman = new()
    {
        Points = 100,
        AimTime = 0.4f,
        CooldownTime = 0.3f,
        AssaultTime = 0.9f,
        AssaultSpeed = 70f,
        MinFirstStandOff = 64,
        MaxFirstStandOff = 144,
        PressOn = 24f,
        MinStandOff = 32f,
    };

    /// <summary>
    /// The Knife-rusher. It outruns the player, leaps over pits and up to him on platforms, and stops within reach of
    /// its machete, raised for a moment before the blow.
    /// </summary>
    public static readonly FootSoldierTuning KnifeRusher = new()
    {
        Points = 100,
        AimTime = 0.25f,
        CooldownTime = 0.5f,
        AssaultSpeed = 105f,
        MinFirstStandOff = 14,
        MaxFirstStandOff = 14,
        MinStandOff = 14f,
        AttackRange = 32f,
        AttackHeight = 28f,
        LungeSpeed = 150f,
        LungeTime = 0.12f,
        HopHeight = 60f,
        Leaps = true,
    };

    /// <summary>
    /// The Bazooka trooper. Slow under its load, it stays far back, and kneels for a good while before each rocket.
    /// </summary>
    public static readonly FootSoldierTuning BazookaTrooper = new()
    {
        Points = 200,
        AimTime = 0.7f,
        CooldownTime = 0.6f,
        AssaultTime = 1.2f,
        AssaultSpeed = 45f,
        MinFirstStandOff = 120,
        MaxFirstStandOff = 168,
        PressOn = 12f,
        MinStandOff = 96f,
    };

    /// <summary>
    /// The Shield Trooper, a special enemy. He walks up behind a shield that stops shots, turns round slowly, and bashes
    /// forward with it once near. The bash leaves him open.
    /// </summary>
    public static readonly FootSoldierTuning ShieldTrooper = new()
    {
        MaxHealth = 5,
        Points = 500,
        AimTime = 0.45f,
        CooldownTime = 1.15f,
        AssaultSpeed = 48f,
        MinFirstStandOff = 30,
        MaxFirstStandOff = 30,
        MinStandOff = 30f,
        AttackRange = 44f,
        AttackHeight = 28f,
        LungeSpeed = 170f,
        LungeTime = 0.25f,
        TurnTime = 0.5f,
    };

    /// <summary>
    /// The Grenadier, a special enemy. He keeps his distance and lobs grenades at where the player stands, over any cover.
    /// </summary>
    public static readonly FootSoldierTuning Grenadier = new()
    {
        MaxHealth = 3,
        Points = 300,
        AimTime = 0.5f,
        CooldownTime = 0.5f,
        AssaultTime = 1.1f,
        AssaultSpeed = 60f,
        MinFirstStandOff = 104,
        MaxFirstStandOff = 152,
        PressOn = 8f,
        MinStandOff = 88f,
        Lobs = true,
    };

    /// <summary>
    /// The Heavy Gunner, a special enemy: huge and slow. His minigun spins up for a good while, then sprays low.
    /// </summary>
    public static readonly FootSoldierTuning HeavyGunner = new()
    {
        MaxHealth = 8,
        Points = 800,
        AimTime = 0.75f,
        CooldownTime = 1.2f,
        AssaultTime = 0.8f,
        AssaultSpeed = 30f,
        MinFirstStandOff = 96,
        MaxFirstStandOff = 136,
        PressOn = 12f,
        MinStandOff = 72f,
        TurnTime = 0.3f,
    };

    /// <summary>Hit points: any hit kills a standard enemy, which has 1.</summary>
    public int MaxHealth { get; init; } = 1;

    /// <summary>Whether it is a special enemy, which takes several hits, wears down, and always leaves something.</summary>
    public bool IsSpecial => MaxHealth > 1;

    /// <summary>A vehicle cannot run over a special enemy, even on its last hit point.</summary>
    public bool IsRoadkillImmune => IsSpecial;

    /// <summary>Points that killing it scores.</summary>
    public required int Points { get; init; }

    /// <summary>How long it aims, weapon raised, before each attack: the tell that it is coming.</summary>
    public required float AimTime { get; init; }

    /// <summary>How long it recovers from an attack, before it goes on with its assault.</summary>
    public required float CooldownTime { get; init; }

    /// <summary>How long it runs at the player, at least, before it stops to aim again.</summary>
    public float AssaultTime { get; init; }

    /// <summary>Running speed on the assault. The player runs at <see cref="MovementTuning.RunSpeed"/>.</summary>
    public required float AssaultSpeed { get; init; }

    /// <summary>
    /// How near it first comes to the player, at the nearest. Each one draws its own distance, up to
    /// <see cref="MaxFirstStandOff"/>, so that they spread out.
    /// </summary>
    public required int MinFirstStandOff { get; init; }

    /// <summary>How near it first comes to the player, at the farthest.</summary>
    public required int MaxFirstStandOff { get; init; }

    /// <summary>How much nearer it comes after each attack.</summary>
    public float PressOn { get; init; }

    /// <summary>How near it ends up.</summary>
    public required float MinStandOff { get; init; }

    /// <summary>How near the player must be for it to attack: for a shooter, in sight.</summary>
    public float AttackRange { get; init; } = SightRange;

    /// <summary>How far above it the player may be for it to attack: for a shooter, any height.</summary>
    public float AttackHeight { get; init; } = float.PositiveInfinity;

    /// <summary>Speed at which its attack throws it forward, for <see cref="LungeTime"/>.</summary>
    public float LungeSpeed { get; init; }

    /// <summary>How long its attack throws it forward, or 0 if it stands still.</summary>
    public float LungeTime { get; init; }

    /// <summary>How long it stands before it turns round to the player, or 0 if it turns at once.</summary>
    public float TurnTime { get; init; }

    /// <summary>Whether its attack goes over cover, and reaches the player whatever the height.</summary>
    public bool Lobs { get; init; }

    /// <summary>Height of its hop: by default, over a crate, two tiles high.</summary>
    public float HopHeight { get; init; } = 44f;

    /// <summary>Whether it leaps over pits, and up to the player when he stands above it.</summary>
    public bool Leaps { get; init; }

    /// <summary>Upward speed of its hop, under the gravity of the player's jumps.</summary>
    public float HopSpeed => MathF.Sqrt(2 * MovementTuning.Gravity * HopHeight);
}
