#pragma once

#include "Fighter.h"

/** Who plays a class of raider or a kind of enemy, as "Hero/Skin". Pick tells apart people of the same class. */
FName CastFor(const FString& Kind, int32 Role, int32 Pick);
/** Loads a "Hero/Skin". Says in the log what is missing. */
FFighterLook LoadLook(FName Part);
/** All of them, as "Hero/Skin". */
TArray<FName> EveryLook();
