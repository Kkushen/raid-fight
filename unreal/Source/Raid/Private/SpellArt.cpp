#include "SpellArt.h"

#define GOLD_HIT TEXT("/Game/ParagonGreystone/FX/Particles/Greystone/Skins/Novaborn/P_Greystone_Novaborn_Primary_Impact")
#define GOLD_PILLAR TEXT("/Game/ParagonGreystone/FX/Particles/Greystone/Skins/Novaborn/P_Greystone_Novaborn_HToKill_Resurrect")
#define SMASH TEXT("/Game/ParagonGreystone/FX/Particles/Greystone/Abilities/LeapAOE/FX/P_Greystone_LeapAOE_GroundSmash")
#define FEY(Name) TEXT("/Game/ParagonFey/FX/Particles/Fey/Abilities/" Name)
#define KALLARI(Name) TEXT("/Game/ParagonKallari/FX/Particles/Kallari/Abilities/" Name)
#define COUNTESS(Name) TEXT("/Game/ParagonCountess/FX/Particles/Abilities/" Name)
#define GIDEON(Name) TEXT("/Game/ParagonGideon/FX/Particles/Gideon/Abilities/" Name)
#define MAGMA(Name) TEXT("/Game/ParagonGrux/FX/Particles/Skins/Grux_Beetle_Magma/" Name)
#define SPARROW(Name) TEXT("/Game/ParagonSparrow/FX/Particles/Sparrow/Abilities/" Name)
#define KING(Name) TEXT("/Game/ParagonRevenant/FX/Particles/Revenant/Skins/FrostKing/Abilities/" Name)
#define AURORA(Name) TEXT("/Game/ParagonAurora/FX/Particles/Abilities/" Name)
#define RAMPAGE(Name) TEXT("/Game/ParagonRampage/FX/Particles/Abilities/" Name)
#define ZINX(Name) TEXT("/Game/ParagonZinx/FX/Particles/Zinx/Abilities/" Name)
#define YIN(Name) TEXT("/Game/ParagonYin/FX/Particles/Yin/Abilities/" Name)
#define KHAI(Name) TEXT("/Game/ParagonKhaimera/FX/ParticleSystems/Abilities/" Name)
#define GUN(Name) TEXT("/Game/ParagonRevenant/FX/Particles/Revenant/Abilities/" Name)
#define IGGY(Name) TEXT("/Game/ParagonIggyScorch/FX/Particles/IggyScorch/" Name)
#define TERRA(Name) TEXT("/Game/ParagonTerra/FX/Particles/Terra/Abilities/" Name)
#define WING(Name) TEXT("/Game/ParagonSerath/FX/Particles/" Name)
#define STORM(Name) TEXT("/Game/ParagonKwang/FX/Particles/Abilities/" Name)
#define GIANT(Name) TEXT("/Game/ParagonSteel/FX/Particles/Steel/Abilities/" Name)
#define HEX(Name) TEXT("/Game/ParagonMorigesh/FX/Particles/Morigesh/Abilities/" Name)
#define DRUM(Name) TEXT("/Game/ParagonNarbash/FX/Particles/Abilities/" Name)
#define DRAGON TEXT("/Game/ParagonMinions/FX/Particles/Minions/Dragon/FX/P_Dragon_Fireball_Projectile")
#define PHASE(Name) TEXT("/Game/ParagonPhase/FX/Particles/Abilities/" Name)
#define GRUX(Name) TEXT("/Game/ParagonGrux/FX/Particles/Abilities/" Name)
#define REAPER(Name) TEXT("/Game/ParagonSevarog/FX/Particles/Abilities/" Name)
#define ANGEL(Name) TEXT("/Game/ParagonMuriel/FX/Particles/Abilities/" Name)
#define SHAFT TEXT("/Game/ParagonSparrow/FX/Meshes/Heroes/Sparrow/Abilities/SM_Sparrow_Arrow")
#define SMOKE GIDEON("Burden/FX/P_Gideon_Burden_HitCharacter")
#define LEAVES FEY("Nettles/FX/P_Fey_Nettles_HitWorld_Plants")

#define SPELLS(Name) TEXT("/Game/Free_Spells/VFX_Niagara/NS_Free_Spells_" Name)
#define MAGIC(Name) TEXT("/Game/Free_Magic/VFX_Niagara/NS_Free_Magic_" Name)
#define MODEL(Name) TEXT("/Game/Raid/Spells/SM_Spell_" Name)

namespace
{
	const FSpellShape Comet = { MODEL("Flame"), 0.9f, 1, true }, Lance = { MODEL("Ice"), 0.7f, 0, false, true }, Seed = { MODEL("Seed"), 1.6f, 0.4f, false, true }, Blossom = { MODEL("Blossom"), 0.6f, 0, false, true }, Star = { MODEL("Star"), 1.2f },
		Skull = { MODEL("Skull"), 0, 1 }, Wave = { MODEL("Water"), 1.1f, 0.7f, true }, Glob = { MODEL("Venom"), 0.8f, 0.8f, true }, Thorn = { MODEL("Thorn"), 2.2f, 0, false, true }, Axe = { MODEL("Axe"), 0, 0, false, true }, Shield = { MODEL("Shield"), 0, 0, false, true }, Gem = { MODEL("Gem"), 0, 0, false, true },
		Crag = { MODEL("Crag"), 0, 0, false, true }, Thicket = { MODEL("Thicket"), 0, 0, false, true }, Chain = { MODEL("Chain"), 0, 0, false, true }, Harpoon = { MODEL("Harpoon"), 0, 0, false, true }, Bloom = { MODEL("Bloom"), 0, 0.15f, false, true };
}

const FSpellShape& GemShape() { return Gem; }
const FSpellShape& SkullShape() { return Skull; }
const FSpellShape& ThicketShape() { return Thicket; }
const FSpellShape& ChainShape() { return Chain; }
const FSpellShape& HarpoonShape() { return Harpoon; }
const FSpellShape& BloomShape() { return Bloom; }

const TArray<FSpellArt>& AllArt()
{
	static const FLinearColor Gold(1, 0.62f, 0.16f), Green(0.25f, 1, 0.22f), Violet(0.45f, 0.14f, 1), Fire(1, 0.26f, 0.03f), Amber(1, 0.72f, 0.30f), Dawn(1, 0.80f, 0.42f), Venom(0.45f, 1, 0.08f), Blood(1, 0.05f, 0.12f), Ice(0.30f, 0.72f, 1), Rust(1, 0.16f, 0.04f), Steel(0.55f, 0.75f, 1);
	static const FLinearColor Volt(0.28f, 0.60f, 1), Rose(1, 0.42f, 0.30f), Water(0.08f, 0.42f, 1), Hex(0.62f, 0.02f, 0.42f), Souls(0.12f, 1, 0.42f), Drowned(0.20f, 0.95f, 0.90f);
	static const TArray<FSpellArt> All = {
		// the tank. A shell always means: protected
		{ .Spell = TEXT("sunstrike"), .Colour = Gold, .Hit = GOLD_HIT },
		{ .Spell = TEXT("shield_of_dawn"), .Colour = Gold, .Shell = 1.35f, .Strength = 1.3f, .bWall = true, .bLasts = true },
		{ .Spell = TEXT("bulwark"), .Colour = Gold, .Shell = 1.15f, .Strength = 0.16f, .bLasts = true },
		{ .Spell = TEXT("hallowed_ground"), .Colour = Gold, .Self = GOLD_HIT, .SelfSize = 1.5f, .Strength = 0.6f, .bStays = true, .bLasts = true },
		{ .Spell = TEXT("thrown_light"), .Colour = Gold, .Missile = EMissile::Disc, .Size = 0.8f, .Shape = &Shield, .Hit = GOLD_HIT },
		{ .Spell = TEXT("hold_the_dawn"), .Colour = Gold, .Self = GOLD_PILLAR, .Shell = 1.3f, .Strength = 0.4f, .bLasts = true },
		{ .Spell = TEXT("charge_of_light"), .Colour = Gold, .Self = SMASH, .SelfSize = 0.6f },
		// the healer
		{ .Spell = TEXT("rejuvenation"), .Colour = Green, .Missile = EMissile::Orb, .Size = 0.45f, .Shape = &Seed, .Ground = LEAVES },
		{ .Spell = TEXT("lifebloom"), .Colour = FLinearColor(1, 0.35f, 0.55f), .Missile = EMissile::Orb, .Size = 0.6f, .Shape = &Blossom, .Ground = FEY("Primary/FX/P_Fey_Primary_HitWorld_Flower"), .GroundSize = 1.6f, .Strength = 0.4f, .bLasts = true },
		{ .Spell = TEXT("wild_growth"), .Colour = Green, .Missile = EMissile::Orb, .Size = 0.45f, .Shape = &Seed, .Ground = LEAVES, .Self = FEY("Brambles/FX/P_Brambles_Vines_Spawn"), .SelfSize = 0.7f },
		{ .Spell = TEXT("regrowth"), .Colour = Green, .Missile = EMissile::Orb, .Size = 0.8f, .Shape = &Seed, .Hit = FEY("Primary/FX/P_Fey_Primary_HitPlayer"), .Ground = SPELLS("Buff_Mana"), .GroundSize = 0.6f },
		{ .Spell = TEXT("swiftmend"), .Colour = Green, .Missile = EMissile::Orb, .Size = 0.8f, .Shape = &Blossom, .Hit = FEY("Primary/FX/P_Fey_Primary_HitPlayer"), .Ground = SPELLS("Buff_Mana"), .GroundSize = 0.6f },
		{ .Spell = TEXT("thorn_dart"), .Colour = Venom, .Missile = EMissile::Arrow, .Size = 0.8f, .Shape = &Thorn, .Hit = FEY("Primary/FX/P_Fey_Primary_HitPlayer") },
		{ .Spell = TEXT("full_bloom"), .Colour = Green, .Self = FEY("Brambles/FX/P_Brambles_Dust_Flowers"), .Strength = 0.4f, .Wears = { { SPELLS("Aura_Mana"), TEXT(""), 0.8f } }, .bLasts = true },
		// the healer with the whip
		{ .Spell = TEXT("radiant_mend"), .Colour = Dawn, .Hit = GOLD_HIT, .bWhip = true },
		{ .Spell = TEXT("quick_mend"), .Colour = Dawn, .Size = 0.7f, .Hit = GOLD_HIT, .HitSize = 0.7f, .bWhip = true },
		{ .Spell = TEXT("beacon"), .Colour = Dawn, .Missile = EMissile::Orb, .Size = 0.6f, .Shape = &Star },
		{ .Spell = TEXT("dawn_prayer"), .Colour = Dawn, .Missile = EMissile::Orb, .Size = 0.8f, .Shape = &Star, .Hit = GOLD_HIT, .HitSize = 0.8f, .Self = GOLD_PILLAR, .SelfSize = 0.7f },
		{ .Spell = TEXT("flash_of_dawn"), .Colour = Dawn, .Missile = EMissile::Orb, .Size = 0.8f, .Shape = &Star, .Hit = GOLD_HIT },
		{ .Spell = TEXT("guardian_light"), .Colour = Dawn, .Hit = GOLD_PILLAR, .HitSize = 0.6f, .Shell = 1.15f, .Strength = 0.45f, .bWhip = true, .bLasts = true },
		{ .Spell = TEXT("zenith"), .Colour = Dawn, .Self = GOLD_PILLAR, .Strength = 0.7f, .bLasts = true },
		{ .Spell = TEXT("light_lash"), .Colour = Dawn, .Hit = YIN("Primary/FX/P_Yin_Primary_Impact"), .bWhip = true },
		// the rogue
		{ .Spell = TEXT("twin_stab"), .Colour = Venom, .Hit = KALLARI("Primary/FX/P_Kallari_Melee_SucessfulImpact") },
		{ .Spell = TEXT("eviscerate"), .Colour = Violet, .Hit = SMOKE, .HitSize = 0.7f },
		{ .Spell = TEXT("fan_of_knives"), .Colour = Violet, .Hit = KALLARI("Primary/FX/P_Kallari_Melee_SucessfulImpact") },
		{ .Spell = TEXT("shadow_step"), .Colour = Violet, .Self = SMOKE, .SelfSize = 0.7f },
		{ .Spell = TEXT("shadow_dance"), .Colour = Violet, .Self = SMOKE, .SelfSize = 0.7f, .Wears = { { SPELLS("Aura_Soul"), TEXT(""), 0.45f } }, .bLasts = true },
		// the duelist who bleeds everybody
		{ .Spell = TEXT("slice"), .Colour = Blood, .Hit = COUNTESS("BlinkStrike/FX/P_Countess_BlinkStrike_HitFX") },
		{ .Spell = TEXT("open_wound"), .Colour = Blood, .Hit = COUNTESS("Ultimate/FX/P_CountessUlt_Stab") },
		{ .Spell = TEXT("blood_whirl"), .Colour = Blood, .Hit = COUNTESS("Ultimate/FX/P_CountessUlt_Stab"), .Self = COUNTESS("BladeSiphon/FX/P_Countess_BladeSiphon_RingFX") },
		{ .Spell = TEXT("mist_step"), .Colour = Blood, .Self = COUNTESS("BlinkStrike/FX/P_Countess_TeleportArrive") },
		{ .Spell = TEXT("veil"), .Colour = Blood, .Self = COUNTESS("BlinkStrike/FX/P_Countess_TeleportBegin") },
		{ .Spell = TEXT("crimson_feast"), .Colour = Blood, .Hit = COUNTESS("Ultimate/FX/P_CountessUlt_Stab"), .HitSize = 1.5f, .Self = COUNTESS("BladeSiphon/FX/P_Countess_SiphonFX"), .bLasts = true },
		// the mage
		{ .Spell = TEXT("fireball"), .Colour = Fire, .Missile = EMissile::Orb, .Size = 0.9f, .Shape = &Comet, .Flies = DRAGON, .FliesSize = 0.5f, .Hit = MAGMA("P_Grux_Magma_Melee_Impact"), .HitSize = 0.9f },
		{ .Spell = TEXT("pyroblast"), .Colour = Fire, .Missile = EMissile::Orb, .Size = 1.7f, .Shape = &Comet, .Flies = DRAGON, .FliesSize = 1.1f, .Hit = TEXT("/Game/ParagonMinions/FX/Particles/Minions/Dragon/FX/P_Dragon_FireBall_CharacterImpact"), .HitSize = 1.2f },
		{ .Spell = TEXT("flame_wave"), .Colour = Fire, .Ground = MAGMA("P_MagmaHardknocks_AOE"), .GroundSize = 0.35f },
		{ .Spell = TEXT("scorch"), .Colour = Fire, .Missile = EMissile::Orb, .Size = 0.6f, .Shape = &Comet, .Hit = MAGMA("P_Grux_Magma_Melee_Impact"), .HitSize = 0.6f },
		{ .Spell = TEXT("draw_breath"), .Colour = Fire },
		{ .Spell = TEXT("combustion"), .Colour = Fire, .Self = MAGMA("P_Grux_Magma_Ultimate_Cast"), .SelfSize = 0.4f, .Strength = 0.6f, .Wears = { { SPELLS("Aura_Fire"), TEXT(""), 0.5f } }, .bLasts = true },
		{ .Spell = TEXT("torn_space"), .Colour = Violet, .Self = SPELLS("Buff_Soul") },
		// the hunter
		{ .Spell = TEXT("quick_shot"), .Colour = Amber, .Missile = EMissile::Arrow, .Size = 0.6f, .Shaft = SHAFT, .Hit = SPARROW("Primary/FX/P_Sparrow_HitHero") },
		{ .Spell = TEXT("rapid_fire"), .Colour = Amber, .Missile = EMissile::Arrow, .Size = 0.6f, .Shaft = SHAFT, .Hit = SPARROW("Primary/FX/P_Sparrow_HitHero") },
		{ .Spell = TEXT("aimed_shot"), .Colour = FLinearColor(1, 0.85f, 0.45f), .Missile = EMissile::Arrow, .Size = 1.5f, .Shaft = SHAFT, .ShaftSize = 1.3f, .Hit = SPARROW("Ultimate/FX/P_Sparrow_UltHit") },
		{ .Spell = TEXT("serpent_sting"), .Colour = Venom, .Missile = EMissile::Arrow, .Size = 0.8f, .Shaft = SHAFT, .Hit = FEY("Growth/FX/P_Growth_PoisonSpores_Boom"), .HitSize = 0.8f },
		{ .Spell = TEXT("volley"), .Colour = Amber, .Ground = SPARROW("RainOfArrows/FX/P_RainofArrows") },
		{ .Spell = TEXT("leap_back"), .Colour = Amber, .Self = TEXT("/Game/ParagonSparrow/FX/Particles/Sparrow/Effects/P_Sparrow_DustKickUp") },
		// the wild one with two axes
		{ .Spell = TEXT("hack"), .Colour = Rust, .Hit = KHAI("Primary/FX/P_Khaimera_LMB_Impact") },
		{ .Spell = TEXT("wild_cleave"), .Colour = Rust, .Hit = KHAI("Primary/FX/P_Khaimera_LMB_Impact"), .Self = KHAI("Leap/FX/P_Khaimera_Leap_AOE_Burst"), .SelfSize = 0.8f, .Strength = 0.6f },
		{ .Spell = TEXT("pounce"), .Colour = Rust, .Self = KHAI("Leap/FX/P_Khaimera_Leap_AOE_Burst") },
		{ .Spell = TEXT("axe_throw"), .Colour = Rust, .Missile = EMissile::Disc, .Size = 1, .Shape = &Axe, .Hit = KHAI("Primary/FX/P_Khaimera_LMB_Impact") },
		{ .Spell = TEXT("blood_roar"), .Colour = Rust, .Self = KHAI("Ultimate/FX/P_Khaimera_Ult_Activate"), .Strength = 0.7f, .Wears = { { KHAI("Ultimate/FX/P_Khaimera_Beast_ULT_Active_Looping"), TEXT("Chest") } }, .bLasts = true },
		// the one with four souls
		{ .Spell = TEXT("soul_bolt"), .Colour = Violet, .Missile = EMissile::Orb, .Size = 0.8f, .Shape = &Skull, .Hit = SMOKE, .HitSize = 1.2f, .Self = SMOKE, .SelfSize = 0.35f, .bMuzzle = true },
		{ .Spell = TEXT("last_soul"), .Colour = Violet, .Missile = EMissile::Orb, .Size = 1.6f, .Shape = &Skull, .Flies = GIDEON("Burden/FX/P_Gideon_Burden_Projectile"), .Hit = GIDEON("Burden/FX/P_Gideon_Burden_NoHit"), .HitSize = 1.3f, .Self = SMOKE, .SelfSize = 0.6f, .bMuzzle = true },
		{ .Spell = TEXT("gather_souls"), .Colour = Violet, .Wears = { { GIDEON("Burden/FX/P_Burden_Cast"), TEXT("Muzzle_01") } } },
		{ .Spell = TEXT("soul_mark"), .Colour = Violet, .Hit = GUN("Mark/FX/P_Revenant_Mark_Hit"), .Strength = 0.8f, .Wears = { { GUN("Mark/FX/P_Revenant_Mark_Loop_v3"), TEXT("Chest") } }, .bLasts = true },
		{ .Spell = TEXT("shadow_form"), .Colour = Violet, .Self = GUN("Ultimate/FX/P_Revenant_Ultimate_Self_Enter"), .Strength = 0.8f, .Wears = { { GUN("Ultimate/FX/P_Revenant_Ultimate_Aim_RightArm"), TEXT("Muzzle_01") } }, .bLasts = true },
		// the goblin and his beast
		{ .Spell = TEXT("grenade"), .Colour = Fire, .Flies = IGGY("Abilities/Primary/FX/P_IggyScorch_Molotov_Trail"), .Hit = IGGY("Abilities/Primary/FX/P_IggyScorch_Projectile_HitPlayer") },
		{ .Spell = TEXT("toxic_spit"), .Colour = Venom, .Missile = EMissile::Orb, .Size = 0.9f, .Shape = &Glob, .Hit = FEY("Growth/FX/P_Growth_PoisonSpores_Boom"), .Strength = 0.35f, .bLasts = true },
		{ .Spell = TEXT("turret"), .Colour = Amber, .Missile = EMissile::Arrow, .Size = 0.5f, .Hit = IGGY("Abilities/Turret/FX/Alternate/P_Turret_Proj_HitPlayer"), .HitSize = 0.6f, .Strength = 0.4f,
			.Stands = TEXT("/Game/ParagonProps/Turrets/Turrets_inhibitors/Meshes/Turret_Dark_GDC"), .Moves = TEXT("/Game/ParagonProps/Turrets/Turrets_inhibitors/Animations/Attacking_Idle"), .StandsSize = 0.17f, .Barrel = 0.95f, .bStays = true, .bLasts = true },
		{ .Spell = TEXT("oil_dash"), .Colour = Fire, .Wears = { { IGGY("Effects/P_IggyScorch_SpeedBoost_Trail"), TEXT("Tail") } }, .bLasts = true },
		{ .Spell = TEXT("furnace_breath"), .Colour = Fire, .Hit = MAGMA("P_Grux_Magma_Melee_Impact"), .Wears = { { IGGY("Abilities/Ultimate/FX/P_IggyScorch_Ultimate_FlameBreath"), TEXT("FX_FlameBreath"), 1, true } } },
		// the shield maiden
		{ .Spell = TEXT("carve"), .Colour = Steel, .Hit = TERRA("Primary/FX/P_Terra_Primary_Impact") },
		{ .Spell = TEXT("counter_guard"), .Colour = Steel, .Shell = 1.3f, .Strength = 0.9f, .bWall = true, .bLasts = true },
		{ .Spell = TEXT("guard_blow"), .Colour = Steel, .Hit = TERRA("Balance/FX/P_Terra_Boom_ShieldImpact") },
		{ .Spell = TEXT("shield_quake"), .Colour = Steel, .Self = TERRA("Balance/FX/P_Terra_Boom_Shockwave"), .Strength = 0.6f },
		{ .Spell = TEXT("reckless_spin"), .Colour = Rust, .Hit = TERRA("DoubleSweep/FX/P_Terra_DoubleSweep_Impact"), .Self = TERRA("DoubleSweep/FX/P_Terra_DoubleSweep_DustImpact"), .Strength = 0.6f },
		{ .Spell = TEXT("unstoppable"), .Colour = Rust, .Self = TERRA("Ultimate/FX/P_Terra_Ultimate_Activate_Dust"), .Strength = 0.6f, .Wears = { { TERRA("Ultimate/FX/P_Terra_Ultimate"), TEXT("FX_Center") } }, .bLasts = true },
		{ .Spell = TEXT("war_leap"), .Colour = Steel, .Self = SMASH, .SelfSize = 0.6f },
		// the one with wings of light. They are only there while nothing can hurt her, or when it counts
		{ .Spell = TEXT("bright_swing"), .Colour = Dawn, .Hit = GOLD_HIT, .HitSize = 0.8f },
		{ .Spell = TEXT("flare"), .Colour = Dawn, .Hit = GOLD_HIT, .HitSize = 0.8f, .Self = WING("Abilities/Chastise/FX/P_WingSweepHoly"), .Strength = 0.7f },
		{ .Spell = TEXT("dive"), .Colour = Dawn, .Hit = GOLD_HIT, .HitSize = 1.4f, .Self = WING("Abilities/Ascend/FX/P_AscendTakeoffHoly"), .bWings = true, .bAloft = true },
		{ .Spell = TEXT("glide"), .Colour = Dawn, .Self = WING("Abilities/Fury/FX/P_AngelTeleport"), .bWings = true },
		{ .Spell = TEXT("holy_fire"), .Colour = Dawn, .Self = GOLD_PILLAR, .SelfSize = 0.7f, .Strength = 0.7f, .Wears = { { WING("Abilities/Ultimate/FX/P_MaceFire"), TEXT("Mace_head") } }, .bWings = true, .bLasts = true },
		// the one with the sword of storms
		{ .Spell = TEXT("storm_cut"), .Colour = Volt, .Hit = STORM("Primary/FX/P_Kwang_Primary_Impact") },
		{ .Spell = TEXT("spark"), .Colour = Volt, .Hit = STORM("LightStrike/FX/P_LightStrikeImpact"), .HitSize = 0.5f },
		{ .Spell = TEXT("storm_shield"), .Colour = Volt, .Shell = 1.2f, .Strength = 0.28f, .bWhip = true, .bLasts = true },
		{ .Spell = TEXT("planted_blade"), .Colour = Volt, .Self = STORM("Sword/FX/P_Kwang_Sword_Impact"), .Rune = 8, .Strength = 0.6f,
			.Stands = TEXT("/Game/ParagonKwang/Characters/Heroes/Kwang/Meshes/KwangSunrise"), .Moves = TEXT("/Game/ParagonKwang/Characters/Heroes/Kwang/Animations/LevelStart"), .Shows = TEXT("M05_Weapon"), .Moment = 0.6f, .Lift = 0.6f, .bStays = true, .bLasts = true, .bPlain = true, .bHeals = true },
		{ .Spell = TEXT("blade_return"), .Colour = Volt, .Self = STORM("LightStrike/FX/P_Kwang_LightStrike_Burst"), .Strength = 0.6f },
		{ .Spell = TEXT("eye_of_the_storm"), .Colour = Volt, .Hit = STORM("LightStrike/FX/P_LightStrikeImpact"), .HitSize = 0.7f, .Strength = 0.7f, .Wears = { { SPELLS("Aura_Lightning"), TEXT(""), 0.6f }, { STORM("LightStrike/FX/P_KwangBuff"), TEXT("Chest"), 1.5f }, { STORM("LightStrike/FX/P_Kwang_LightStrike_Burst_Holding"), TEXT("FX_weapon_tip") } } },
		{ .Spell = TEXT("ride_the_lightning"), .Colour = Volt, .Self = STORM("LightStrike/FX/P_Kwang_LightStrike_Burst") },
		// the giant
		{ .Spell = TEXT("fist_blow"), .Colour = Rose, .Hit = GIANT("Primary/FX/P_Steel_Melee_SucessfulImpact") },
		{ .Spell = TEXT("ground_slam"), .Colour = Rose, .Self = MAGIC("Attack1"), .SelfSize = 0.8f, .Strength = 0.6f },
		{ .Spell = TEXT("bond"), .Colour = Rose, .Strength = 0.7f, .bWhip = true, .bLasts = true },
		{ .Spell = TEXT("shake_off"), .Colour = Rose, .Self = GIANT("AbilityArmor/FX/P_Steel_AbilityArmor_Break"), .Shell = 1.6f, .Strength = 0.5f },
		{ .Spell = TEXT("stone_wall"), .Colour = Rose, .Shell = 1.7f, .Strength = 0.6f, .bWall = true, .bLasts = true },
		{ .Spell = TEXT("safe_circle"), .Colour = Rose, .Self = GIANT("AbilityArmor/FX/P_Steel_AbilityArmor_Spawn"), .Shell = 1.1f, .Strength = 0.22f, .bLasts = true },
		// the drummer
		{ .Spell = TEXT("splash"), .Colour = Water, .Missile = EMissile::Orb, .Size = 0.8f, .Shape = &Wave, .Hit = DRUM("Throw/FX/P_Narbash_Throw_HitWater"), .HitSize = 0.6f },
		{ .Spell = TEXT("chain_heal"), .Colour = Water, .Hit = DRUM("Shield/FX/P_Narbash_Shield_Applied"), .bWhip = true },
		{ .Spell = TEXT("healing_wave"), .Colour = Water, .Missile = EMissile::Orb, .Size = 1.3f, .Shape = &Wave, .Hit = DRUM("Shield/FX/P_Narbash_Shield_Applied"), .Ground = SPELLS("Buff_Mana"), .GroundSize = 0.7f },
		{ .Spell = TEXT("riptide"), .Colour = Water, .Missile = EMissile::Orb, .Size = 0.7f, .Shape = &Wave, .Strength = 0.6f, .bLasts = true },
		{ .Spell = TEXT("tide_ward"), .Colour = Water, .Shell = 1.15f, .Strength = 0.17f, .bLasts = true },
		{ .Spell = TEXT("high_tide"), .Colour = Water, .Self = DRUM("Ultimate/FX/P_NarbashUlt_BigKnockup"), .Rune = 10, .Strength = 0.6f, .bStays = true, .bLasts = true, .bPlain = true, .bHeals = true },
		// the dancer on the ice
		{ .Spell = TEXT("frost_cut"), .Colour = Ice, .Hit = AURORA("Primary/FX/P_Aurora_Melee_SucessfulImpact") },
		{ .Spell = TEXT("shatter"), .Colour = Ice, .Hit = AURORA("Leap/FX/P_Aurora_Decoy_Explode_Fragments"), .HitSize = 0.8f },
		{ .Spell = TEXT("ring_of_frost"), .Colour = Ice, .Self = AURORA("Ultimate/FX/P_Aurora_Ultimate_InitialBlast"), .SelfSize = 0.5f, .Strength = 0.7f },
		{ .Spell = TEXT("deep_winter"), .Colour = Ice, .Self = AURORA("Ultimate/FX/P_Aurora_Ultimate_Explode") },
		{ .Spell = TEXT("ice_slide"), .Colour = Ice, .Self = AURORA("Dash/FX/P_Aurora_Dash_Flare") },
		{ .Spell = TEXT("frozen_image"), .Colour = Ice, .Self = AURORA("Leap/FX/P_Aurora_Decoy_Spawn") },
		// the witch
		{ .Spell = TEXT("hex_bolt"), .Colour = Hex, .Missile = EMissile::Orb, .Size = 0.7f, .Shape = &Thorn, .Flies = HEX("Primary/FX/P_Morigesh_Dagger_Projectile"), .Hit = HEX("Primary/FX/P_Morigesh_Primary_HitCharacter") },
		{ .Spell = TEXT("needle"), .Colour = Hex, .Missile = EMissile::Arrow, .Size = 0.9f, .Shape = &Thorn, .Flies = HEX("Primary/FX/P_Morigesh_Dagger_Projectile"), .Hit = HEX("Primary/FX/P_Morigesh_Primary_HitCharacter") },
		{ .Spell = TEXT("rot"), .Colour = Hex, .Hit = HEX("StabDoll/FX/P_Morigesh_StabDoll_TargetHit"), .Strength = 0.5f, .bLasts = true },
		{ .Spell = TEXT("swarm"), .Colour = Hex, .Flies = HEX("SkillshotAOE/FX/P_Morigesh_SkillshotAOE_Projectile"), .Hit = HEX("SkillshotAOE/FX/P_Morigesh_DOT_Impact") },
		{ .Spell = TEXT("broken_hive"), .Colour = Hex, .Hit = HEX("SkillshotAOE/FX/P_Morigesh_SkillshotAOE_Explosion"), .HitSize = 0.8f },
		{ .Spell = TEXT("siphon"), .Colour = Hex, .Wears = { { HEX("LifeDrain/FX/P_Morigesh_LifeDrain_FaceMask"), TEXT("FX_Head") } }, .bWhip = true },
		{ .Spell = TEXT("harvest"), .Colour = Hex, .Self = HEX("Ultimate/FX/P_Morigesh_Ultimate_Reveal"), .Strength = 0.8f, .bLasts = true },
		// the bosses
		{ .Spell = TEXT("wolf_gone"), .Colour = FLinearColor(0.35f, 0.5f, 1), .Self = TEXT("/Game/ParagonShinbi/FX/Particles/Abilities/CirclingWolves/FX/P_Mudang_WolfRemoval"), .SelfSize = 1.6f, .bFoe = true },
		{ .Spell = TEXT("mothers_fury"), .Colour = FLinearColor(1, 0.04f, 0.04f), .Rune = 2.4f, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("shot"), .Colour = Ice, .Missile = EMissile::Arrow, .Size = 1.8f, .Shape = &Lance, .Hit = KING("Primary/FX/P_Revenant_FrostKing_Primary_HitCharacter"), .Self = KING("Primary/FX/P_Revenant_FrostKing_Primary_MuzzleFlash"), .SelfSize = 1.8f, .bMuzzle = true, .bFoe = true },
		{ .Spell = TEXT("last_shot"), .Colour = FLinearColor(1, 0.10f, 0.05f), .Missile = EMissile::Arrow, .Size = 3, .Shape = &Lance, .Hit = KING("Obliterate/FX/P_Revenant_FrostKing_Obliterate_Hit"), .HitSize = 1.3f, .Self = KING("Primary/FX/P_Revenant_FrostKing_LastShot_MuzzleFlash"), .SelfSize = 2.4f, .Rune = 1.7f, .bMuzzle = true, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("cold_coffin"), .Colour = Ice, .Hit = AURORA("Ultimate/FX/P_Aurora_Ultimate_InitialBlast"), .HitSize = 0.5f, .bFoe = true },
		{ .Spell = TEXT("frozen"), .Colour = Ice, .Rune = 1.6f, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("ice_breaks"), .Colour = Ice, .Self = AURORA("Leap/FX/P_Aurora_Decoy_Explode_Fragments"), .SelfSize = 1.4f, .bFoe = true },
		{ .Spell = TEXT("winter_court"), .Colour = Ice, .Self = AURORA("Ultimate/FX/P_Aurora_Ultimate_Explode"), .SelfSize = 2.2f, .Rune = 24, .bFoe = true },
		{ .Spell = TEXT("rock_throw"), .Colour = Amber, .Ground = RAMPAGE("RipNToss/FX/P_Rampage_Rock_HitWorld"), .GroundSize = 2, .bFoe = true },
		{ .Spell = TEXT("earthshaker"), .Colour = Amber, .Self = MAGIC("Attack1"), .SelfSize = 2, .Rune = 24, .bFoe = true },
		{ .Spell = TEXT("pummel"), .Colour = Amber, .Hit = RAMPAGE("Primary/FX/P_Rampage_Melee_Impact"), .HitSize = 1.8f, .bFoe = true },
		// once the fight has turned, for the rest of it
		{ .Spell = TEXT("turned_embers"), .Colour = Fire, .Wears = { { SPELLS("Aura_Fire"), TEXT(""), 1.3f } }, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("turned_storm"), .Colour = Volt, .Wears = { { SPELLS("Aura_Lightning"), TEXT(""), 1.3f } }, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("turned_winter"), .Colour = Ice, .Wears = { { SPELLS("Aura_Mana"), TEXT(""), 1.3f } }, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("turned_grave"), .Colour = Souls, .Wears = { { SPELLS("Aura_Soul"), TEXT(""), 1.3f } }, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("turned_deep"), .Colour = Drowned, .Wears = { { SPELLS("Aura_Mana"), TEXT(""), 1.2f } }, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("turned_halo"), .Colour = Gold, .Wears = { { SPELLS("Aura_Mana"), TEXT(""), 1.2f } }, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("turned_marsh"), .Colour = Venom, .Wears = { { SPELLS("Aura_Soul"), TEXT(""), 1.2f } }, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("phase:brannoch"), .Colour = Amber, .Self = GRUX("Ultimate/FX/P_Execute_Roar_Shockwave"), .SelfSize = 1.6f, .bFoe = true },
		{ .Spell = TEXT("phase:ashka"), .Colour = FLinearColor(1, 0.04f, 0.04f), .Self = GRUX("Ultimate/FX/P_Execute_Roar_Shockwave"), .SelfSize = 1.4f, .bFoe = true },
		{ .Spell = TEXT("phase:brothers"), .Colour = FLinearColor(1, 0.04f, 0.04f), .Self = GRUX("Ultimate/FX/P_Execute_Roar_Shockwave"), .SelfSize = 1.6f, .bFoe = true },
		{ .Spell = TEXT("phase:halvard"), .Colour = Ice, .Self = AURORA("Ultimate/FX/P_Aurora_Ultimate_Explode"), .SelfSize = 1.6f, .bFoe = true },
		{ .Spell = TEXT("phase:morvane"), .Colour = Fire, .Self = GRUX("Ultimate/FX/P_Execute_Roar_Shockwave"), .SelfSize = 2, .bFoe = true },
		{ .Spell = TEXT("phase:ysolde"), .Colour = Ice, .Self = AURORA("Ultimate/FX/P_Aurora_Ultimate_Explode"), .SelfSize = 2, .bFoe = true },
		{ .Spell = TEXT("phase:gravemaw"), .Colour = Souls, .Self = REAPER("Subjugate/FX/P_Sevarog_Subjugate_Blast"), .SelfSize = 2.2f, .bFoe = true },
		{ .Spell = TEXT("phase:voltharax"), .Colour = Volt, .Self = STORM("LightStrike/FX/P_Kwang_LightStrike_Burst"), .SelfSize = 2, .bFoe = true },
		{ .Spell = TEXT("lightning"), .Colour = Volt, .Ground = STORM("LightStrike/FX/P_LightStrikeImpact"), .bFoe = true },
		{ .Spell = TEXT("phase:gorrum"), .Colour = Amber, .Self = RAMPAGE("Ultimate/FX/P_Enrage_Cast"), .SelfSize = 1.6f, .bFoe = true },
		{ .Spell = TEXT("spore_seeds"), .Colour = Venom, .Hit = ZINX("DotShot/FX/P_Zinx_Dotshot_HitCharacter"), .Ground = FEY("Growth/FX/P_Growth_PoisonSpores_Boom"), .GroundSize = 2.2f, .bFoe = true },
		{ .Spell = TEXT("spore_rot"), .Colour = Venom, .Rune = 1.1f, .Strength = 0.6f, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("bog_leap"), .Colour = Venom, .Ground = FEY("Growth/FX/P_Growth_PoisonSpores_Boom"), .GroundSize = 2.6f, .bFoe = true },
		{ .Spell = TEXT("mire_takes"), .Colour = Venom, .Self = FEY("Growth/FX/P_Growth_PoisonSpores_Boom"), .SelfSize = 2.4f, .Rune = 3.2f, .bStays = true, .bFoe = true },
		{ .Spell = TEXT("phase:nettle"), .Colour = Venom, .Self = ZINX("Ultimate/FX/P_Zinx_Ultimate_Shield_LateActivate"), .SelfSize = 2, .bFoe = true },
		{ .Spell = TEXT("blade_ward"), .Colour = FLinearColor(0.10f, 0.45f, 1), .Shell = 2.1f, .Strength = 0.75f, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("ward_breaks"), .Colour = Volt, .Self = GIANT("AbilityArmor/FX/P_Steel_AbilityArmor_Break"), .SelfSize = 2.2f, .Rune = 4, .bFoe = true },
		{ .Spell = TEXT("blade_lands"), .Colour = Volt, .Self = AURORA("Leap/FX/P_Aurora_Decoy_Explode_Fragments"), .SelfSize = 1.8f, .bFoe = true },
		{ .Spell = TEXT("thunderclap"), .Colour = Volt, .Ground = STORM("LightStrike/FX/P_LightStrikeImpact"), .Self = STORM("LightStrike/FX/P_Kwang_LightStrike_Burst"), .SelfSize = 1.8f, .Rune = 20, .Strength = 0.8f, .bFoe = true },
		{ .Spell = TEXT("out_of_the_ice"), .Colour = Ice, .Self = AURORA("Leap/FX/P_Aurora_Decoy_Explode_Fragments"), .bFoe = true },
		{ .Spell = TEXT("phase:edric"), .Colour = Volt, .Self = STORM("LightStrike/FX/P_LightStrikeImpact"), .SelfSize = 1.6f, .Rune = 5, .bFoe = true },
		{ .Spell = TEXT("four_strikes"), .Hit = GRUX("Primary/FX/P_Grux_Melee_SucessfulImpact"), .bFoe = true },
		{ .Spell = TEXT("stampede"), .Self = GRUX("Ultimate/FX/P_Execute_Roar_Shockwave"), .bFoe = true },
		{ .Spell = TEXT("aims"), .Self = GRUX("Stampede/FX/P_Stampede_Cast"), .bFoe = true },
		{ .Spell = TEXT("charges"), .Self = GRUX("Stampede/FX/P_Stampede_Trail"), .bFoe = true },
		{ .Spell = TEXT("dazed"), .Self = TEXT("/Game/ParagonMinions/FX/Particles/SharedGameplay/States/Stun/P_StunnedLoop"), .SelfSize = 1.6f, .bFoe = true },
		{ .Spell = TEXT("stampede_mark"), .Colour = FLinearColor(1, 0.12f, 0.08f), .Rune = 1.6f, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("grasp"), .Colour = Drowned, .Hit = PHASE("Link/FX/P_PhaseLinkImpact"), .Self = PHASE("Link/FX/P_PhaseLinkBreak"), .bFoe = true },
		{ .Spell = TEXT("sweeping_light"), .Colour = Drowned, .Self = PHASE("Flash/FX/P_PhaseFlash"), .SelfSize = 1.4f, .bFoe = true },
		{ .Spell = TEXT("last_note"), .Colour = Drowned, .Self = PHASE("Ultimate/FX/P_PhaseUltEnd"), .SelfSize = 2, .Rune = 20, .bAloft = true, .bFoe = true },
		{ .Spell = TEXT("phase:lisbeth"), .Colour = Drowned, .Self = PHASE("Flash/FX/P_PhaseFlash"), .SelfSize = 1.6f, .Rune = 5, .bFoe = true },
		{ .Spell = TEXT("ghost_hand"), .Colour = Souls, .Hit = REAPER("SoulSiphon/FX/P_SiphonImpact"), .Self = REAPER("SoulSiphon/FX/P_GhostHand"), .SelfSize = 3, .Rune = 14, .bFoe = true },
		{ .Spell = TEXT("soul_harvest"), .Colour = Souls, .Self = REAPER("SoulSiphon/FX/P_SiphonImpact"), .SelfSize = 1.4f, .bFoe = true },
		{ .Spell = TEXT("soulless"), .Colour = Souls, .Rune = 1.1f, .Strength = 0.6f, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("soul_back"), .Colour = Souls, .Missile = EMissile::Orb, .Size = 1.4f, .Shape = &Skull, .Hit = REAPER("SoulSiphon/FX/P_SiphonImpact"), .bFoe = true },
		{ .Spell = TEXT("soul_eaten"), .Colour = Souls, .Self = SPELLS("Buff_Soul"), .SelfSize = 1.6f, .Rune = 6, .bFoe = true },
		{ .Spell = TEXT("fed"), .Colour = Souls, .Rune = 2.6f, .Strength = 0.7f, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("last_toll"), .Colour = Souls, .Self = REAPER("Subjugate/FX/P_Sevarog_Subjugate_Blast"), .SelfSize = 2.6f, .Rune = 20, .bFoe = true },
		{ .Spell = TEXT("phase:osric"), .Colour = Souls, .Self = REAPER("Ultimate/FX/P_UltActivate"), .SelfSize = 1.5f, .bFoe = true },
		{ .Spell = TEXT("halo"), .Colour = Gold, .Self = ANGEL("Ultimate/FX/P_FortuneReverse_Flare"), .SelfSize = 2, .Rune = 24, .bFoe = true },
		{ .Spell = TEXT("judgement"), .Colour = Gold, .Ground = ANGEL("Ultimate/FX/P_FortuneReverse_GroundImpact"), .GroundSize = 1.4f, .Self = ANGEL("Ultimate/FX/P_FortuneReverse_TakeOffDust"), .SelfSize = 1.6f, .bAloft = true, .bFoe = true },
		{ .Spell = TEXT("judged"), .Colour = Gold, .Self = ANGEL("Ultimate/FX/P_FortuneReverse_Incoming"), .Rune = 1.6f, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("holy_ground"), .Colour = Gold, .Self = ANGEL("ConsGround/FX/P_ConsGround_Cast"), .SelfSize = 2, .bFoe = true },
		{ .Spell = TEXT("phase:ordane"), .Colour = Gold, .Self = ANGEL("Ultimate/FX/P_FortuneReverse_Flare"), .SelfSize = 1.6f, .bFoe = true },
		{ .Spell = TEXT("ice_armour"), .Colour = Ice, .Self = AURORA("Ultimate/FX/P_Aurora_Ultimate_InitialBlast"), .Shell = 2.3f, .Strength = 0.35f, .Around = &Crag, .AroundSize = 2.4f, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("armour_breaks"), .Colour = Ice, .Self = AURORA("Leap/FX/P_Aurora_Decoy_Explode_Fragments"), .SelfSize = 2.6f, .Rune = 5, .bFoe = true },
		{ .Spell = TEXT("last_hymn"), .Colour = Ice, .Self = AURORA("Ultimate/FX/P_Aurora_Ultimate_Explode"), .SelfSize = 2.2f, .Rune = 24, .bFoe = true },
		{ .Spell = TEXT("stoked"), .Colour = Fire, .Rune = 2.6f, .Strength = 0.7f, .Wears = { { SPELLS("Aura_Fire"), TEXT(""), 1.1f } }, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("harpoon"), .Colour = Volt, .Ground = STORM("LightStrike/FX/P_LightStrikeImpact"), .GroundSize = 1.6f, .Self = GRUX("Ultimate/FX/P_Execute_Roar_Shockwave"), .bFoe = true },
		{ .Spell = TEXT("blood_scent"), .Colour = Blood, .Self = GRUX("Ultimate/FX/P_Execute_Roar_Shockwave"), .SelfSize = 0.8f, .Rune = 5, .Strength = 0.8f, .bFoe = true },
		{ .Spell = TEXT("hunted"), .Colour = FLinearColor(1, 0.05f, 0.05f), .Rune = 1.6f, .bLasts = true, .bFoe = true },
		{ .Spell = TEXT("thorns"), .Colour = Green, .Ground = LEAVES, .GroundSize = 1.4f, .bFoe = true },
		// what talents add
		{ .Spell = TEXT("battle_cry"), .Colour = Steel, .Shell = 1.1f, .Strength = 0.15f, .bLasts = true },
		{ .Spell = TEXT("follow_me"), .Colour = Steel, .Strength = 0.5f, .bLasts = true },
		{ .Spell = TEXT("wings_for_all"), .Colour = Dawn, .Strength = 0.5f, .bLasts = true },
		{ .Spell = TEXT("repair_kit"), .Colour = FLinearColor(0.25f, 1, 0.22f), .Rune = 8, .Strength = 0.6f, .bStays = true, .bLasts = true, .bPlain = true, .bHeals = true },
		{ .Spell = TEXT("coral_shell"), .Colour = Water, .Shell = 1.1f, .Strength = 0.15f, .bLasts = true },
		{ .Spell = TEXT("beacon"), .Colour = Dawn, .Hit = GOLD_HIT, .HitSize = 0.6f },
		// what everybody has once: their own defence
		{ .Spell = TEXT("defence:dawnguard"), .Colour = Gold, .Shell = 1.15f, .Strength = 0.09f, .bLasts = true },
		{ .Spell = TEXT("defence:wildkeeper"), .Colour = FLinearColor(0.45f, 0.8f, 0.15f), .Ground = LEAVES, .Shell = 1.15f, .Strength = 0.09f, .bLasts = true },
		{ .Spell = TEXT("defence:lightbringer"), .Colour = Dawn, .Self = GOLD_HIT, .Shell = 1.15f, .Strength = 0.09f, .bLasts = true },
		{ .Spell = TEXT("defence:shadowblade"), .Colour = Violet, .Self = SMOKE, .SelfSize = 2, .Shell = 1.1f, .Strength = 0.09f, .bLasts = true },
		{ .Spell = TEXT("defence:nightfang"), .Colour = Blood, .Self = COUNTESS("BlinkStrike/FX/P_Countess_TeleportBegin"), .Shell = 1.1f, .Strength = 0.09f, .bLasts = true },
		{ .Spell = TEXT("defence:pyromancer"), .Colour = Fire, .Shell = 1.15f, .Strength = 0.09f, .bLasts = true },
		{ .Spell = TEXT("defence:reaver"), .Colour = Rust, .Shell = 1.15f, .Strength = 0.09f, .bLasts = true },
		{ .Spell = TEXT("defence:revenant"), .Colour = Violet, .Self = SMOKE, .SelfSize = 2, .Shell = 1.25f, .Strength = 0.09f, .bLasts = true },
		{ .Spell = TEXT("defence:tinker"), .Colour = Amber, .Shell = 1.3f, .Strength = 0.09f, .bLasts = true },
		{ .Spell = TEXT("defence:warden"), .Colour = Steel, .Shell = 1.25f, .Strength = 0.09f, .bLasts = true },
		{ .Spell = TEXT("defence:stormkeeper"), .Colour = Volt, .Shell = 1.15f, .Strength = 0.09f, .bLasts = true },
		{ .Spell = TEXT("defence:painbearer"), .Colour = Rose, .Shell = 1.6f, .Strength = 0.09f, .bLasts = true },
		{ .Spell = TEXT("defence:tidecaller"), .Colour = Water, .Shell = 1.35f, .Strength = 0.09f, .bLasts = true },
		{ .Spell = TEXT("defence:frostweaver"), .Colour = Ice, .Shell = 1.15f, .Strength = 0.09f, .bLasts = true },
		{ .Spell = TEXT("defence:hexweaver"), .Colour = Hex, .Shell = 1.15f, .Strength = 0.09f, .bLasts = true },
		{ .Spell = TEXT("defence:sunwing"), .Colour = Dawn, .Shell = 1.2f, .Strength = 0.09f, .bWings = true, .bLasts = true },
		{ .Spell = TEXT("defence:ranger"), .Colour = Amber, .Shell = 1.15f, .Strength = 0.09f, .bLasts = true },
	};
	return All;
}

const FSpellArt* ArtOf(FName Spell)
{
	static const TMap<FName, const FSpellArt*> BySpell = [] { TMap<FName, const FSpellArt*> Map; for (const FSpellArt& One : AllArt()) Map.Add(One.Spell, &One); return Map; }();
	return BySpell.FindRef(Spell);
}
