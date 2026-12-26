#include "Ground.h"
const TArray<FGroundSign>& GroundSigns()
{
	static const TArray<FGroundSign> All = {
		{ TEXT("get_out"), TEXT("Danger"), TEXT("Hits everybody who stands in it when it is full."), EAnswer::GetOut, TEXT("Boss"), FLinearColor(1, 0.1f, 0.05f) },
		{ TEXT("stays"), TEXT("Burning ground"), TEXT("Stays there and hurts as long as you stand in it."), EAnswer::GetOut, TEXT("Boss"), FLinearColor(1, 0.3f, 0.05f) },
		{ TEXT("share"), TEXT("Shared hit"), TEXT("The more stand in it, the less each of them takes."), EAnswer::Share, TEXT("Boss"), FLinearColor(0.1f, 0.8f, 0.3f) },
		{ TEXT("shelter"), TEXT("Shelter"), TEXT("The only safe place while the rest is hit."), EAnswer::GoIn, TEXT("Boss"), FLinearColor(0.1f, 0.8f, 0.3f) },
		{ TEXT("carry"), TEXT("Marked"), TEXT("Goes off around one raider, so they walk away."), EAnswer::CarryAway, TEXT("Boss"), FLinearColor(1, 0.7f, 0.1f) },
		{ TEXT("heal_ground"), TEXT("Healing ground"), TEXT("Heals everybody who stands in it."), EAnswer::GoIn, TEXT("Yours"), FLinearColor(0.3f, 1, 0.4f) },
		{ TEXT("boss_mark"), TEXT("Aim"), TEXT("The boss is after this raider."), EAnswer::None, TEXT("Boss"), FLinearColor(0.7f, 0.2f, 1) },
		{ TEXT("pull"), TEXT("Pull range"), TEXT("Whoever steps in starts the fight."), EAnswer::None, TEXT("Boss"), FLinearColor(0.7f, 0.7f, 0.7f) },
	};
	return All;
}
