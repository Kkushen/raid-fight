#pragma once

#include "CoreMinimal.h"
#include "RaidRules.h"
#include "GuildRules.h"
#include "PracticeRules.h"

// These follow the enums of the same meaning in sim/. BridgeTests checks that the numbers match.
enum class EOrder : int32 { Move, Interrupt, Defensive, Focus, Spread, Stack, Burst, Taunt, TurnBoss, DragBoss, Shift, GetIn, GetOut, Behind, Hold, Home, Burn, PlaySafe, HealUp, Calm, Hype, Special, Save, Raise, Dispel };
constexpr int32 OrderKinds = 25;
enum class ECall : int32 { Dodge, Brace, Kick, Adds, Gather, Count };
enum class ELog : int32 { Damage, Healing, Taken, Casts, Avoidable, Overheal };
enum class ESplit : int32 { Raider, Ability, Other };
enum class EHappening : int32
{
	CastStart, CastDone, CastCancelled, Interrupted, Launch, Damage, Heal, Swing,
	HazardSpawn, HazardImpact, Death, Callout, OrderFollowed, Defensive, AddSpawn, Phase, Victory, Wipe,
	SpellHit, AuraApplied, AuraRemoved, Absorb, Knockback, Taunt, Soaked, Social, Called, Countdown, Raised, Leap, Blocked, Critical, Dispelled, Overheated, Ignored
};
constexpr int32 RoleTank = 0, RoleHealer = 1, RoleBoss = 100, RoleAdd = 101; // 102: a brother nobody can hurt

/** Something the boss will do, and when the raid has to react. */
struct FComing
{
	FString Name;
	int32 School = 0;
	ECall Call = ECall::Dodge;
	float At = 0;
	FName Spell;
};

/** A turning point the player decides. Empty when there is none. */
struct FChoice
{
	FString Title, Text;
	TArray<TPair<FString, FString>> Options; // name, and what it means
};

/** One fight, run by the rules library. Everything here is on the game thread. */
class FRules
{
public:
	/** Null if the library is missing or refuses; the reason is in the log. */
	static TUniquePtr<FRules> Start(const FString& Boss, int32 Difficulty, int32 Size, int32 Seed, bool bWaits = false);
	/** One raider and dummies that never hit back. Talents are ids with commas between. */
	static TUniquePtr<FRules> StartPractice(const FString& Class, const FString& Talents, int32 Targets, int32 Seed);
	TArray<RfAction> Actions() const;
	void Perform(int32 Action, bool bAgain);
	void Rotate(bool bOn);
	/** With the guild's own five and what they wear. */
	static TUniquePtr<FRules> StartGuild(const FString& Boss, int32 Difficulty, int32 Seed, bool bWaits);
	/** Ends the fight for the guild: loot, moods, kills. Walking out of a pulled fight counts as a wipe. Answers the new items, once. */
	TArray<RfItem> Finish();
	~FRules();
	TArray<RfReview> Review() const;
	static TArray<RfReview> ReadReview(int32 Fight, int32 Pull);

	/** One twentieth of a second. False once the fight is over. With bLead, a script gives the orders. */
	bool Step(bool bLead);
	void Order(const FString& Who, int32 Kind, FVector2f Point = FVector2f::ZeroVector, const FString& Target = FString());

	/** Warns the raid. False while that call is still on cooldown. What it does is added to Events. */
	bool Call(ECall Kind);
	/** Counts down from three. */
	/** Before the pull: puts a raider there at once. False if it is too close to the boss. */
	bool Place(const FString& Who, FVector2f At);
	void Pull();
	/** What this would add to the rage right now, said to the whole raid. */
	float Price(ECall Kind) const { return PriceAt((int32)Kind); }
	float Price(EOrder Kind) const { return PriceAt((int32)ECall::Count + (int32)Kind); }
	/** The player has overheated and cannot say anything. */
	/** Whether an enemy is casting something that can be interrupted. */
	bool CanStop() const { return Units.ContainsByPredicate([](const RfUnit& U) { return U.Role >= RoleBoss && U.Alive && U.Casting && U.CanStop; }); }
	bool IsSilent() const { return State.SilentUntil > State.Time; }
	static constexpr float HotFrom = 0.6f; // from here on the raid minds
	static constexpr float OneRaider = 0.35f; // of the price, for each raider an order is meant for
	/** Answers the choice. -1 says nothing. */
	void Choose(int32 Option);
	/** What the raiders are like, in raid order. */
	TArray<RfPerson> People() const;
	/** What everybody has done and suffered so far, in raid order. */
	TArray<RfMeter> Meters() const;
	/** The log added up, the largest first. Who is an id, or empty for everybody. The times are those of State. */
	TArray<RfSum> Sums(ELog Kind, ESplit By, const FString& Who = FString(), float From = 0, float To = 1e9f) const;
	/** How much of it there was in each second since the pull. */
	TArray<float> Flow(ELog Kind, const FString& Who = FString()) const;
	/** The latest hits on this raider, oldest first. */
	TArray<RfHit> Recap(const FString& Who) const;
	bool Engaged() const { return State.PulledAt >= 0; }
	/** Whether a call that was worth this much was about as good as it gets. */
	bool IsGood(float Worth) const { return Worth > 0 && Worth >= Peak * GoodCall; }
	/** How well a call so many seconds ahead would get through, as a share of what this raid can do at best. */
	float Fits(float Ahead) const;
	/** Seconds ahead that are good for a call, and the best of them. They move as the raid gets tired. */
	float Early = 8, Best = 4, Late = 2;
	bool IsTime(float Ahead) const { return Ahead >= Late && Ahead <= Early; }
	static constexpr float GoodCall = 0.8f; // the share that counts as well timed
	/** Seconds since the pull. */
	float Clock() const { return Engaged() ? State.Time - State.PulledAt : 0; }

	static constexpr float StepSeconds = 0.05f;

	RfState State{};
	TArray<RfUnit> Units;    // raiders in raid order, then the boss, then adds
	TArray<RfZone> Zones;
	TArray<RfEvent> Events;  // of the latest step
	TArray<RfAura> Auras;    // on everybody
	TArray<FComing> Coming;  // soonest first
	FChoice Choice;
	float CallAt[(int32)ECall::Count] = {}; // when each call is ready again
	float OrderAt[OrderKinds] = {};         // and each order

	/** What a number stands for, such as a name or the id of a spell. */
	static const FString& Text(int32 Number);

private:
	explicit FRules(int32 InHandle) : Handle(InHandle) {}
	void Read();
	void ReadComing();
	void ReadCurve();
	/** After a call or an order, also while the fight is paused. The next step forgets what happened now, so it has to be read at once. */
	void ReadAnswer();
	float PriceAt(int32 Which) const;
	int32 Handle;
	TArray<float> Curve;     // one for every quarter of a second ahead
	float Peak = 0;
	int32 CurveAge = 0;      // steps since it was read
	bool bGuild = false;     // and not booked yet
};

/** Who a boss is and what he does, for reading before the fight. */
struct FBriefing
{
	RfBoss Boss{};
	TArray<RfMove> Moves;
	/** False for what is no boss. */
	static bool Read(const FString& Id, FBriefing& Into, int32 Difficulty = 0);
};

/** What there is to practise, and what it is worth. */
struct FPractice
{
	static TArray<RfClass> Classes();
	static TArray<RfTalent> Talents(const FString& Class);
	/** Plays several long fights in a moment. On any thread, once Classes has been asked for. */
	static bool Measure(const FString& Class, const FString& Talents, int32 Targets, RfMeasured& Into);
};

/** One of the player's games, for choosing between them. */
struct FSave
{
	int32 Number = 0;
	bool bPlaying = false, bDamaged = false; // a damaged one cannot be loaded
	FDateTime Played;                        // the last time, by the clock on the wall
	RfSave Has{};
};

/** The five between fights: who they are, what they wear, and the chest. Every change is saved at once. */
struct FGuild
{
	/** Loads the guild or founds one. -Guild=file uses another file, for trying things out. */
	static bool Open();
	/** Every game there is, the open one first and then the one played last. Reads all of them, so not in every frame. */
	static TArray<FSave> Saves();
	static bool Archive(int32 Number, int32 Next);
	/** Goes on with another game, or begins a new one in a file of its own. The one before stays as it is. Then the level has to be opened again. */
	static bool Load(int32 Number);
	static bool Begin();
	static TArray<RfMember> Members();
	static TArray<RfItem> Chest();
	static TArray<RfItem> Worn(const FString& Member);
	/** Weapons they could win on the way, the first boss first. */
	static TArray<RfItem> Path(const FString& Member);
	/** What an item from the chest would mean for each of Members. */
	static TArray<RfGain> Gains(const FString& Item);
	/** For good, unless it is taken back at once. What they wore turns into gold. */
	static bool Give(const FString& Item, const FString& Member);
	/** Everything in the chest, to whoever has the worst gear of those who gain by it. Answers how many things found somebody. */
	static int32 Share();
	/** Takes back the last Give or Share. */
	static bool Undo(int32 Item = 0);
	static int32 AwardedTo(int32 Item);
	static bool CanUndo();
	/** From now on nothing can be taken back. */
	static void Settle();

	// ---- the town. What answers false was not possible: too little gold, no points, no room ----
	static RfTown Town();
	static TArray<RfPick> OwnTalents(const FString& Class, const FString& Trait);
	static TArray<RfSkill> OwnSkills(const FString& Class, const FString& Trait);
	static bool Draft(int32 Picks);
	/** The last fight since the game started. False if there was none. */
	static bool Report(RfReport& Into, TArray<RfQuest>& Quests);
	static TArray<RfStat> Stats(const FString& Member);
	static TArray<RfSkill> Skills(const FString& Member);
	static TArray<RfPick> Talents(const FString& Member);
	static TArray<RfOffer> Offers();
	static TArray<RfItem> Shelf();
	static TArray<RfQuest> Quests();
	static TArray<RfMember> Recruits();
	static bool Learn(const FString& Member, const FString& Talent);
	static bool Train(const FString& Member, const FString& Spell);
	static bool Unlearn(const FString& Member);
	static bool Drill(const FString& Member, const FString& Habit);
	static bool Buy(const FString& What);
	/** An item from the shelf, straight for a raider. */
	static bool BuyFor(const FString& Item, const FString& Member);
	/** Answers the gold. */
	static int32 Sell(const FString& Item);
	static bool Swap(const FString& Quest);
	static bool Pick(const FString& Member, bool bComes);
	static bool PickForRaid(const FString& Member, bool bComes);
	/** The best raid there is. */
	static bool FillRaid();
	/** Into the next hall. */
	static bool Rename(const FString& Name);
	static bool Grow();
	/** Asks for a role, or -1 for anybody. */
	static bool Seek(int32 Role);
	static RfPool Pool();
	static RfRival Rival();
	static TArray<RfMember> RivalMembers();
	/** Every boss in every difficulty. */
	static TArray<RfRung> Ladder();
	/** The highest stage of a boss the guild has beaten, or 0. */
	static int32 Beaten();
	/** Oldest first. */
	static TArray<RfRound> Rounds();
	/** Newest first. */
	static TArray<RfPast> History(int32 Pull = -1, int32 Kind = 0, int32 Who = -1);
	static TArray<RfNews> News();
	/** The end of the story, line by line, while it waits to be read. Otherwise empty. */
	static TArray<RfNews> Ending();
	static void EndRead();
	static bool Hire(const FString& Recruit);
	static bool Dismiss(const FString& Member);
	/** The raider the player makes. Points are for the five habits, in the order of OwnStats. */
	static TArray<RfTalent> OwnTraits(const FString& Class);
	static TArray<RfStat> OwnStats(const FString& Class, const TArray<int32>& Points);
	/** Why nobody can have this name and look, or empty. */
	static FString OwnProblem(const FString& Name, const FString& Class, int32 Outfit);
	static bool MakeOwn(const FString& Name, const FString& Class, const FString& Trait, int32 Outfit, const TArray<int32>& Points);
	/** The hired ones first, whoever leads next to the player at the top, then those for hire. */
	static TArray<RfLeader> Leaders();
	static bool Visit(int32 Station);
	static bool BookLeader(const FString& Leader);
	static bool HireLeader(const FString& Leader);
	/** These two work for whoever could be hired as well. */
	static TArray<RfStat> LeaderStats(const FString& Leader);
	static TArray<RfPick> LeaderTalents(const FString& Leader);
	/** And these are for hired ones. Group 1 is the player's and the raid, 0 none. */
	static bool DrillLeader(const FString& Leader, const FString& Habit);
	static bool TeachLeader(const FString& Leader, const FString& Talent);
	static bool LeadGroup(const FString& Leader, int32 Group);
	static bool DismissLeader(const FString& Leader);
	/** The player's own level, and the talents they spend its points on, for good. */
	static RfManager Manager();
	static TArray<RfManagerTalent> ManagerTalents();
	static bool LearnAsManager(const FString& Talent);
	/** The parties that go out at the same time. The first is the player's. */
	static TArray<RfGroup> Groups();
	/** Into a party, or with 0 into none. */
	static bool Assign(const FString& Member, int32 Group);
	/** The best five for a party, or with 0 for all of them and the raid. */
	static bool Fill(int32 Group);
	/** Sends another party to a boss, or without one lets them choose. */
	static bool Send(int32 Group, const FString& Boss);
	/** How the other parties did in the last fight. */
	static TArray<RfOther> Others();
	/** "+1 Strength, +2% crit" */
	static FString Says(const RfItem& Item);
	static const TCHAR* Slot(int32 Slot);
};
