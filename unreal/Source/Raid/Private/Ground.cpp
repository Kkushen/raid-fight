#include "Ground.h"

#include "Rules.h"

const TArray<FGroundSign>& GroundSigns()
{
	static const FLinearColor Red(1.0f, 0.07f, 0.02f), Green(0.15f, 1.0f, 0.25f);
	static const TArray<FGroundSign> All = { // in the order of EGround
		{ EGround::GetOut, TEXT("get_out"), TEXT("Danger"), TEXT("Stripes: something lands here soon. Red or purple."), EAnswer::GetOut, TEXT("Boss"), Red, 0 },
		{ EGround::Stays, TEXT("stays"), TEXT("Burning ground"), TEXT("It has landed and keeps hurting whoever stands in it."), EAnswer::GetOut, TEXT("Boss"), Red, 0 },
		{ EGround::Share, TEXT("share"), TEXT("Shared hit"), TEXT("Arrows run in: enough raiders have to stand inside."), EAnswer::Share, TEXT("Boss"), Green, 1 },
		{ EGround::Shelter, TEXT("shelter"), TEXT("Shelter"), TEXT("The only safe place. Everywhere else is hit."), EAnswer::GoIn, TEXT("Boss"), Green, 1 },
		{ EGround::Carry, TEXT("carry"), TEXT("Cursed raider"), TEXT("Arrows run out: this raider has to leave the others."), EAnswer::CarryAway, TEXT("Boss"), FLinearColor(0.62f, 0.04f, 0.75f), 2 },
		{ EGround::Heals, TEXT("heal_ground"), TEXT("Healing ground"), TEXT("Flowers: it heals everybody who stands among them."), EAnswer::GoIn, TEXT("Yours"), FLinearColor(0.35f, 1.0f, 0.50f), 1 },
		{ EGround::Marked, TEXT("boss_mark"), TEXT("Marked"), TEXT("A star around one raider: the boss has picked them."), EAnswer::None, TEXT("Boss"), Red, 0 },
		{ EGround::Pull, TEXT("pull"), TEXT("Pull range"), TEXT("Whoever steps inside starts the fight."), EAnswer::None, TEXT("Boss"), Red, 0 },
	};
	return All;
}

const FGroundSign& SignOf(EGround Kind) { return GroundSigns()[(int32)Kind]; }

EGround GroundOf(const RfZone& Zone)
{
	if (Zone.Soak) return Zone.Shape == 3 ? EGround::Shelter : EGround::Share;
	if (Zone.Impacted) return EGround::Stays;
	const FString Spell = FRules::Text(Zone.Spell);
	return Spell == TEXT("rime_brand") || Spell == TEXT("spore_seeds") ? EGround::Carry : EGround::GetOut;
}
