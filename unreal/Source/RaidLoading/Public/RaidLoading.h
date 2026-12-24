#pragma once

#include "CoreMinimal.h"

/** The screen while a level loads. It is painted on a thread of its own, so it knows nothing about the game but what it was told here. */
namespace RaidLoading
{
	/** Where the next level goes, until this is called again: a name, a smaller line below it, and a sign as in Paints::Covered, Size by Size. Call it right before the level opens. */
	RAIDLOADING_API void Announce(const FString& Title, const FString& Second, const TArray<float>& Sign, int32 Size);
}
