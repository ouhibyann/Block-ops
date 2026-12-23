using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;

namespace BlockOps.AssetGen.Tests.Godot;

public class SpriteFramesFileTests
{
    [Test]
    public void Write_TwoAnimationsSharingAFrame_WritesGodotsTextFormat()
    {
        var red = new Canvas(2, 2);
        red.Fill(0, 0, 2, 2, Palette.Red);
        var turf = new Canvas(2, 2);
        turf.Fill(0, 0, 2, 2, Palette.Turf);
        Animation[] animations =
        [
            new("blink", 2.5, true, [new Frame(red), new Frame(turf, 2)]),
            Animation.Of("rest", 1, false, red),
        ];

        var text = SpriteFramesFile.Write("res://art/thing.png", SpriteSheet.Pack(animations), animations);

        Assert.That(text, Is.EqualTo("""
            [gd_resource type="SpriteFrames" load_steps=4 format=3]

            [ext_resource type="Texture2D" path="res://art/thing.png" id="1_sheet"]

            [sub_resource type="AtlasTexture" id="AtlasTexture_0"]
            atlas = ExtResource("1_sheet")
            region = Rect2(1, 1, 2, 2)

            [sub_resource type="AtlasTexture" id="AtlasTexture_1"]
            atlas = ExtResource("1_sheet")
            region = Rect2(5, 1, 2, 2)

            [resource]
            animations = [{
            "frames": [{
            "duration": 1.0,
            "texture": SubResource("AtlasTexture_0")
            }, {
            "duration": 2.0,
            "texture": SubResource("AtlasTexture_1")
            }],
            "loop": true,
            "name": &"blink",
            "speed": 2.5
            }, {
            "frames": [{
            "duration": 1.0,
            "texture": SubResource("AtlasTexture_0")
            }],
            "loop": false,
            "name": &"rest",
            "speed": 1.0
            }]

            """));
    }
}
