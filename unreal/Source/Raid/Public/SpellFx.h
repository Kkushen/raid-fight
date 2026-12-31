#pragma once

#include "CoreMinimal.h"
#include "Subsystems/WorldSubsystem.h"
#include "SpellFx.generated.h"

class AFighter;
class UDecalComponent;
class UMaterialInstanceDynamic;
class UMaterialInterface;
class UFXSystemAsset;
class UFXSystemComponent;
class UInstancedStaticMeshComponent;
class UParticleSystem;
class UParticleSystemComponent;
class USceneComponent;
class USkeletalMeshComponent;
class UStaticMesh;
class UStaticMeshComponent;

/** The colours of an effect that can be changed, with what they were. */
struct FSpellDyes { TArray<TPair<FName, FLinearColor>> All; };

/** What a school of magic looks like, for spells without art of their own. Empty parts are simply not shown. */
USTRUCT()
struct FSpellLook
{
	GENERATED_BODY()

	UPROPERTY(Transient) TObjectPtr<UParticleSystem> Hands;   // while casting
	UPROPERTY(Transient) TObjectPtr<UParticleSystem> Missile;
	UPROPERTY(Transient) TObjectPtr<UParticleSystem> Hit;
	UPROPERTY(Transient) TObjectPtr<UParticleSystem> Blast;   // something hits the ground
};

/** A mesh of light. Used again and again, because spells come and go all the time. */
USTRUCT()
struct FSpellGlow
{
	GENERATED_BODY()

	UPROPERTY(Transient) TObjectPtr<UStaticMeshComponent> Mesh;
	UPROPERTY(Transient) TObjectPtr<UMaterialInstanceDynamic> Paint;
};

/** A missile on its way. It follows its target. */
USTRUCT()
struct FSpellFlight
{
	GENERATED_BODY()

	UPROPERTY(Transient) TObjectPtr<UFXSystemComponent> Missile;
	UPROPERTY(Transient) FSpellGlow Body;
	UPROPERTY(Transient) TObjectPtr<UStaticMeshComponent> Shaft;
	UPROPERTY(Transient) FSpellGlow Tail;
	UPROPERTY(Transient) TWeakObjectPtr<const AActor> Target;
	FVector From = FVector::ZeroVector, To = FVector::ZeroVector;
	FName Spell;
	float Gone = 0, Takes = 0.4f;
	float Waits = 0;      // it stays in the hand until the arm has swung
	UPROPERTY(Transient) TWeakObjectPtr<const AFighter> By;
	int32 School = 0;
};

/** An effect of the new kind goes on for as long as it is let. */
USTRUCT()
struct FSpellEnding
{
	GENERATED_BODY()

	UPROPERTY(Transient) TWeakObjectPtr<UFXSystemComponent> What;
	float Left = 1;
};

/** A dome or a circle that stays for a while. */
USTRUCT()
struct FSpellStay
{
	GENERATED_BODY()

	bool bBrief = false;

	UPROPERTY(Transient) FSpellGlow Shell;
	UPROPERTY(Transient) TObjectPtr<UDecalComponent> Rune;
	UPROPERTY(Transient) TObjectPtr<UMaterialInstanceDynamic> RunePaint;
	UPROPERTY(Transient) TWeakObjectPtr<const AFighter> On;
	FName Spell;
	FVector Where = FVector::ZeroVector;
	float Age = 0, Ends = 1;
	bool bStays = false;
	UPROPERTY(Transient) TArray<TObjectPtr<UFXSystemComponent>> Worn;
	UPROPERTY(Transient) TObjectPtr<USkeletalMeshComponent> Stands;
	UPROPERTY(Transient) FSpellGlow Around;
	UPROPERTY(Transient) TObjectPtr<UInstancedStaticMeshComponent> Flowers;
	float Heading = 0;
};

/** Light that gathers in a hand while somebody casts. */
USTRUCT()
struct FSpellGather
{
	GENERATED_BODY()

	UPROPERTY(Transient) FSpellGlow Light;
	UPROPERTY(Transient) TWeakObjectPtr<const AFighter> By;
	UPROPERTY(Transient) TArray<TObjectPtr<UFXSystemComponent>> Worn;
	const struct FSpellShape* Shape = nullptr;
	float Age = 0, Takes = 1, Size = 1;
};

/** A vine from one to another, for as long as it pulls. */
USTRUCT()
struct FSpellRope
{
	GENERATED_BODY()

	UPROPERTY(Transient) TArray<FSpellGlow> Links;
	UPROPERTY(Transient) TWeakObjectPtr<const AFighter> By;
	UPROPERTY(Transient) TWeakObjectPtr<const AFighter> To;
	UPROPERTY(Transient) FSpellGlow Light;                          // of a soul, which is no fighter
	UPROPERTY(Transient) TObjectPtr<UParticleSystemComponent> Mist;
	FVector Spot = FVector::ZeroVector;
	int32 Soul = 0;
	float Age = 0, Takes = 1;
};

/** A straight beam of light. */
USTRUCT()
struct FSpellRay
{
	GENERATED_BODY()

	UPROPERTY(Transient) FSpellGlow Core;
	UPROPERTY(Transient) FSpellGlow Halo;
	int32 Id = 0;
	float Left = 0;
};

/** Something modelled that is simply there: a chain link, a bush. */
USTRUCT()
struct FSpellProp
{
	GENERATED_BODY()

	UPROPERTY(Transient) FSpellGlow Body;
	int32 Id = 0;
	float Left = 0;
};

/** Small lights that circle somebody: one for every charge they have saved up. */
USTRUCT()
struct FSpellCharges
{
	GENERATED_BODY()

	UPROPERTY(Transient) TArray<FSpellGlow> Lights;
};

/** Every spell effect goes through here, so the particle system behind it can change without touching the fight. */
UCLASS()
class RAID_API USpellFx : public UTickableWorldSubsystem
{
	GENERATED_BODY()

public:
	/** Every effect there is, to have them loaded before a fight. */
	static TArray<FSoftObjectPath> Files();
	virtual void OnWorldBeginPlay(UWorld& World) override;
	virtual void Tick(float Seconds) override;
	virtual TStatId GetStatId() const override { RETURN_QUICK_DECLARE_CYCLE_STAT(USpellFx, STATGROUP_Tickables); }
	virtual bool DoesSupportWorldType(const EWorldType::Type Type) const override { return Type == EWorldType::Game || Type == EWorldType::PIE; }

	/** How many raiders there are. The more, the smaller and fainter is what each of them does, so that the boss and the floor stay easy to read. */
	void Crowd(int32 Raiders);
	UParticleSystemComponent* Glow(int32 School, USceneComponent* On, FName Bone);
	void Gather(FName Spell, const AFighter* By, float Seconds);
	void Scatter(const AFighter* By);
	/** The spell leaves whoever casts it. */
	void Cast(FName Spell, const AFighter* By);
	/** Fire out of the barrel. */
	void Flash(FName Spell, const AFighter* By, const FRotator& Way);
	void Shoot(FName Spell, int32 School, const AFighter* By, const AFighter* Target, float Takes);
	/** What somebody left standing shoots by itself. */
	void Fire(FName Spell, const AFighter* By, const AFighter* Target);
	/** It reaches somebody without having flown there. */
	void Land(FName Spell, int32 School, const AFighter* By, const AFighter* Target);
	/** Something that lasts, until End or until its time is up. */
	void Begin(FName Spell, const AFighter* On, float Seconds);
	void End(FName Spell, const AFighter* On);
	void Charges(const AFighter* On, int32 Count, const FLinearColor& Colour);
	/** Vines that grab somebody. */
	void Rope(const AFighter* By, const AFighter* To, float Seconds, const FLinearColor& Colour);
	/** A soul outside its body, held to it by a thread. Call it every frame for as long as it floats. */
	void Soul(int32 Id, const FVector& Where, const AFighter* Owner, const FLinearColor& Colour, bool bMist = true);
	/** A beam of light. Call it every frame for as long as it is there. */
	void Ray(int32 Id, const FVector& From, const FVector& To, const FLinearColor& Colour, float Thick);
	/** Something modelled at a place. Call it every frame for as long as it is there. */
	void Stand(int32 Id, const struct FSpellShape& Shape, const FTransform& Where, const FLinearColor& Colour);
	/** An iron chain that sags down to the ground. Call it every frame too. It takes the 40 numbers from Id on. */
	void Chain(int32 Id, const FVector& From, const FVector& To, const FLinearColor& Colour);
	void Unrope(const AFighter* By);
	/** Somebody leaves: everything around them goes too. */
	void Forget(const AFighter* Who);
	/** What a spell leaves around whoever casts it, at a place where nobody stands. */
	void Leave(FName Spell, const FVector& Where);
	void Hit(int32 School, const FVector& Where, float Size = 1);
	void Blast(int32 School, const FVector& Where, float Size = 1);
	void Arrive(FName Spell, int32 School, const FVector& Chest, const FVector& Feet);

private:
	void Burst(UFXSystemAsset* What, const FVector& Where, float Size, const FLinearColor& Colour = FLinearColor::White);
	void Burst(const TCHAR* What, const FVector& Where, float Size, const FLinearColor& Colour);
	/** One effect in the world, old kind or new. bKeep: somebody gives it back later. */
	UFXSystemComponent* Spawn(UFXSystemAsset* What, const FTransform& Where, const FLinearColor& Colour, bool bKeep);
	UParticleSystemComponent* Pooled(UParticleSystem* What, const FTransform& Where, bool bKeep);
	/** Gives an effect the colour of the spell. Only the new kind can do that. */
	void Dye(UFXSystemComponent* What, const FLinearColor& Colour);
	FSpellGlow Body(const struct FSpellShape& Shape, const FLinearColor& Colour);
	FSpellGlow Take(UStaticMesh* Mesh, UMaterialInterface* Paint, const FLinearColor& Colour);
	void Give(FSpellGlow& Glow);
	void Drop(FSpellStay& Stay);
	void PutOn(const struct FSpellArt& Art, const AFighter* On, TArray<TObjectPtr<UFXSystemComponent>>& Into);
	void TakeOff(TArray<TObjectPtr<UFXSystemComponent>>& Worn);
	UFXSystemAsset* Find(const TCHAR* What);
	FSpellFlight* Launch(FName Spell, int32 School, const FVector& From, const AFighter* Target, float Takes);

	UPROPERTY(Transient) TArray<FSpellLook> Schools;
	UPROPERTY(Transient) TArray<FSpellFlight> Flights;
	UPROPERTY(Transient) TArray<FSpellEnding> Endings;
	UPROPERTY(Transient) TArray<FSpellStay> Stays;
	UPROPERTY(Transient) TArray<FSpellGather> Gathers;
	UPROPERTY(Transient) TArray<FSpellRope> Ropes;
	UPROPERTY(Transient) TArray<FSpellRay> Rays;
	UPROPERTY(Transient) TArray<FSpellProp> Props;
	UPROPERTY(Transient) TMap<TObjectPtr<const AFighter>, FSpellCharges> Saved;
	UPROPERTY(Transient) TMap<FName, TObjectPtr<UObject>> Held; // every file a spell needs, so that none is read in the middle of a fight
	UPROPERTY(Transient) TArray<TObjectPtr<UStaticMeshComponent>> SpareShafts;
	TMap<const UFXSystemAsset*, FSpellDyes> Dyes;
	UPROPERTY(Transient) TArray<FSpellGlow> Spare;
	UPROPERTY(Transient) TObjectPtr<AActor> Stage; // owns everything that glows
	UPROPERTY(Transient) TObjectPtr<UMaterialInterface> ShellPaint;
	UPROPERTY(Transient) TObjectPtr<UMaterialInterface> RunePaint;
	UPROPERTY(Transient) TObjectPtr<UMaterialInterface> OrbPaint;
	UPROPERTY(Transient) TObjectPtr<UMaterialInterface> TailPaint;
	UPROPERTY(Transient) TObjectPtr<UMaterialInterface> BodyPaint;
	UPROPERTY(Transient) TObjectPtr<UStaticMesh> Ball;
	UPROPERTY(Transient) TObjectPtr<UStaticMesh> Cone;
	UPROPERTY(Transient) TObjectPtr<UStaticMesh> Tube;
	float Loud(const struct FSpellArt& Art) const;

	float BurstBudget = 4;
	bool bLightFx = false, bBriefBuffs = false;
	float Quiet = 1;    // 1 for a small group
	double LastHit = 0;
	double Clock = 0;
};
