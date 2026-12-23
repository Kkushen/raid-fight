#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "Fighter.generated.h"

class UAnimSequenceBase;
class UFighterAnim;
class USkeletalMesh;
class USkeletalMeshComponent;
class UParticleSystemComponent;

/** Everything that makes a character look like itself. One per hero in Looks.cpp, loaded once and shared. */
USTRUCT()
struct FFighterLook
{
	GENERATED_BODY()

	UPROPERTY(Transient) TObjectPtr<USkeletalMesh> Mesh;
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Idle;
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Rest;    // stands around with nothing to fear. May be missing
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Run;
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Cast;    // while a spell is being cast
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Prayer;  // the same for healers. May be missing
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Release; // a spell leaves the hand
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Slam;    // the big one
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Flinch;
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Death;
	UPROPERTY(Transient) TArray<TObjectPtr<UAnimSequenceBase>> Swings;
	FName Spine = TEXT("spine_01"), HandBone = TEXT("hand_r");
	bool bWeaves = false;  // Cast is one gesture that takes as long as the spell, otherwise it loops
	float RunSpeed = 600;  // cm/s at which the feet match the ground
	float Scale = 1;
	float Yaw = -90;       // turns the mesh to look along +X
};

/** Somebody in the fight: a raider, the boss, or a helper of the boss. Shows what the rules decide. */
UCLASS(NotPlaceable, Transient)
class RAID_API AFighter : public AActor
{
	GENERATED_BODY()

public:
	AFighter();
	void Dress(const FFighterLook& InLook, float Scale);

	/** Where the rules put them, once per step. */
	void Place(const FVector2D& Where, const FVector2D& Facing, bool bMoving);
	void Snap();
	/** Between two steps: 0 is the step before, 1 the latest. */
	void Show(float Between, float Seconds);

	void Swing();
	void StartCast(float Seconds, bool bBig, int32 School);
	void EndCast(bool bReleased);
	/** A spell without a cast still leaves the hand. */
	void Throw();
	void Hurt();
	void Fall();
	/** Back from the dead. */
	void Rise();
	bool IsDown() const { return bDown; }
	bool bHeals = false;
	/** Added to where the rules say, for entrances. */
	FVector Aside = FVector::ZeroVector;

	/** Where spells leave from. */
	FVector Hand() const;
	/** Chest height, for spells and names. */
	FVector Chest() const;
	float Height() const { return Tall; }

	UPROPERTY(VisibleAnywhere, Category = "Raid") TObjectPtr<USkeletalMeshComponent> Body;

private:
	UPROPERTY(Transient) FFighterLook Look;
	UPROPERTY(Transient) TObjectPtr<UParticleSystemComponent> Glow;
	UPROPERTY(Transient) TObjectPtr<UParticleSystemComponent> OtherGlow; // of the left hand
	UFighterAnim* Anim() const;
	void StopGlow();

	FVector2D Before = FVector2D::ZeroVector, Now = FVector2D::ZeroVector, Facing = FVector2D(1, 0);
	float Pace = 0, Tall = 180;
	int32 NextSwing = 0;
	bool bMoving = false, bDown = false, bCasting = false;
};
