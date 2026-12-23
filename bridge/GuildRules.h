// The guild between fights as C functions: five raiders, their gear and the chest. See RaidRules.h for how names and errors work.
// There is one guild at a time. Everything that changes it also saves it. Use the game thread.
#pragma once
#include <stdint.h>

#ifdef __cplusplus
extern "C" {
#endif

// Main: 0 any, 1 strength, 2 agility, 3 intellect. A class uses exactly one of them.
// Power is how much of its main stat: "+1 Strength". One point is 1% more damage, healing and health. On an item for any class
// it counts as the main stat of whoever wears it. Crit and toughness are in percent; one spirit is one more mana a minute.
// Mood runs from 0 to 1: below 0.4 unhappy, above 0.7 happy. Role as in RfUnit. Class is the id, as in RfUnit.Kind.
typedef struct RfMember { int32_t Id, Name, Class, Role, Main, Power, Crit, Toughness, Spirit, Kills, Deaths; float Mood; } RfMember;

// Slot: 0 weapon, 1 upper armour, 2 lower armour, 3 ring, 4 trinket. Bonus: 0 none, 1 crit, 2 toughness, 3 spirit, and Amount how much.
// Quality is the colour: 1 green (main stat only), 2 blue (with a bonus), 3 purple (trinket). Text says what a trinket does, or 0.
typedef struct RfItem { int32_t Id, Name, Slot, Quality, Main, Power, Bonus, Amount, Text, From; } RfItem;

// What an item from the chest would mean for one raider. CanWear 0 or 1. Gain compares it with what they wear, above 0 is better.
// The other four are the change.
typedef struct RfGain { int32_t Member, CanWear, Gain, Power, Crit, Toughness, Spirit; } RfGain;

// Loads the guild from this file (UTF-8 path), or founds one. Answers 1 loaded, 0 new, 2 new because the file was damaged (it is kept as .broken).
typedef int32_t (*rf_guild_open_t)(const char* Path);
// Like rf_start, but with the guild's own five and their gear. Answers a fight for all the functions in RaidRules.h.
typedef int32_t (*rf_guild_fight_t)(const char* Boss, int32_t Difficulty, int32_t Seed, int32_t Waits);
// Books a fight from rf_guild_fight: loot, moods, kills. Call it before rf_end, also when the player walks out, which counts as a wipe.
// Writes the new items and answers how many there are. A second call changes nothing and answers 0.
typedef int32_t (*rf_guild_finish_t)(int32_t Fight, RfItem* Into, int32_t Room);
typedef int32_t (*rf_guild_members_t)(RfMember* Into, int32_t Room);
// What lies in the chest, best first.
typedef int32_t (*rf_guild_chest_t)(RfItem* Into, int32_t Room);
// What a raider wears, by slot.
typedef int32_t (*rf_guild_worn_t)(const char* Member, RfItem* Into, int32_t Room);
// Everybody in the order of rf_guild_members, for one item from the chest.
typedef int32_t (*rf_guild_gains_t)(const char* Item, RfGain* Into, int32_t Room);
// Hands an item over. What they wore goes back into the chest if anybody has a use for it. Answers 1, or 0 if they cannot wear it.
typedef int32_t (*rf_guild_give_t)(const char* Item, const char* Member);

#ifdef __cplusplus
}
#endif
