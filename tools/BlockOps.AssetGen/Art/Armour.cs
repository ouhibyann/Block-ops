using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The steel that the special enemies wear over their uniforms, and how it comes off them: whole, with a plate on the
/// chest and a pad on each shoulder; then without the near pad, the helmet broken; then with nothing left.
/// </summary>
internal static class Armour
{
    /// <summary>Stages of wear that the game shows: see <c>EnemyLife.Wear</c>.</summary>
    public const int Stages = 3;

    private static readonly Dictionary<char, Texel> Steel = new()
    {
        ['1'] = new(Palette.SteelRamp, Ramp.DeepTone),
        ['2'] = new(Palette.SteelRamp, Ramp.DarkTone),
        ['3'] = new(Palette.SteelRamp),
        ['4'] = new(Palette.SteelRamp, Ramp.LightTone),
    };

    private static readonly Paint Plate = Paints.Solid(Palette.SteelRamp)
        .With(Steel, ["4444444", "3333333", "3133313", "3333333", "3333333", "2222222"], Face.Near);

    private static readonly Paint Pad = Paints.Solid(Palette.SteelRamp).With(Steel, ["44444", "31313", "22222"], Face.Near);

    /// <summary>
    /// Adds the sprites of an enemy at each stage of wear, whose animations <paramref name="animations"/> draws: at
    /// <paramref name="path"/> when whole, then with the number of the stage behind it.
    /// </summary>
    public static void AddWorn(AssetSet assets, string path, Func<int, IReadOnlyList<Animation>> animations)
    {
        for (var wear = 0; wear < Stages; wear++)
        {
            assets.AddSpriteFrames(wear == 0 ? path : $"{path}_{wear}", animations(wear));
        }
    }

    /// <summary><paramref name="kit"/>, its helmet as it is after some <paramref name="wear"/>.</summary>
    public static Kit Worn(Kit kit, int wear) => kit with
    {
        Headgear = wear switch
        {
            0 => Headgear.Helmet,
            1 => Headgear.BrokenHelmet,
            _ => Headgear.None,
        },
    };

    /// <summary>What is left of the steel on the chest at <paramref name="chest"/>: under the near arm, over the rest.</summary>
    public static Model On(Place chest, int wear)
    {
        var model = new Model();
        if (wear < 2)
        {
            model
                .Add(new Place(chest.Turn, Soldier.Shoulder(chest, false)), -1, Box.Of(-2.5, -0.5, 0, 5, 3, 1, Pad))
                .Add(chest, Box.Of(-3, 2, -1, 7, 6, 3.4, Plate));
        }

        return model;
    }

    /// <summary>The pad over the near arm of the chest at <paramref name="chest"/>, until it falls off.</summary>
    public static Model NearPad(Place chest, int wear) => wear > 0
        ? new Model()
        : new Model().Add(new Place(chest.Turn, Soldier.Shoulder(chest, true)), Box.Of(-2.5, -0.5, 0, 5, 3, 2, Pad));
}
