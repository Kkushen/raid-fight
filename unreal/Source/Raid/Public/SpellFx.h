#pragma once

#include "CoreMinimal.h"
#include "Subsystems/WorldSubsystem.h"
#include "SpellFx.generated.h"

class UParticleSystem;
class UParticleSystemComponent;
class USceneComponent;

/** What a spell looks like. Empty parts are simply not shown. */
USTRUCT()
struct FSpellLook
{
	GENERATED_BODY()

	UPROPERTY(Transient) TObjectPtr<UParticleSystem> Hands;   // while casting
	UPROPERTY(Transient) TObjectPtr<UParticleSystem> Missile;
	UPROPERTY(Transient) TObjectPtr<UParticleSystem> Hit;
	UPROPERTY(Transient) TObjectPtr<UParticleSystem> Blast;   // something hits the ground
};

/** A missile on its way. It follows its target. */
USTRUCT()
struct FSpellFlight
{
	GENERATED_BODY()

	UPROPERTY(Transient) TObjectPtr<UParticleSystemComponent> Missile;
	UPROPERTY(Transient) TWeakObjectPtr<const AActor> Target;
	FVector From = FVector::ZeroVector, To = FVector::ZeroVector;
	float Gone = 0, Takes = 0.4f;
	int32 School = 0;
};

/** Every spell effect goes through here, so the particle system behind it can change without touching the fight. */
UCLASS()
class RAID_API USpellFx : public UTickableWorldSubsystem
{
	GENERATED_BODY()

public:
	virtual void OnWorldBeginPlay(UWorld& World) override;
	virtual void Tick(float Seconds) override;
	virtual TStatId GetStatId() const override { RETURN_QUICK_DECLARE_CYCLE_STAT(USpellFx, STATGROUP_Tickables); }
	virtual bool DoesSupportWorldType(const EWorldType::Type Type) const override { return Type == EWorldType::Game || Type == EWorldType::PIE; }

	UParticleSystemComponent* Glow(int32 School, USceneComponent* On, FName Bone);
	void Shoot(int32 School, const FVector& From, const AActor* Target, float Takes);
	void Hit(int32 School, const FVector& Where, float Size = 1);
	void Blast(int32 School, const FVector& Where, float Size = 1);

private:
	void Burst(UParticleSystem* What, const FVector& Where, float Size);

	UPROPERTY(Transient) TArray<FSpellLook> Schools;
	UPROPERTY(Transient) TArray<FSpellFlight> Flights;
	int32 Bursts = 0;   // this frame
};
