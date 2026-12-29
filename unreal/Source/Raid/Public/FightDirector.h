#pragma once

#include "CoreMinimal.h"
#include "Fighter.h"
#include "GameFramework/Actor.h"
#include "GuildRules.h"
#include "FightDirector.generated.h"

class ADecalActor;
class ASkeletalMeshActor;
class AStaticMeshActor;
class UStaticMesh;
class FRules;
class ULightComponent;
enum class ECall : int32;
enum class EOrder : int32;
struct RfEvent;
class UMaterialInstanceDynamic;
class UMaterialInterface;

DECLARE_MULTICAST_DELEGATE_OneParam(FOnHappening, const RfEvent&);

/** A marked area on the ground. */
USTRUCT()
struct FZoneMark
{
	GENERATED_BODY()

	UPROPERTY(Transient) TObjectPtr<ADecalActor> Decal;
	UPROPERTY(Transient) TObjectPtr<UMaterialInstanceDynamic> Paint;
	UPROPERTY(Transient) TObjectPtr<AStaticMeshActor> Rock; // on its way through the air, or lying there for good
	UPROPERTY(Transient) TObjectPtr<ADecalActor> Floor;     // everything else, if this is the only safe place
	int32 Owner = 0;                                        // whose soul it is
	float UpdatedAt = -1;
	float Leaves = 0;                                       // seconds it stays in his hand
	FVector From = FVector::ZeroVector;
	bool bSeen = false;
	bool bLay = false;                                      // the rock had landed
};

/** Where somebody climbed out of the ice. */
USTRUCT()
struct FHole
{
	GENERATED_BODY()

	UPROPERTY(Transient) TObjectPtr<ADecalActor> Decal;
	UPROPERTY(Transient) TObjectPtr<UMaterialInstanceDynamic> Paint;
	float Age = 0;
};

/** A piece of a broken rock. */
USTRUCT()
struct FCrumb
{
	GENERATED_BODY()

	UPROPERTY(Transient) TObjectPtr<AStaticMeshActor> Rock;
	FVector Speed = FVector::ZeroVector;
	FRotator Spin = FRotator::ZeroRotator;
	float Size = 40, Age = 0;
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

	/** With bGuild the guild's own five fight, and what falls is theirs. */
	bool Begin(const FString& Boss, int32 Size, int32 Seed, float StartAt, bool bWaits, int32 Difficulty = 0, bool bGuild = false);
	/** One raider and dummies that never hit back. */
	bool BeginPractice(const FString& Class, const FString& Talents, int32 Targets);
	void Perform(int32 Action, bool bAgain);
	void Rotate(bool bOn);
	/** Takes everybody off the field, before somebody else begins. */
	void Clear();
	/** What fell, once the fight is won. */
	const TArray<RfItem>& Drops() const { return Fallen; }
	bool IsGuild() const { return bOurs; }
	const FString& Whom() const { return BossName_; }
	int32 Hardness() const { return Grade; }

	const FRules* Rules() const { return Fight.Get(); }
	const AFighter* Boss() const;
	/** The middle of everybody still standing. */
	float Now() const;
	/** What happened last, for finding out what a slow frame was busy with. */
	FString Recent() const { return FString::Join(Lately, TEXT(" ")); }
	/** Where her chain ends while they can pull it. */
	bool ChainEnd(FVector& Where) const;
	FVector Middle(float* Reach = nullptr) const;
	int32 RaidSize() const { return Raiders; }
	AFighter* Find(int32 Id) const;
	static FLinearColor ColourOf(int32 School);

	/** Nobody named means the whole raid. Point is in centimetres, Target a unit or 0. */
	void Order(EOrder Kind, const TArray<int32>& Who, const FVector& Point = FVector::ZeroVector, int32 Target = 0);
	bool Call(ECall Kind);
	void Pull();
	/** Whether somebody stands where the player put them, tonight or the last time. */
	bool HasPlaced() const { return !Placed.IsEmpty(); }
	void Choose(int32 Option);
	/** The boss has made his entrance. */
	bool Arrived() const { return Entrance >= 1; }
	/** How much the ground shakes, 0 to 1. */
	float Shaking() const { return Quake; }

	/** Whom the boss will shoot, and when. The last shot is the one that kills. */
	struct FNamed { int32 Who, Number; bool bLast; float At; };
	const TArray<FNamed>& NamedOnes() const { return Named; }
	bool IsFrozen(int32 Id) const { return Frozen.Contains(Id); }

	/** Everything that happens, right after the step in which it did. */
	FOnHappening OnHappening;
	/** A script gives the orders instead of the player. */
	bool bLead = false;
	/** Time stands still while the player reads. */
	bool bHold = false;
	/** The boss that teaches, and how far he has come. */
	bool IsLesson() const { return bLesson; }
	int32 Part() const { return Phase; }
	/** The fight has changed for good, and the music can too. */
	bool HasTurned() const;

protected:
	virtual void EndPlay(const EEndPlayReason::Type Reason) override;

private:
	TMap<int32, float> Running; // who charges, and until when
	void Step(bool bQuiet);
	/** Tells what a call or an order has set off, from this one of the events on. */
	void Tell(int32 From);
	void PlaceAll(bool bSnap);
	void MarkZones();
	/** Tells an area about others of its kind that it overlaps, so that they look like one. */
	void Join(const struct RfZone& Zone, class UMaterialInstanceDynamic& Paint) const;
	/** Before the pull everybody goes where the player had put them against this boss. Whoever is new takes the place of somebody missing with the same role. */
	void RecallPlaces();
	void WalkToPlaces();
	/** At the pull, for the next time. */
	void KeepPlaces();
	FString PlacesKey() const { return FString::Printf(TEXT("%ls_%d"), *BossName_, Raiders); }
	struct FWay { FVector2f Goal, Next; bool bOn = false; };
	TMap<int32, FWay> Ways;     // who is still walking there
	TSet<int32> Placed;         // by the player
	bool bPlaces = false;       // they are kept: a fight of the guild that waits for the pull
	void MarkPull();                       // how close anybody may come before it begins
	void Break(const AStaticMeshActor& Rock);
	void Crumble();
	void FindPortal();
	void ShowThreat(float Seconds);
	/** He roars, and with a few bosses the light changes. Nobody loses the camera or a command for that. */
	void ShowTurn(float Seconds);
	void BurnAround(float Radius); // a wall of flames that walks in
	UPROPERTY() TArray<TObjectPtr<class UParticleSystemComponent>> Wall;
	void ShowEntrance(float Seconds);
	/** With -FightMoves: how abruptly the raiders turn and how often their feet slide. In the log at the end. */
	void Watch(float Seconds);
	struct FWatched { float Heading = 0, Speed = 0; bool bKnown = false; };
	TMap<int32, FWatched> Watched;
	int32 Jerks = 0, Whirls = 0, Slides = 0, Runs = 0, Looked = 0;
	float Worst = 0;
	FName Wears(int32 Index) const;
	AFighter* Bring(int32 Index);
	const FFighterLook& LookFor(FName Part);

	TSharedPtr<FRules> Fight;
	UPROPERTY(Transient) TMap<int32, TObjectPtr<AFighter>> Fighters;
	UPROPERTY(Transient) TMap<int32, FZoneMark> Zones;
	UPROPERTY(Transient) TArray<FCrumb> Crumbs;
	UPROPERTY(Transient) TObjectPtr<ADecalActor> PullRing;
	UPROPERTY(Transient) TMap<FName, FFighterLook> Looks;
	TMap<int32, int32> Outfits; // of the guild, by unit
	UPROPERTY(Transient) TObjectPtr<UMaterialInterface> ZonePaint;
	/** The rock between his hands while he tears it out of the ground. */
	void HoldRock(float Now);
	AStaticMeshActor* NewRock(const FVector& Where, float Size);
	/** The scale at which it is this wide, from the middle to the side in cm. */
	double Wide(float Size) const;
	UPROPERTY(Transient) TObjectPtr<AStaticMeshActor> InHand;
	/** The sword of Edric: in the ice for as long as its circle is there, then it flies back to him. */
	void HoldBlade(float Now);
	UPROPERTY(Transient) TObjectPtr<ASkeletalMeshActor> Blade;
	FVector BladeAt = FVector::ZeroVector, BladeOff = FVector::ZeroVector;
	float BladeBack = -1; // seconds it has been on its way back
	void Dig(const FVector& Where);
	void CloseHoles();
	UPROPERTY(Transient) TArray<FHole> Holes;
	TMap<int32, int32> SoulOf; // by zone
	FString BossName_;
	int32 Grade = 0;            // how difficult
	UPROPERTY(Transient) TObjectPtr<UStaticMesh> Boulder;
	int32 Raiders = 0, BossId = 0, Phase = 0;
	TArray<RfItem> Fallen;
	bool bOurs = false;
	bool bLesson = false, bDummies = false;
	float Waiting = 0;

	// the great ring behind the boss turns red when something bad is about to happen
	UPROPERTY(Transient) TObjectPtr<UMaterialInstanceDynamic> Portal;
	UPROPERTY(Transient) TArray<TObjectPtr<ULightComponent>> PortalLights;
	TArray<float> PortalPower;
	FLinearColor PortalColour = FLinearColor::White;
	float Threat = 0;

	// what the turn of the fight changes, and how it was
	UPROPERTY(Transient) TObjectPtr<class UDirectionalLightComponent> Sun;
	UPROPERTY(Transient) TObjectPtr<class USkyLightComponent> Sky;
	UPROPERTY(Transient) TObjectPtr<class UExponentialHeightFogComponent> Fog;
	UPROPERTY(Transient) TObjectPtr<class UPointLightComponent> Halo;
	FLinearColor SunColour, SkyColour, FogColour, FogGlow;
	float SunPower = 0, SkyPower = 0, FogThick = 0;
	float Mood = 0;            // 0 as always, 1 turned
	bool bChanged = false;     // seen, once
	bool bRoars = false;       // he still has to, but not in the middle of a cast
	float NextChange = -1;     // the health at which the rules change him next
	float Entrance = 1, Quake = 0, Roar = 0;   // Entrance: 0 inside the ring, 1 landed

	TArray<FNamed> Named;
	TSet<int32> Frozen;
	TArray<FString> Lately;
	TSet<FName> Flown; // spells that travel
};
