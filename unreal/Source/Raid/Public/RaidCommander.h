#pragma once

#include "CoreMinimal.h"
#include "FightKeys.h"
#include "HandPlayer.h"
#include "RaidCommander.generated.h"

class ADecalActor;
class AFightDirector;
class AFightHud;
class UMaterialInstanceDynamic;
class UMaterialInterface;
enum class ECall : int32;
struct RfUnit;
enum class EOrder : int32;

/** Everything on the screen that can be pressed. Raid frames start at Frame, in raid order. */
enum class EButton : int32
{
	None,
	Dodge, Brace, Kick, Adds, Gather,                          // calls, in the order of ECall
	Bloodlust,
	Interrupt, Defensive, Focus, Taunt, Spread, Stack, Dispel, // orders
	All, Tanks, Healers, Melee, Ranged,                        // whom to select
	Turn, Drag, Left, Right, In, Out, Behind, Hold, Home,      // commands: where to be
	AllIn, Safe, HealUp, Calm, Hype,                           // and how to play
	Pull,
	AllSpecials, Save, Raise,                                  // big abilities, and the fallen
	Option,                                                    // the answers to a choice, up to four
	LastOption = Option + 3,
	Pause, Lead, Options,
	Again, Next, Leave, Abandon,                               // once it is over, or before
	Meter,                                                     // damage, healing, taken, kicks, deaths
	LastMeter = Meter + 4,
	Arranged, Unmoved,                                         // everything has its place, or gets the old one back
	Covered,                                                   // a window. It only keeps clicks from what lies behind
	Extra,                                                     // the places of the main bar after the fifth, as long as they are empty
	LastExtra = Extra + 4,
	Continue,                                                  // a lesson was read
	Frame = 100,
	Special = 200,                                             // one for each raider, as the frames
};

/** Stops the fight once to explain something. Pressing the answer is how it goes on. */
struct FLessonCard
{
	FName Id;
	FString Title, Text;
	EButton Answer = EButton::None; // Continue where there is nothing to do yet
	TOptional<EPart> Shows;         // the part of the screen it is about
};

/** A ring on the ground. */
USTRUCT()
struct FGroundMark
{
	GENERATED_BODY()

	UPROPERTY(Transient) TObjectPtr<ADecalActor> Decal;
	UPROPERTY(Transient) TObjectPtr<UMaterialInstanceDynamic> Paint;
};

/**
 * The player as raid leader: selects raiders, gives them orders and calls out warnings.
 * Left click or drag selects, shift adds. A click on an enemy makes them the target. Right click sends the selected somewhere or onto an enemy. Right drag turns the view.
 * Which key does what is in FFightKeys. Shift and a number picks one raider, Ctrl and a number a group, Alt and drag moves a button.
 * Gather and Move boss want a click on the ground next. A right click or Escape takes that back.
 */
UCLASS()
class RAID_API ARaidCommander : public AHandPlayer
{
	GENERATED_BODY()

public:
	ARaidCommander();
	virtual void BeginPlay() override;
	virtual void PlayerTick(float Seconds) override;

	void Press(EButton What);
	/** What pressing this button would come to right now: some do the one thing or the other. */
	EButton Means(EButton What) const;
	/** Whether this button is there at all. The first boss brings them in one by one, and the settings can hide the finer ones. */
	bool Knows(EButton What) const;
	/** Whether it is there for the first time, because this stage has not been beaten yet. */
	bool IsNew(EButton What) const;
	virtual void ShowOptions(bool bShow) override;
	/** Rings under people. Call it once everybody has moved. */
	void ShowMarks(float Seconds);

	UPROPERTY(Transient) TObjectPtr<AFightDirector> Director;
	/** Ids of selected raiders. With nobody selected, orders are for the whole raid. */
	TArray<int32> Selected;
	int32 Hovered = 0;              // the unit under the mouse, or 0
	int32 Target = 0;               // the enemy last clicked on, or 0
	EButton Carried = EButton::None; // on the way to another place
	EButton Placing = EButton::None; // an order that waits for a click on the ground
	bool bArranges = false;         // the parts of the screen are being moved, and the fight waits
	void Arrange(bool bOn);
	/** Abandon was pressed once and waits for the second time. */
	bool IsSure() const { return Sure > 0; }
	FVector2D BoxStart = FVector2D::ZeroVector; // in pixels
	bool bBoxing = false;
	/** The share of the thinking time left for a choice, or 0 without one. */
	float Thinking = 0;
	TOptional<FLessonCard> Card;

private:
	AFightHud* Screen() const;
	void ReadMouse();
	void Buttons(float Seconds);
	void Select(int32 Id, bool bAdd);
	void SelectRole(int32 Which);    // -1 is everybody
	void SelectBox(bool bAdd);
	void SendThem();
	/** Gather or drag the boss, where the mouse is. */
	void Place();
	const RfUnit* RaiderUnder() const; // the raider under the mouse, or null
	void MakeCall(ECall Kind);
	/** The player has lost their voice. The screen shows it once more. */
	bool IsMute() const;
	void Command(EOrder Kind, const FVector& Point = FVector::ZeroVector);
	void OrderInterrupt();
	void OrderTaunt();
	void OrderDispel();
	void OrderSpecial(int32 Index);
	void OrderRaise(int32 Id);       // 0: whoever is needed most
	void SlowDown();
	/** What this boss needs and how far the guild is, once for every fight. */
	void Remember();
	void Keep();       // what goes on without the player
	void Teach();
	int32 UnitAt(const FVector2D& Pixel, bool bFoes = false) const; // bFoes: only helpers and what else the boss brings
	FVector Ground(const FVector2D& Pixel) const;
	FVector Sideways() const;       // to the right as the player sees it
	void ShowMark(const FVector& Where, float Size, const FLinearColor& Colour, float Strength);

	UPROPERTY(Transient) TArray<FGroundMark> Marks;
	UPROPERTY(Transient) TObjectPtr<UMaterialInterface> MarkPaint;
	int32 MarksUsed = 0;
	bool bPilot = false;            // the autopilot was switched on by hand
	const AFightDirector* RememberedFor = nullptr;
	int32 Reached = 100, Stage = 100; // the highest stage the guild has beaten, and the one the buttons are for
	TSet<int32> Needed;             // the calls this boss asks for
	struct FSpot { FVector Where; float Age; FLinearColor Colour; };
	TArray<FSpot> Spots;            // where people were sent, fading

	FVector2D DragFrom = FVector2D::ZeroVector, TurnFrom = FVector2D::ZeroVector, TurnStart = FVector2D::ZeroVector;
	float Sure = 0;
	float Speed = 1;                // of the whole game, slow while there is something to decide
	bool bTurning = false, bWasPaused = false;
};
