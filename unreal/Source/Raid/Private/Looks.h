#pragma once

#include "Fighter.h"

/** Which hero plays a class of raider or a kind of enemy. */
FName HeroFor(const FString& Kind, int32 Role);
/** Loads a hero. Says in the log what is missing. */
FFighterLook LoadLook(FName Hero);
