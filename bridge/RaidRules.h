// The fight rules as C functions. The code behind them is C# in sim/, compiled to RaidRules.dll by bridge/.
// Every function answers -1 when something went wrong; rf_error then says what. Use one thread per fight.
// Names travel as numbers: rf_text says what a number means, and it never changes while the game runs. 0 is nobody.
#pragma once
#include <stdint.h>

#ifdef __cplusplus
extern "C" {
#endif

// NextPhase is the share of health at which the boss changes next, or 0. NextPhaseCall is what to call for that, or -1.
// PulledAt is when the fight began, or -1 while the raid still waits. PullAt is when the countdown ends, or -1.
// PullRadius: whoever comes this close to the boss before the pull starts the fight. BurstArmed: Bloodlust was ordered before the
// pull and starts with it; ordering it again takes that back. It works once: afterwards BurstAt is beyond any fight.
// Teaches is 0 for a guild that has beaten this boss before: the same fight, but it should not stop to explain anything.
// EnrageAt: so many seconds after PulledAt the boss loses patience and gets stronger every few seconds. 0 if it never does.
// Turned: the boss has reached the point where the fight changes for good. It stays 1 from then on.
typedef struct RfState { float Time, ArenaRadius, BurstAt, BurstUntil, NextPhase, PulledAt, PullAt, Rage, RaiseAt, PullRadius; int32_t NextPhaseCall, Over, Won, Units, Zones, Events, Raises, BurstArmed, Teaches; float SilentUntil, CoLeaderRage, EnrageAt; int32_t Turned; } RfState;

// Harm: stacks of the worst thing on a raider. CanStop: the cast can be interrupted. The ...At times say when that is ready again.
// Kind is the class of a raider or the kind of enemy. Role: 0 tank, 1 healer, 2 melee, 3 ranged, 100 boss, 101 add.
typedef struct RfUnit {
	int32_t Id, Name, Kind, Role, Alive, Moving, Casting, CastTarget, CanStop, Harm;
	float X, Y, FaceX, FaceY, Hp, MaxHp, Shield, CastStart, CastEnd, Stress, InterruptAt, DefensiveAt, TauntAt, DispelAt, DamageDone;
	int32_t Special, Saves; float SpecialAt, SpecialCool; // their big ability: its name, whether they keep it, when it is ready, how long it takes
	int32_t Resource, Charges, MostCharges, Poison; float Fuel; // Resource: 0 none, 1 mana, 2 energy, 3 focus. Fuel is how full it is, 0 to 100. Poison: stacks on an enemy
	int32_t Missing; // everybody is wanted somewhere, and they are not there yet
} RfUnit;

// Shape: 0 circle, 1 cone, 2 ring, 3 line. Lengths are in metres.
typedef struct RfZone {
	int32_t Id, Spell, Shape, School, Impacted, Soak, SoakNeeded, SoakInside, Gaps;
	float X, Y, DirX, DirY, Radius, InnerRadius, HalfAngle, HalfWidth, SpawnedAt, ImpactAt, ExpiresAt, Turns; // Turns: radians a second, above 0 from x to y
} RfZone;

// The event Called: Source is raid or coleader, Text the call, Duration the seconds until
// what it was for, or -1 if nothing is coming, Amount how well it was timed, 0..1.
typedef struct RfEvent { int32_t Kind, Source, Target, Text, Zone, School; float Time, Amount, Duration; } RfEvent;

// What the boss does next. Call: 0 dodge, 1 brace, 2 kick, 3 adds, 4 gather. At is when the raid has to react.
typedef struct RfTimer { int32_t Spell, Name, School, Call; float At; } RfTimer;

// Something the player has to decide while the game crawls.
typedef struct RfChoice { int32_t Title, Text, Names[4], Texts[4]; } RfChoice;

// What a raider is like, 0..1 each. Temper is a word for it.
typedef struct RfPerson { int32_t Id, Temper; float Awareness, Greed, Composure, Discipline; } RfPerson;

// Something a unit carries. Unit and Source are ids, Id is the kind of aura. Cleansable: the order Dispel takes it off.
typedef struct RfAura { int32_t Unit, Id, Name, School, Stacks, Harmful, Cleansable, Source, Effect, Unsafe; float ExpiresAt, Duration; } RfAura;

// What a raider has done and suffered since the pull. Avoidable is damage they could have dodged. Falls: how often they died.
typedef struct RfMeter { int32_t Unit, Kicks, Dispels, Falls; float Damage, Healing, Taken, Avoidable; } RfMeter;

// Lines of the log added up. Key is the id of a raider, or the name of an ability or of whoever was at the other end.
// Wasted: healing that nobody needed, or of damage taken what could have been dodged. Casts only when split by ability.
typedef struct RfSum { int32_t Key, School, Hits, Criticals, Casts; float Amount, Wasted, Largest, First, Last; } RfSum;

// One hit on a raider, for the death recap. Source and What are names to show.
typedef struct RfHit { int32_t Source, What, School; float Time, Amount, HpAfter; } RfHit;

// Who a boss is, and what he does. Intro is one line, Story a few sentences, Moves how many lines rf_boss_moves has.
// Text says what a move does. Tags: what kind of thing it is, such as "Cast|Heal". Spell is empty for what is no ability of its own, and Call is -1 when no call
// answers it: that is for choosing buttons and never shown. From: the share of health at which it starts. Harder ones have a line more than Moves.
typedef struct RfBoss { int32_t Name, Title, Intro, Story, Moves; } RfBoss;
typedef struct RfMove { int32_t Spell, Name, School, Call, Text, Tags; float From; } RfMove;

// Loaded from the dll by name.
typedef int32_t (*rf_start_t)(const char* Boss, int32_t Difficulty, int32_t Size, int32_t Seed, int32_t Waits);
typedef int32_t (*rf_step_t)(int32_t Fight, int32_t Lead);
typedef int32_t (*rf_state_t)(int32_t Fight, RfState* Into);
typedef int32_t (*rf_units_t)(int32_t Fight, RfUnit* Into, int32_t Room);
typedef int32_t (*rf_zones_t)(int32_t Fight, RfZone* Into, int32_t Room);
typedef int32_t (*rf_events_t)(int32_t Fight, RfEvent* Into, int32_t Room);
typedef int32_t (*rf_auras_t)(int32_t Fight, RfAura* Into, int32_t Room);
typedef int32_t (*rf_meters_t)(int32_t Fight, RfMeter* Into, int32_t Room);
// Kind: 0 damage, 1 healing, 2 damage taken, 3 casts, 4 avoidable damage, 5 overheal. First and Last are hit times. Split: 0 by raider, 1 by ability, 2 by whoever was at the other end.
// Who is a raider's id, or empty for all of them. From and To are times of the fight, as in RfState. The largest comes first.
typedef int32_t (*rf_sums_t)(int32_t Fight, int32_t Kind, const char* Who, int32_t Split, float From, float To, RfSum* Into, int32_t Room);
// How much there was in each second since the pull.
typedef int32_t (*rf_flow_t)(int32_t Fight, int32_t Kind, const char* Who, float* Into, int32_t Room);
// Who is a raider's id. Up to 8 hits, oldest first; for the fallen the last one killed them.
typedef int32_t (*rf_recap_t)(int32_t Fight, const char* Who, RfHit* Into, int32_t Room);
typedef int32_t (*rf_order_t)(int32_t Fight, const char* Who, int32_t Kind, float X, float Y, const char* Target);
// A call answers 1, or 0 while it is on cooldown. rf_calls writes when each call is ready again.
typedef int32_t (*rf_call_t)(int32_t Fight, int32_t Kind);
typedef int32_t (*rf_calls_t)(int32_t Fight, float* Into, int32_t Room);
// How well a call fits the raid if it is made i / 4 seconds before the event, 0..1. It changes as they tire or fall.
typedef int32_t (*rf_curve_t)(int32_t Fight, float* Into, int32_t Room);
typedef int32_t (*rf_timers_t)(int32_t Fight, RfTimer* Into, int32_t Room);
// Boss is the id, such as "ashka". These need no fight.
typedef int32_t (*rf_boss_t)(const char* Boss, RfBoss* Into);
typedef int32_t (*rf_boss_moves_t)(const char* Boss, int32_t Difficulty, RfMove* Into, int32_t Room);
typedef int32_t (*rf_people_t)(int32_t Fight, RfPerson* Into, int32_t Room);
typedef int32_t (*rf_choice_t)(int32_t Fight, RfChoice* Into);
typedef int32_t (*rf_choose_t)(int32_t Fight, int32_t Option);
// Before the pull: puts a raider there at once. 0 if it is too close to the boss or too late.
typedef int32_t (*rf_place_t)(int32_t Fight, const char* Who, float X, float Y);
typedef int32_t (*rf_pull_t)(int32_t Fight);
// The price in rage of each call and then of each order, in the order of the enums.
typedef int32_t (*rf_prices_t)(int32_t Fight, float* Into, int32_t Room);
typedef int32_t (*rf_ready_t)(int32_t Fight, float* Into, int32_t Room);
typedef int32_t (*rf_text_t)(int32_t Number, char* Into, int32_t Room);
typedef int32_t (*rf_error_t)(char* Into, int32_t Room);
typedef int32_t (*rf_end_t)(int32_t Fight);

#ifdef __cplusplus
}
#endif
