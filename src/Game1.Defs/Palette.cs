namespace Game1.Defs;

/// <summary>
/// Every colour the game commits to, in one place.
///
/// It lives in Defs rather than next to the drawing code because both sides need it: the art
/// generator bakes these into <c>Assets/atlas.png</c>, and the renderer tints and clears with
/// them at runtime. Two copies would drift.
/// </summary>
public static class Palette
{
    /// <summary>What is behind everything — the colour the frame is cleared to.</summary>
    public static readonly Rgba Void = new(14, 15, 20);

    public static readonly Rgba Ground = new(58, 82, 54);
    public static readonly Rgba GroundDetail = new(70, 96, 62);

    public static readonly Rgba Player = new(232, 206, 148);
    public static readonly Rgba PlayerShade = new(176, 142, 92);

    public static readonly Rgba EnemyEye = new(28, 18, 22);

    public static readonly Rgba SlimeBlue = new(84, 140, 214);
    public static readonly Rgba SlimeBlueShade = new(52, 96, 162);
    public static readonly Rgba SlimeGreen = new(104, 190, 96);
    public static readonly Rgba SlimeGreenShade = new(62, 138, 64);

    public static readonly Rgba Snake = new(190, 176, 68);
    public static readonly Rgba SnakeShade = new(132, 118, 44);

    public static readonly Rgba Bark = new(122, 88, 56);
    public static readonly Rgba BarkShade = new(84, 58, 38);
    public static readonly Rgba Leaf = new(74, 132, 62);

    public static readonly Rgba BossScale = new(96, 168, 92);
    public static readonly Rgba BossScaleShade = new(52, 104, 62);
    public static readonly Rgba BossFang = new(240, 240, 228);
    public static readonly Rgba BossEye = new(226, 84, 60);

    public static readonly Rgba ElderBark = new(84, 62, 44);
    public static readonly Rgba ElderBarkShade = new(54, 38, 30);
    public static readonly Rgba ElderLeaf = new(48, 92, 50);
    public static readonly Rgba ElderLeafDark = new(32, 64, 38);

    public static readonly Rgba Bone = new(226, 224, 208);
    public static readonly Rgba BoneShade = new(168, 164, 148);

    public static readonly Rgba Rock = new(134, 132, 140);
    public static readonly Rgba RockShade = new(92, 90, 100);
    public static readonly Rgba RockLight = new(172, 170, 178);

    public static readonly Rgba PotIron = new(78, 80, 88);
    public static readonly Rgba PotIronShade = new(48, 50, 58);
    public static readonly Rgba PotFire = new(230, 130, 54);
    public static readonly Rgba PotFireCore = new(250, 210, 100);
    public static readonly Rgba PotEmber = new(120, 60, 30);

    public static readonly Rgba Shaft = new(186, 152, 106);
    public static readonly Rgba Fletch = new(214, 96, 84);
    public static readonly Rgba BowWood = new(140, 102, 62);
    public static readonly Rgba BowString = new(226, 222, 210);

    public static readonly Rgba Shot = new(150, 226, 120);
    public static readonly Rgba ShotCore = new(226, 250, 200);

    public static readonly Rgba Blade = new(206, 214, 228);
    public static readonly Rgba BladeShade = new(146, 156, 174);
    public static readonly Rgba Hilt = new(122, 84, 50);

    public static readonly Rgba EmberCap = new(206, 74, 62);
    public static readonly Rgba EmberCapShade = new(150, 44, 44);
    public static readonly Rgba DewCap = new(92, 148, 208);
    public static readonly Rgba DewCapShade = new(58, 100, 158);
    public static readonly Rgba Stem = new(228, 216, 190);
    public static readonly Rgba StemShade = new(178, 164, 140);
    public static readonly Rgba Spot = new(240, 236, 220);
    public static readonly Rgba Cooked = new(126, 88, 54);
    public static readonly Rgba CookedShade = new(88, 60, 38);
    public static readonly Rgba Steam = new(230, 226, 216, 150);

    public static readonly Rgba HouseWall = new(214, 186, 140);
    public static readonly Rgba HouseWallShade = new(170, 144, 104);
    public static readonly Rgba HouseRoof = new(158, 68, 58);
    public static readonly Rgba HouseRoofShade = new(112, 44, 40);
    public static readonly Rgba HouseDoor = new(90, 62, 40);
    public static readonly Rgba HouseWindow = new(150, 196, 214);

    public static readonly Rgba BrokenWall = new(96, 88, 82);
    public static readonly Rgba BrokenWallShade = new(64, 58, 54);
    public static readonly Rgba BrokenRoof = new(60, 48, 44);
    public static readonly Rgba Char = new(30, 26, 24);

    public static readonly Rgba Road = new(168, 140, 96, 210);

    public static readonly Rgba PersonSkin = new(216, 178, 140);
    public static readonly Rgba PersonCloth = new(90, 130, 96);
    public static readonly Rgba PersonClothShade = new(58, 92, 64);

    public static readonly Rgba GuardArmor = new(120, 124, 138);
    public static readonly Rgba GuardArmorShade = new(78, 82, 96);
    public static readonly Rgba GuardHelmet = new(96, 100, 112);
    public static readonly Rgba GuardSpear = new(184, 180, 168);

    public static readonly Rgba SheepWool = new(238, 234, 224);
    public static readonly Rgba SheepWoolShade = new(198, 192, 180);
    public static readonly Rgba SheepFace = new(64, 58, 56);
    public static readonly Rgba SheepLeg = new(40, 36, 34);

    public static readonly Rgba PieCrust = new(214, 168, 96);
    public static readonly Rgba PieCrustShade = new(168, 124, 64);
    public static readonly Rgba PieFilling = new(176, 82, 64);

    public static readonly Rgba Meat = new(176, 74, 62);
    public static readonly Rgba MeatShade = new(120, 46, 42);
    public static readonly Rgba MeatBone = new(232, 226, 210);

    /// <summary>Deliberately a sicklier, greyer red than <see cref="Meat"/> — it should look
    /// like the wrong colour for food, not just a re-tint.</summary>
    public static readonly Rgba Beef = new(150, 92, 92);
    public static readonly Rgba BeefShade = new(104, 58, 60);
    public static readonly Rgba BeefSheen = new(190, 130, 128);

    public static readonly Rgba RoastedBeefCrust = new(122, 70, 46);
    public static readonly Rgba RoastedBeefCrustShade = new(84, 46, 30);

    public static readonly Rgba CampfireLog = new(96, 66, 44);
    public static readonly Rgba CampfireLogShade = new(64, 42, 28);

    public static readonly Rgba InteriorFloor = new(150, 118, 82);
    public static readonly Rgba InteriorWall = new(94, 74, 52);
    public static readonly Rgba InteriorDoor = new(206, 178, 128);

    public static readonly Rgba Heart = new(216, 66, 82);
    public static readonly Rgba HeartShine = new(246, 150, 158);
    public static readonly Rgba HeartEmpty = new(54, 50, 60);

    /// <summary>Sprites sit on backgrounds of unpredictable colour, so a dark 1px outline is
    /// what keeps them readable. Generated, not drawn by hand — see tools/ArtGen.</summary>
    public static readonly Rgba Outline = new(22, 20, 26, 220);

    // ---- HUD ---------------------------------------------------------------------------

    public static readonly Rgba HudPanel = new(0, 0, 0, 107);
    public static readonly Rgba HudText = new(226, 226, 234);
    public static readonly Rgba HudAccent = new(140, 220, 255);
    public static readonly Rgba HudDebug = new(180, 214, 240);

    // ---- game over ----------------------------------------------------------------------

    public static readonly Rgba DeathBackdrop = new(26, 12, 16);
    public static readonly Rgba DeathTitle = new(224, 74, 84);
    public static readonly Rgba DeathPrompt = new(198, 194, 204);
}
