#pragma once

#include "CoreMinimal.h"
#include "GameFramework/PlayerController.h"
#include "RaidCommander.generated.h"

class ADecalActor;
class AFightDirector;
class AFightHud;
class UMaterialInstanceDynamic;
class UMaterialInterface;
enum class ECall : int32;
enum class EOrder : int32;

/** Everything on the screen that can be pressed. Raid frames start at Frame, in raid order. */
enum class EButton : int32
{
	None,
	Dodge, Brace, Kick, Adds, Gather,                          // calls, in the order of ECall
	Bloodlust,
	Interrupt, Defensive, Focus, Taunt, Spread, Stack,         // orders
	All, Tanks, Healers, Melee, Ranged,                        // whom to select
	Turn, Drag, Left, Right, In, Out, Behind, Hold, Home,      // commands: where to be
	AllIn, Safe, HealUp, Calm, Hype,                           // and how to play
	Pull, Rage,
	AllSpecials, Save, Raise,                                  // big abilities, and the fallen
	Option,                                                    // the answers to a choice, up to four
	LastOption = Option + 3,
	Pause, Lead,
	Frame = 100,
	Special = 200,                                             // one for each raider, as the frames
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
 * Left click or drag selects, shift adds. Right click sends them somewhere or onto an enemy. Right drag turns the view.
 */
UCLASS()
class RAID_API ARaidCommander : public APlayerController
{
	GENERATED_BODY()

public:
	ARaidCommander();
	virtual void BeginPlay() override;
	virtual void PlayerTick(float Seconds) override;

	void Press(EButton What);
	/** Rings under people. Call it once everybody has moved. */
	void ShowMarks(float Seconds);

	UPROPERTY(Transient) TObjectPtr<AFightDirector> Director;
	/** Ids of selected raiders. With nobody selected, orders are for the whole raid. */
	TArray<int32> Selected;
	int32 Hovered = 0;              // the unit under the mouse, or 0
	FVector2D Mouse = FVector2D::ZeroVector, BoxStart = FVector2D::ZeroVector; // in pixels
	bool bBoxing = false;
	/** The share of the thinking time left for a choice, or 0 without one. */
	float Thinking = 0;

private:
	AFightHud* Screen() const;
	void ReadMouse();
	void Buttons(float Seconds);
	void Select(int32 Id, bool bAdd);
	void SelectRole(int32 Which);    // -1 is everybody
	void SelectBox(bool bAdd);
	void SendThem();
	void MakeCall(ECall Kind);
	void Command(EOrder Kind, const FVector& Point = FVector::ZeroVector);
	void OrderInterrupt();
	void OrderTaunt();
	void OrderSpecial(int32 Index);
	void OrderRaise(int32 Id);       // 0: whoever is needed most
	void SlowDown();
	int32 UnitAt(const FVector2D& Pixel) const;
	FVector Ground(const FVector2D& Pixel) const;
	FVector Sideways() const;       // to the right as the player sees it
	void ShowMark(const FVector& Where, float Size, const FLinearColor& Colour, float Strength);
	void RunTry(float Seconds);

	UPROPERTY(Transient) TArray<FGroundMark> Marks;
	UPROPERTY(Transient) TObjectPtr<UMaterialInterface> MarkPaint;
	int32 MarksUsed = 0;
	struct FSpot { FVector Where; float Age; FLinearColor Colour; };
	TArray<FSpot> Spots;            // where people were sent, fading

	FVector2D TurnFrom = FVector2D::ZeroVector, TurnStart = FVector2D::ZeroVector;
	float Speed = 1;                // of the whole game, slow while there is something to decide
	bool bTurning = false, bByMouse = false, bRaging = false;

	// -FightTry="3:F1;4:To@960/500;4.1:LeftMouseButton" presses real keys at those seconds, for tests without a player
	struct FTry { float At; FString What; };
	TArray<FTry> Tries;
	TArray<FKey> Held;
	float Lived = 0;
	bool bTestMouse = false;
};
