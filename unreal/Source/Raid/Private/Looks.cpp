#include "Looks.h"

#include "Animation/AnimSequenceBase.h"
#include "Engine/SkeletalMesh.h"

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
		const TCHAR* Prayer = nullptr;
	};

	const TArray<FHero>& Heroes()
	{
		static const TArray<FHero> All = {
			{ TEXT("Greystone"), {
					{ TEXT("Plain"), TEXT("Meshes/Greystone") }, { TEXT("Dragonlord"), TEXT("Skins/Dragonlord/Meshes/Greystone_Dragonlord") },
					{ TEXT("Novaborn"), TEXT("Skins/Novaborn/Meshes/Greystone_Novaborn") }, { TEXT("Tough"), TEXT("Skins/Tough/Meshes/Greystone_Tough") },
					{ TEXT("WhiteTiger"), TEXT("Skins/WhiteTiger/Meshes/Greystone_WhiteTiger") } },
				TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("Cast"), TEXT("Attack_RMB"), TEXT("Ability_E"), TEXT("HitReact_Front"), TEXT("Death"),
				{ TEXT("Attack_PrimaryA"), TEXT("Attack_PrimaryB"), TEXT("Attack_PrimaryC") }, 600 },
			{ TEXT("Gideon"), {
					{ TEXT("Plain"), TEXT("Meshes/Gideon") }, { TEXT("Inquisitor"), TEXT("Skins/Inquisitor/Meshes/Gideon_Inquisitor") },
					{ TEXT("Mephisto"), TEXT("Skins/Mephisto/Meshes/Gideon_Mephisto") }, { TEXT("Tough"), TEXT("Skins/Tough/Meshes/Gideon_Tough") },
					{ TEXT("Undertow"), TEXT("Skins/Undertow/Meshes/Gideon_Undertow") } },
				TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("BlackHole_Loop"), TEXT("Primary_Attack_A_Medium"), TEXT("Burden"), TEXT("HitReact_Front"), TEXT("Death_Fwd"),
				{ TEXT("Primary_Attack_A_Medium"), TEXT("Primary_Attack_B_Medium"), TEXT("Primary_Attack_C_Medium") }, 600, TEXT("Idle_Relaxed"), true, TEXT("Recall") },
			{ TEXT("Grux"), {
					{ TEXT("Plain"), TEXT("Meshes/Grux") }, { TEXT("Warchief"), TEXT("Skins/Tier_1/War_Chief/Meshes/GruxWarchief") },
					{ TEXT("Molten"), TEXT("Skins/Tier_2/Grux_Beetle_Molten/Meshes/GruxMolten") }, { TEXT("Red"), TEXT("Skins/Tier_2/Grux_Beetle_Red/Meshes/GruxBeetleRed") },
					{ TEXT("Qilin"), TEXT("Skins/Tier_2/Grux_Qilin/Meshes/GruxQilin") } },
				TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("Ultimate_Roar"), TEXT("Cast"), TEXT("DoublePain"), TEXT("HitReact_Front"), TEXT("Death_A"),
				{ TEXT("PrimaryAttack_LA"), TEXT("PrimaryAttack_RA"), TEXT("PrimaryAttack_LB"), TEXT("PrimaryAttack_RB") }, 600 },
		};
		return All;
	}

	/** Several entries means variety within the class. Classes share heroes until more of them move in. */
	const TMap<FString, TArray<const TCHAR*>>& Cast()
	{
		static const TMap<FString, TArray<const TCHAR*>> All = {
			{ TEXT("warden"), { TEXT("Greystone/Plain"), TEXT("Greystone/WhiteTiger") } }, { TEXT("graveknight"), { TEXT("Greystone/Dragonlord") } },
			{ TEXT("reaver"), { TEXT("Greystone/Tough") } }, { TEXT("shadowblade"), { TEXT("Greystone/Novaborn") } },
			{ TEXT("lightbringer"), { TEXT("Gideon/Inquisitor"), TEXT("Gideon/Plain") } },
			{ TEXT("pyromancer"), { TEXT("Gideon/Tough"), TEXT("Gideon/Mephisto") } },
			{ TEXT("morvane"), { TEXT("Grux/Molten") } }, { TEXT("brannoch"), { TEXT("Grux/Plain") } }, { TEXT("cinderling"), { TEXT("Grux/Molten") } },
			{ TEXT("ysolde"), { TEXT("Grux/Qilin") } }, { TEXT("gravemaw"), { TEXT("Grux/Warchief") } }, { TEXT("voltharax"), { TEXT("Grux/Red") } },
		};
		return All;
	}

	template <class T> T* Load(const FString& Path)
	{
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

FFighterLook LoadLook(FName Part)
{
	FFighterLook Look;
	FString Name, SkinName;
	Part.ToString().Split(TEXT("/"), &Name, &SkinName);
	const FHero* Hero = Heroes().FindByPredicate([&](const FHero& H) { return Name == H.Name; });
	const FSkin* Skin = Hero ? Hero->Skins.FindByPredicate([&](const FSkin& S) { return SkinName == S.Name; }) : nullptr;
	if (!Skin) { UE_LOGF(LogLooks, Error, "Nobody is called %ls", *Part.ToString()); return Look; }

	const FString Home = FString::Printf(TEXT("/Game/Paragon%ls/Characters/Heroes/%ls"), Hero->Name, Hero->Name);
	auto Move = [&](const TCHAR* Clip) { return Load<UAnimSequenceBase>(Home / TEXT("Animations") / Clip); };
	Look.Mesh = Load<USkeletalMesh>(Home / Skin->Mesh);
	Look.Idle = Move(Hero->Idle); Look.Run = Move(Hero->Run); Look.Cast = Move(Hero->Cast); Look.Release = Move(Hero->Release);
	Look.Slam = Move(Hero->Slam); Look.Flinch = Move(Hero->Flinch); Look.Death = Move(Hero->Death);
	for (const TCHAR* Swing : Hero->Swings) if (UAnimSequenceBase* Clip = Move(Swing)) Look.Swings.Add(Clip);
	if (Hero->Rest) Look.Rest = Move(Hero->Rest);
	Look.RunSpeed = Hero->RunSpeed;
	Look.bWeaves = Hero->bWeaves;
	if (Hero->Prayer) Look.Prayer = Move(Hero->Prayer);
	return Look;
}

TArray<FName> EveryLook()
{
	TArray<FName> All;
	for (const FHero& Hero : Heroes()) for (const FSkin& Skin : Hero.Skins) All.Add(*FString::Printf(TEXT("%ls/%ls"), Hero.Name, Skin.Name));
	return All;
}
