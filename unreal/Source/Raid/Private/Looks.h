#pragma once

#include "Fighter.h"

/** Who plays a class of raider or a kind of enemy, as "Hero/Skin". Pick tells apart people of the same class. */
FName CastFor(const FString& Kind, int32 Role, int32 Pick);
/** How many different looks a class has. */
int32 LooksOf(const FString& Kind);
/** Loads a "Hero/Skin". Says in the log what is missing. */
FFighterLook LoadLook(FName Part, bool bFace = false); // with bFace only what a portrait needs
/** The files behind the portrait of this Part, to have them loaded in the background first. */
TArray<FSoftObjectPath> FaceFiles(FName Part);
/** All of them, as "Hero/Skin". */
TArray<FName> EveryLook();
