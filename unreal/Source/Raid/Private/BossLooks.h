#pragma once

#include "CoreMinimal.h"

/** How a boss or one of their helpers appears in the arena. What they do is in the rules, sim/Bosses. */
struct FBossSheet
{
	const TCHAR* Look;                  // "Hero/Skin", see Looks.cpp
	float Scale;                        // next to a raider. Whoever is slim and fights with a blade must not hide the arena
	const TCHAR* Colour;                // of their name, their bar and their frame
	TArray<const TCHAR*> Helpers = {};  // who else comes in this fight, to have them loaded in time
	bool bThrowsRocks = false;
	FLinearColor Rope = FLinearColor(0, 0, 0, 0); // what they drag people with, if they do
};

/** What the arena and the boss look like once the fight has turned. It stays like that until he falls. */
struct FBossTurn
{
	FLinearColor Sun;      // colour of the daylight
	float Day;             // how much of it is left
	FLinearColor Air;      // of the haze and the light from the sky
	float Haze;            // so many times as thick
	const TCHAR* Wears;    // a row of SpellArt.cpp, or nothing
};
const FBossTurn* BossTurn(const FString& Kind);

/** The sheet of a boss or a helper by their id in the rules, or null for anybody else. */
const FBossSheet* BossSheet(const FString& Kind);
/** All of them by id. */
const TMap<FString, FBossSheet>& BossSheets();
