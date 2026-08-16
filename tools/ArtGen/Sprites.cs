using Game1.Defs;

namespace Game1.ArtGen;

/// <summary>
/// Draws every sprite. One method per <see cref="Sprite"/>, dispatched from
/// <see cref="Draw"/> — which throws on an unhandled value, so adding an enum entry without
/// art fails the build's first run rather than shipping a blank cell.
///
/// Everything here is a pure function of <see cref="Palette"/>, <see cref="Hash"/> and
/// <see cref="Noise"/>, so the output is byte-for-byte reproducible and a look change is a
/// code change. Never hand-edit the PNG.
/// </summary>
public static class Sprites
{
    private const int Size = Atlas.Cell;

    public static Canvas Draw(Sprite sprite, int seed) => sprite switch
    {
        Sprite.White => White(),
        Sprite.Tile => Tile(seed),
        Sprite.Player => Player(),
        Sprite.BlueSlime => Slime(Palette.SlimeBlue, Palette.SlimeBlueShade),
        Sprite.GreenSlime => Slime(Palette.SlimeGreen, Palette.SlimeGreenShade),
        Sprite.Snake => Snake(),
        Sprite.SnakeBoss => SnakeBoss(),
        Sprite.Tree => Tree(),
        Sprite.TreeBoss => TreeBoss(),
        Sprite.Skull => Skull(),
        Sprite.SkullBoss => SkullBoss(),
        Sprite.Boulder => Boulder(),
        Sprite.CookPot => CookPot(),
        Sprite.House => House(),
        Sprite.BrokenHouse => BrokenHouse(),
        Sprite.Person => Person(),
        Sprite.Guard => Guard(),
        Sprite.Sheep => Sheep(),
        Sprite.Shot => Shot(),
        Sprite.Sword => Sword(),
        Sprite.Arrow => Arrow(),
        Sprite.Bow => Bow(),
        Sprite.MushroomPie => MushroomPie(),
        Sprite.Meat => Meat(),
        Sprite.Beef => Beef(),
        Sprite.RoastedBeef => RoastedBeef(),
        Sprite.Campfire => Campfire(),
        Sprite.EmberCap => Mushroom(Palette.EmberCap, Palette.EmberCapShade, spotted: true),
        Sprite.DewCap => Mushroom(Palette.DewCap, Palette.DewCapShade, spotted: false),
        Sprite.RoastEmber => Cooked(Palette.EmberCap),
        Sprite.BraisedDew => Cooked(Palette.DewCap),
        Sprite.Heart => Heart(Palette.Heart, Palette.HeartShine),
        Sprite.HeartEmpty => Heart(Palette.HeartEmpty, Palette.HeartEmpty),
        _ => throw new NotSupportedException(
            $"{sprite} has no art. Add a case to ArtGen/Sprites.cs."),
    };

    /// <summary>Solid white, so tinting it gives any flat colour. Drawn edge to edge; the
    /// renderer samples one interior pixel of it, never the border.</summary>
    private static Canvas White()
    {
        var c = new Canvas(Size, Size);
        c.Rect(0, 0, Size, Size, new Rgba(255, 255, 255));
        return c;
    }

    /// <summary>
    /// Ground. The texture comes from noise that WRAPS over the sprite (period = Size), so
    /// the tile repeats without a seam. Any term that reads the raw pixel coordinate instead
    /// — a vignette, a gradient, a border — restarts at every tile boundary and puts the grid
    /// straight back; keep it a function of the wrapped field only.
    /// </summary>
    private static Canvas Tile(int seed)
    {
        var c = new Canvas(Size, Size);
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float n = Noise.Fbm(x * 0.5f, y * 0.5f, 3, Size / 2, seed);
                c.Set(x, y, Palette.Ground.Lerp(Palette.GroundDetail, n));
            }
        return c;
    }

    /// <summary>Placeholder protagonist: a body, a lighter head, and the outline that keeps
    /// it readable over any ground.</summary>
    private static Canvas Player()
    {
        var c = new Canvas(Size, Size);
        c.Ellipse(7.5f, 10f, 3.5f, 4.5f, Palette.PlayerShade);
        c.Disc(7.5f, 5.5f, 3.2f, Palette.Player);
        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>
    /// A slime — the baseline enemy, and the shooter in green. Squat dome with a flat base, so
    /// it reads as low to the ground and clearly not the player. Colour is the only difference
    /// between the two: at 16 pixels a shape change would cost more legibility than it buys.
    /// </summary>
    private static Canvas Slime(Rgba body, Rgba shade)
    {
        var c = new Canvas(Size, Size);

        c.Ellipse(7.5f, 10f, 6f, 4.5f, shade);
        c.Ellipse(7.5f, 9f, 5.5f, 4f, body);
        c.Rect(2, 10, 12, 3, shade);
        c.Ellipse(5.5f, 7f, 1.5f, 1f, body.Shade(0.35f));   // wet highlight

        c.Rect(5, 8, 2, 2, Palette.EnemyEye);
        c.Rect(9, 8, 2, 2, Palette.EnemyEye);

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>The fast one. A coiled S with a raised head — long and thin, so it reads as
    /// quick before you have seen it move.</summary>
    private static Canvas Snake()
    {
        var c = new Canvas(Size, Size);

        // Body: an S laid out by hand, because a curve this small has to be placed, not swept.
        c.Rect(3, 11, 8, 2, Palette.SnakeShade);
        c.Rect(2, 9, 2, 3, Palette.SnakeShade);
        c.Rect(3, 8, 7, 2, Palette.Snake);
        c.Rect(9, 6, 2, 3, Palette.Snake);
        c.Rect(7, 4, 5, 2, Palette.Snake);

        c.Ellipse(6f, 4f, 2.5f, 2f, Palette.Snake);          // head
        c.Set(5, 4, Palette.EnemyEye);
        c.Set(7, 4, Palette.EnemyEye);
        c.Rect(3, 4, 2, 1, Palette.SnakeShade);              // tongue

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>
    /// The boss. A head-on serpent head rather than a coil — drawn at 2.5x, so it needs to hold
    /// up magnified, and a big shape with few, large features does that where a busy one does
    /// not. Red eyes and fangs mark it as the thing on screen that matters.
    /// </summary>
    private static Canvas SnakeBoss()
    {
        var c = new Canvas(Size, Size);

        c.Ellipse(7.5f, 8.5f, 7f, 6.5f, Palette.BossScaleShade);
        c.Ellipse(7.5f, 7.5f, 6f, 5.5f, Palette.BossScale);

        // Brow ridges, angled inwards — the whole reason it reads as angry.
        c.Rect(2, 4, 4, 2, Palette.BossScaleShade);
        c.Rect(10, 4, 4, 2, Palette.BossScaleShade);

        c.Rect(3, 6, 3, 3, Palette.BossEye);
        c.Rect(10, 6, 3, 3, Palette.BossEye);
        c.Set(4, 7, Palette.EnemyEye);
        c.Set(11, 7, Palette.EnemyEye);

        c.Rect(5, 11, 6, 2, Palette.BossScaleShade);       // mouth
        c.Set(5, 13, Palette.BossFang);                     // fangs
        c.Set(10, 13, Palette.BossFang);
        c.Set(5, 12, Palette.BossFang);
        c.Set(10, 12, Palette.BossFang);

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>The tough one. Wide trunk and a heavy canopy so it looks like it will take a
    /// while, with a face in the bark so it reads as a creature rather than scenery.</summary>
    private static Canvas Tree()
    {
        var c = new Canvas(Size, Size);

        c.Ellipse(7.5f, 5f, 7f, 4.5f, Palette.Leaf);            // canopy
        c.Ellipse(5f, 4f, 3f, 2.5f, Palette.Leaf.Shade(0.22f));

        c.Rect(5, 8, 6, 7, Palette.Bark);                       // trunk
        c.Rect(5, 8, 2, 7, Palette.BarkShade);
        c.Rect(2, 10, 3, 2, Palette.BarkShade);                 // arms
        c.Rect(11, 10, 3, 2, Palette.BarkShade);

        c.Rect(6, 10, 2, 2, Palette.EnemyEye);
        c.Rect(9, 10, 2, 2, Palette.EnemyEye);
        c.Rect(7, 13, 3, 1, Palette.EnemyEye);                  // mouth

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>
    /// The treant boss: the same silhouette gone dark and heavy, with red eyes. Kept recognisably
    /// a tree on purpose — you should know what summoned it without being told.
    /// </summary>
    private static Canvas TreeBoss()
    {
        var c = new Canvas(Size, Size);

        c.Ellipse(7.5f, 4.5f, 7.5f, 4.5f, Palette.ElderLeafDark);   // canopy
        c.Ellipse(7.5f, 4f, 6.5f, 3.5f, Palette.ElderLeaf);
        c.Ellipse(4.5f, 3.5f, 2.5f, 1.8f, Palette.ElderLeaf.Shade(0.18f));

        c.Rect(4, 8, 8, 8, Palette.ElderBark);                      // trunk, wider than thesmall one
        c.Rect(4, 8, 2, 8, Palette.ElderBarkShade);
        c.Rect(1, 9, 3, 3, Palette.ElderBarkShade);                 // arms
        c.Rect(12, 9, 3, 3, Palette.ElderBarkShade);

        c.Rect(5, 10, 2, 2, Palette.BossEye);
        c.Rect(9, 10, 2, 2, Palette.BossEye);
        c.Rect(5, 13, 6, 2, Palette.EnemyEye);                      // maw
        c.Set(6, 13, Palette.BossFang);
        c.Set(9, 13, Palette.BossFang);

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>The skull boss: horned and red-eyed, so it is not mistaken for the ordinary one
    /// at a glance in a crowd.</summary>
    private static Canvas SkullBoss()
    {
        var c = new Canvas(Size, Size);

        c.Rect(0, 1, 3, 2, Palette.BoneShade);                      // horns
        c.Rect(1, 3, 2, 2, Palette.BoneShade);
        c.Rect(13, 1, 3, 2, Palette.BoneShade);
        c.Rect(13, 3, 2, 2, Palette.BoneShade);

        c.Ellipse(7.5f, 7f, 6f, 5.5f, Palette.Bone);
        c.Rect(3, 10, 9, 5, Palette.Bone);                          // jaw
        c.Rect(3, 13, 9, 2, Palette.BoneShade);

        c.Rect(3, 5, 4, 4, Palette.EnemyEye);                       // sockets
        c.Rect(9, 5, 4, 4, Palette.EnemyEye);
        c.Rect(4, 6, 2, 2, Palette.BossEye);                        // burning within
        c.Rect(10, 6, 2, 2, Palette.BossEye);
        c.Rect(7, 9, 2, 2, Palette.BoneShade);                      // nose

        for (int x = 4; x <= 11; x += 2) c.Set(x, 14, Palette.EnemyEye);   // teeth

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>The hard-hitting one. Bone white with big sockets — the highest contrast sprite
    /// in the set, because it is the one you most need to notice.</summary>
    private static Canvas Skull()
    {
        var c = new Canvas(Size, Size);

        c.Ellipse(7.5f, 7f, 5.5f, 5f, Palette.Bone);
        c.Rect(4, 10, 7, 4, Palette.Bone);                      // jaw
        c.Rect(4, 12, 7, 2, Palette.BoneShade);

        c.Rect(4, 6, 3, 3, Palette.EnemyEye);                   // sockets
        c.Rect(9, 6, 3, 3, Palette.EnemyEye);
        c.Rect(7, 9, 2, 2, Palette.BoneShade);                  // nose

        for (int x = 5; x <= 10; x += 2) c.Set(x, 13, Palette.EnemyEye);   // teeth

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>Terrain you cannot walk through. Deliberately flat-lit and dull so it never
    /// competes with an enemy for attention — it is an obstacle, not a threat.</summary>
    private static Canvas Boulder()
    {
        var c = new Canvas(Size, Size);

        c.Ellipse(7.5f, 9f, 7f, 6f, Palette.RockShade);
        c.Ellipse(7.5f, 8f, 6.5f, 5.5f, Palette.Rock);
        c.Ellipse(5.5f, 5.5f, 2.5f, 1.8f, Palette.RockLight);
        c.Rect(9, 9, 3, 1, Palette.RockShade);
        c.Rect(4, 11, 4, 1, Palette.RockShade);

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>
    /// A house: a stepped triangular roof over a wall with a window and a door. Simple on
    /// purpose — the interesting read is normal-vs-broken, not the house itself.
    /// </summary>
    private static Canvas House()
    {
        var c = new Canvas(Size, Size);

        for (int row = 0; row < 6; row++)
            c.Rect(1 + row, row, 14 - row * 2, 1, Palette.HouseRoofShade);
        c.Rect(2, 5, 12, 1, Palette.HouseRoof);

        c.Rect(2, 6, 12, 8, Palette.HouseWall);
        c.Rect(2, 6, 2, 8, Palette.HouseWallShade);

        c.Rect(3, 7, 2, 2, Palette.HouseWindow);
        c.Rect(11, 7, 2, 2, Palette.HouseWindow);
        c.Rect(7, 10, 2, 4, Palette.HouseDoor);

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>
    /// The same house with its roof caved in and a hole punched through the wall — same
    /// footprint and silhouette family, so it reads as "this one, but wrong" rather than a
    /// different building.
    /// </summary>
    private static Canvas BrokenHouse()
    {
        var c = new Canvas(Size, Size);

        c.Rect(2, 4, 12, 2, Palette.BrokenRoof);
        c.Rect(4, 2, 5, 2, Palette.BrokenRoof);
        c.Set(10, 5, Palette.Char);

        c.Rect(2, 6, 12, 8, Palette.BrokenWall);
        c.Rect(2, 6, 2, 8, Palette.BrokenWallShade);

        c.Rect(6, 7, 5, 5, Palette.Char);            // punched-through hole, not windows
        c.Rect(3, 12, 10, 2, Palette.BrokenWallShade); // rubble along the base

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>
    /// A townsperson. This is also, deliberately, the house eater's entire disguise — see
    /// Defs/EnemyKind.cs — so there is nothing about the art itself that gives one away. Cloth
    /// colour is picked to read clearly as "resident" against both the player and the guard.
    /// </summary>
    private static Canvas Person()
    {
        var c = new Canvas(Size, Size);

        c.Ellipse(7.5f, 10.5f, 3.6f, 4.2f, Palette.PersonClothShade);
        c.Rect(5, 8, 6, 5, Palette.PersonCloth);
        c.Disc(7.5f, 5.5f, 3f, Palette.PersonSkin);

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>The guard: armoured and helmeted rather than skin-headed like a villager, with
    /// a spear held above the head — silhouette alone should say "not to be touched."</summary>
    private static Canvas Guard()
    {
        var c = new Canvas(Size, Size);

        c.Rect(7, 0, 1, 6, Palette.GuardSpear);
        c.Rect(6, 0, 3, 1, Palette.GuardSpear.Shade(0.3f));

        c.Ellipse(7.5f, 10.5f, 3.6f, 4.2f, Palette.GuardArmorShade);
        c.Rect(5, 8, 6, 5, Palette.GuardArmor);
        c.Disc(7.5f, 5.5f, 3f, Palette.GuardHelmet);

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>What a guard's touch turns the player into: a low woolly body on short dark
    /// legs, with the pink face standing out against the wool — nothing about it should read
    /// as tough, which is the point.</summary>
    private static Canvas Sheep()
    {
        var c = new Canvas(Size, Size);

        c.Ellipse(7.5f, 9f, 6f, 4.5f, Palette.SheepWoolShade);
        c.Ellipse(7.5f, 8.5f, 5.5f, 4f, Palette.SheepWool);

        c.Ellipse(3f, 8f, 2f, 2f, Palette.SheepFace);
        c.Rect(4, 12, 2, 3, Palette.SheepLeg);
        c.Rect(10, 12, 2, 3, Palette.SheepLeg);

        c.Set(2, 7, Palette.EnemyEye);

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>The rare, better thing out of the pot: a golden-crust pie with a lattice top,
    /// visually a cut above the plain roasted or braised results it replaces.</summary>
    private static Canvas MushroomPie()
    {
        var c = new Canvas(Size, Size);

        c.Ellipse(7.5f, 9.5f, 6.5f, 4f, Palette.PieCrustShade);
        c.Ellipse(7.5f, 8.5f, 6f, 3.5f, Palette.PieCrust);

        c.Rect(4, 7, 8, 1, Palette.PieFilling);
        c.Rect(4, 5, 1, 3, Palette.PieFilling);
        c.Rect(7, 5, 1, 3, Palette.PieFilling);
        c.Rect(10, 5, 1, 3, Palette.PieFilling);

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>What a guard leaves behind instead of a mushroom — a plain cut of meat, the
    /// simplest possible shape so it never competes for attention with a real pickup.</summary>
    private static Canvas Meat()
    {
        var c = new Canvas(Size, Size);

        c.Ellipse(7.5f, 8.5f, 5f, 4f, Palette.MeatShade);
        c.Ellipse(7f, 7.5f, 4.2f, 3.2f, Palette.Meat);
        c.Rect(9, 10, 3, 2, Palette.MeatBone);

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>
    /// Beef: the same cut of meat, but wrong — a sickly, greyer red than <see cref="Meat"/>
    /// rather than a simple recolour, so it reads as spoiled before anyone reads the tooltip.
    /// A pot got it this far and no further; only a fire finishes the job.
    /// </summary>
    private static Canvas Beef()
    {
        var c = new Canvas(Size, Size);

        c.Ellipse(7.5f, 8.5f, 5.2f, 4.2f, Palette.BeefShade);
        c.Ellipse(7f, 7.5f, 4.4f, 3.4f, Palette.Beef);
        c.Ellipse(5.5f, 6f, 1.6f, 0.9f, Palette.BeefSheen);   // a raw, wet sheen
        c.Rect(9, 10, 3, 2, Palette.MeatBone);

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>Roasted beef: the same silhouette again, browned and dry rather than glistening
    /// — the sheen from <see cref="Beef"/> is gone, which is the whole visual argument that
    /// this one is safe.</summary>
    private static Canvas RoastedBeef()
    {
        var c = new Canvas(Size, Size);

        c.Ellipse(7.5f, 8.5f, 5.2f, 4.2f, Palette.RoastedBeefCrustShade);
        c.Ellipse(7f, 7.5f, 4.4f, 3.4f, Palette.RoastedBeefCrust);
        c.Rect(9, 10, 3, 2, Palette.MeatBone);

        // Char marks, so it reads as fire-cooked rather than merely a different colour of raw.
        c.Rect(4, 6, 1, 3, Palette.RoastedBeefCrustShade);
        c.Rect(6, 5, 1, 4, Palette.RoastedBeefCrustShade);

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>
    /// The campfire: logs and open flame, low to the ground — deliberately not the cook pot's
    /// silhouette (a raised cauldron), so the two are never confused from a distance, only one
    /// of them roasts beef and it matters which.
    /// </summary>
    private static Canvas Campfire()
    {
        var c = new Canvas(Size, Size);

        c.Rect(2, 12, 12, 2, Palette.CampfireLogShade);
        c.Rect(3, 11, 10, 2, Palette.CampfireLog);
        c.Rect(2, 10, 12, 1, Palette.CampfireLogShade);   // crossed log, second axis

        c.Ellipse(7.5f, 9f, 3f, 2f, Palette.PotFire);
        c.Ellipse(7.5f, 7f, 2f, 3f, Palette.PotFireCore);
        c.Set(7, 3, Palette.PotFireCore);
        c.Set(8, 4, Palette.PotFire);

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>
    /// A cook pot: an iron cauldron over a small fire. Landmark-scaled features — a wide rim,
    /// bright fire — so it reads from well outside the radius that actually lets you use it.
    /// </summary>
    private static Canvas CookPot()
    {
        var c = new Canvas(Size, Size);

        c.Ellipse(7.5f, 13f, 4.5f, 1.5f, Palette.PotEmber);   // ember bed under it
        c.Set(5, 13, Palette.PotFireCore);
        c.Set(10, 13, Palette.PotFireCore);
        c.Ellipse(6f, 11.5f, 1.3f, 2f, Palette.PotFire);       // flames
        c.Ellipse(9.5f, 11f, 1.1f, 2.3f, Palette.PotFireCore);
        c.Ellipse(7.5f, 10.5f, 1.4f, 2.6f, Palette.PotFire);

        c.Ellipse(7.5f, 8f, 6f, 4f, Palette.PotIronShade);     // cauldron body
        c.Ellipse(7.5f, 7f, 5.5f, 3.5f, Palette.PotIron);
        c.Rect(2, 6, 12, 2, Palette.PotIronShade);              // rim
        c.Rect(2, 5, 12, 1, Palette.PotIron.Shade(0.25f));

        c.Rect(0, 5, 2, 2, Palette.PotIronShade);               // handles
        c.Rect(13, 5, 2, 2, Palette.PotIronShade);

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>A spitter's shot. Small, bright core, no outline — it must read as light
    /// rather than as an object, so it is never mistaken for a pickup.</summary>
    private static Canvas Shot()
    {
        var c = new Canvas(Size, Size);
        c.Disc(7.5f, 7.5f, 3.2f, Palette.Shot.WithAlpha(140));
        c.Disc(7.5f, 7.5f, 2.1f, Palette.Shot);
        c.Disc(7.5f, 7.5f, 1.1f, Palette.ShotCore);
        return c;
    }

    /// <summary>
    /// The blade, authored pointing UP with the hilt at the bottom. It is the one sprite drawn
    /// rotated, and <c>Gfx.SpriteRotated</c> turns about the cell's centre — so the grip sits
    /// low in the cell, putting the player's hand near the pivot and the tip out at the reach.
    /// </summary>
    private static Canvas Sword()
    {
        var c = new Canvas(Size, Size);

        c.Rect(7, 1, 2, 9, Palette.Blade);          // blade
        c.Rect(7, 1, 1, 9, Palette.BladeShade);     // one shaded edge, for a direction of light
        c.Set(7, 1, Palette.Blade);
        c.Rect(4, 10, 8, 2, Palette.Hilt);          // crossguard
        c.Rect(7, 12, 2, 3, Palette.Hilt);          // grip

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>
    /// A raw mushroom: pale stem, domed cap. The two kinds differ by colour and by whether the
    /// cap is spotted, so they are told apart at a glance and also without colour — which is
    /// what keeps them readable for a colour-blind player.
    /// </summary>
    private static Canvas Mushroom(Rgba cap, Rgba shade, bool spotted)
    {
        var c = new Canvas(Size, Size);

        c.Rect(6, 8, 4, 6, Palette.Stem);
        c.Rect(6, 8, 1, 6, Palette.StemShade);
        c.Rect(5, 13, 6, 1, Palette.StemShade);

        c.Ellipse(7.5f, 7f, 6f, 4f, shade);
        c.Ellipse(7.5f, 6f, 5.5f, 3.5f, cap);

        if (spotted)
        {
            c.Rect(4, 5, 2, 2, Palette.Spot);
            c.Rect(9, 4, 2, 2, Palette.Spot);
            c.Set(7, 7, Palette.Spot);
        }
        else
        {
            c.Rect(3, 7, 10, 1, shade);   // gills instead of spots
            c.Ellipse(5f, 4.5f, 1.8f, 1f, cap.Shade(0.3f));
        }

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>
    /// A cooked mushroom: the same silhouette browned off, keeping a band of the original colour
    /// so you can still tell which one it came from, plus steam so cooked and raw are never
    /// confused in the inventory.
    /// </summary>
    private static Canvas Cooked(Rgba origin)
    {
        var c = new Canvas(Size, Size);

        c.Rect(6, 9, 4, 5, Palette.CookedShade);
        c.Rect(5, 13, 6, 1, Palette.CookedShade);

        c.Ellipse(7.5f, 8f, 6f, 4f, Palette.CookedShade);
        c.Ellipse(7.5f, 7f, 5.5f, 3.5f, Palette.Cooked);
        c.Rect(3, 8, 10, 1, origin);              // the band that says which kind it was
        c.Ellipse(5.5f, 5.5f, 1.8f, 1f, Palette.Cooked.Shade(0.28f));

        // Steam, curling up out of the cap.
        c.Set(5, 2, Palette.Steam);
        c.Set(6, 1, Palette.Steam);
        c.Set(9, 2, Palette.Steam);
        c.Set(10, 1, Palette.Steam);
        c.Set(7, 0, Palette.Steam);

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>An arrow in flight, authored pointing UP so the same rotation maths as the
    /// sword applies. Head at the top, fletching at the tail.</summary>
    private static Canvas Arrow()
    {
        var c = new Canvas(Size, Size);

        c.Rect(7, 3, 2, 11, Palette.Shaft);        // shaft
        c.Rect(6, 2, 4, 2, Palette.Blade);         // head
        c.Rect(7, 0, 2, 3, Palette.Blade);
        c.Rect(5, 12, 2, 3, Palette.Fletch);       // fletching
        c.Rect(9, 12, 2, 3, Palette.Fletch);

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>The bow, drawn in the player's hand while shooting. Also authored pointing UP,
    /// so it turns with the same maths as everything else held.</summary>
    private static Canvas Bow()
    {
        var c = new Canvas(Size, Size);

        // Limbs: a C opening away from the direction of fire.
        for (int y = 2; y <= 13; y++)
        {
            float t = (y - 7.5f) / 5.5f;
            int x = 10 - (int)MathF.Round((1f - t * t) * 3f);
            c.Set(x, y, Palette.BowWood);
            c.Set(x + 1, y, Palette.BowWood);
        }

        for (int y = 3; y <= 12; y++) c.Set(11, y, Palette.BowString);   // string

        c.Outline(Palette.Outline);
        return c;
    }

    /// <summary>
    /// One unit of health. Written as an explicit mask rather than composed from discs: at 16
    /// pixels a heart either reads instantly or does not, and that is decided by individual
    /// pixels, not by geometry. Symmetric about the cell's centre line.
    /// </summary>
    private static Canvas Heart(Rgba body, Rgba shine)
    {
        string[] mask =
        [
            "................",
            "................",
            "...XX......XX...",
            "..XXXX....XXXX..",
            ".XXXXXX..XXXXXX.",
            ".XXXXXXXXXXXXXX.",
            ".XXXXXXXXXXXXXX.",
            "..XXXXXXXXXXXX..",
            "..XXXXXXXXXXXX..",
            "...XXXXXXXXXX...",
            "....XXXXXXXX....",
            ".....XXXXXX.....",
            "......XXXX......",
            ".......XX.......",
            "................",
            "................",
        ];

        var c = new Canvas(Size, Size);
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                if (mask[y][x] == 'X') c.Set(x, y, body);

        // A highlight on the upper-left lobe. Skipped when it would match the body, which is
        // how the empty heart comes out as a flat silhouette.
        c.Rect(3, 4, 2, 2, shine);

        c.Outline(Palette.Outline);
        return c;
    }
}
