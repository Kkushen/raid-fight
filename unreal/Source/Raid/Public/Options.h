#pragma once

#include "CoreMinimal.h"

/** What the player has set up: how much the graphics card has to do, how fast the fight runs, how many buttons there are. */
struct RAID_API FOptions
{
	int32 Quality = 1;   // 0 low, 1 medium, 2 high, 3 best
	int32 Picture = 100; // how many of the pixels the world is drawn with, in percent. The interface is always sharp
	int32 Frames = 60;   // a second at most, 0 for no limit
	int32 Pace = 100;    // of the fight, in percent
	bool bFew = false;   // only the basic buttons
	bool bCurve = true;  // how well a call would work, drawn on every timer

	/** Loaded and applied the first time. */
	static FOptions& Get();
	void Apply() const;
	void Save() const;
};
