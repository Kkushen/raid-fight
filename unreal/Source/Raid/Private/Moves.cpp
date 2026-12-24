#include "Moves.h"

#define C(Name) TEXT(Name)

const TArray<FMoveRow>& MovesOf(const FString& Hero)
{
	static const TMap<FString, TArray<FMoveRow>> All = {
		{ C("Greystone"), {
			{ C("sunstrike"), { { C("Attack_PrimaryA"), 0.38f }, { C("Attack_PrimaryB"), 0.39f }, { C("Attack_PrimaryC"), 0.63f, 0, 1.3f } } },
			{ C("shield_of_dawn"), { { C("Ability_Q"), 0.20f } } },
			{ C("hallowed_ground"), { { C("Ultimate_Part1"), 0.50f, 1.6f, 1.25f } } },
			{ C("thrown_light"), { { C("Attack_B_Med"), 0.28f }, { C("Attack_D_Med"), 0.28f } } },
			{ C("bulwark"), { { C("Deflect_InPlace"), 0.15f } } },
			{ C("hold_the_dawn"), { { C("Ultimate_Part2"), 0.45f, 2.2f, 1.1f } } },
			{ C("charge_of_light"), { { C("Ability_R"), 0.75f } } },
			{ C("taunt"), { { C("Emote_Taunt_SwordPoint_T1"), 0.40f, 1.9f, 1.3f } } },
			{ C("kick"), { { C("Ability_E"), 0.58f, 0, 1.4f } } },
			{ C("defence"), { { C("Deflect_InPlace"), 0.15f } } } } },
		{ C("Fey"), {
			{ C("rejuvenation"), { { C("Ability_LMB_B_Fast"), 0.18f }, { C("Ability_LMB_A_Fast"), 0.13f } } },
			{ C("lifebloom"), { { C("Ability_E"), 0.13f } } },
			{ C("wild_growth"), { { C("Ability_R"), 0.10f, 1.5f, 1.2f } }, C("Ability_R_Intro"), 0, 1.1f },
			{ C("regrowth"), { { C("Cast"), 0.12f } }, C("Ability_E_Intro"), 0, 0.7f },
			{ C("thorn_dart"), { { C("Ability_LMB_A_Medium"), 0.13f }, { C("Ability_LMB_B_Medium"), 0.18f } }, C("Ability_RMB_Intro"), 0, 0.85f },
			{ C("full_bloom"), { { C("Ability_Q"), 0.20f, 0, 1.0f } } },
			{ C("swiftmend"), { { C("Ability_LMB_B_Medium"), 0.18f } } },
			{ C("kick"), { { C("Ability_LMB_A_Fast"), 0.13f } } },
			{ C("defence"), { { C("Cast"), 0.12f } } } } },
		{ C("Kallari"), {
			{ C("twin_stab"), { { C("Attack_Melee_A"), 0.23f }, { C("Attack_Melee_B"), 0.28f }, { C("Attack_Melee_C"), 0.28f }, { C("Attack_GuardBreak_A"), 0.39f, 0, 1.3f } } },
			{ C("eviscerate"), { { C("Ability_Ultimate"), 0.48f, 0, 1.2f } } },
			{ C("fan_of_knives"), { { C("Attack_GuardBreak_C"), 0.36f } } },
			{ C("shadow_step"), { { C("Attack_Melee_C_Dash"), 0.30f } } },
			{ C("shadow_dance"), { { C("Cast"), 0.13f } } },
			{ C("kick"), { { C("Attack01"), 0.24f } } },
			{ C("defence"), { { C("Evade_Bwd_Start"), 0.15f, 1.0f, 1.3f } } } } },
		{ C("Countess"), {
			{ C("slice"), { { C("Primary_Attack_A_Normal"), 0.20f }, { C("Primary_Attack_B_Normal"), 0.18f }, { C("Primary_Attack_Normal"), 0.15f } } },
			{ C("open_wound"), { { C("Ability_Q"), 0.22f } } },
			{ C("blood_whirl"), { { C("Ability_RMB"), 0.42f, 0, 1.2f } } },
			{ C("mist_step"), { { C("Ability_E"), 0.35f, 0, 1.2f } } },
			{ C("veil"), { { C("Cast"), 0.10f } } },
			{ C("crimson_feast"), { { C("Ability_Ultimate"), 0.75f, 2.6f, 1.25f } } },
			{ C("kick"), { { C("Attack_Melee_Air"), 0.25f } } },
			{ C("defence"), { { C("Cast"), 0.10f } } } } },
		{ C("Yin"), {
			{ C("radiant_mend"), { { C("Primary_Attack_A_Slow"), 0.25f }, { C("Primary_Attack_B_Slow"), 0.28f } }, C("E_Ability_Intro"), 0, 0.9f },
			{ C("quick_mend"), { { C("Primary_Attack_C_Medium"), 0.25f }, { C("Primary_Attack_D_Medium"), 0.25f } }, C("E_Ability_Intro"), 0, 0.6f },
			{ C("light_lash"), { { C("E_Ability_Attack_A"), 0.25f }, { C("E_Ability_Attack_B"), 0.25f } }, C("Q_Targeting_Loop") },
			{ C("dawn_prayer"), { { C("RMB"), 0.28f } }, C("Recall"), 0.6f, 3.1f },
			{ C("guardian_light"), { { C("Q_Intro"), 0.38f } } },
			{ C("flash_of_dawn"), { { C("Cast"), 0.10f } } },
			{ C("zenith"), { { C("R_Ability"), 0.65f, 0, 1.2f } } },
			{ C("kick"), { { C("Primary_Attack_C_Fast"), 0.25f } } },
			{ C("defence"), { { C("Cast"), 0.10f } } } } },
		{ C("Gideon"), {
			{ C("fireball"), { { C("Primary_Attack_A_Medium"), 0.13f }, { C("Primary_Attack_B_Medium"), 0.13f }, { C("Primary_Attack_C_Medium"), 0.13f } }, C("RMB_Intro"), 0, 0.9f },
			{ C("pyroblast"), { { C("portal_blast_medium"), 0.28f } } },
			{ C("flame_wave"), { { C("Cosmic_Rift"), 0.63f, 0, 1.3f } }, C("Cosmic_Rift"), 0, 0.40f },
			{ C("scorch"), { { C("Cast"), 0.13f }, { C("portal_blast_fast"), 0.28f } } },
			{ C("draw_breath"), {}, C("Recall"), 0.8f, 4.0f },
			{ C("combustion"), { { C("RMB_Cast"), 0.40f, 1.4f, 1.2f } } },
			{ C("kick"), { { C("Primary_Attack_C_Medium"), 0.13f } } },
			{ C("defence"), { { C("Torn_Space"), 0.20f } } } } },
		{ C("Sparrow"), { // her clips begin with the arrow leaving, then she reaches for the next
			{ C("quick_shot"), { { C("Primary_Fire_Fast"), 0 }, { C("Primary_Fire_Med"), 0, 0, 1.25f } } },
			{ C("aimed_shot"), { { C("RMB_Fire"), 0, 0, 1.4f } }, C("RMB_Drawback"), 0, 1.3f },
			{ C("serpent_sting"), { { C("R_Ability_Med_Fire"), 0 } } },
			{ C("volley"), { { C("Q_Ability"), 0.36f, 0, 1.2f } } },
			{ C("rapid_fire"), { { C("R_Ability_Fast_Fire"), 0, 0, 1.6f } }, C("RMB_Loop") },
			{ C("leap_back"), { { C("Knock_Bwd"), 0.10f, 0.75f, 1 } } },
			{ C("kick"), { { C("Primary_Fire_Fast"), 0 } } },
			{ C("defence"), { { C("Cast"), 0.13f } } } } },
		{ C("Shinbi"), { // the wolf
			{ C("swing"), { { C("Shinbi_Wolf/Animations/Temp_Wolf_Attack"), 0.33f, 0.62f, 0.9f } } },
			{ C("pounce"), { { C("Shinbi_Wolf/Animations/Temp_Wolf_LeapAttack"), 0.15f, 0.75f } } },
			{ C("the_pack"), {}, C("Shinbi_Wolf/Animations/Wolf_ScreenSelect_A") } } },
		{ C("Revenant"), { // a clip begins with the shot, then the arm comes down
			{ C("four_shots"), {}, C("RMB_Reload_Slow"), 0, 1.95f },
			{ C("shot"), { { C("Primary_Fire_Slow"), 0 } } },
			{ C("last_shot"), { { C("Q_Ability"), 0.18f } } },
			{ C("cold_coffin"), { { C("E_Ability"), 0.15f } }, C("E_Targeting_Loop") },
			{ C("winter_court"), { { C("R_Ability"), 0.18f } }, C("R_Ability_Targeting_Loop") } } },
		{ C("Rampage"), {
			{ C("rock_throw"), { { C("Ability_RipNToss_Toss"), 0.24f, 0, 1 } }, C("Ability_RipNToss_Rip"), 0, 1.1f },
			{ C("earthshaker"), { { C("Ability_GroundSmash_End"), 0.20f, 0, 0.9f } }, C("Ability_GroundSmash_Start"), 0, 0.82f },
			{ C("pummel"), { { C("Ability_RMB_Smash"), 0.28f, 0, 0.9f } }, C("Ability_RMB_Smash"), 0, 0.17f },
			{ C("phase"), { { C("Ability_Enrage_Start"), 0.14f, 0, 0.8f } } } } },
		{ C("Zinx"), {
			{ C("bitter_brew"), { { C("Primary_Fire_Med"), 0.05f } }, C("Cast") },
			{ C("spore_seeds"), { { C("Ability_Stun"), 0.22f } }, C("Ability_Stun"), 0, 0.14f },
			{ C("bog_leap"), {}, C("Ability_RMB"), 0, 0.22f },
			{ C("leap:bog_leap"), { { C("Ability_RMB"), 0.24f, 1.0f } } },
			{ C("kicked"), { { C("Stun_Loop"), 0.14f, 1.3f, 1 } } },
			{ C("phase"), { { C("Ability_Ultimate"), 0.20f, 0, 0.9f } } } } },
		{ C("Grux"), {
			{ C("great_roar"), {}, C("Ultimate_Roar") },
			{ C("war_chant"), {}, C("Emote_Master_BattleCry_T3"), 0, 6 },
			{ C("boulder"), { { C("Stampede_Knockup"), 0.64f, 0, 1 } }, C("Stampede_Knockup"), 0, 0.45f },
			{ C("bone_spikes"), { { C("Stampede_Knockup"), 0.64f, 0, 1 } }, C("Stampede_Knockup"), 0, 0.45f },
			{ C("thunder_ring"), { { C("Stampede_Knockup"), 0.64f, 0, 1 } }, C("Stampede_Knockup"), 0, 0.45f },
			{ C("slam"), { { C("DoublePain"), 0.43f, 0, 0.9f } }, C("DoublePain"), 0, 0.30f },
			{ C("bonecrusher"), { { C("DoublePain"), 0.43f, 0, 0.9f } }, C("DoublePain"), 0, 0.30f },
			{ C("shatterline"), { { C("DoublePain"), 0.43f, 0, 0.9f } }, C("DoublePain"), 0, 0.30f },
			{ C("arc_sweep"), { { C("PrimaryAttack_RA"), 0.35f, 0, 0.9f } }, C("PrimaryAttack_RA"), 0, 0.22f } } },
	};
	static const TArray<FMoveRow> None;
	const TArray<FMoveRow>* Found = All.Find(Hero);
	return Found ? *Found : None;
}
#undef C
