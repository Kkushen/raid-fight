#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Pawn.h"
#include "HandPlayer.h"
#include "MeasuredGame.h"
#include "PaintedHud.h"
#include "GuildRules.h"
#include "RaidRules.h"
#include "LoungeGame.generated.h"

class AFighter;
class FRules;
class UCameraComponent;
class UPointLightComponent;
class UPrimitiveComponent;

/** What the player looks at in the lounge. Everything before Raider is a thing in the room with a key of its own. */
enum class EPlace : int32 { Nothing = -1, Loot, Roster, Notices, War, Things, Raider = 100 };

/** A thing in the room that opens a screen. The level marks its parts with a tag. */
struct FThing
{
	const TCHAR* Tag;
	const TCHAR* Name;
	FKey Key;
	FBox Room = FBox(ForceInit);
	TArray<TWeakObjectPtr<UPrimitiveComponent>> Parts;
};

/** The guild's own room between raids: the raid hangs around, and the furniture opens the screens. Start it with lounge.cmd. */
UCLASS()
class RAID_API ALoungeGame : public AMeasuredGame
{
	GENERATED_BODY()

public:
	ALoungeGame();
	virtual void BeginPlay() override;
	virtual void Tick(float Seconds) override;

	/** What this line of sight meets first. */
	EPlace Under(const FVector& From, const FVector& Way) const;
	void Light(EPlace What, bool bOn);
	/** A little above it, for its name. */
	FVector Above(EPlace What) const;
	/** Leaves for the raid. */
	void SetOut();

	const FRules* Raid() const { return Rules.Get(); }
	const TArray<RfPerson>& People() const { return Persons; }
	/** Whoever this is in raid order, or null. */
	const RfUnit* Who(EPlace What) const;
	/** Somebody in raid order as they stand in the room, or null. */
	AFighter* Body(int32 Index) const;

	/** Reads the guild again. Call after every change. */
	void Reread();
	void Pick(int32 InPicked) { Picked = InPicked; Reread(); }
	/** Hands the picked item to this member, and hears what they say. */
	void Give(int32 To);

	TArray<RfMember> Members;   // of the guild, in the order of the raid
	TArray<TArray<RfItem>> Worn; // of each member
	TArray<RfItem> Chest;       // best first
	TArray<RfGain> Gains;       // of the picked item, for each member
	int32 Picked = 0, Above0 = 0; // in the chest, and the first one shown
	FString Thanks;             // what the last one to get something said
	int32 Difficulty = 0;
	static constexpr int32 ChestAcross = 4;
	static constexpr int32 ChestSeen = 2 * ChestAcross; // cards
	/** The furthest the chest can be scrolled, always by whole rows. */
	int32 LastAbove() const { return FMath::Max(0, FMath::DivideAndRoundUp(Chest.Num(), ChestAcross) * ChestAcross - ChestSeen); }

	TArray<FThing> Things;
	int32 Boss = 0;             // the one chosen on the war table
	struct FGoal { const TCHAR* Id; const TCHAR* Name; const TCHAR* Note; int32 Size; };
	static const FGoal Bosses[7]; // the last one is no boss but the training yard

protected:
	virtual FString Doing() const override { return TEXT("in the lounge"); }

private:
	/** Somebody in the room, who now and then goes from one of two places to the other. */
	struct FGuest { int32 Index; FVector2D Spots[2], Looks[2]; int32 At = 0; float Until = 0; FVector2D Now; bool bWalks = false; };

	TSharedPtr<FRules> Rules;   // a raid that has not begun: who they are comes from the rules
	TArray<RfPerson> Persons;
	TArray<FGuest> Guests;
	UPROPERTY(Transient) TArray<TObjectPtr<AFighter>> Bodies; // as Guests
	struct FFlame { TWeakObjectPtr<UPointLightComponent> Lamp; float Power, Offset; };
	TArray<FFlame> Flames;
	float Left = 0;             // of a step
	bool bLeaving = false;
};

UCLASS()
class RAID_API ALoungePlayer : public AHandPlayer
{
	GENERATED_BODY()

public:
	virtual void PlayerTick(float Seconds) override;
	void Open(EPlace What);

	EPlace Hovered = EPlace::Nothing, Opened = EPlace::Nothing;
	float Since = 0;            // seconds the open screen has been there
};

/** Looks down into the room and leans a little with the mouse. */
UCLASS(Transient)
class RAID_API ALoungeCamera : public APawn
{
	GENERATED_BODY()

public:
	ALoungeCamera();
	virtual void Tick(float Seconds) override;

private:
	UPROPERTY() TObjectPtr<UCameraComponent> Camera;
	FVector2D Lean = FVector2D::ZeroVector;
};

UCLASS(Transient)
class RAID_API ALoungeHud : public APaintedHud
{
	GENERATED_BODY()

public:
	virtual void DrawHUD() override;
	/** Whether the mouse is on a screen instead of in the room. */
	bool Covers(const FVector2D& Pixel) const { return bFull || Pixel.Y < 80 * Unit; }

private:
	/** Darkens the room and finds the places: a list on the left from PX on, LW wide, and a sheet on the right from SX on, SW wide. */
	void Page();
	void DrawNav();
	void DrawRoster(int32 Index);
	void DrawWar();
	void DrawChest();
	void DrawEmpty(const FString& Symbol, const FString& Text);
	void DrawNames();
	FString Named(int32 Member) const;

	UPROPERTY(Transient) TObjectPtr<ALoungeGame> Game;
	UPROPERTY(Transient) TObjectPtr<ALoungePlayer> Player;
	bool bFull = false;         // a page covers the room
	float PX = 0, LW = 0, SX = 0, SW = 0;
	int32 Taker = 0, TakerOf = 0; // who is to get the piece from the chest, and which piece that was
};
