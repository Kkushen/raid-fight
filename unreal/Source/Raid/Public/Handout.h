#pragma once

#include "CoreMinimal.h"
#include "GuildRules.h"

/** Everything that waits to be handed out, and what it would mean for whom. Behind the loot page in the lounge and the one after a fight. */
struct FHandout
{
	TArray<RfItem> Chest;        // best first
	TArray<RfMember> Members;
	TArray<TArray<RfItem>> Worn; // of each member
	TArray<RfGain> Gains;        // of the picked item, for each member
	bool bUndo = false;          // the last one can be taken back
	FString Thanks;              // what the last one to get something said
	int32 Page = 0;
	TFunction<void()> Changed;   // after everything that is done here. Without it only this is read again

	static constexpr int32 Columns = 4, Seen = 2 * Columns; // cards on a page
	int32 LastPage() const { return FMath::Max(0, (Chest.Num() - 1) / Seen); }
	void Turn(int32 By) { Page = FMath::Clamp(Page + By, 0, LastPage()); }

	void Read();
	/** The one that is looked at, or null if everything is handed out. */
	const RfItem* Item() const { return Chest.FindByPredicate([this](const RfItem& One) { return One.Id == Picked; }); }
	/** By RfItem.Id. */
	void Pick(int32 InPicked);
	/** To one of Members. */
	void Give(int32 To);
	/** Everything, to whoever has the worst gear of those who gain by it. */
	void Share();
	void Undo();
	void Sell();
	/** Nothing can be taken back any more. */
	void Settle();
	/** Who wears this now, or nobody. */
	FString Owner(int32 Id) const;
	/** "+8% damage". Small steps get a decimal. */
	static FString Step(float Percent, const TCHAR* Of);

private:
	void Done() { if (Changed) Changed(); else Read(); }
	int32 Picked = 0;
};
