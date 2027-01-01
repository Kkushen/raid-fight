#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Pawn.h"
#include "HandPlayer.h"
#include "MeasuredGame.h"
#include "PaintedHud.h"
#include "GuildRules.h"
#include "PracticeRules.h"
#include "Handout.h"
#include "RaidRules.h"
#include "LoungeGame.generated.h"

class AFighter;
class USceneCaptureComponent2D;
class UCameraComponent;
class UPrimitiveComponent;

/** What the player looks at in the lounge. Everything before Raider is a thing in the room with a key of its own. Own is the page where the player makes a raider, Opening tells a new guild what this is all about, and Ending how it ends. Raider counts through Members, Recruit through Recruits. */
enum class EPlace : int32 { Nothing = -1, Loot, Roster, Merchant, Quests, War, Guild, Things, Own = 90, Opening, Ending, Raider = 100, Recruit = 200 };

/** A thing in the room that opens a screen. The level marks its parts with a tag. */
struct FThing
{
	const TCHAR* Tag;
	const TCHAR* Name;
	FKey Key;
	FBox Room = FBox(ForceInit);
	TArray<TWeakObjectPtr<UPrimitiveComponent>> Parts;
};

/** The raider the player is making, as far as they are. In OwnRaider.cpp. */
struct FNewcomer
{
	static constexpr int32 All = 8, Most = 4, Longest = 12; // points, points on one habit, letters
	FString Name;
	int32 Class = 0;            // one of Classes
	int32 Look = 0;             // as RfMember.Outfit, so it can be higher than the class has looks
	int32 Trait = 0;            // RfTalent.Id
	TArray<int32> Points;       // on each of Habits

	TArray<RfClass> Classes;    // by their role
	TArray<RfTalent> Traits;    // that suit this class
	TArray<RfStat> Habits;
	FString Problem;            // with the name or the look, or empty

	/** Call before anything else here, and after every change. */
	void Read(const TArray<RfMember>& Members, bool bFounding = false);
	int32 Left() const;
	FString Id() const;         // of the class
	/** The number for one of the looks, or INDEX_NONE if somebody has it and others are free. Once all are worn, each can be worn again. */
	int32 Outfit(int32 Which, const TArray<RfMember>& Members, bool bFounding = false) const;
	void Become(int32 Which, const TArray<RfMember>& Members, bool bFounding = false);
	/** Spends points on a habit, or takes them back. */
	void Spend(int32 Habit, int32 By);
};

/** The guild's own room between raids: the raid hangs around, and the furniture opens the screens. The game starts here. */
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
	/** A little above it, for its name. */
	FVector Above(EPlace What) const;
	/** The arena, with this boss from the war table. */
	static void GoTo(const UObject* From, int32 Which, int32 In);
	/** Back into the lounge from wherever this is. */
	static void GoHome(const UObject* From);
	/** The one after him on the war table, or INDEX_NONE if there is none or he cannot be fought yet. */
	static int32 NextOf(const FString& Id, int32 In);
	/** Leaves for the raid. */
	void SetOut();

	/** A member or a recruit, or null. */
	const RfMember* Who(EPlace What) const;
	/** Somebody as they stand in the room, or null. */
	AFighter* Body(int32 Id) const;

	/** Reads the guild again. Call after every change. */
	void Reread();
	bool bScreensDirty = true;
	void Furnish();
	void ProjectArena();
	FVector ChartGate = FVector::ZeroVector;
	/** The same after somebody came or went. */
	void Changed() { Reread(); Gather(); }
	/** Who this is about to read: stats, spells and talents. */
	void Study(const RfMember& Of);
	void Study(const RfLeader& Of);
	/** What the merchant has: first the items on the shelf, then the supplies. */
	void Look(int32 InWanted) { Wanted = InWanted; Buyer = INDEX_NONE; Reread(); }

	/** Of the boss on this place of the war table, or null. */
	const RfRung* RungOf(int32 Which, int32 In) const;
	int32 NextUnbeaten() const;
	/** Why the chosen boss cannot be fought now, or empty. */
	FString Closed() const;
	/** Whom you last took to the chosen boss. Empty if they are the ones who come now, or if one of them has left the guild. */
	TArray<FString> LineUp() const;
	void TakeLineUp();
	/** What was packed for the last fight that had supplies, by its place in Offers. Empty once something is packed. */
	TArray<int32> LastSupplies() const;

	RfTown Town{};
	RfManager Manager{};        // the player's own level
	TArray<RfManagerTalent> ManagerTalents;
	RfPool Pool{};
	RfRival Rival{};
	TArray<RfRung> Ladder;
	TArray<RfRound> Rounds;
	TArray<RfNews> News;
	TArray<RfNews> Ending;      // while it waits to be read
	TArray<RfMember> Theirs;    // the rival's
	TArray<RfMember> Members, Recruits; // the party in the order of the raid, with the bench between them
	TArray<TArray<RfItem>> Worn; // of each member
	TArray<RfQuest> Quests;
	TArray<RfItem> Shelf;
	TArray<RfLeader> Leaders;   // whoever is hired comes first
	TArray<RfOffer> Offers;
	TArray<RfGroup> Groups;     // the parties, the player's first
	int32 Wanted = 0;           // at the merchant
	TArray<RfGain> Wanting;     // what that would mean for each member
	int32 Buyer = INDEX_NONE;   // the member it is for
	int32 Studied = 0;          // whose the next three are
	TArray<RfStat> Stats;
	TArray<RfSkill> Skills;
	TArray<RfPick> Talents;
	FHandout Loot;
	FNewcomer Newcomer;
	int32 Difficulty = 0;

	TArray<FThing> Things;
	int32 Boss = 0;             // the one chosen on the war table
	int32 Leading = 0;          // the co-leader whose sheet is open there instead, or 0
	struct FGoal { FString Id; int32 Size; }; // 5 for the party, 20 for the raid, however many that are today, and 1 for the training yard
	/** "Somebody, the Something" */
	static FString Called(int32 Which);
	/** Where this boss is among Bosses, or INDEX_NONE. */
	static int32 PlaceOnTable(const FString& Id);
	/** What can be chosen on the war table: every boss of the rules in the order they are met, and the training yard at the end. */
	static const TArray<FGoal>& Bosses();

protected:
	virtual FString Doing() const override { return TEXT("in the lounge"); }

private:
	/** Somebody of the guild on a sofa, and what they wear. */
	struct FGuest { int32 Id, Seat; FName Part; };
	/** Two of the guild sit down, and whoever left it or changed clothes gets up. */
	void Gather();
	/** Has the next fight loaded while the player looks around. */
	void Prepare();
	bool bMissing = false;      // somebody of the guild is still on their way
	int32 Prepared = -1;        // for this boss
	EPlace PlaceOf(int32 Id) const;

	TArray<FGuest> Guests;
	UPROPERTY(Transient) TArray<TObjectPtr<AFighter>> Bodies; // as Guests
	float Left = 0;             // of a step
	bool bLeaving = false;
};

UCLASS()
class RAID_API ALoungePlayer : public AHandPlayer
{
	GENERATED_BODY()

public:
	virtual void PlayerTick(float Seconds) override;
	virtual void EndPlay(const EEndPlayReason::Type Reason) override;
	FVector2D PreviousPointer = FVector2D::ZeroVector;
	float IdleTime = 0;
	void Open(EPlace What);
	/** To the next tab, or with -1 to the one before. */
	void Step(int32 By);
	/** Under which tab the open page lies. */
	EPlace Tab() const;
	/** The pages that follow character creation on a new guild. */
	static int32 IntroPages();
	void TurnIntro(int32 By);
	void SkipIntro();
	int32 Picks = 0, ChildTab = 0;
	int32 PickCount(int32 Job) const;
	/** The end was read. Back into the room. */
	void CloseEnding();
	virtual bool Types() const override { return Opened == EPlace::Own || bNaming; }
	/** Puts what was typed in this frame into the name. */
	void Type(FString& Name);
	bool bNaming = false;
	FString GuildDraft;
	void FinishName(bool bSave);
	virtual bool InputKey(const FInputKeyEventArgs& Args) override;

	EPlace Hovered = EPlace::Nothing, Opened = EPlace::Nothing;
	float Since = 0;            // seconds the open screen has been there
	bool bTraining = false;     // the second page of a raider
	bool bGround = false;       // the war table explains the areas on the ground instead of the boss
	int32 Intro = 0;            // the page of the intro
	bool bHistory = false;
	bool bContracts = false;
	bool bManager = false;      // the guild's second page: the player's own talents
	FString Picked;             // the one of those that a point would go into. It is for good, so that takes a second step
	/** Puts the point there. */
	void Learn();
	/** Picks the next talent that can be learned, or the one before. */
	void Pick(int32 By);
	int32 Page = 1;             // of the roster: the party with this number, or 0 for the raid

private:
	TArray<FKey> Typed;         // since the last frame, while a text is open
};

/** The fixed view is shared by the room capture and mouse picking. */
UCLASS(Transient)
class RAID_API ALoungeCamera : public APawn
{
	GENERATED_BODY()

public:
	ALoungeCamera();
	void UpdateRoom(bool bChanged, FIntPoint Size);
	UPROPERTY(Transient) TObjectPtr<UTextureRenderTarget2D> RoomView;

protected:
	/** It stands still: whatever moves in the picture gets blurred and flickers. */
	virtual void BeginPlay() override;

private:
	UPROPERTY() TObjectPtr<UCameraComponent> Camera;
	UPROPERTY() TObjectPtr<USceneCaptureComponent2D> Capture;
	double RefreshAt = 0;
	bool bPending = true;
};

UCLASS(Transient)
class RAID_API ALoungeHud : public APaintedHud
{
	GENERATED_BODY()

public:
	virtual void DrawHUD() override;
	virtual bool CanSwitch() const override { return true; }
	virtual void Switched() override;

	/** The usual thing for what the mouse is on, without a detour: a raider changes sides, and a piece goes to whoever gains most. */
	void Quick(const FVector2D& Pixel);
	/** The next raider on the roster, or the one before. */
	void Turn(int32 By, bool bUnspent = false);
	/** Whether the mouse is on a screen instead of in the room. */
	bool Covers(const FVector2D& Pixel) const { return bFull || Pixel.Y < 80 * Unit; }

private:
	/** Darkens the room and finds the places: a list on the left from PX on, LW wide, and a sheet on the right from SX on, SW wide. */
	void Page();
	void DrawNav();
	void HallScreens();
	void QuestArt(const FString& Name, float X, float Y, float W, float H);
	void DrawRoster();
	/** How many talents somebody has to choose. Undecided counts the points as well. */
	static int32 TalentsOf(const RfMember& Who) { return FMath::Max(0, Who.Undecided - Who.Points); }
	/** The mark of somebody who has. */
	void Note(float X, float Y, float R);
	/** How good a player somebody is: one star for the weak, three for the best. X is the middle of the first. */
	void Stars(int32 Tier, float X, float Y, float R);
	/** One of the raiders in the list, or a free place. */
	void DrawRaider(const RfMember* Who, EPlace What, float X, float Y, float Size, float Height = 0);
	void DrawSheet(const RfMember& Who, bool bRecruit);
	void DrawCharacter(const RfMember& Who, bool bRecruit, float In, float Room);
	void DrawTraining(const RfMember& Who, bool bRecruit, float In, float Room);
	/** One line of somebody's sheet. Part is how full its bar is, or -1 without one. Do pays for a drill, and without it there is no button. */
	void DrawStat(const RfStat& Stat, const FString& Drawn, float X, float Y, float W, float Part, const FLinearColor& Bar, TFunction<void()> Do);
	/** Rows of two. Do chooses one, and without it they can only be looked at. */
	void DrawTalents(float X, float Y, float W, float H, TFunction<void(const FString&)> Do, float TipX = 0);
	void DrawMerchant();
	void DrawQuests();
	/** The page where the player makes a raider of their own. In OwnRaider.cpp. */
	void DrawOwn();
	/** What a new guild sees first, page by page. In Intro.cpp. */
	void DrawOpening();
	void IntroStory(float X, float W);
	void IntroFive(float X, float W);
	void IntroTalents(float X, float W);
	void IntroGear(float X, float W);
	void IntroDraft(float X, float W);
	int32 DraftTab = 0;
	bool bPinnedVolunteer = false;
	FString PreviewClass;
	int32 PreviewTrait = 0;
	TArray<RfSkill> ChildSkills;
	TArray<RfPick> ChildTalents;
	void PreviewTabs(int32& Current, const FString& First, float X, float Y, float W);
	void PreviewKit(int32 At, const FString& Class, const TArray<RfSkill>& Spells, const TArray<RfPick>& Picks, float X, float Y, float W, float H);
	void IntroManager(float X, float W);
	void IntroWay(float X, float W);
	/** The five in a row, to choose the one a page is about. */
	const RfMember* IntroFaces(float X, float W, float Y, float Size);
	int32 IntroWho = INDEX_NONE; // among Members
	FString IntroPathOf;        // whose the next ones are
	TArray<RfItem> IntroPath;
	/** What the player reads after the last raid boss on heroic, once. In OwnRaider.cpp. */
	void DrawEnding();
	/** The sign of that raider. */
	void Crown(float X, float Y, float R);
	/** Dropped on the party or the bench, maybe on somebody who then goes the other way. Recruits are hired. */
	void Reseat(int32 Which, bool bParty, int32 Instead = INDEX_NONE);
	/** To the party the page is about, or to the raid. */
	bool Comes(const RfMember& Who) const { return Player->Page ? Who.Group == Player->Page : Who.InRaid != 0; }
	/** Whose sheet is open as long as nobody was clicked: the first one the page is about. */
	TArray<int32> RosterOrder() const;
	int32 FirstRaider = 0;
	/** Where a party goes and who leads it: everything there is to choose from in one row. */
	void DrawOrders(int32 Page, float Y);
	void DrawWar();
	/** What the areas on the ground mean, on the sheet of the war table. */
	void DrawGround();
	/** The hall, the news, and the other guild. In GuildPage.cpp. */
	void DrawGuild();
	void DrawContracts();
	void DrawHistory();
	void SelectPull(int32 Pull, int32 Kind, int32 Who = -1);
	TArray<RfReview> PastReview;
	TArray<RfPast> PastFights, PastTeam, PastAbilities;
	int32 PastPull = 0, PastKind = 0, PastWho = -1, PastPage = 0;
	void DrawHall(float X, float Y, float W);
	/** The player's own level and talents. In ManagerPage.cpp. */
	void DrawManager();
	/** The button that turns the page to those, and back. */
	void TurnToManager(float X, float Y, float W);
	/** Two numbers and a bar from the middle for each guild. */
	void DrawAgainst(const FString& Name, float Ours, float Theirs, float X, float Y, float W, bool bWhole);
	/** How many bosses each had beaten after every fight. */
	void DrawRace(float X, float Y, float W, float H);
	/** Story and mechanics. */
	void DrawBriefing(float X, float Y, float W, float End);
	/** What a boss asks for and what a win brings. */
	void DrawTerms(const RfRung& Rung, bool bAll, float X, float Y, float W);
	/** Whoever leads next to the player, and who could. */
	void DrawLeaders(float X, float Y, float W, float H);
	void DrawLeader(const RfLeader& Who);
	/** The two calls somebody sees best and hardly ever. */
	void DrawEyes(const RfLeader& Who, float X, float Y, float R);
	void DrawChest();
	void DrawEmpty(const FString& Symbol, const FString& Text);
	void DrawNames();
	/** Whoever comes along to this boss. Click one to see them. */
	void DrawTag(const FString& Tag, float X, float Y);
	void DrawTags(const RfMove& Move, float X, float Y, float W);
	void DrawParty(bool bAll, float X, float Y, float W);
	FString Named(int32 Member) const;

	UPROPERTY(Transient) TObjectPtr<ALoungeGame> Game;
	UPROPERTY(Transient) TObjectPtr<ALoungePlayer> Player;
	bool bFull = false;         // a page covers the room
	float PX = 0, LW = 0, SX = 0, SW = 0;
	int32 BriefOf = INDEX_NONE, BriefHard = 0; // the boss and the difficulty these belong to
	RfBoss Brief{};
	TArray<RfMove> BossMoves;
	int32 Reading = 0;          // the move whose text is shown, when there is no room for all
	int32 Sacking = 0;          // who is dismissed with one more click
};
