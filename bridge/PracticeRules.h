// Practice as C functions: one raider against dummies, and how much each class does. See RaidRules.h for how names and errors work.
#pragma once
#include <stdint.h>

#ifdef __cplusplus
extern "C" {
#endif

// Role as in RfUnit. Text says what the class is like.
typedef struct RfClass { int32_t Id, Name, Role, Text; } RfClass;

// Row 0 to 2. One of each row can be chosen.
typedef struct RfTalent { int32_t Id, Name, Text, Row; } RfTalent;

// Something the raider in practice can be told to do. Index is what rf_perform wants. The last ones are not spells: they have Id 0.
typedef struct RfAction { int32_t Id, Name, School, Heals; float CastTime, Cooldown, Cost, Amount; } RfAction;

// All a second, but Uses a minute. Only the first Count parts are filled, the biggest first.
typedef struct RfMeasured { float Damage, Healing; int32_t Count, Names[12]; float Amounts[12], Uses[12]; } RfMeasured;

// Talents are ids with commas between, or empty. Loaded from the dll by name.
typedef int32_t (*rf_classes_t)(RfClass* Into, int32_t Room);
typedef int32_t (*rf_talents_t)(const char* Class, RfTalent* Into, int32_t Room);
// Answers a fight like rf_start. The raider in practice is the first unit and waits for rf_perform.
typedef int32_t (*rf_practice_t)(const char* Class, const char* Talents, int32_t Targets, int32_t Seed);
typedef int32_t (*rf_actions_t)(int32_t Fight, RfAction* Into, int32_t Room);
typedef int32_t (*rf_perform_t)(int32_t Fight, int32_t Action, int32_t Again);
// 1: they fight as they would in a raid. 0: they wait.
typedef int32_t (*rf_rotate_t)(int32_t Fight, int32_t On);
// Takes a while (about a tenth of a second) and can run on any thread.
typedef int32_t (*rf_measure_t)(const char* Class, const char* Talents, int32_t Targets, RfMeasured* Into);

#ifdef __cplusplus
}
#endif
