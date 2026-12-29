#include "Backstage.h"

#include "Engine/AssetManager.h"
#include "Engine/GameInstance.h"
#include "Engine/Level.h"
#include "Engine/SkinnedAsset.h"
#include "Engine/StreamableManager.h"
#include "Engine/World.h"
#include "Looks.h"
#include "SpellFx.h"
#include "UObject/ReferencerFinder.h"
#include "UObject/UObjectGlobals.h"
#include "UObject/UObjectHash.h"

UBackstage* UBackstage::Of(const UObject* Any)
{
	const UWorld* World = Any ? Any->GetWorld() : nullptr;
	return World && World->GetGameInstance() ? World->GetGameInstance()->GetSubsystem<UBackstage>() : nullptr;
}

void UBackstage::Deinitialize()
{
	Known.Reset();
	Kept.Reset();
	Super::Deinitialize();
}

void UBackstage::Fetch(FName What, const TArray<FSoftObjectPath>& Files)
{
	if (!Known.Contains(What)) Known.Add(What, UAssetManager::GetStreamableManager().RequestAsyncLoad(Files, FStreamableDelegate(), FStreamableManager::DefaultAsyncLoadPriority));
}

bool UBackstage::Has(FName Part)
{
	if (!Known.Contains(Part)) Fetch(Part, LookFiles(Part));
	const TSharedPtr<FStreamableHandle>& Way = Known[Part];
	if (!Way) return true; // nothing to wait for
	if (!Way->HasLoadCompleted()) return false;
	TArray<UObject*> Brought;
	Way->GetLoadedAssets(Brought);
	for (const UObject* One : Brought) if (const USkinnedAsset* Mesh = Cast<USkinnedAsset>(One); Mesh && Mesh->IsCompiling()) return false; // whoever touches it now stands still until it is done
	return true;
}

void UBackstage::Expect(const FString& Boss) { for (const FName Part : PartsOf(Boss)) Has(Part); }

void UBackstage::Await(const TArray<FName>& Parts)
{
	for (const FName Part : Parts) Has(Part);
	for (const FName Part : Parts) if (const TSharedPtr<FStreamableHandle>& Way = Known[Part]) Way->WaitUntilComplete();
}

void UBackstage::ExpectFight()
{
	if (bPlace) return;
	Fetch(TEXT("spells"), USpellFx::Files());
	bPlace = bPlaceComing = true;
	LoadPackageAsync(TEXT("/Game/Raid/Arena"), FLoadPackageAsyncDelegate::CreateWeakLambda(this, [this](const FName&, UPackage* Package, EAsyncLoadingResult::Type)
	{
		bPlaceComing = false;
		if (Package) Keep(UWorld::FindWorldInPackage(Package));
	}));
}

bool UBackstage::IsIdle() const
{
	if (bPlaceComing) return false;
	for (const TPair<FName, TSharedPtr<FStreamableHandle>>& One : Known) if (One.Value && !One.Value->HasLoadCompleted()) return false;
	return true;
}

void UBackstage::Keep(const UWorld* Level)
{
	if (!Level || !Level->PersistentLevel) return;
	TArray<UObject*> Parts, Used;
	GetObjectsWithOuter(Level->PersistentLevel, Parts, EGetObjectsFlags::IncludeNestedObjects);
	for (UObject* Part : Parts)
	{
		Used.Reset();
		FReferenceFinder(Used, nullptr, false, true, false, false).FindReferences(Part);
		for (UObject* One : Used) if (One && One->IsAsset() && !One->IsA<UWorld>() && !One->IsIn(Level)) Kept.Add(One);
	}
}
