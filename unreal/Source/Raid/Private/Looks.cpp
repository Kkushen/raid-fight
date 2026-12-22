#include "Looks.h"

#include "Animation/AnimSequenceBase.h"
#include "Engine/SkeletalMesh.h"

DEFINE_LOG_CATEGORY_STATIC(LogLooks, Log, All);

namespace
{
	/** Animations are named without their folder. Empty means the hero has none. */
	struct FHero
	{
		const TCHAR* Name;
		const TCHAR* Mesh;
		const TCHAR* Idle;
		const TCHAR* Run;
		const TCHAR* Cast;
		const TCHAR* Release;
		const TCHAR* Slam;
		const TCHAR* Flinch;
		const TCHAR* Death;
		TArray<const TCHAR*> Swings;
		float RunSpeed;
	};

	const TArray<FHero>& Heroes()
	{
		static const TArray<FHero> All = {
			{ TEXT("Greystone"), TEXT("Greystone"), TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("Cast"), TEXT("Ability_Q"), TEXT("Ability_R"), TEXT("HitReact_Front"), TEXT("Death_A"),
				{ TEXT("PrimaryAttack_A"), TEXT("PrimaryAttack_B"), TEXT("PrimaryAttack_C") }, 600 },
			{ TEXT("Gideon"), TEXT("Gideon"), TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("Cast"), TEXT("Primary_Attack_A"), TEXT("Ultimate"), TEXT("HitReact_Front"), TEXT("Death_A"),
				{ TEXT("Primary_Attack_A"), TEXT("Primary_Attack_B") }, 600 },
			{ TEXT("Grux"), TEXT("Grux"), TEXT("Idle"), TEXT("Jog_Fwd"), TEXT("Cast"), TEXT("Ability_Q"), TEXT("Ability_R"), TEXT("HitReact_Front"), TEXT("Death_A"),
				{ TEXT("PrimaryAttack_LA"), TEXT("PrimaryAttack_RA") }, 600 },
		};
		return All;
	}

	template <class T> T* Load(const FString& Folder, const TCHAR* Name)
	{
		if (!Name || !*Name) return nullptr;
		T* Found = LoadObject<T>(nullptr, *FString::Printf(TEXT("%ls/%ls.%ls"), *Folder, Name, Name), nullptr, LOAD_NoWarn | LOAD_Quiet);
		if (!Found) UE_LOGF(LogLooks, Warning, "Missing: %ls/%ls", *Folder, Name);
		return Found;
	}
}

FName HeroFor(const FString& Kind, int32 Role)
{
	if (Role >= 100) return TEXT("Grux");
	return Role == 0 || Role == 2 ? TEXT("Greystone") : TEXT("Gideon");
}

FFighterLook LoadLook(FName Hero)
{
	FFighterLook Look;
	const FHero* From = Heroes().FindByPredicate([&](const FHero& H) { return Hero == H.Name; });
	if (!From) { UE_LOGF(LogLooks, Error, "Nobody is called %ls", *Hero.ToString()); return Look; }
	const FString Home = FString::Printf(TEXT("/Game/Paragon%ls/Characters/Heroes/%ls"), From->Name, From->Name);
	const FString Moves = Home / TEXT("Animations");
	Look.Mesh = Load<USkeletalMesh>(Home / TEXT("Meshes"), From->Mesh);
	Look.Idle = Load<UAnimSequenceBase>(Moves, From->Idle);
	Look.Run = Load<UAnimSequenceBase>(Moves, From->Run);
	Look.Cast = Load<UAnimSequenceBase>(Moves, From->Cast);
	Look.Release = Load<UAnimSequenceBase>(Moves, From->Release);
	Look.Slam = Load<UAnimSequenceBase>(Moves, From->Slam);
	Look.Flinch = Load<UAnimSequenceBase>(Moves, From->Flinch);
	Look.Death = Load<UAnimSequenceBase>(Moves, From->Death);
	for (const TCHAR* Swing : From->Swings) if (UAnimSequenceBase* Clip = Load<UAnimSequenceBase>(Moves, Swing)) Look.Swings.Add(Clip);
	Look.RunSpeed = From->RunSpeed;
	return Look;
}
