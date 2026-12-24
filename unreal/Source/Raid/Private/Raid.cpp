#include "GameDelegates.h"
#include "Looks.h"
#include "Misc/PackageName.h"
#include "Modules/ModuleManager.h"
#include "SpellFx.h"

/** Heroes and spells are looked up by name while the game runs, so nothing points at them. A packed game has to be told about them. */
class FRaid : public FDefaultGameModuleImpl
{
#if WITH_EDITOR
public:
	virtual void StartupModule() override { if (IsRunningCommandlet()) Packing = FGameDelegates::Get().GetModifyCookDelegate().AddStatic(&FRaid::Pack); }
	virtual void ShutdownModule() override { if (Packing.IsValid()) FGameDelegates::Get().GetModifyCookDelegate().Remove(Packing); }

private:
	static void Pack(TConstArrayView<const ITargetPlatform*>, TArray<FName>& Along, TArray<FName>&)
	{
		TArray<FSoftObjectPath> All = USpellFx::Files();
		auto Add = [&All](const TArray<FSoftObjectPath>& More) { for (const FSoftObjectPath& One : More) All.AddUnique(One); };
		for (const FName Part : EveryLook()) Add(LookFiles(Part));
		for (const TCHAR* Part : { TEXT("Dummy"), TEXT("Ice") }) Add(LookFiles(Part));
		for (const TCHAR* One : { TEXT("/Game/KiteDemo/Environments/Rocks/Medium_Boulder_001/Medium_Boulder_001"), TEXT("/Game/ParagonKwang/Characters/Heroes/Kwang/Animations/LevelStart"),
			TEXT("/Game/ParagonSevarog/FX/Particles/Abilities/SoulSiphon/FX/P_SoulSwirls"), TEXT("/Engine/BasicShapes/Sphere"), TEXT("/Engine/BasicShapes/Cylinder"), TEXT("/Engine/BasicShapes/Cone") }) All.AddUnique(FSoftObjectPath(One));
		int32 Missing = 0;
		for (const FSoftObjectPath& One : All)
			if (FPackageName::DoesPackageExist(One.GetLongPackageName())) Along.AddUnique(One.GetLongPackageFName());
			else Missing++;
		UE_LOG(LogTemp, Display, TEXT("LogRaid packs %d files of heroes and spells, %d are not there"), All.Num() - Missing, Missing);
	}

	FDelegateHandle Packing;
#endif
};

IMPLEMENT_PRIMARY_GAME_MODULE(FRaid, Raid, "Raid");
