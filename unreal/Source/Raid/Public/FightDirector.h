#pragma once

#include "CoreMinimal.h"
#include "Fighter.h"
#include "GameFramework/Actor.h"
#include "FightDirector.generated.h"

class ADecalActor;
class FRules;
class UMaterialInstanceDynamic;
class UMaterialInterface;

/** A marked area on the ground. */
USTRUCT()
struct FZoneMark
{
	GENERATED_BODY()

	UPROPERTY(Transient) TObjectPtr<ADecalActor> Decal;
	UPROPERTY(Transient) TObjectPtr<UMaterialInstanceDynamic> Paint;
	bool bSeen = false;
};

/**
 * Runs one fight: steps the rules twenty times a second and shows what they decide.
 * It never decides anything itself. Rules count in metres, the world in centimetres.
 */
UCLASS()
class RAID_API AFightDirector : public AActor
{
	GENERATED_BODY()

public:
	AFightDirector();
	virtual void Tick(float Seconds) override;

	bool Begin(const FString& Boss, int32 Size, int32 Seed, float StartAt);

	const FRules* Rules() const { return Fight.Get(); }
	const AFighter* Boss() const;
	/** The middle of everybody still standing. */
	float Now() const;
	/** What happened last, for finding out what a slow frame was busy with. */
	FString Recent() const { return FString::Join(Lately, TEXT(" ")); }
	FVector Middle(float* Reach = nullptr) const;
	int32 RaidSize() const { return Raiders; }

protected:
	virtual void EndPlay(const EEndPlayReason::Type Reason) override;

private:
	void Step(bool bQuiet);
	void PlaceAll(bool bSnap);
	void MarkZones();
	AFighter* Find(int32 Id) const;
	AFighter* Bring(int32 Index);
	const FFighterLook& LookFor(FName Part);

	TSharedPtr<FRules> Fight;
	UPROPERTY(Transient) TMap<int32, TObjectPtr<AFighter>> Fighters;
	UPROPERTY(Transient) TMap<int32, FZoneMark> Zones;
	UPROPERTY(Transient) TMap<FName, FFighterLook> Looks;
	UPROPERTY(Transient) TObjectPtr<UMaterialInterface> ZonePaint;
	int32 Raiders = 0, BossId = 0;
	float Waiting = 0;

	TArray<FString> Lately;
};
