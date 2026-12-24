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
#define SMOKE GIDEON("Burden/FX/P_Gideon_Burden_HitCharacter")
#define LEAVES FEY("Nettles/FX/P_Fey_Nettles_HitWorld_Plants")

const TArray<FSpellArt>& AllArt()
{
	static const FLinearColor Gold(1, 0.62f, 0.16f), Green(0.25f, 1, 0.22f), Violet(0.45f, 0.14f, 1), Fire(1, 0.26f, 0.03f), Amber(1, 0.72f, 0.30f), Dawn(1, 0.80f, 0.42f), Venom(0.45f, 1, 0.08f), Blood(1, 0.05f, 0.12f), Ice(0.30f, 0.72f, 1);
	static const TArray<FSpellArt> All = {
		// the tank. A shell always means: protected
		{ .Spell = TEXT("sunstrike"), .Colour = Gold, .Hit = GOLD_HIT },
		{ .Spell = TEXT("shield_of_dawn"), .Colour = Gold, .Shell = 1.35f, .Strength = 1.3f, .bWall = true, .bLasts = true },
		{ .Spell = TEXT("bulwark"), .Colour = Gold, .Shell = 1.15f, .Strength = 0.16f, .bLasts = true },
		{ .Spell = TEXT("hallowed_ground"), .Colour = Gold, .Self = GOLD_HIT, .SelfSize = 1.5f, .Rune = 8, .Strength = 0.6f, .bStays = true, .bLasts = true },
		{ .Spell = TEXT("thrown_light"), .Colour = Gold, .Missile = EMissile::Disc, .Size = 1, .Hit = GOLD_HIT },
		{ .Spell = TEXT("hold_the_dawn"), .Colour = Gold, .Self = GOLD_PILLAR, .Rune = 8, .Shell = 8, .Strength = 0.18f, .bStays = true, .bLasts = true },
		{ .Spell = TEXT("charge_of_light"), .Colour = Gold, .Self = SMASH, .SelfSize = 0.6f },
		// the healer
		{ .Spell = TEXT("rejuvenation"), .Colour = Green, .Missile = EMissile::Orb, .Size = 0.6f, .Ground = LEAVES },
		{ .Spell = TEXT("lifebloom"), .Colour = FLinearColor(1, 0.35f, 0.55f), .Missile = EMissile::Orb, .Size = 0.8f, .Ground = FEY("Primary/FX/P_Fey_Primary_HitWorld_Flower"), .GroundSize = 1.6f, .Rune = 0.9f, .Strength = 0.4f, .bLasts = true },
		{ .Spell = TEXT("wild_growth"), .Colour = Green, .Missile = EMissile::Orb, .Size = 0.6f, .Ground = LEAVES, .Self = FEY("Brambles/FX/P_Brambles_Vines_Spawn"), .SelfSize = 0.7f },
		{ .Spell = TEXT("regrowth"), .Colour = Green, .Missile = EMissile::Orb, .Size = 1.1f, .Hit = FEY("Primary/FX/P_Fey_Primary_HitPlayer"), .Ground = LEAVES, .GroundSize = 1.3f },
		{ .Spell = TEXT("swiftmend"), .Colour = Green, .Missile = EMissile::Orb, .Size = 1.1f, .Hit = FEY("Primary/FX/P_Fey_Primary_HitPlayer"), .Ground = LEAVES, .GroundSize = 1.3f },
		{ .Spell = TEXT("thorn_dart"), .Colour = Venom, .Missile = EMissile::Arrow, .Size = 0.8f, .Hit = FEY("Primary/FX/P_Fey_Primary_HitPlayer") },
		{ .Spell = TEXT("full_bloom"), .Colour = Green, .Self = FEY("Brambles/FX/P_Brambles_Dust_Flowers"), .Rune = 3, .Strength = 0.4f, .bLasts = true },
		// the healer with the whip
		{ .Spell = TEXT("radiant_mend"), .Colour = Dawn, .Hit = GOLD_HIT, .bWhip = true },
		{ .Spell = TEXT("quick_mend"), .Colour = Dawn, .Size = 0.7f, .Hit = GOLD_HIT, .HitSize = 0.7f, .bWhip = true },
		{ .Spell = TEXT("beacon"), .Colour = Dawn, .Missile = EMissile::Orb, .Size = 0.5f },
		{ .Spell = TEXT("dawn_prayer"), .Colour = Dawn, .Missile = EMissile::Orb, .Size = 0.7f, .Hit = GOLD_HIT, .HitSize = 0.8f, .Self = GOLD_PILLAR, .SelfSize = 0.7f },
		{ .Spell = TEXT("flash_of_dawn"), .Colour = Dawn, .Missile = EMissile::Orb, .Size = 0.7f, .Hit = GOLD_HIT },
		{ .Spell = TEXT("guardian_light"), .Colour = Dawn, .Hit = GOLD_PILLAR, .HitSize = 0.6f, .Shell = 1.15f, .Strength = 0.45f, .bWhip = true, .bLasts = true },
		{ .Spell = TEXT("zenith"), .Colour = Dawn, .Self = GOLD_PILLAR, .Rune = 1.8f, .Strength = 0.7f, .bLasts = true },
		{ .Spell = TEXT("light_lash"), .Colour = Dawn, .Hit = YIN("Primary/FX/P_Yin_Primary_Impact"), .bWhip = true },
		// the rogue
		{ .Spell = TEXT("twin_stab"), .Colour = Venom, .Hit = KALLARI("Primary/FX/P_Kallari_Melee_SucessfulImpact") },
		{ .Spell = TEXT("eviscerate"), .Colour = Violet, .Hit = SMOKE, .HitSize = 1.8f },
		{ .Spell = TEXT("fan_of_knives"), .Colour = Violet, .Hit = KALLARI("Primary/FX/P_Kallari_Melee_SucessfulImpact"), .Rune = 6 },
		{ .Spell = TEXT("shadow_step"), .Colour = Violet, .Self = SMOKE, .SelfSize = 1.6f },
		{ .Spell = TEXT("shadow_dance"), .Colour = Violet, .Self = SMOKE, .SelfSize = 1.6f, .Rune = 1.5f, .bLasts = true },
		// the duelist who bleeds everybody
		{ .Spell = TEXT("slice"), .Colour = Blood, .Hit = COUNTESS("BlinkStrike/FX/P_Countess_BlinkStrike_HitFX") },
		{ .Spell = TEXT("open_wound"), .Colour = Blood, .Hit = COUNTESS("Ultimate/FX/P_CountessUlt_Stab") },
		{ .Spell = TEXT("blood_whirl"), .Colour = Blood, .Hit = COUNTESS("Ultimate/FX/P_CountessUlt_Stab"), .Self = COUNTESS("BladeSiphon/FX/P_Countess_BladeSiphon_RingFX"), .Rune = 6 },
		{ .Spell = TEXT("mist_step"), .Colour = Blood, .Self = COUNTESS("BlinkStrike/FX/P_Countess_TeleportArrive") },
		{ .Spell = TEXT("veil"), .Colour = Blood, .Self = COUNTESS("BlinkStrike/FX/P_Countess_TeleportBegin") },
		{ .Spell = TEXT("crimson_feast"), .Colour = Blood, .Hit = COUNTESS("Ultimate/FX/P_CountessUlt_Stab"), .HitSize = 1.5f, .Self = COUNTESS("BladeSiphon/FX/P_Countess_SiphonFX"), .Rune = 1.5f, .bLasts = true },
		// the mage
		{ .Spell = TEXT("fireball"), .Colour = Fire, .Missile = EMissile::Orb, .Size = 1.1f, .Hit = MAGMA("P_Grux_Magma_Melee_Impact"), .HitSize = 0.9f },
		{ .Spell = TEXT("pyroblast"), .Colour = Fire, .Missile = EMissile::Orb, .Size = 2.4f, .Hit = GIDEON("Meteor/FX/P_Gideon_MeteorBigImpact"), .HitSize = 0.45f },
		{ .Spell = TEXT("flame_wave"), .Colour = Fire, .Ground = MAGMA("P_MagmaHardknocks_AOE"), .GroundSize = 0.9f },
		{ .Spell = TEXT("scorch"), .Colour = Fire, .Missile = EMissile::Orb, .Size = 0.6f, .Hit = MAGMA("P_Grux_Magma_Melee_Impact"), .HitSize = 0.6f },
		{ .Spell = TEXT("draw_breath"), .Colour = Fire, .Rune = 2.2f },
		{ .Spell = TEXT("combustion"), .Colour = Fire, .Self = MAGMA("P_Grux_Magma_Ultimate_Cast"), .SelfSize = 0.8f, .Rune = 1.5f, .Strength = 0.6f, .bLasts = true },
		// the hunter
		{ .Spell = TEXT("quick_shot"), .Colour = Amber, .Missile = EMissile::Arrow, .Size = 0.8f, .Hit = SPARROW("Primary/FX/P_Sparrow_HitHero") },
		{ .Spell = TEXT("rapid_fire"), .Colour = Amber, .Missile = EMissile::Arrow, .Size = 0.8f, .Hit = SPARROW("Primary/FX/P_Sparrow_HitHero") },
		{ .Spell = TEXT("aimed_shot"), .Colour = FLinearColor(1, 0.85f, 0.45f), .Missile = EMissile::Arrow, .Size = 1.7f, .Hit = SPARROW("Ultimate/FX/P_Sparrow_UltHit") },
		{ .Spell = TEXT("serpent_sting"), .Colour = Venom, .Missile = EMissile::Arrow, .Size = 1, .Hit = FEY("Growth/FX/P_Growth_PoisonSpores_Boom"), .HitSize = 0.8f },
		{ .Spell = TEXT("volley"), .Colour = Amber, .Ground = SPARROW("RainOfArrows/FX/P_RainofArrows") },
		{ .Spell = TEXT("leap_back"), .Colour = Amber, .Self = TEXT("/Game/ParagonSparrow/FX/Particles/Sparrow/Effects/P_Sparrow_DustKickUp") },
		// the bosses
		{ .Spell = TEXT("wolf_gone"), .Colour = FLinearColor(0.35f, 0.5f, 1), .Self = TEXT("/Game/ParagonShinbi/FX/Particles/Abilities/CirclingWolves/FX/P_Mudang_WolfRemoval"), .SelfSize = 1.6f },
		{ .Spell = TEXT("mothers_fury"), .Colour = FLinearColor(1, 0.04f, 0.04f), .Rune = 2.4f, .bLasts = true },
		{ .Spell = TEXT("shot"), .Colour = Ice, .Missile = EMissile::Arrow, .Size = 1.8f, .Hit = KING("Primary/FX/P_Revenant_FrostKing_Primary_HitCharacter"), .Self = KING("Primary/FX/P_Revenant_FrostKing_Primary_MuzzleFlash"), .SelfSize = 1.8f, .bMuzzle = true },
		{ .Spell = TEXT("last_shot"), .Colour = FLinearColor(1, 0.10f, 0.05f), .Missile = EMissile::Arrow, .Size = 3.2f, .Hit = KING("Obliterate/FX/P_Revenant_FrostKing_Obliterate_Hit"), .HitSize = 1.3f, .Self = KING("Primary/FX/P_Revenant_FrostKing_LastShot_MuzzleFlash"), .SelfSize = 2.4f, .Rune = 1.7f, .bMuzzle = true, .bLasts = true },
		{ .Spell = TEXT("cold_coffin"), .Colour = Ice, .Hit = AURORA("Ultimate/FX/P_Aurora_Ultimate_InitialBlast"), .HitSize = 0.5f },
		{ .Spell = TEXT("frozen"), .Colour = Ice, .Rune = 1.6f, .bLasts = true },
		{ .Spell = TEXT("ice_breaks"), .Colour = Ice, .Self = AURORA("Leap/FX/P_Aurora_Decoy_Explode_Fragments"), .SelfSize = 1.4f },
		{ .Spell = TEXT("winter_court"), .Colour = Ice, .Self = AURORA("Ultimate/FX/P_Aurora_Ultimate_Explode"), .SelfSize = 2.2f, .Rune = 24 },
		{ .Spell = TEXT("rock_throw"), .Colour = Amber, .Ground = RAMPAGE("RipNToss/FX/P_Rampage_Rock_HitWorld"), .GroundSize = 2 },
		{ .Spell = TEXT("earthshaker"), .Colour = Amber, .Self = RAMPAGE("Lunge/FX/P_Rampage_Lunge_Impact"), .SelfSize = 2.5f, .Rune = 24 },
		{ .Spell = TEXT("pummel"), .Colour = Amber, .Hit = RAMPAGE("Primary/FX/P_Rampage_Melee_Impact"), .HitSize = 1.8f },
		{ .Spell = TEXT("phase:gorrum"), .Colour = Amber, .Self = RAMPAGE("Ultimate/FX/P_Enrage_Cast"), .SelfSize = 1.6f },
		{ .Spell = TEXT("spore_seeds"), .Colour = Venom, .Hit = ZINX("DotShot/FX/P_Zinx_Dotshot_HitCharacter"), .Ground = FEY("Growth/FX/P_Growth_PoisonSpores_Boom"), .GroundSize = 2.2f },
		{ .Spell = TEXT("spore_rot"), .Colour = Venom, .Rune = 1.1f, .Strength = 0.6f, .bLasts = true },
		{ .Spell = TEXT("bog_leap"), .Colour = Venom, .Ground = FEY("Growth/FX/P_Growth_PoisonSpores_Boom"), .GroundSize = 2.6f },
		{ .Spell = TEXT("mire_takes"), .Colour = Venom, .Self = FEY("Growth/FX/P_Growth_PoisonSpores_Boom"), .SelfSize = 2.4f, .Rune = 3.2f, .bStays = true },
		{ .Spell = TEXT("phase:nettle"), .Colour = Venom, .Self = ZINX("Ultimate/FX/P_Zinx_Ultimate_Shield_LateActivate"), .SelfSize = 2 },
		// what everybody has once: their own defence
		{ .Spell = TEXT("defence:dawnguard"), .Colour = Gold, .Shell = 1.15f, .Strength = 0.15f, .bLasts = true },
		{ .Spell = TEXT("defence:wildkeeper"), .Colour = FLinearColor(0.45f, 0.8f, 0.15f), .Ground = LEAVES, .Shell = 1.15f, .Strength = 0.15f, .bLasts = true },
		{ .Spell = TEXT("defence:lightbringer"), .Colour = Dawn, .Self = GOLD_HIT, .Shell = 1.15f, .Strength = 0.15f, .bLasts = true },
		{ .Spell = TEXT("defence:shadowblade"), .Colour = Violet, .Self = SMOKE, .SelfSize = 2, .Shell = 1.1f, .Strength = 0.15f, .bLasts = true },
		{ .Spell = TEXT("defence:nightfang"), .Colour = Blood, .Self = COUNTESS("BlinkStrike/FX/P_Countess_TeleportBegin"), .Shell = 1.1f, .Strength = 0.15f, .bLasts = true },
		{ .Spell = TEXT("defence:pyromancer"), .Colour = Fire, .Shell = 1.15f, .Strength = 0.15f, .bLasts = true },
		{ .Spell = TEXT("defence:ranger"), .Colour = Amber, .Shell = 1.15f, .Strength = 0.15f, .bLasts = true },
	};
	return All;
}

const FSpellArt* ArtOf(FName Spell)
{
	static const TMap<FName, const FSpellArt*> BySpell = [] { TMap<FName, const FSpellArt*> Map; for (const FSpellArt& One : AllArt()) Map.Add(One.Spell, &One); return Map; }();
	return BySpell.FindRef(Spell);
}
