#pragma once

#include "PaintedHud.h"
#include "Rules.h"

/** What the screens of the lounge share. They are in LoungeGame.cpp, and those about the guild in GuildScreens.cpp. */
namespace Lounge
{
	inline FString ClassOf(const RfMember& Who) { return FRules::Text(Who.Class); }
	inline FLinearColor MoodColour(float Mood) { return Mood < 0.4f ? Paints::Worse : Mood > 0.7f ? Paints::Better : Paints::White; }
	inline const TCHAR* const StatSymbols[] = { TEXT("stat/power"), TEXT("stat/crit"), TEXT("stat/toughness"), TEXT("stat/spirit") };
	inline const TCHAR* const MainNames[] = { TEXT("Main stat"), TEXT("Strength"), TEXT("Agility"), TEXT("Intellect") };

	/** Who gains most from an item, or INDEX_NONE if nobody can wear it. */
	inline int32 BestOf(const TArray<RfGain>& Gains)
	{
		int32 Best = INDEX_NONE;
		for (int32 i = 0; i < Gains.Num(); i++) if (Gains[i].CanWear && (Best == INDEX_NONE || Gains[i].Gain > Gains[Best].Gain || (Gains[i].Gain == Gains[Best].Gain && Gains[i].Has < Gains[Best].Has))) Best = i;
		return Best;
	}
}
