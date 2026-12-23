#pragma once

#include "CoreMinimal.h"
#include "RaidRules.h"

// These follow the enums of the same meaning in sim/. BridgeTests checks that the numbers match.
enum class EOrder : int32 { Move, Interrupt, Defensive, Focus, Spread, Stack, Burst, Taunt, TurnBoss, DragBoss, Shift, GetIn, GetOut, Behind, Hold, Home, Burn, PlaySafe, HealUp, Calm, Hype, Special, Save, Raise };
constexpr int32 OrderKinds = 24;
enum class ECall : int32 { Dodge, Brace, Kick, Adds, Gather, Count };
enum class EHappening : int32
{
	CastStart, CastDone, CastCancelled, Interrupted, Launch, Damage, Heal, Swing,
	HazardSpawn, HazardImpact, Death, Callout, OrderFollowed, Defensive, AddSpawn, Phase, Victory, Wipe,
	SpellHit, AuraApplied, AuraRemoved, Absorb, Knockback, Taunt, Soaked, Social, Called, Countdown, Raised
};
constexpr int32 RoleTank = 0, RoleHealer = 1, RoleBoss = 100, RoleAdd = 101;

/** Something the boss will do, and when the raid has to react. */
struct FComing
{
	FString Name;
	int32 School = 0;
	ECall Call = ECall::Dodge;
	float At = 0;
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
	~FRules();

	/** One twentieth of a second. False once the fight is over. With bLead, a script gives the orders. */
	bool Step(bool bLead);
	void Order(const FString& Who, int32 Kind, FVector2f Point = FVector2f::ZeroVector, const FString& Target = FString());

	/** Warns the raid. False while that call is still on cooldown. */
	bool Call(ECall Kind);
	/** Counts down from three. */
	void Pull();
	void SetRage(float Rage);
	/** Answers the choice. -1 says nothing. */
	void Choose(int32 Option);
	/** What the raiders are like, in raid order. */
	TArray<RfPerson> People() const;
	bool Engaged() const { return State.PulledAt >= 0; }
	/** Seconds since the pull. */
	float Clock() const { return Engaged() ? State.Time - State.PulledAt : 0; }

	static constexpr float StepSeconds = 0.05f;

	RfState State{};
	TArray<RfUnit> Units;    // raiders in raid order, then the boss, then adds
	TArray<RfZone> Zones;
	TArray<RfEvent> Events;  // of the latest step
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
	int32 Handle;
};
