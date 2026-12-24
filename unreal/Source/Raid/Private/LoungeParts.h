#pragma once

#include "PaintedHud.h"
#include "Rules.h"

/** What the screens of the lounge share. They are in LoungeGame.cpp, and those about the guild in GuildScreens.cpp. */
namespace Lounge
{
	inline FString ClassOf(const RfMember& Who) { return FRules::Text(Who.Class); }
	inline FLinearColor MoodColour(float Mood) { return Mood < 0.4f ? Paints::Worse : Mood > 0.7f ? Paints::Better : Paints::White; }
}
