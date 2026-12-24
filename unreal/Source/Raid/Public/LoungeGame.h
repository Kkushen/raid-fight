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
class UCameraComponent;
class UPointLightComponent;
class UPrimitiveComponent;

/** What the player looks at in the lounge. Everything before Raider is a thing in the room with a key of its own. Raider counts through Members, Recruit through Recruits. */
enum class EPlace : int32 { Nothing = -1, Loot, Roster, Merchant, Quests, War, Guild, Things, Raider = 100, Recruit = 200 };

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
	/** The arena, with this boss from the war table. */
	static void GoTo(const UObject* From, int32 Which, int32 In);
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
	void Pick(int32 InPicked) { Picked = InPicked; Reread(); }
	/** Hands the picked item to this member, and hears what they say. */
	void Give(int32 To);
	/** The same after somebody came or went. */
	void Changed() { Reread(); Gather(); }
	/** Who this is about to read: stats, spells and talents. */
	void Study(const RfMember& Of);
	void Study(const RfLeader& Of);
	/** What the merchant has: first the items on the shelf, then the supplies. */
	void Look(int32 InWanted) { Wanted = InWanted; Reread(); }

	/** Of the boss on this place of the war table, or null. */
	const RfRung* RungOf(int32 Which, int32 In) const;
	/** Why the chosen boss cannot be fought now, or empty. */
	FString Closed() const;
	/** Whom you last took to the chosen boss. Empty if they are the ones who come now, or if one of them has left the guild. */
	TArray<FString> LineUp() const;
	void TakeLineUp();
	/** What was packed for the last fight that had supplies, by its place in Offers. Empty once something is packed. */
	TArray<int32> LastSupplies() const;

	RfTown Town{};
	RfPool Pool{};
	RfRival Rival{};
	TArray<RfRung> Ladder;
	TArray<RfRound> Rounds;
	TArray<RfNews> News;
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
	int32 Studied = 0;          // whose the next three are
	TArray<RfStat> Stats;
	TArray<RfSkill> Skills;
	TArray<RfPick> Talents;
	TArray<RfItem> Chest;       // best first
	TArray<RfGain> Gains;       // of the picked item, for each member
	TMap<int32, TArray<int32>> Finer; // by the id of a member, for every slot: what in the chest would be the most better, or INDEX_NONE
	TArray<int32> Spare;        // what in the chest is better for nobody
	int32 Picked = 0, Above0 = 0; // in the chest, and the first one shown
	FString Thanks;             // what the last one to get something said
	int32 Difficulty = 0;
	static constexpr int32 ChestAcross = 4;
	static constexpr int32 ChestSeen = 2 * ChestAcross; // cards
	/** The furthest the chest can be scrolled, always by whole rows. */
	int32 LastAbove() const { return FMath::Max(0, FMath::DivideAndRoundUp(Chest.Num(), ChestAcross) * ChestAcross - ChestSeen); }

	TArray<FThing> Things;
	int32 Boss = 0;             // the one chosen on the war table
	int32 Leading = 0;          // the co-leader whose sheet is open there instead, or 0
	struct FGoal { const TCHAR* Id; int32 Size; };
	/** "Somebody, the Something" */
	static FString Called(int32 Which);
	/** Where this boss is among Bosses, or INDEX_NONE. */
	static int32 PlaceOnTable(const FString& Id);
	static const FGoal Bosses[14]; // the last one is no boss but the training yard

protected:
	virtual FString Doing() const override { return TEXT("in the lounge"); }

private:
	/** Somebody of the party in the room, who now and then goes from one of two places to the other. */
	struct FGuest { int32 Id, Spot; int32 At = 0; float Until = 0; FVector2D Now; bool bWalks = false; };
	/** The party comes in, and whoever went to the bench leaves. */
	void Gather();
	EPlace PlaceOf(int32 Id) const;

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
	bool bTraining = false;     // the second page of a raider
	int32 Page = 1;             // of the roster: the party with this number, or 0 for the raid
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
	/** The usual thing for what the mouse is on, without a detour: a raider changes sides, and a piece goes to whoever gains most. */
	void Quick(const FVector2D& Pixel);
	/** The next raider on the roster, or the one before. */
	void Turn(int32 By);
	/** Whether the mouse is on a screen instead of in the room. */
	bool Covers(const FVector2D& Pixel) const { return bFull || Pixel.Y < 80 * Unit; }

private:
	/** Darkens the room and finds the places: a list on the left from PX on, LW wide, and a sheet on the right from SX on, SW wide. */
	void Page();
	void DrawNav();
	void DrawRoster();
	/** One of the raiders in the list, or a free place. */
	void DrawRaider(const RfMember* Who, EPlace What, float X, float Y, float Size);
	void DrawSheet(const RfMember& Who, bool bRecruit);
	void DrawCharacter(const RfMember& Who, bool bRecruit, float In, float Room);
	void DrawTraining(const RfMember& Who, bool bRecruit, float In, float Room);
	/** One line of somebody's sheet. Part is how full its bar is, or -1 without one. Do pays for a drill, and without it there is no button. */
	void DrawStat(const RfStat& Stat, const FString& Drawn, float X, float Y, float W, float Part, const FLinearColor& Bar, TFunction<void()> Do);
	/** Rows of two. Do chooses one, and without it they can only be looked at. */
	void DrawTalents(float X, float Y, float W, float H, TFunction<void(const FString&)> Do);
	void DrawMerchant();
	void DrawQuests();
	/** Everybody in a row with what this item would mean for them. Answers who would gain most. */
	int32 DrawTakers(const TArray<RfGain>& Gains, int32 Chosen, float X, float Y, float W, TFunction<void(int32)> Do, FName Kind = FName(), TFunction<void(int32 To, int32 Which)> Get = nullptr);
	/** In the hand. */
	void DrawPiece(const RfItem& Item, float X, float Y);
	/** Dropped on the party or the bench, maybe on somebody who then goes the other way. Recruits are hired. */
	void Reseat(int32 Which, bool bParty, int32 Instead = INDEX_NONE);
	/** To the party the page is about, or to the raid. */
	bool Comes(const RfMember& Who) const { return Player->Page ? Who.Group == Player->Page : Who.InRaid != 0; }
	/** Whose sheet is open as long as nobody was clicked: the first one the page is about. */
	int32 FirstOf() const { return FMath::Max(0, Game->Members.IndexOfByPredicate([this](const RfMember& One) { return Comes(One); })); }
	/** Where a party goes and who leads it: everything there is to choose from in one row. */
	void DrawOrders(int32 Page, float Y);
	/** The hired one who leads this party, or null. */
	const RfLeader* LeaderOf(int32 Page) const { return Game->Leaders.FindByPredicate([Page](const RfLeader& One) { return One.Hired && One.Group == Page; }); }
	void DrawWar();
	/** The hall, the news, and the other guild. In GuildPage.cpp. */
	void DrawGuild();
	void DrawHall(float X, float Y, float W);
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
	void DrawParty(bool bAll, float X, float Y, float W);
	FString Named(int32 Member) const;

	UPROPERTY(Transient) TObjectPtr<ALoungeGame> Game;
	UPROPERTY(Transient) TObjectPtr<ALoungePlayer> Player;
	bool bFull = false;         // a page covers the room
	float PX = 0, LW = 0, SX = 0, SW = 0;
	int32 Taker = 0, TakerOf = 0; // who is to get the piece from the chest, and which piece that was
	int32 BriefOf = INDEX_NONE; // the boss these belong to
	RfBoss Brief{};
	TArray<RfMove> BossMoves;
	bool bClearing = false;     // the rest is sold with one more click
	int32 Sacking = 0;          // who is dismissed with one more click
};
