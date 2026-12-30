#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "Fighter.generated.h"

class UAnimSequenceBase;
class UStaticMesh;
class UStaticMeshComponent;
class UMaterialInterface;
class UParticleSystem;
class UFighterAnim;
class USkeletalMesh;
class USkeletalMeshComponent;
class UParticleSystemComponent;

/** What somebody does for one spell. */
USTRUCT()
struct FFighterMove
{
	GENERATED_BODY()

	UPROPERTY(Transient) TArray<TObjectPtr<UAnimSequenceBase>> Blows; // taken in turn
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Charge;        // while casting. May be missing
	TArray<float> Hits, Untils, Rates;
	TArray<bool> Fronts; // see FBlow
	float From = 0, To = 0;
};

/** Everything that makes a character look like itself. One per hero in Looks.cpp, loaded once and shared. */
USTRUCT()
struct FFighterLook
{
	GENERATED_BODY()

	FName Part;                                                // what LoadLook was asked for
	UPROPERTY(Transient) TObjectPtr<UStaticMesh> Block;        // a thing that stands there instead of a body, and what it is made of
	UPROPERTY(Transient) TObjectPtr<UMaterialInterface> Stuff;
	UPROPERTY(Transient) TObjectPtr<USkeletalMesh> Mesh;
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Idle;
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Rest;    // stands around with nothing to fear. May be missing
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Run;
	UPROPERTY(Transient) TArray<TObjectPtr<UAnimSequenceBase>> Sides; // the same run backwards, to the left and to the right. Empty if there is none
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Cast;    // while a spell is being cast
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Release; // a spell leaves the hand
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Slam;    // the big one
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Flinch;
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Death;
	UPROPERTY(Transient) TArray<TObjectPtr<UAnimSequenceBase>> Swings;
	UPROPERTY(Transient) TMap<FName, FFighterMove> Moves; // by spell
	FLinearColor Trail = FLinearColor(0, 0, 0, 0); // the light their blades leave behind
	TArray<FName> Blades;  // sockets, two for each weapon: hilt and tip
	bool bSinks = false;   // the ground takes them when they die
	bool bClimbs = false;  // out of a hole in the ground, that is how they come
	FName Weapon;          // the part of the mesh that can be missing from their hands
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> BareIdle; // and how they stand and run then
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> BareRun;
	FName Vanish;          // the effect of somebody who has no clip for dying and fades away instead
	FName Launcher;        // where missiles leave, if not from the hand
	FName Spine = TEXT("spine_01"), HandBone = TEXT("hand_r");
	bool bWeaves = false;  // Cast is one gesture that takes as long as the spell, otherwise it loops
	float RunSpeed = 600;  // cm/s at which the feet match the ground
	float Scale = 1;
	bool bStiff = false;   // no loose cloth
	float Hovers = 0;      // cm above the ground, always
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
	const FFighterLook& Wears() const { return Look; }
	/** From when the rules say now until a blow lands on the screen. */
	static constexpr float WindUp = 0.22f;
	/** Seconds until the blow or throw that has begun lets go. */
	float LetsGoIn() const;
	double LetsGo = 0;
	/** A raider casts one spell after the other and at the speed of a person. What a boss does lasts as long as the cast, because it warns people. */
	bool bRaider = false, bHelper = false;

	/** Where the rules put them, once per step. */
	/** Sits down on something this high, in cm, and puts the weapons away. */
	void Sit(float Seat);
	void Place(const FVector2D& Where, const FVector2D& Facing, bool bMoving);
	void Snap();
	/** Between two steps: 0 is the step before, 1 the latest. */
	void Show(float Between, float Seconds);

	/** An ordinary blow. */
	void Swing();
	/** Does the move for a spell, "kick", "taunt" or "defence" at once. False if there is none. */
	bool Act(FName Spell);
	void StartCast(FName Spell, float Seconds, int32 School);
	void EndCast(FName Spell, bool bReleased);
	bool IsCasting() const { return bCasting; }
	/** Whom the next move is meant for. Whoever runs while they do it turns their upper body there, or runs backwards. */
	void Aim(const AFighter* At, bool bInShoots) { Aims = At == this ? nullptr : At; bShoots = bInShoots; }
	/** Turns to somebody else for a moment, whatever the rules say. */
	void Glance(const FVector& At, float Seconds);
	/** Cannot move a finger. */
	void Freeze(bool bStiff);
	/** Off the ground for a moment. */
	void Hop(float Seconds, float High);
	/** Rises into the air and stays there, or comes down fast. */
	/** So many times as large as they came. */
	void Swell(float Times) { SwellTo = Times; }
	void Soar(bool bUp) { bSoars = bUp; }
	/** They stay up there after the cast, until they leap. */
	bool Waits(FName Spell) const { return Look.Moves.Contains(FName(TEXT("wait:") + Spell.ToString())); }
	/** Wings of light, for those who have them. */
	void Unfold(float Seconds) { WingsLeft = FMath::Max(WingsLeft, Seconds); }
	/** An enemy jumps at somebody, with the clip for that spell. */
	void Pounce(FName Spell, float Seconds);
	/** Without their weapon, which is somewhere else. Moves called "x_bare" take the place of "x". */
	void Disarm(bool bGone);
	/** Comes out of nowhere, if they are that kind. */
	void Appear();
	void Hurt();
	void Fall();
	/** Back from the dead. */
	void Rise();
	bool IsDown() const { return bDown; }
	/** Added to where the rules say, for entrances. */
	FVector Aside = FVector::ZeroVector;

	/** Where spells leave from. */
	FVector Hand() const;
	/** Chest height, for spells and names. */
	FVector Chest() const;
	/** Where their chest is in the pose they are in, for whoever aims at them. */
	FVector Heart() const;
	/** Where an arrow for that place leaves the bow, even if the arms are not up yet. */
	FVector Bow(const FVector& To) const;
	/** Where a shot from there meets their body. */
	FVector Skin(const FVector& From) const;
	float Height() const { return Tall; }
	/** The way they look, in degrees. */
	float Heading() const { return GetActorRotation().Yaw - Look.Yaw; }
	/** The way their feet run, in degrees, and how fast they really go. For measuring. */
	float Feet() const { return Heading() + Legs; }
	FVector2D Going() const { return Drift; }

	UPROPERTY(VisibleAnywhere, Category = "Raid") TObjectPtr<USkeletalMeshComponent> Body;

private:
	void Haunt();
	void Cool();
	FName Mine(FName Spell) const;
	bool bBare = false;
	float Climbed = 10; // seconds since they came out of the ground
	float Hovering = 0;
	UPROPERTY(Transient) FFighterLook Look;
	UPROPERTY(Transient) TObjectPtr<UStaticMeshComponent> Thing; // for a look with a Block
	UPROPERTY(Transient) TObjectPtr<UParticleSystemComponent> Glow;
	UPROPERTY(Transient) TObjectPtr<UParticleSystemComponent> OtherGlow; // of the left hand
	UFighterAnim* Anim() const;
	void StopGlow();
	void DrawTrail() { TrailLeft = 0.42f; }
	void EndTrail() { TrailLeft = 0; }
	UPROPERTY(Transient) TArray<TObjectPtr<class UBladeTrail>> Trails;
	TWeakObjectPtr<const AFighter> Aims;
	bool bShoots = false; // the move sends something flying
	float Legs = 0;            // the way the feet run, seen from where the body looks
	FVector2D Drift = FVector2D::ZeroVector; // cm/s
	float Spin = 0;            // how fast the body turns, in degrees per second
	float RanFor = 0, AimsFor = 0; // seconds since they set off, and how long they still look at whom their last move was for
	FVector2D Faced = FVector2D(1, 0); // where they looked before they set off
	float Turned(float Want, float Quick, float Fastest, float Seconds);
	float Twist = 0, Lean = 0; // of the upper body, in degrees: to the side, and up
	FVector2D Glancing = FVector2D::ZeroVector;
	float GlanceLeft = 0;
	float Swelled = 1, SwellTo = 1;
	float Sunk = 0, Soared = 0, Dive = 0;
	bool bSoars = false;
	float WingsLeft = 0, Wings = 0;
	float TrailLeft = 0, HopTook = 0, HopLasts = 0, HopHigh = 0;
	TMap<FName, int32> NextBlow; // which blow comes next

	FVector2D Shown = FVector2D::ZeroVector; // where they were drawn last
	FVector2D Before = FVector2D::ZeroVector, Now = FVector2D::ZeroVector, Facing = FVector2D(1, 0);
	float Pace = 0, Tall = 180, Thick = 20; // from the middle of the chest to the front
	int32 NextSwing = 0;
	float FallenFor = 0;
	bool bMoving = false, bDown = false, bCasting = false;
};
