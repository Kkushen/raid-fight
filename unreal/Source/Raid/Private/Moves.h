#pragma once

#include "Fighter.h"

/** One way to strike. Hit is when it lands, in seconds of the clip. */
struct FBlow { const TCHAR* Clip; float Hit; float Until = 0; float Rate = 1.15f; };

/** What a character does for a spell, or for "kick", "taunt" and "defence". */
struct FMoveRow
{
	const TCHAR* Spell;
	TArray<FBlow> Blows;            // taken in turn
	const TCHAR* Charge = nullptr;  // while casting
	float From = 0, To = 0;         // this part of it lasts as long as the cast. To 0: it goes round and round
};

/** Every move of a hero. Which clip belongs to which spell is decided here and nowhere else. */
const TArray<FMoveRow>& MovesOf(const FString& Hero);
