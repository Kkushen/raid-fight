#include "Looks.h"

#include "Animation/AnimSequenceBase.h"
#include "ChaosCloth/ChaosClothConfig.h"
#include "ClothingAsset.h"
#include "PhysicsEngine/PhysicsAsset.h"
#include "Engine/SkeletalMesh.h"
#include "Engine/StaticMesh.h"
#include "Materials/MaterialInterface.h"
#include "Moves.h"
#include "Particles/ParticleEmitter.h"
#include "Particles/ParticleLODLevel.h"
#include "Particles/ParticleSystem.h"

DEFINE_LOG_CATEGORY_STATIC(LogLooks, Log, All);

namespace
{
	struct FSkin { const TCHAR* Name; const TCHAR* Mesh; }; // the mesh from the folder of the hero

	/** A hero from Epic's free character packs. Animations are named without their folder. */
	struct FHero
	{
		const TCHAR* Name;
		TArray<FSkin> Skins;
		const TCHAR* Idle;
		const TCHAR* Run;
		const TCHAR* Cast;
		const TCHAR* Release;
		const TCHAR* Slam;
		const TCHAR* Flinch;
		const TCHAR* Death;
		TArray<const TCHAR*> Swings;
		float RunSpeed;
		const TCHAR* Rest = nullptr;
		bool bWeaves = false;
		FLinearColor Trail = FLinearColor(0, 0, 0, 0); // the light their blades leave behind
		TArray<const TCHAR*> Blades;
		const TCHAR* Launcher = nullptr;
		const TCHAR* Vanish = nullptr;  // the effect that takes them away, for those who cannot fall over
		float Scale = 1;
		const TCHAR* Spine = nullptr;
		bool bStiff = false;            // their cloth does not work in this engine
	};

	const TArray<FHero>& Heroes()
	{
		static const TArray<FHero> All = {
			{ TEXT("Greystone"), {
					{ TEXT("Plain"), TEXT("Meshes/Greystone") }, { TEXT("Dragonlord"), TEXT("Skins/Dragonlord/Meshes/Greystone_Dragonlord") },
					{ TEXT("Novaborn"), TEXT("Skins/Novaborn/Meshes/Greystone_Novaborn") }, { TEXT("Tough"), TEXT("Skins/Tough/Meshes/Greystone_Tough") },
					{ TEXT("WhiteTiger"), TEXT("Skins/WhiteTiger/Meshes/Greystone_WhiteTiger") } },
				TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("Cast"), TEXT("Attack_RMB"), TEXT("Ability_E"), TEXT("HitReact_Front"), TEXT("Death"),
				{ TEXT("Attack_PrimaryA"), TEXT("Attack_PrimaryB"), TEXT("Attack_PrimaryC") }, 600, nullptr, false,
				FLinearColor(1.f, 0.72f, 0.32f), { TEXT("FX_Sword_Bottom"), TEXT("FX_Sword_Top") } },
			{ TEXT("Gideon"), {
					{ TEXT("Plain"), TEXT("Meshes/Gideon") }, { TEXT("Inquisitor"), TEXT("Skins/Inquisitor/Meshes/Gideon_Inquisitor") },
					{ TEXT("Mephisto"), TEXT("Skins/Mephisto/Meshes/Gideon_Mephisto") }, { TEXT("Tough"), TEXT("Skins/Tough/Meshes/Gideon_Tough") },
					{ TEXT("Undertow"), TEXT("Skins/Undertow/Meshes/Gideon_Undertow") } },
				TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("BlackHole_Loop"), TEXT("Primary_Attack_A_Medium"), TEXT("Burden"), TEXT("HitReact_Front"), TEXT("Death_Fwd"),
				{ TEXT("Primary_Attack_A_Medium"), TEXT("Primary_Attack_B_Medium"), TEXT("Primary_Attack_C_Medium") }, 600, TEXT("Idle_Relaxed"), true },
			{ TEXT("Grux"), {
					{ TEXT("Plain"), TEXT("Meshes/Grux") }, { TEXT("Warchief"), TEXT("Skins/Tier_1/War_Chief/Meshes/GruxWarchief") },
					{ TEXT("Molten"), TEXT("Skins/Tier_2/Grux_Beetle_Molten/Meshes/GruxMolten") }, { TEXT("Red"), TEXT("Skins/Tier_2/Grux_Beetle_Red/Meshes/GruxBeetleRed") },
					{ TEXT("Qilin"), TEXT("Skins/Tier_2/Grux_Qilin/Meshes/GruxQilin") }, { TEXT("Chestplate"), TEXT("Skins/Tier_1_5/Chestplate/Meshes/GruxChestplate") } },
				TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("Ultimate_Roar"), TEXT("Cast"), TEXT("DoublePain"), TEXT("HitReact_Front"), TEXT("Death_A"),
				{ TEXT("PrimaryAttack_LA"), TEXT("PrimaryAttack_RA"), TEXT("PrimaryAttack_LB"), TEXT("PrimaryAttack_RB") }, 600, nullptr, false,
				FLinearColor(1.f, 0.36f, 0.1f), { TEXT("FX_Trail_R_01"), TEXT("FX_Trail_R_02"), TEXT("FX_Trail_L_01"), TEXT("FX_Trail_L_02") } },
			{ TEXT("Kallari"), {
					{ TEXT("Plain"), TEXT("Meshes/Kallari") }, { TEXT("DeathLotus"), TEXT("Skins/DeathLotus/Meshes/Kallari_DeathLotus") },
					{ TEXT("RedDeath"), TEXT("Skins/RedDeath/Meshes/Kallari_RedDeath") }, { TEXT("Rogue"), TEXT("Skins/Rogue/Meshes/Kallari_Rogue") },
					{ TEXT("Tough"), TEXT("Skins/Tough/Meshes/Kallari_Tough") }, { TEXT("Wasteland"), TEXT("Skins/Wasteland/Meshes/Kallari_Wasteland") } },
				TEXT("Idle_Combat_NonAdditive"), TEXT("Jog_Fwd"), TEXT("Cast"), TEXT("Attack01"), TEXT("Ability_Ultimate"), TEXT("HitReact_Front"), TEXT("Death_A"),
				{ TEXT("Attack_Melee_A"), TEXT("Attack_Melee_B"), TEXT("Attack_Melee_C") }, 600, TEXT("Idle"), false,
				FLinearColor(0.5f, 0.2f, 1.f), { TEXT("FX_Trail_R01"), TEXT("FX_Trail_R02"), TEXT("FX_Trail_L_01"), TEXT("FX_Trail_L_02") } },
			{ TEXT("Sparrow"), {
					{ TEXT("Plain"), TEXT("Meshes/Sparrow") }, { TEXT("AutumnFire"), TEXT("Skins/AutumnFire/Meshes/Sparrow_AutumnFire") },
					{ TEXT("Monarch"), TEXT("Skins/Monarch/Meshes/Sparrow_Monarch") }, { TEXT("Raven"), TEXT("Skins/Raven/Meshes/Sparrow_Raven") },
					{ TEXT("Rogue"), TEXT("Skins/Rogue/Meshes/Sparrow_Rogue") }, { TEXT("Tough"), TEXT("Skins/Tough/Meshes/Sparrow_Tough") },
					{ TEXT("Zechin"), TEXT("Skins/ZechinHuntress/Meshes/Sparrow_ZechinHuntress") } },
				TEXT("idle"), TEXT("Jog_Fwd"), TEXT("RMB_Drawback"), TEXT("RMB_Fire"), TEXT("R_Ability_Slow_Fire"), TEXT("HitReact_Fwd"), TEXT("Death_Fwd"),
				{ TEXT("Primary_Fire_Fast"), TEXT("Primary_Fire_Med") }, 600, TEXT("idle_relaxed"), false, FLinearColor(0, 0, 0, 0), {}, TEXT("Arrow") },
			{ TEXT("Fey"), {
					{ TEXT("Plain"), TEXT("Meshes/Fey_GDC") }, { TEXT("AutumnKeeper"), TEXT("Skins/AutumnKeeper/Meshes/Fey_AutumnKeeper") },
					{ TEXT("Frostbloom"), TEXT("Skins/Frostbloom/Meshes/Fey_Frostbloom") }, { TEXT("Nightshade"), TEXT("Skins/Nightshade/Meshes/Fey_Nightshade") },
					{ TEXT("Opaline"), TEXT("Skins/Opaline/Meshes/Fey_Opaline") } },
				TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("Cast"), TEXT("Ability_LMB_A_Medium"), TEXT("Ability_R"), TEXT("HitReact_Fwd"), TEXT("Death_Fwd"),
				{ TEXT("Ability_LMB_A_Medium"), TEXT("Ability_LMB_B_Medium") }, 600 },
			{ TEXT("Countess"), {
					{ TEXT("Plain"), TEXT("Meshes/SM_Countess") }, { TEXT("Carnivale"), TEXT("Skins/Tier1/Count_Carnivale/Meshes/SM_Countess_Carnivale") },
					{ TEXT("Gilded"), TEXT("Skins/Tier1/Count_Gold/Meshes/SM_CountessGilded") }, { TEXT("RedRevo"), TEXT("Skins/Tier1/Count_RedRevo/Meshes/SM_Countess_RedRevo") },
					{ TEXT("Shogun"), TEXT("Skins/Tier2/Shogun/Meshes/SM_Countess_Shogun") } },
				TEXT("Idle_Pose"), TEXT("Jog_Fwd_Combat"), TEXT("Cast"), TEXT("Ability_E"), TEXT("Ability_RMB"), TEXT("Hitreact_Fwd"), TEXT("Death"),
				{ TEXT("Primary_Attack_A_Normal"), TEXT("Primary_Attack_B_Normal"), TEXT("Primary_Attack_Normal") }, 600, TEXT("Idle_Relaxed"), false,
				FLinearColor(1.f, 0.14f, 0.22f), { TEXT("FX_WeaponBase_R"), TEXT("FX_WeaponTip_R"), TEXT("FX_WeaponBase_L"), TEXT("FX_WeaponTip_L") } },
			{ TEXT("Revenant"), {
					{ TEXT("Plain"), TEXT("Meshes/Revenant") }, { TEXT("FrostKing"), TEXT("Skins/FrostKing/Meshes/Revenant_FrostKing") },
					{ TEXT("RavenQuill"), TEXT("Skins/RavenQuill/Meshes/Revenant_RavenQuill") }, { TEXT("Chrono"), TEXT("Skins/ChronoBoss/Meshes/Revenant_ChronoBoss") } },
				TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("E_Targeting_Loop"), nullptr, TEXT("E_Ability"), TEXT("HitReact_Front"), TEXT("Death_Backward"),
				{ TEXT("Fire_Fast_Var_A"), TEXT("Primary_Fire_Med"), TEXT("Fire_Fast_Var_B") }, 600, TEXT("Idle_NonCombat_Loop"), false, FLinearColor(0, 0, 0, 0), {}, TEXT("gun_blade_top_l") },
			{ TEXT("Rampage"), {
					{ TEXT("Plain"), TEXT("Meshes/Rampage") }, { TEXT("Stone"), TEXT("Skins/Tier2/Elemental/Meshes/Rampage_Elemental") } },
				TEXT("Idle"), TEXT("Jog_Biped_Fwd"), TEXT("Ability_GroundSmash_Loop"), nullptr, TEXT("Ability_GroundSmash_End"), TEXT("HitReact_Front"), TEXT("Death_A"),
				{ TEXT("Attack_Melee_A"), TEXT("Attack_Biped_Melee_B"), TEXT("Attack_Melee_C"), TEXT("Attack_Biped_Melee_A"), TEXT("Attack_Melee_B"), TEXT("Attack_Biped_Melee_C") }, 600 },
			{ TEXT("Phase"), {
					{ TEXT("Plain"), TEXT("Meshes/Phase_GDC") }, { TEXT("Kitty"), TEXT("Skins/Tier_1_5/Kitty/Meshes/Phase_Kitty_GDC") }, { TEXT("Pandapack"), TEXT("Skins/Tier_1_5/Pandapack/Meshes/Phase_Pandapack_GDC") } },
				TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("R_Ability_Loop"), nullptr, TEXT("RMB_Pull"), TEXT("HitReact_Fwd"), TEXT("Death"),
				{ TEXT("Primary_Attack_A_Medium"), TEXT("Primary_Attack_B_Medium"), TEXT("Primary_Attack_C_Medium"), TEXT("Primary_Attack_D_Medium") }, 600 },
			{ TEXT("Sevarog"), {
					{ TEXT("Plain"), TEXT("Meshes/Sevarog") }, { TEXT("Chronos"), TEXT("Skins/Tier_1/Sevarog_Chronos/Meshes/SevarogChronos") }, { TEXT("Bloodred"), TEXT("Skins/Tier_1/Sevarog_Red/Meshes/SevarogBloodred") } },
				TEXT("Idle"), TEXT("Run_Fwd"), TEXT("Ultimate_Targeting_Loop"), nullptr, TEXT("Subjugation"), TEXT("Hitreact_Front"), TEXT("Death_front"),
				{ TEXT("Swing1_Slow"), TEXT("Swing2_Slow"), TEXT("Swing3_Slow") }, 600 },
			{ TEXT("Muriel"), {
					{ TEXT("Plain"), TEXT("Meshes/Muriel_GDC") }, { TEXT("Black"), TEXT("Skins/Tier_1/Muriel_Black/Meshes/MurielBlack") },
					{ TEXT("Amethyst"), TEXT("Skins/Tier_1/Muriel_Amethyst/Meshes/MurielAmethyst") }, { TEXT("Sepia"), TEXT("Skins/Tier_1/Muriel_sepia/Meshes/MurielSepia") } },
				TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("Cast"), nullptr, TEXT("ConsecratedGround_Cast"), TEXT("HitReact_Front"), nullptr,
				{ TEXT("Primary_Fire_A_Slow_V1"), TEXT("Primary_Fire_B_Slow_V1") }, 600, nullptr, false, FLinearColor(0, 0, 0, 0) },
			{ TEXT("Zinx"), {
					{ TEXT("Plain"), TEXT("Meshes/Zinx") }, { TEXT("BattleQueen"), TEXT("Skins/BattleQueen/Meshes/Zinx_BattleQueen") } },
				TEXT("Idle_Combat"), TEXT("Jog_Fwd"), TEXT("Cast"), nullptr, TEXT("Ability_Stun"), TEXT("HitReact_Fwd"), TEXT("Death_Front"),
				{ TEXT("Primary_Fire_Fast"), TEXT("Primary_Fire_Med") }, 600, TEXT("Idle") },
			{ TEXT("Yin"), {
					{ TEXT("Plain"), TEXT("Meshes/Yin") }, { TEXT("CryptGoddess"), TEXT("Skins/CryptGoddess/Meshes/Yin_CryptGoddess") }, { TEXT("WindGauntlet"), TEXT("Skins/WindGauntlet/Meshes/Yin_WindGauntlet") } },
				TEXT("Idle_Combat"), TEXT("Jog_Fwd_Combat"), TEXT("E_Ability_Intro"), TEXT("Primary_Attack_A_Slow"), TEXT("R_Ability"), TEXT("HitReact_Front"), TEXT("Death"),
				{ TEXT("Primary_Attack_A_Slow"), TEXT("Primary_Attack_B_Slow") }, 600, nullptr, false,
				FLinearColor(0.7f, 1.f, 0.62f), { TEXT("FX_MidWhip"), TEXT("FX_WhipEnd") }, TEXT("FX_WhipBase") },
			{ TEXT("Khaimera"), {
					{ TEXT("Plain"), TEXT("Meshes/Khaimera") }, { TEXT("GruxPelt"), TEXT("Skins/Tier2/GruxPelt/Meshes/Khaimera_GruxPelt") } },
				TEXT("Idle_NonAdditive"), TEXT("Jog_Fwd"), TEXT("Cast"), nullptr, TEXT("R_Ability"), TEXT("HitReact_Front"), TEXT("Death_A"),
				{ TEXT("Melee_A_Slow"), TEXT("Melee_B_Slow"), TEXT("Melee_C_Slow") }, 600, TEXT("HS_Idle_Relaxed_A"), false,
				FLinearColor(1.f, 0.42f, 0.2f), { TEXT("FX_Trail_R_01"), TEXT("FX_Trail_R_02"), TEXT("FX_Trail_L_01"), TEXT("FX_Trail_L_02") } },
			{ TEXT("Terra"), {
					{ TEXT("Plain"), TEXT("Meshes/Terra") }, { TEXT("GryphonKnight"), TEXT("Skins/GryphonKnight/Meshes/Terra_GryphonKnight") }, { TEXT("MountainForge"), TEXT("Skins/MountainForge/Meshes/Terra_MountainForge") } },
				TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("Cast"), nullptr, TEXT("E_ability"), TEXT("HitReact_Front"), TEXT("Death"),
				{ TEXT("Primary_Melee_A_slow"), TEXT("Primary_Melee_B_slow"), TEXT("Primary_Melee_C_slow"), TEXT("Primary_Melee_D_slow") }, 600, nullptr, false,
				FLinearColor(0.55f, 0.75f, 1.f), { TEXT("FX_Trail_R_01"), TEXT("FX_Trail_R_02") }, nullptr, nullptr, 1, nullptr, true },
			{ TEXT("Serath"), {
					{ TEXT("Plain"), TEXT("Meshes/Serath") }, { TEXT("Gold"), TEXT("Skins/Tier1/Serath_Gold/Meshes/SerathGold") }, { TEXT("Frost"), TEXT("Skins/Tier1/Serath_Frost/Meshes/SerathFrost") },
					{ TEXT("Valentine"), TEXT("Skins/Tier1/Serath_Val/Meshes/SerathValentine") }, { TEXT("Future"), TEXT("Skins/Tier1/Serath_Future/Meshes/Serath_Future") } },
				TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("Cast"), nullptr, TEXT("RMB_Land"), TEXT("HitReact_Front"), TEXT("Death_Fwd"),
				{ TEXT("Primary_Attack_A_Fast"), TEXT("Primary_Attack_B_Fast"), TEXT("Primary_Attack_C_Slow"), TEXT("Primary_Attack_D_Slow") }, 600, TEXT("Idle_Alt"), false,
				FLinearColor(1.f, 0.8f, 0.42f), { TEXT("Muzzle_01"), TEXT("Mace_head") } },
			{ TEXT("IggyScorch"), {
					{ TEXT("Plain"), TEXT("Meshes/IggyScorch") }, { TEXT("CharDemon"), TEXT("Skins/CharDemon/Meshes/IggyScorch_CharDemon") }, { TEXT("Fireball"), TEXT("Skins/Fireball/Meshes/IggyScorch_Fireball") },
					{ TEXT("MechaTerror"), TEXT("Skins/MechaTerror/Meshes/IggyScorch_MechaTerror") }, { TEXT("Phoenix"), TEXT("Skins/Phoenix/Meshes/IggyScorch_Phoenix") } },
				TEXT("IggyScorch_Idle_HS"), TEXT("Jog_Fwd"), TEXT("Q_Ability_Start"), nullptr, TEXT("E_Ability"), TEXT("IggyScorch_HitReact_Front"), TEXT("Death_Front"),
				{ TEXT("Primary_Med_Fire") }, 600, TEXT("IggyScorch_Idle_Relaxed_HS"), false, FLinearColor(0, 0, 0, 0), {}, TEXT("Muzzle_01") },
			{ TEXT("Kwang"), {
					{ TEXT("Plain"), TEXT("Meshes/Kwang_GDC") }, { TEXT("Sunrise"), TEXT("Meshes/KwangSunrise") }, { TEXT("Rosewood"), TEXT("Meshes/KwangRosewood") }, { TEXT("Albino"), TEXT("Meshes/KwangAlbino") },
					{ TEXT("Manbun"), TEXT("Skins/Tier2/Kwang_Manban/Meshes/KwangManbun") }, { TEXT("Frostwalker"), TEXT("Skins/Tier2/Kwang_Manbun_Zombie/Meshes/KwangFrostwalker") } },
				TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("Ability_RMB"), nullptr, TEXT("Ability_R"), TEXT("Hitreact_Fwd"), TEXT("Death_Bwd"),
				{ TEXT("PrimaryAttack_A_Slow"), TEXT("PrimaryAttack_B_Slow"), TEXT("PrimaryAttack_C_Slow"), TEXT("PrimaryAttack_D_Slow") }, 600, TEXT("Idle_TravelMode"), false,
				FLinearColor(0.35f, 0.65f, 1.f), { TEXT("FX_weapon_base"), TEXT("FX_weapon_tip") } },
			{ TEXT("Steel"), {
					{ TEXT("Plain"), TEXT("Meshes/Steel") }, { TEXT("Aegis"), TEXT("Skins/Aegis/Meshes/Steel_Aegis") }, { TEXT("BlackCarbon"), TEXT("Skins/BlackCarbon/Meshes/Steel_BlackCarbon") },
					{ TEXT("Cobalt"), TEXT("Skins/Cobalt/Meshes/Steel_Cobalt") }, { TEXT("Diesel"), TEXT("Skins/Diesel/Meshes/Steel_Diesel") }, { TEXT("Doomsday"), TEXT("Skins/Doomsday/Meshes/Steel_Doomsday") } },
				TEXT("Steel_Idle_Combat"), TEXT("Steel_Jog_Fwd_Combat"), TEXT("Cast"), nullptr, TEXT("Steel_Ability_GroundSmash_End"), TEXT("Steel_HitReact_Front"), TEXT("Steel_Death_A"),
				{ TEXT("Steel_Attack_Melee_A_Normal_V1"), TEXT("Steel_Attack_Melee_B_Normal_V1"), TEXT("Steel_Attack_Melee_C_Normal_V1") }, 600, TEXT("Steel_Idle") },
			{ TEXT("Aurora"), {
					{ TEXT("Plain"), TEXT("Meshes/Aurora") }, { TEXT("FrozenHearth"), TEXT("Skins/FrozenHearth/Meshes/Aurora_FrozenHearth") }, { TEXT("GlacialEmpress"), TEXT("Skins/GlacialEmpress/Meshes/Aurora_GlacialEmpress") },
					{ TEXT("MoonCrystal"), TEXT("Skins/MoonCrystal/Meshes/Aurora_MoonCrystal") }, { TEXT("SpringCeremony"), TEXT("Skins/SpringCeremony/Meshes/Aurora_SpringCeremony") } },
				TEXT("Idle"), TEXT("Jog_Fwd_Combat"), TEXT("Cast"), nullptr, TEXT("Ability_R_InPlace"), TEXT("HitReact_Front"), TEXT("Death"),
				{ TEXT("Primary_Attack_A"), TEXT("Primary_Attack_B"), TEXT("Primary_Attack_C") }, 600, nullptr, false,
				FLinearColor(0.3f, 0.72f, 1.f), { TEXT("Sword_Base"), TEXT("Sword_Tip") } },
			{ TEXT("Morigesh"), {
					{ TEXT("Plain"), TEXT("Meshes/Morigesh") }, { TEXT("DarkHeart"), TEXT("Skins/DarkHeart/Meshes/Morigesh_DarkHeart") },
					{ TEXT("NorthernMystic"), TEXT("Skins/NorthernMystic/Meshes/Morigesh_NorthernMystic") }, { TEXT("Antlers"), TEXT("Skins/NorthernMysticAntlers/Meshes/Morigesh_NorthernMysticAntlers") } },
				TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("Ability_Q_Targeting"), nullptr, TEXT("Ability_RMB"), TEXT("HitReact_Front"), TEXT("Death"),
				{ TEXT("PrimaryAttack_A_Slow"), TEXT("PrimaryAttack_B_Slow"), TEXT("PrimaryAttack_C_Slow") }, 600, nullptr, false, FLinearColor(0, 0, 0, 0), {}, TEXT("Muzzle_01") },
			{ TEXT("Narbash"), {
					{ TEXT("Plain"), TEXT("Meshes/Narbash") }, { TEXT("TribalVibe"), TEXT("Skins/TribalVibe/Meshes/Narbash_TribalVibe") }, { TEXT("GingerJamz"), TEXT("Skins/GingerJamz/Meshes/Narbash_GingerJamz") } },
				TEXT("Idle_combat"), TEXT("Jog_Fwd"), TEXT("E_ability_loop"), nullptr, TEXT("R_Ability_End"), TEXT("HitReact_Front"), TEXT("Death_Fwd"),
				{ TEXT("Primary_Swing1_Medium"), TEXT("Primary_Swing2_Medium"), TEXT("Primary_Swing3_Medium") }, 600, TEXT("Idle_relaxed"), false,
				FLinearColor(0.15f, 0.5f, 1.f), { TEXT("FX_Weapon_R_Base"), TEXT("FX_Weapon_R_Tip"), TEXT("FX_Weapon_L_Base"), TEXT("FX_Weapon_L_Tip") } },
			// Shinbi's spirit wolf. It has no clip for standing, see UFighterAnim
			{ TEXT("Shinbi"), { { TEXT("Wolf"), TEXT("Shinbi_Wolf/Meshes/Shinbi_Wolf") } },
				nullptr, TEXT("Shinbi_Wolf/Animations/Temp_Wolf_Run"), TEXT("Shinbi_Wolf/Animations/Wolf_ScreenSelect_A"), nullptr, nullptr, nullptr, nullptr,
				{}, 420, nullptr, false, FLinearColor(0, 0, 0, 0), {}, nullptr, TEXT("wolf_gone"), 1.35f, TEXT("j_spine") },
		};
		return All;
	}

	/** The first is how the class looks. The others are for a second and third raider of it. */
	const TMap<FString, TArray<const TCHAR*>>& Cast()
	{
		static const TMap<FString, TArray<const TCHAR*>> All = {
			{ TEXT("dawnguard"), { TEXT("Greystone/Tough"), TEXT("Greystone/WhiteTiger"), TEXT("Greystone/Plain") } },
			{ TEXT("wildkeeper"), { TEXT("Fey/Plain"), TEXT("Fey/AutumnKeeper"), TEXT("Fey/Opaline") } },
			{ TEXT("shadowblade"), { TEXT("Kallari/Rogue"), TEXT("Kallari/Tough"), TEXT("Kallari/Plain") } },
			{ TEXT("pyromancer"), { TEXT("Gideon/Tough"), TEXT("Gideon/Mephisto"), TEXT("Gideon/Inquisitor") } },
			{ TEXT("ranger"), { TEXT("Sparrow/Rogue"), TEXT("Sparrow/Zechin"), TEXT("Sparrow/AutumnFire"), TEXT("Sparrow/Raven") } },
			{ TEXT("nightfang"), { TEXT("Countess/Plain"), TEXT("Countess/RedRevo"), TEXT("Countess/Shogun"), TEXT("Countess/Gilded") } },
			{ TEXT("lightbringer"), { TEXT("Yin/Plain"), TEXT("Yin/WindGauntlet"), TEXT("Yin/CryptGoddess") } },
			{ TEXT("reaver"), { TEXT("Khaimera/Plain"), TEXT("Khaimera/GruxPelt") } },
			{ TEXT("revenant"), { TEXT("Revenant/RavenQuill"), TEXT("Revenant/Plain"), TEXT("Revenant/Chrono") } },
			{ TEXT("tinker"), { TEXT("IggyScorch/Plain"), TEXT("IggyScorch/MechaTerror"), TEXT("IggyScorch/CharDemon"), TEXT("IggyScorch/Phoenix") } },
			{ TEXT("warden"), { TEXT("Terra/GryphonKnight"), TEXT("Terra/MountainForge"), TEXT("Terra/Plain") } },
			{ TEXT("sunwing"), { TEXT("Serath/Plain"), TEXT("Serath/Gold"), TEXT("Serath/Frost"), TEXT("Serath/Future"), TEXT("Serath/Valentine") } },
			{ TEXT("stormkeeper"), { TEXT("Kwang/Sunrise"), TEXT("Kwang/Manbun"), TEXT("Kwang/Rosewood"), TEXT("Kwang/Plain") } },
			{ TEXT("painbearer"), { TEXT("Steel/Aegis"), TEXT("Steel/Cobalt"), TEXT("Steel/BlackCarbon"), TEXT("Steel/Diesel") } },
			{ TEXT("tidecaller"), { TEXT("Narbash/Plain"), TEXT("Narbash/TribalVibe") } },
			{ TEXT("frostweaver"), { TEXT("Aurora/Plain"), TEXT("Aurora/GlacialEmpress"), TEXT("Aurora/MoonCrystal"), TEXT("Aurora/FrozenHearth") } },
			{ TEXT("hexweaver"), { TEXT("Morigesh/Plain"), TEXT("Morigesh/DarkHeart"), TEXT("Morigesh/NorthernMystic"), TEXT("Morigesh/Antlers") } },
			{ TEXT("dummy"), { TEXT("Dummy") } },
			{ TEXT("morvane"), { TEXT("Grux/Molten") } }, { TEXT("brannoch"), { TEXT("Grux/Plain") } }, { TEXT("cinderling"), { TEXT("Grux/Molten") } },
			{ TEXT("ysolde"), { TEXT("Grux/Qilin") } }, { TEXT("gravemaw"), { TEXT("Grux/Warchief") } }, { TEXT("voltharax"), { TEXT("Grux/Red") } },
			{ TEXT("gorrum"), { TEXT("Rampage/Stone") } },
			{ TEXT("nettle"), { TEXT("Zinx/BattleQueen") } },
			{ TEXT("ordane"), { TEXT("Muriel/Black") } }, { TEXT("osric"), { TEXT("Sevarog/Plain") } }, { TEXT("lisbeth"), { TEXT("Phase/Plain") } }, { TEXT("dorn"), { TEXT("Grux/Chestplate") } }, { TEXT("krag"), { TEXT("Grux/Warchief") } }, { TEXT("brothers"), { TEXT("Grux/Chestplate") } }, { TEXT("halvard"), { TEXT("Revenant/FrostKing") } }, { TEXT("coffin"), { TEXT("Ice") } },
			{ TEXT("edric"), { TEXT("Kwang/Frostwalker") } }, { TEXT("drowned"), { TEXT("Kwang/Albino") } },
			{ TEXT("ashka"), { TEXT("Shinbi/Wolf") } }, { TEXT("pup"), { TEXT("Shinbi/Wolf") } },
		};
		return All;
	}

	TArray<FSoftObjectPath>* Files = nullptr; // instead of loading, write down what would be loaded

	template <class T> T* Load(const FString& Path)
	{
		if (Files) { Files->AddUnique(FSoftObjectPath(Path + TEXT(".") + FPaths::GetBaseFilename(Path))); return nullptr; }
		T* Found = LoadObject<T>(nullptr, *FString::Printf(TEXT("%ls.%ls"), *Path, *FPaths::GetBaseFilename(Path)), nullptr, LOAD_NoWarn | LOAD_Quiet);
		if (!Found) UE_LOGF(LogLooks, Warning, "Missing: %ls", *Path);
		return Found;
	}
}

FName CastFor(const FString& Kind, int32 Role, int32 Pick)
{
	if (const TArray<const TCHAR*>* Parts = Cast().Find(Kind)) return (*Parts)[Pick % Parts->Num()];
	if (Role >= 100) return TEXT("Grux/Plain");
	if (Role == 0 || Role == 2) return TEXT("Greystone/Plain");
	static const TCHAR* Casters[] = { TEXT("Gideon/Plain"), TEXT("Gideon/Mephisto"), TEXT("Gideon/Undertow"), TEXT("Gideon/Tough"), TEXT("Gideon/Inquisitor") };
	return Casters[Pick % UE_ARRAY_COUNT(Casters)];
}

int32 LooksOf(const FString& Kind)
{
	const TArray<const TCHAR*>* Parts = Cast().Find(Kind);
	return Parts ? Parts->Num() : 1;
}

/** This cape came with a material that does not work. The one from the plain outfit fits it. */
static void MendCape(USkeletalMesh* Mesh)
{
	UMaterialInterface* Good = Load<UMaterialInterface>(TEXT("/Game/ParagonZinx/Characters/Heroes/Zinx/Materials/MI_Zinx_Cape"));
	if (!Good) return;
	TArray<FSkeletalMaterial> All = Mesh->GetMaterials();
	for (FSkeletalMaterial& One : All) if (One.MaterialSlotName == TEXT("M03_CapeCloth")) One.MaterialInterface = Good;
	Mesh->SetMaterials(All);
}

/**
 * The capes came without a body to rest on and swing far too easily. This gives them the body from another outfit
 * of the same hero, and a pull back to where the animation has them, so they follow and never stand up. It has to happen before anybody wears them.
 */
static void CalmCloth(USkeletalMesh* Mesh, const TCHAR* Body, float Heavy)
{
	if (!Mesh) return;
	FString Other;
	if (FParse::Value(FCommandLine::Get(), TEXT("-ClothBody="), Other)) Body = Other == TEXT("none") ? nullptr : *Other;
	UPhysicsAsset* Solid = Body ? Load<UPhysicsAsset>(Body) : nullptr;
	for (const TObjectPtr<UClothingAssetBase>& One : Mesh->GetMeshClothingAssets())
	{
		UClothingAssetCommon* Cloth = Cast<UClothingAssetCommon>(One);
		UChaosClothConfig* Config = Cloth ? Cloth->GetClothConfig<UChaosClothConfig>() : nullptr;
		if (!Config) continue;
		if (FParse::Param(FCommandLine::Get(), TEXT("ClothSays")))
			for (const FClothLODDataCommon& Lod : Cloth->LodData)
				UE_LOGF(LogLooks, Display, "%ls %ls: %d points, max distance %d, backstop %d, body %ls, damping %.2f, speed %.2f", *Mesh->GetName(), *Cloth->GetName(),
					Lod.PhysicalMeshData.Vertices.Num(), Lod.PhysicalMeshData.GetWeightMap(EWeightMapTargetCommon::MaxDistance).Values.Num(), Lod.PhysicalMeshData.GetWeightMap(EWeightMapTargetCommon::BackstopDistance).Values.Num(),
					Cloth->PhysicsAsset ? *Cloth->PhysicsAsset->GetName() : TEXT("none"), Config->DampingCoefficient, Config->LinearVelocityScale.X);
		if (FParse::Param(FCommandLine::Get(), TEXT("ClothOld"))) continue;
		if (!Cloth->PhysicsAsset) Cloth->PhysicsAsset = Solid;
		auto Try = [](const TCHAR* Name, float Usual) { FParse::Value(FCommandLine::Get(), Name, Usual); return Usual; };
		Config->CollisionThickness = 1.5f;
		Config->GravityScale = Try(TEXT("-ClothGrav="), Heavy);
		Config->AnimDriveStiffness.Low = Try(TEXT("-ClothAnim="), 0.35f);
		Config->AnimDriveStiffness.High = Config->AnimDriveStiffness.Low;
		Config->FrictionCoefficient = 0.2f;
		Config->DampingCoefficient = Try(TEXT("-ClothDamp="), 0.15f);
		Config->LocalDampingCoefficient = Try(TEXT("-ClothLocal="), 0);
		Config->LinearVelocityScale = FVector(Try(TEXT("-ClothSpeed="), 0.3f));
		Config->AngularVelocityScale = Try(TEXT("-ClothSpin="), 0.3f);
		if (UChaosClothSharedSimConfig* Shared = Cloth->GetClothConfig<UChaosClothSharedSimConfig>())
		{
			Shared->IterationCount = 2;
			Shared->SubdivisionCount = 2;
		}
	}
}

TArray<FSoftObjectPath> LookFiles(FName Part, bool bFace)
{
	TArray<FSoftObjectPath> All;
	Files = &All;
	LoadLook(Part, bFace);
	Files = nullptr;
	return All;
}

TArray<FName> PartsOf(const FString& Boss)
{
	static const TMap<FString, TArray<const TCHAR*>> Helpers = {
		{ TEXT("ashka"), { TEXT("pup") } }, { TEXT("brothers"), { TEXT("krag"), TEXT("dorn") } }, { TEXT("edric"), { TEXT("drowned") } }, { TEXT("halvard"), { TEXT("coffin") } },
		{ TEXT("morvane"), { TEXT("cinderling") } }, { TEXT("gravemaw"), { TEXT("boneling"), TEXT("gravecaller") } } };
	TArray<FName> All = { CastFor(Boss, 100, 0) };
	if (const TArray<const TCHAR*>* Known = Helpers.Find(Boss)) for (const TCHAR* One : *Known) All.AddUnique(CastFor(One, 100, 0));
	return All;
}

FFighterLook LoadLook(FName Part, bool bFace)
{
	FFighterLook Look;
	Look.Part = Part;
	FString Name, SkinName;
	// Hero:Mesh:Idle shows a hero nobody plays yet
	TArray<FString> Bits;
	if (Part == TEXT("Ice"))
	{
		Look.Block = Load<UStaticMesh>(TEXT("/Game/ParagonAurora/FX/Meshes/Aurora/SM_Aurora_Sculpture_StarterChunked"));
		Look.Stuff = Load<UMaterialInterface>(TEXT("/Game/Raid/M_Ice"));
		Look.Vanish = TEXT("ice_breaks");
		return Look;
	}
	if (Part == TEXT("Dummy"))
	{
		const FString Place = TEXT("/Game/ParagonMinions/Characters/Minions/Down_Minions");
		Look.Mesh = Load<USkeletalMesh>(Place / TEXT("Meshes/Minion_Lane_Super_Core_Dawn"));
		Look.Idle = Load<UAnimSequenceBase>(Place / TEXT("Animations/Super/Idle"));
		Look.Flinch = Load<UAnimSequenceBase>(Place / TEXT("Animations/Super/Hit_React_Front"));
		return Look;
	}
	if (Part.ToString().ParseIntoArray(Bits, TEXT(":")) == 3)
	{
		const FString Place = FString::Printf(TEXT("/Game/Paragon%ls/Characters/Heroes/%ls"), *Bits[0], *Bits[0]);
		Look.Mesh = Load<USkeletalMesh>(Place / Bits[1]);
		Look.Idle = Load<UAnimSequenceBase>(Bits[2].Contains(TEXT("/")) ? Place / Bits[2] : Place / TEXT("Animations") / Bits[2]);
		return Look;
	}
	Part.ToString().Split(TEXT("/"), &Name, &SkinName);
	const FHero* Hero = Heroes().FindByPredicate([&](const FHero& H) { return Name == H.Name; });
	const FSkin* Skin = Hero ? Hero->Skins.FindByPredicate([&](const FSkin& S) { return SkinName == S.Name; }) : nullptr;
	if (!Skin) { UE_LOGF(LogLooks, Error, "Nobody is called %ls", *Part.ToString()); return Look; }

	const FString Home = FString::Printf(TEXT("/Game/Paragon%ls/Characters/Heroes/%ls"), Hero->Name, Hero->Name);
	auto Move = [&](const TCHAR* Clip) { return !Clip ? nullptr : Load<UAnimSequenceBase>(FCString::Strchr(Clip, TEXT('/')) ? Home / Clip : Home / TEXT("Animations") / Clip); };
	Look.Mesh = Load<USkeletalMesh>(Home / Skin->Mesh);
	if (Look.Mesh && SkinName == TEXT("BattleQueen")) MendCape(Look.Mesh);
	if (Name == TEXT("Phase")) { Look.Stuff = Load<UMaterialInterface>(TEXT("/Game/Raid/M_Ghost")); Look.Hovers = 24; }
	Look.bSinks = SkinName == TEXT("BattleQueen"); // her clip for dying ends before she lies on the ground
	Look.bClimbs = SkinName == TEXT("Albino");     // the drowned, out of the ice
	if (SkinName == TEXT("Frostwalker") && !bFace)
	{
		Look.Weapon = TEXT("M16_Weapon");
		Look.BareIdle = Move(TEXT("Ability_Q_SwordInWorld_Pose"));
	}
	CalmCloth(Look.Mesh, Name == TEXT("Kallari") ? TEXT("/Game/ParagonKallari/Characters/Heroes/Kallari/Meshes/Kallari_Physics") : Name == TEXT("Sparrow") ? TEXT("/Game/ParagonSparrow/Characters/Heroes/Sparrow/Skins/Tough/Meshes/ToughPhysicsAsset") : nullptr, Name == TEXT("Kallari") ? 8 : 1.5f); // she fights bent over, so hers has to fall harder
	if (bFace)
	{
		Look.Idle = Move(Hero->Idle);
		if (Hero->Rest) Look.Rest = Move(Hero->Rest);
		Look.Scale = Hero->Scale;
		Look.bStiff = Hero->bStiff;
		if (Hero->Spine) Look.Spine = Hero->Spine;
		return Look;
	}
	Look.Idle = Move(Hero->Idle); Look.Run = Move(Hero->Run); Look.Cast = Move(Hero->Cast); Look.Release = Move(Hero->Release);
	Look.Slam = Move(Hero->Slam); Look.Flinch = Move(Hero->Flinch); Look.Death = Move(Hero->Death);
	for (const TCHAR* Swing : Hero->Swings) if (UAnimSequenceBase* Clip = Move(Swing)) Look.Swings.Add(Clip);
	if (Hero->Rest) Look.Rest = Move(Hero->Rest);
	Look.RunSpeed = Hero->RunSpeed;
	Look.bWeaves = Hero->bWeaves;
	Look.Scale = Hero->Scale;
	Look.bStiff = Hero->bStiff;
	if (Hero->Vanish) Look.Vanish = Hero->Vanish;
	if (Hero->Spine) Look.Spine = Hero->Spine;
	const FString Sparks = FString::Printf(TEXT("/Game/Paragon%ls/FX/Particles"), Hero->Name);
	Look.Trail = Hero->Trail;
	for (const TCHAR* Blade : Hero->Blades) Look.Blades.Add(Blade);
	if (Hero->Launcher) Look.Launcher = Hero->Launcher;
	for (const FMoveRow& Row : MovesOf(Hero->Name))
	{
		FFighterMove& One = Look.Moves.Add(Row.Spell);
		if (Row.Charge) One.Charge = Move(Row.Charge);
		One.From = Row.From; One.To = Row.To;
		for (const FBlow& Blow : Row.Blows)
			if (UAnimSequenceBase* Clip = Move(Blow.Clip)) { One.Blows.Add(Clip); One.Hits.Add(Blow.Hit); One.Untils.Add(Blow.Until); One.Rates.Add(Blow.Rate); }
	}
	return Look;
}

TArray<FName> RaiderLooks()
{
	TArray<FName> All;
	for (const auto& One : Cast())
	{
		if (One.Key == TEXT("dummy")) break; // from here on nobody is on our side
		for (const TCHAR* Part : One.Value) All.AddUnique(Part);
	}
	return All;
}

TArray<FName> EveryLook()
{
	TArray<FName> All;
	for (const FHero& Hero : Heroes()) for (const FSkin& Skin : Hero.Skins) All.Add(*FString::Printf(TEXT("%ls/%ls"), Hero.Name, Skin.Name));
	return All;
}
