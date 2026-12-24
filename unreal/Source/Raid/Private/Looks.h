#pragma once

#include "Fighter.h"

/** Who plays a class of raider or a kind of enemy, as "Hero/Skin". Pick tells apart people of the same class. */
FName CastFor(const FString& Kind, int32 Role, int32 Pick);
/** How many different looks a class has. */
int32 LooksOf(const FString& Kind);
/** Loads a "Hero/Skin". Says in the log what is missing. */
FFighterLook LoadLook(FName Part, bool bFace = false); // with bFace only what a portrait needs
/** The files LoadLook would read, to have them loaded in the background first. */
TArray<FSoftObjectPath> LookFiles(FName Part, bool bFace = false);
/** The looks of a boss and of whoever helps them. */
TArray<FName> PartsOf(const FString& Boss);
/** What the raiders of all classes can wear. */
TArray<FName> RaiderLooks();
/** All of them, as "Hero/Skin". */
TArray<FName> EveryLook();
