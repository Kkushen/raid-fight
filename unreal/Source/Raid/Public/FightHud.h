#pragma once

#include "CoreMinimal.h"
#include "FightKeys.h"
#include "GuildRules.h"
#include "Handout.h"
#include "PaintedHud.h"
#include "RaidRules.h"
#include "FightHud.generated.h"

class AFightDirector;
class AFighter;
class ARaidCommander;
class FRules;
enum class ECall : int32;
enum class EOrder : int32;
struct FComing;

/** The boss above, what he does next on the right, the raid on the left, and the raid leader's buttons below. */
UCLASS(Transient)
class RAID_API AFightHud : public APaintedHud
{
	GENERATED_BODY()

public:
	virtual void DrawHUD() override;
	void Watch(AFightDirector* InDirector);

	/** What can be pressed at this pixel. */
	EButton Under(const FVector2D& Pixel) const;
	/** The button lights up. */
	void Flash(EButton What) { Flashes.Add((int32)What, 1.f); }
	/** The player called something out. How well it was timed comes with the event. */
	void Called(ECall Kind);
	/** The player gave a command. What the raid makes of it is shown as they carry it out. */
	void Commanded(EOrder Kind);
	/** The player said this out loud. */
	void Decided(const FString& Words);
	/** Shows this list of the meter, or folds it away. */
	void ShowMeter(int32 Which) { Meter = Meter == Which ? -1 : Which; MeterFrom = 0; }
	/** The wheel turns a list here, and not the camera. */
	bool Scrolls(const FVector2D& Pixel) const { return Rolls.bIsValid && Rolls.IsInside(Pixel); }
	/** Moves the part under the mouse along, or puts it back. */
	void MoveParts(bool bPressed, bool bHeld, bool bBack);
	/** A short remark to the player. */
	void Hint(const FString& Text);
	/** After the fight: what is to be handed out, and whether its page is open. */
	FHandout Loot;
	bool bHanding = false;
	int32 PinnedRaider = 0;
	/** After the fight: the page that says who did what with which ability, and when. */
	bool bLog = false;
	bool bRecap = false;
	void TurnLog(int32 Tab);
	void StepLog(int32 By);
	/** Abilities, or whom they went to. */
	void SwapLog() { bLogEnds = !bLogEnds; LogRow = 0; }
	/** Nobody can hear that. */
	void Muted() { Hush = 0.4f; }

	/** Somebody has already warned them of this. */
	bool IsCalled(const FComing& Next) const;
protected:
	virtual bool CanArrange() const override;
	virtual void StartArranging() override;

private:
	/** Where a part belongs, in units. */
	FBox2D HomeOf(EPart Part) const;
	/** How far it was moved, but never off the screen. */
	FVector2D ShiftOf(EPart Part) const;
	FBox2D PlaceOf(EPart Part) const { return HomeOf(Part).ShiftBy(ShiftOf(Part)); }
	bool IsThere(EPart Part) const;
	/** The smallest one at this pixel, or Count. */
	EPart PartAt(const FVector2D& Pixel) const;
	void DrawParts();
	/** Which corner the meter has, and how many lines. */
	FBox2D MeterHome(int32& Rows) const;
	void Button(EButton What, int32 Icon, float X, float Y, float Size, const FString& Key, const FString& Name, float Cool, float Lit, bool bSquare);
	/** What a boss is about to do, in a diamond: its painting, or that of the Else that answers it. */
	void Sign(const FString& Name, float X, float Y, float R, const FLinearColor& Line, const FString& Else);
	/** Whoever stands at this place now, with their key. */
	void Slot(EButton Place, float X, float Y, float Size, bool bSquare);
	/** Whether anybody stands there who has a use in this fight. */
	bool Shows(EButton Place) const;
	/** The squares of a part, side by side in its middle. */
	void Squares(EPart Part, TConstArrayView<EButton> Whose);
	void DrawLust();
	void DrawEnd();
	void Tab(EButton What, float X, float Y, float W, const FString& Text, bool bOn);

	void DrawBoss(const RfUnit& Boss);
	void DrawRaid();
	void DrawComing();
	/** The curve of the rules under a timer, and where on it the raid is. To see how it behaves: the settings can turn it off. */
	void DrawCurve(float X, float Y, float W, float H, float In, bool bCalled);
	void DrawButtons();
	/** A screen less wide than 16:9: the buttons of the right corner go to the top. */
	bool IsTight() const { return Across < 1900; }
	void DrawCommands();
	void DrawRage();
	/** What pressing this would add to the rage, or 0. */
	float PriceOf(EButton What) const;
	void DrawPull();
	void DrawSpecials();
	void DrawChoice();
	void DrawCard();
	/** The raider the orders are for, and the enemy last clicked on, to the left above the buttons. */
	void DrawTargets();
	/** The only one selected, or null. */
	const RfUnit* Alone() const;
	void DrawOverHeads();
	/** Over whoever the boss will shoot. */
	void DrawNamed();
	void DrawNews();
	void Happened(const RfEvent& Event);
	struct FFall { int32 Who; float At; TArray<RfHit> Hits; };
	/** What the enemy has put on this raider. What a healer can take off comes first. */
	struct FRaidLabel
	{
		int32 NameId = -1, KindId = -1, SpecialId = -1;
		FString Name, Kind, Special;
		FLinearColor Colour;
		int32 NameSize[4] = {};
		TArray<RfAura, TInlineAllocator<3>> Ills;
	};
	TArray<FRaidLabel> RaidLabels;
	float LabelScale = 0, AuraTime = -1;
	int32 SpecialSize = 11;
	void PrepareRaid();
	const FFall* LastFall(int32 Who) const;
	/** Answers where the next one would begin. */
	float DrawFall(const FFall& Fall, float X, float Y, float W, int32 Most = 5);
	void DrawMeter(float X, float Y, float W, int32 Rows);
	/** Which abilities this list of the meter comes from, for one raider. In FightLog.cpp, like the page. */
	void DrawWork(const RfUnit& Who, float X, float Y, float W);
	void ReadLog();
	void DrawLog();
	void DrawFlow(float X, float Y, float W, float Long);
	void DrawLogDeaths(float X, float Y, float W);
	/** Lets the wheel turn a list of the page. First is the line on top. */
	void Wheel(int32& First, int32 Rows, int32 All, float X, float Y, float W, float H);
	/** The deaths, the latest first. Pointing at one shows what led to it. */
	void DrawDeaths(float X, float Y, float W, int32 Rows);
	/** Lets the wheel turn a list that is longer than its place. Answers which line is the first. */
	int32 Roll(float X, float Y, float W, int32 Rows, int32 All);
	bool Above(const AFighter* Who, float Up, FVector2D& At) const;

	UPROPERTY(Transient) TObjectPtr<AFightDirector> Director;
	UPROPERTY(Transient) TObjectPtr<ARaidCommander> Leader;
	const FRules* Rules = nullptr;  // while drawing

	struct FPlace { FBox2D Where; EButton What; };
	TArray<FPlace> Places;          // everything pressable, in pixels, as last drawn
	TMap<int32, float> Flashes;

	struct FBubble { int32 Who; FString Text; float Age; };
	struct FFloater { FVector Where; FString Text; FLinearColor Colour; float Age, Drift; int32 Size; };
	struct FNews { FString Text; FLinearColor Colour; float Age; };
	TArray<FBubble> Bubbles;
	TArray<FFloater> Floaters;
	TArray<FNews> News;
	FNews Shout{ FString(), FLinearColor::White, 100 }, Verdict{ FString(), FLinearColor::White, 100 }, OtherShout{ FString(), FLinearColor::White, 100 };

	EPart Held = EPart::Count;      // in the hand
	FVector2D HeldFrom = FVector2D::ZeroVector, HeldWas = FVector2D::ZeroVector;
	void Yell(const FString& Words, const FLinearColor& Colour);
	float Hush = 0;                 // how much of the red of a lost voice is on the screen
	float FollowSum = 0, CountAge = 10;
	int32 Followed = 0, Count = 0;
	TSet<int32> Heard;              // who has answered the latest shout

	float EndedAt = -1;             // by Clock
	bool bBooked = false;           // the guild fought, and the rest says what it got
	TArray<RfOther> Others;         // the parties that were somewhere else in the meantime
	bool bNext = false;             // there is another boss after this one
	RfReport Report{};
	TArray<RfQuest> Finished;
	TArray<RfMember> After;         // everybody, afterwards
	/** Below one of the drops: who has it, or nothing while it waits. */
	void DrawDrop(int32 Which, float X, float Y, float W, float H);
	/** Nobody has this item yet. */
	bool Waits(int32 Item) const;
	/** Whoever was in the fight, to give something to. Answers where they end. Risen: who has a new level. */
	void DrawTakers(float W, const TArray<FString>& Risen);
	TArray<FFall> Falls;
	float Due[5] = { -100, -100, -100, -100, -100 }; // when the thing comes that was last called, for every call
	TArray<int32> SecondCalls;
	int32 CallTotal = 0;
	FString LastSecondCall, SecondFocus;
	int32 BestCall = -1, WeakCall = -1, LatestCall = -1;
	TOptional<FVector2D> SecondTip;
	void DrawSecondTip();
	int32 LastCallTime[5] = { -1, -1, -1, -1, -1 };
	FString SecondName;             // of whoever leads next to the player
	struct FMeterRow
	{
		int32 Unit;
		float Much;
		RfMeter Of;
		FString Name, Amount, Rate, Share;
		FLinearColor Colour;
	};
	TArray<FMeterRow> MeterRows;
	float MeterTime = -1;
	int32 MeterKind = -1;
	bool bFinalMeter = false;
	int32 Meter = 0;                // damage, healing, taken, kicks, deaths, or -1: folded away
	int32 MeterFrom = 0;            // its first line
	int32 LogTab = 0, LogWho = 0;   // damage, healing, taken or deaths, and of whom. 0 is everybody
	bool bLogEnds = false;          // by whoever was at the other end, and not by ability
	int32 LogFirst = 0, LogRow = 0; // the first line of both lists
	float LogFrom = 0, LogTo = 0;   // the part of the fight that is looked at, in seconds since the pull. LogTo 0 is all of it
	float LogGrab = -1;             // where the mouse went down on the curve
	FString LogAsked;               // what the lists below were added up for
	TArray<RfReview> DispelReview;
	TArray<RfSum> LogRaid, LogRows;
	TArray<float> LogFlow, Smoothed;
	float LogPeak = 1, WorkAt = -1;
	int32 WorkId = 0, WorkMeter = -1;
	TArray<RfSum> Work;
	TArray<int32> LogOrder;         // the raiders as they stand there
	FBox2D Rolls = FBox2D(ForceInit); // where the wheel turns it, in pixels. Not valid while everything fits
	static constexpr int32 Timers = 5;
	FString TimerOf[Timers];        // what each place in the list of timers is for, also while nothing is there
	int32 LostOf = 0;
	float Lost = 1;                 // the health of the boss a moment ago
	float ShieldWas = 0;            // the most that what protects the boss could take
	TMap<int32, float> Spoke, Said; // who spoke when, and which words
	float Spoken = -100;

	float Clock = 100;              // so that nobody has just said anything
};
