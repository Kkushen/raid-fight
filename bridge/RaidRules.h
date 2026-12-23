// The fight rules as C functions. The code behind them is C# in sim/, compiled to RaidRules.dll by bridge/.
// Every function answers -1 when something went wrong; rf_error then says what. Use one thread per fight.
// Names travel as numbers: rf_text says what a number means, and it never changes while the game runs. 0 is nobody.
#pragma once
#include <stdint.h>

#ifdef __cplusplus
extern "C" {
#endif

typedef struct RfState { float Time, ArenaRadius, BurstAt; int32_t Over, Won, Units, Zones, Events; } RfState;

// Harm: stacks of the worst thing on a raider. CanStop: the cast can be interrupted. The ...At times say when that is ready again.
// Kind is the class of a raider or the kind of enemy. Role: 0 tank, 1 healer, 2 melee, 3 ranged, 100 boss, 101 add.
typedef struct RfUnit {
	int32_t Id, Name, Kind, Role, Alive, Moving, Casting, CastTarget, CanStop, Harm;
	float X, Y, FaceX, FaceY, Hp, MaxHp, Shield, CastStart, CastEnd, Stress, InterruptAt, DefensiveAt, TauntAt, DamageDone;
} RfUnit;

// Shape: 0 circle, 1 cone, 2 ring, 3 line. Lengths are in metres.
typedef struct RfZone {
	int32_t Id, Spell, Shape, School, Impacted, Soak, SoakNeeded, SoakInside, Gaps;
	float X, Y, DirX, DirY, Radius, InnerRadius, HalfAngle, HalfWidth, SpawnedAt, ImpactAt, ExpiresAt;
} RfZone;

typedef struct RfEvent { int32_t Kind, Source, Target, Text, Zone, School; float Time, Amount, Duration; } RfEvent;

// Loaded from the dll by name.
typedef int32_t (*rf_start_t)(const char* Boss, int32_t Difficulty, int32_t Size, int32_t Seed);
typedef int32_t (*rf_step_t)(int32_t Fight, int32_t Lead);
typedef int32_t (*rf_state_t)(int32_t Fight, RfState* Into);
typedef int32_t (*rf_units_t)(int32_t Fight, RfUnit* Into, int32_t Room);
typedef int32_t (*rf_zones_t)(int32_t Fight, RfZone* Into, int32_t Room);
typedef int32_t (*rf_events_t)(int32_t Fight, RfEvent* Into, int32_t Room);
typedef int32_t (*rf_order_t)(int32_t Fight, const char* Who, int32_t Kind, float X, float Y, const char* Target);
typedef int32_t (*rf_text_t)(int32_t Number, char* Into, int32_t Room);
typedef int32_t (*rf_error_t)(char* Into, int32_t Room);
typedef int32_t (*rf_end_t)(int32_t Fight);

#ifdef __cplusplus
}
#endif
