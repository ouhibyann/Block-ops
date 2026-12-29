using System.Numerics;

namespace BlockOps.Core.Weapons;

/// <summary>Starting values of the weapons, in pixels and seconds, with y pointing down as in Godot.</summary>
public static class WeaponTuning
{
    /// <summary>
    /// The default weapon, with unlimited ammo. It fires as fast as the player taps, up to 10 shots per second, and its
    /// bullets cross the 384-pixel screen in about 1 s.
    /// </summary>
    public static readonly WeaponStats Pistol = new()
    {
        FireInterval = 0.1f,
        MaxShotsOnScreen = 6,
        ShotSpeed = 400f,
        Damage = 1,
    };

    /// <summary>
    /// The heavy machine gun: 15 shots a second for as long as shoot is held, about 13 s of fire to a crate. A quarter
    /// turn spreads over 4 shots.
    /// </summary>
    public static readonly WeaponStats HeavyMachineGun = new()
    {
        FireInterval = 4f / 60f,
        MaxShotsOnScreen = 16,
        ShotSpeed = 520f,
        Damage = 1,
        Automatic = true,
        Spread = 2.5f,
        SweepTime = 0.25f,
        CrateRounds = 200,
        MaxRounds = 400,
    };

    /// <summary>
    /// The shotgun: two blasts a second, each a quarter of the screen long and twice as high as a man at its end, which
    /// clears whoever comes at the player.
    /// </summary>
    public static readonly WeaponStats Shotgun = new()
    {
        FireInterval = 0.5f,
        MaxShotsOnScreen = 1,
        BlastReach = 92f,
        Damage = 3,
        Automatic = true,
        Spread = 20f,
        CrateRounds = 30,
        MaxRounds = 60,
    };

    /// <summary>One unit of fuel burns every target in the stream once, ten times a second.</summary>
    public static readonly WeaponStats Flamethrower = new()
    {
        FireInterval = 0.1f,
        MaxShotsOnScreen = 1,
        Damage = 1,
        Automatic = true,
        Continuous = true,
        CrateRounds = 50,
        MaxRounds = 100,
    };

    /// <summary>Length of the flame from the muzzle, in pixels.</summary>
    public const int FlameLength = 64;

    /// <summary>Width of the stream, without its sparks.</summary>
    public const int FlameWidth = 16;

    /// <summary>Slow guided rockets with a heavy direct hit and a weaker blast at the edge.</summary>
    public static readonly WeaponStats RocketLauncher = new()
    {
        FireInterval = 0.6f,
        MaxShotsOnScreen = 4,
        ShotSpeed = 150f,
        Damage = 6,
        Automatic = true,
        CrateRounds = 30,
        MaxRounds = 60,
    };

    /// <summary>Maximum change of course of the player's rocket, in radians per second.</summary>
    public const float RocketTurnRate = MathF.PI / 2;

    /// <summary>
    /// The Riflemen's rifle. It fires a shot every 1.6 s at most, aim included, and its slow bullets, 2 pixels a frame,
    /// take 3.2 s to cross the screen: there's time to crouch under them or jump over them.
    /// </summary>
    public static readonly WeaponStats Rifle = new()
    {
        FireInterval = 1.6f,
        MaxShotsOnScreen = 2,
        ShotSpeed = 120f,
        Damage = 1,
    };

    /// <summary>
    /// The Heavy Gunner's minigun, which fires <see cref="MinigunBurst"/> shots in a row, low enough to hit a crouching
    /// player: about 50 pixels of bullets, which he jumps over.
    /// </summary>
    public static readonly WeaponStats Minigun = new()
    {
        FireInterval = 4f / 60f,
        MaxShotsOnScreen = 14,
        ShotSpeed = 160f,
        Damage = 1,
    };

    /// <summary>Shots in a burst of the <see cref="Minigun"/>.</summary>
    public const int MinigunBurst = 6;

    /// <summary>
    /// How long a grenade of the Grenadier's flies before it lands where the player stood: time enough to leave.
    /// </summary>
    public const float LobTime = 0.95f;

    /// <summary>
    /// Speed of a bazooka's rocket as it leaves the tube: slow enough to see it come. It speeds up by
    /// <see cref="RocketAcceleration"/>, up to <see cref="RocketTopSpeed"/>.
    /// </summary>
    public const float RocketLaunchSpeed = 60f;

    /// <summary>How much faster a rocket gets each second: from its launch, it crosses half the screen in about 1.4 s.</summary>
    public const float RocketAcceleration = 130f;

    public const float RocketTopSpeed = 200f;

    /// <summary>
    /// The explosion of an enemy's rocket or grenade kills the player within this distance: less than it shows, so that a
    /// near miss is one.
    /// </summary>
    public const float EnemyBlastRadius = 22f;

    /// <summary>How long a press made before the trigger is ready still attacks, as soon as it is.</summary>
    public const float ShotBufferTime = 0.1f;

    /// <summary>How far the knife reaches past the front of the body: see <see cref="Knife"/>.</summary>
    public const float KnifeReach = 6f;

    /// <summary>Shortest time from a slash to the next attack, slash or shot: at most 4 slashes a second.</summary>
    public const float KnifeSlashInterval = 0.25f;

    /// <summary>Hit points that a slash takes: it kills a standard enemy, which has 1.</summary>
    public const int KnifeDamage = 1;

    /// <summary>Grenades that the player holds at the start.</summary>
    public const int GrenadesAtStart = 10;

    /// <summary>Most grenades that the player holds: those picked up past it are lost.</summary>
    public const int MaxGrenades = 20;

    /// <summary>Shortest time between two throws. Any number of grenades can be in the air.</summary>
    public const float GrenadeThrowInterval = 0.5f;

    /// <summary>
    /// Velocity of a grenade thrown to the right, whatever the aim. It rises about 26 pixels, and from a standing
    /// player's hand, lands about 96 pixels ahead on flat ground.
    /// </summary>
    public static readonly Vector2 GrenadeThrowVelocity = new(144f, -198f);

    public const float GrenadeGravity = 700f;

    /// <summary>Share of its speed into a surface that a grenade bounces back with.</summary>
    public const float GrenadeRestitution = 0.4f;

    /// <summary>Share of its speed along a surface that a grenade keeps at each bounce.</summary>
    public const float GrenadeFriction = 0.7f;

    /// <summary>A grenade that would bounce back slower than this rests against the surface instead.</summary>
    public const float GrenadeRestSpeed = 30f;

    /// <summary>
    /// Slowest speed into a surface at which a grenade knocks against it, with a sound. A grenade resting on the floor,
    /// which its gravity pulls into the floor at every frame, stays quiet.
    /// </summary>
    public const float GrenadeKnockSpeed = 40f;

    /// <summary>Time from the throw to the explosion, unless the grenade touches an enemy before.</summary>
    public const float GrenadeFuseTime = 1f;

    /// <summary>Hit points that a blast takes: it kills a Grenadier, which has 3.</summary>
    public const int GrenadeDamage = 3;

    /// <summary>A blast hits the targets within this distance of its centre: see <see cref="Blast"/>.</summary>
    public const float GrenadeBlastRadius = 32f;

    /// <summary>Fewest kills of one grenade that make a multi-kill.</summary>
    public const int GrenadeMultiKillMinimum = 3;

    /// <summary>How the weapon of <paramref name="kind"/> fires.</summary>
    public static WeaponStats StatsOf(WeaponKind kind) => kind switch
    {
        WeaponKind.HeavyMachineGun => HeavyMachineGun,
        WeaponKind.Shotgun => Shotgun,
        WeaponKind.Flamethrower => Flamethrower,
        WeaponKind.RocketLauncher => RocketLauncher,
        _ => Pistol,
    };
}
