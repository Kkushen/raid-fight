#pragma once

#include "CoreMinimal.h"

/** What the player has set up: how much the graphics card has to do, how fast the fight runs, how many buttons there are. */
struct RAID_API FOptions
{
	int32 Quality = 1;   // 0 low, 1 medium, 2 high, 3 best
	int32 Shadows = -1; // follow graphics, 0 off, 1 cap at medium
	int32 Picture = 100; // how many of the pixels the world is drawn with, in percent. The interface is always sharp
	int32 Window = 1;    // 0 fullscreen, 1 a window without a frame over the whole screen, 2 a window. The numbers of EWindowMode
	int32 Frames = 60;   // a second at most, 0 for no limit
	int32 Pace = 100;    // of the fight, in percent
	int32 Music = 50;    // how loud, in percent. 0 is off
	int32 Tips = 1;
	void SkipTips() { Tips = 0; Save(); }
	int32 Buttons = -1;  // 0 more of them with every stage, 1 only the basics, 2 all of them. -1 until Settle
	bool bPilot = false; // the autopilot can be switched on in a fight. For trying things out, because in the game that is what a co-leader is for
	bool bCurve = true;  // how well a call would work, drawn on every timer

	/** Loaded and applied the first time. */
	static FOptions& Get();
	void Apply() const;
	void Save() const;
	/** Puts the game on the screen the way Window says. Not while a test asks for a window of its own size. */
	void Place() const;
	/** The first time: a guild that has beaten a stage keeps every button, and a new one gets them step by step. */
	void Settle(int32 Reached);
};
