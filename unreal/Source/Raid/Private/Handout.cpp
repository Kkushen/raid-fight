#include "Handout.h"
#include "PaintedHud.h"
#include "Rules.h"

using namespace Paints;

namespace
{
	FString ThanksFrom(const FString& Temper, bool bBetter)
	{
		if (!bBetter) return TEXT("If you say so. I liked my old one.");
		static const TMap<FString, const TCHAR*> All = {
			{ TEXT("Rock"), TEXT("Good.") }, { TEXT("Perfectionist"), TEXT("I had already worked out that it should be mine.") }, { TEXT("Brawler"), TEXT("Ha! Now where is that boss?") },
			{ TEXT("Diva"), TEXT("Finally. Did everybody see that?") }, { TEXT("Nervous wreck"), TEXT("For me? Are you sure? I'll be careful with it.") }, { TEXT("Hothead"), TEXT("Let me try it. Now.") },
			{ TEXT("Joker"), TEXT("I'll name it after you. No refunds.") }, { TEXT("Newcomer"), TEXT("My first real one! Thank you!") }, { TEXT("Meter-watcher"), TEXT("This is going to look good in the numbers.") } };
		const TCHAR* const* Found = All.Find(Temper);
		return Found ? *Found : TEXT("Thank you. I'll make it count.");
	}
}

// ---- what there is ----

void FHandout::Read()
{
	Recipients.Reset();
	Chest = FGuild::Chest();
	Members = FGuild::Members();
	Worn.Reset();
	for (const RfMember& One : Members) Worn.Add(FGuild::Worn(FRules::Text(One.Id)));
	bUndo = FGuild::CanUndo();
	if (!Item()) Picked = Chest.Num() ? Chest[0].Id : 0;
	Gains = Picked ? FGuild::Gains(FRules::Text(Picked)) : TArray<RfGain>();
	Turn(0);
}

void FHandout::Pick(int32 InPicked)
{
	Picked = InPicked;
	const int32 At = Chest.IndexOfByPredicate([this](const RfItem& One) { return One.Id == Picked; });
	if (At != INDEX_NONE) Page = At / Seen;
	Gains = At != INDEX_NONE ? FGuild::Gains(FRules::Text(Picked)) : TArray<RfGain>();
}

void FHandout::Give(int32 To)
{
	const RfItem* Gift = Item();
	if (!Gift || !Members.IsValidIndex(To)) return;
	const bool bBetter = Gains.IsValidIndex(To) && Gains[To].Gain > 0;
	const FString Name = FRules::Text(Gift->Name);
	const int32 At = Chest.IndexOfByPredicate([this](const RfItem& One) { return One.Id == Picked; });
	if (!FGuild::Give(FRules::Text(Picked), FRules::Text(Members[To].Id))) return;
	Thanks = FString::Printf(TEXT("%ls takes %ls. \u201C%ls\u201D"), *FRules::Text(Members[To].Name), *Name, *ThanksFrom(FRules::Text(Members[To].Temper), bBetter));
	if (Chest.Num() > 1) Picked = Chest[At + 1 < Chest.Num() ? At + 1 : At - 1].Id; // on to the next one
	Done();
}

void FHandout::Share()
{
	const int32 Count = FGuild::Share();
	Thanks = Count ? FString::Printf(TEXT("%d handed out"), Count) : FString(TEXT("Nobody gains by what is left"));
	Done();
}

int32 FHandout::Recipient(int32 ItemId)
{
	if (!bUndo) return 0;
	if (const int32* Found = Recipients.Find(ItemId)) return *Found;
	return Recipients.Add(ItemId, FGuild::AwardedTo(ItemId));
}

void FHandout::Undo(int32 ItemId)
{
	if (!FGuild::Undo(ItemId)) return;
	if (ItemId) Picked = ItemId;
	Thanks.Empty();
	Done();
}

void FHandout::Sell()
{
	if (!Picked || !FGuild::Sell(FRules::Text(Picked))) return;
	Thanks.Empty();
	Done();
}

void FHandout::Settle()
{
	FGuild::Settle();
	Thanks.Empty();
	bUndo = false;
}

FString FHandout::Owner(int32 Id) const
{
	for (int32 i = 0; i < Worn.Num(); i++) if (Worn[i].ContainsByPredicate([Id](const RfItem& One) { return One.Id == Id; })) return FRules::Text(Members[i].Name);
	return FString();
}

void APaintedHud::DrawStatChanges(const RfMember& Who, const RfGain& Gain, float Right, float Mid, float Room, float Height)
{
	static const FString Keys[] = {
		TEXT("stat/power"), TEXT("stat/main/1"), TEXT("stat/main/2"), TEXT("stat/main/3"),
		TEXT("stat/crit"), TEXT("stat/haste"), TEXT("stat/stamina"), TEXT("stat/spirit"), TEXT("role/0")
	};
	const struct { int32 Amount; const FString& Key; bool Percent; } Stats[] = {
		{ Gain.Power, Keys[FMath::Clamp(Who.Main, 0, 3)], false }, { Gain.Crit, Keys[4], true },
		{ Gain.Haste, Keys[5], true }, { Gain.Stamina, Keys[6], false },
		{ Gain.Spirit, Keys[7], false }, { Gain.Armour, Keys[8], true }
	};
	// Gains first. Even a swap changing all six stats fits in two lines.
	int32 Order[6], Many = 0;
	for (int32 Sign : { 1, -1 })
		for (int32 i = 0; i < UE_ARRAY_COUNT(Stats); ++i)
			if (Sign * Stats[i].Amount > 0) Order[Many++] = i;
	if (!Many && Gain.Trade) return;
	if (!Many) { Say(TEXT("Same stats"), Right, Mid - 9, 10, Faded(Grey, Shown), 1); return; }
	const int32 Columns = (Many + 1) / 2;
	const float Step = Room / Columns;
	const int32 Size = Height < 48 || Columns == 3 ? 11 : 12;
	const float Icon = Columns == 3 ? 13.f : Height < 48 ? 15.f : 18.f;
	for (int32 i = 0; i < Many; ++i)
	{
		const auto& Stat = Stats[Order[i]];
		const FString Label = FString::Printf(TEXT("%+d%ls"), Stat.Amount, Stat.Percent ? TEXT("%") : TEXT(""));
		const float End = Right - (FMath::Min(Columns, Many - i / Columns * Columns) - 1 - i % Columns) * Step;
		const float Y = Mid + (Many == 1 ? 0 : i < Columns ? -1 : 1) * FMath::Min(11.f, Height / 4);
		const int32 FontSize = Fit(Label, Size, Step - Icon - 5);
		Say(Label, End - Icon - 3, Y - FontSize * 0.85f, FontSize, Faded(Stat.Amount > 0 ? Better : Worse, Shown), 1);
		Symbol(Stat.Key, End - Icon / 2, Y, Icon, Faded(StatColour(Stat.Key), Shown));
	}
}

// ---- drawing it ----

void APaintedHud::DrawPiece(const RfItem& Item, float X, float Y)
{
	Slab(X - 60, Y - 60, 120, 120, 8, ESlab::Hollow, QualityColour(Item.Quality));
	Treasure(Item, X - 56, Y - 56, 112, 112, 100);
}

void APaintedHud::DrawInspect()
{
	const RfMember Who = Inspected;
	Inspected.Id = 0;
	if (!Who.Id) return;
	const float X = FMath::Clamp(InspectedAt.X, 12.0, Across - InspectW - 12.0), Y = FMath::Clamp(InspectedAt.Y, 12.0, 1068.0 - InspectH);
	const FString Class = FRules::Text(Who.Class), Name = FRules::Text(Who.Name);
	const FLinearColor Of = ClassColour(Class);
	Slab(X, Y, InspectW, InspectH, 10, ESlab::Key, Brass);
	if (Who.GearGuide) Say(FRules::Text(Who.GearGuide), X + 22, Y + 228, 12, Glint, 0, false);
	Face(Who.Id, Class, X + 56, Y + 60, 40, Of);
	Say(Name, X + 108, Y + 34, Fit(Name, 15, 126), FLinearColor::White);
	Say(FString::Printf(TEXT("Level %d"), Who.Level), X + 108, Y + 60, 11, Grey, 0, false);
	int32 Armour = 0;
	for (const RfItem& Item : InspectedHas) Armour += Item.Armour;
	const struct { FString Drawn; int32 Much; const TCHAR* Behind; } Sums[] = { { FString::Printf(TEXT("stat/main/%d"), Who.Main), Who.Power, TEXT("") }, { TEXT("stat/stamina"), Who.Stamina, TEXT("") }, { TEXT("stat/crit"), Who.Crit, TEXT("%") }, { TEXT("stat/haste"), Who.Haste, TEXT("%") },
		{ TEXT("role/0"), Armour, TEXT("%") }, { TEXT("stat/spirit"), Who.Spirit, TEXT("") } };
	for (int32 i = 0; i < UE_ARRAY_COUNT(Sums); i++)
	{
		const float SX = X + 34 + i % 2 * 104, SY = Y + 117 + i / 2 * 35;
		Symbol(Sums[i].Drawn, SX, SY + 10, 22, StatColour(Sums[i].Drawn));
		Say(FString::Printf(TEXT("+%d%ls"), Sums[i].Much, Sums[i].Behind), SX + 20, SY, 12, White);
	}
	constexpr float First = 250, Each = (InspectW - First - 14) / 5, Size = 92;
	for (int32 Slot = 0; Slot < 5; Slot++)
	{
		const RfItem* Has = InspectedHas.FindByPredicate([Slot](const RfItem& One) { return One.Slot == Slot; });
		const float Left = X + First + Slot * Each, Middle = Left + Each / 2;
		if (Slot == InspectedSlot) Fill(Left + 3, Y + 8, Each - 6, InspectH - 54, Faded(Brass, 0.2f)); // this is what would go
		Slab(Middle - Size / 2, Y + 16, Size, Size, 7, ESlab::Hollow, Has ? QualityColour(Has->Quality) : FLinearColor::Transparent);
		if (Has) Treasure(*Has, Middle - Size / 2 + 4, Y + 20, Size - 8, Size - 8, Size * 0.82f);
		if (Slot == InspectedSlot && InspectDrop && Carries(TEXT("loot")))
			Land(Left + 3, Y + 8, Each - 6, InspectH - 54, TEXT("loot"), MoveTemp(InspectDrop));
		if (!Has)
		{
			Symbol(FString::Printf(TEXT("slot/%d"), Slot), Middle, Y + 16 + Size / 2, Size * 0.5f, Faded(White, 0.15f));
			Say(TEXT("Nothing"), Middle, Y + 116, 11, Grey, 0.5f, false);
			continue;
		}
		if (!Load.bMoves && Over(Left, Y + 10, Each, 190)) ItemTip(*Has, Middle - 170, Y + 110);
		const TArray<FString> Lines = Broken(FRules::Text(Has->Name), 11, Each - 12);
		const int32 Many = FMath::Min(2, Lines.Num());
		for (int32 i = 0; i < Many; i++) Say(i == 1 && Lines.Num() > 2 ? Cut(Lines[1] + TEXT(" ") + Lines[2], 11, Each - 12) : Lines[i], Middle, Y + 114 + i * 19, 11, QualityColour(Has->Quality), 0.5f);
		ItemStats(*Has, Middle, Y + 120 + Many * 19, Each - 6);
	}
}

void APaintedHud::DrawGains(const RfItem& Item, const FHandout& Of, const TArray<RfGain>& Gains, int32 Chosen, float X, float Y, float W, float H, TFunction<void(int32)> Do, FName Kind, TFunction<void(int32, int32)> Get)
{
	// ---- the item ----
	constexpr float Large = 144, Head0 = Large + 32;
	const FLinearColor Colour = QualityColour(Item.Quality);
	Slab(X, Y, Large, Large, 9, ESlab::Hollow, Colour, Shown);
	Treasure(Item, X + 4, Y + 4, Large - 8, Large - 8, Large * 0.84f);
	const FString Name = FRules::Text(Item.Name);
	const float Beside = X + Large + 24, Room = W - Large - 24, Long = HeadWide(Name, 28);
	const TCHAR* Qualities[] = { TEXT("Common"), TEXT("Uncommon"), TEXT("Rare"), TEXT("Epic"), TEXT("Legendary") };
	const TCHAR* Slots[] = { TEXT("Weapon"), TEXT("Upper"), TEXT("Lower"), TEXT("Ring"), TEXT("Trinket") };
	const FString Type = FString::Printf(TEXT("%s   /   %s"), Qualities[FMath::Clamp(Item.Quality, 0, 4)], Slots[FMath::Clamp(Item.Slot, 0, 4)]);
	Swash(Beside - 10, Y - 3, Wide(Type, 12) + 35, 29, Faded(Colour, 0.4f * Shown));
	Say(Type, Beside + 6, Y + 1, 12, Faded(White, Shown));
	Head(Name, Beside, Y + 38, Long > Room ? 28 * Room / Long : 28, Faded(FLinearColor::White, Shown));
	const FString Gives = FGuild::Says(Item);
	Say(Gives, Beside, Y + 68, Fit(Gives, 14, Room), Faded(White, Shown), 0, false);
	if (Over(X, Y, W, Large)) ItemTip(Item, Beside, Y + Large + 8);
	if (Item.Text) Tell(FRules::Text(Item.Text), Beside, Y + (Gives.IsEmpty() ? 68 : 94), Room, 12, Faded(Glint, Shown));

	// ---- everybody who can use it, in the order of the roster. Nobody is marked as the best choice ----
	TArray<int32> Asked;
	for (int32 i = 0; i < FMath::Min(Of.Members.Num(), Gains.Num()); i++) if (Gains[i].CanWear) Asked.Add(i);
	if (Asked.IsEmpty()) { Say(TEXT("Nobody can use it"), X + W / 2, Y + Head0 + 60, 16, Faded(Grey, Shown), 0.5f); return; }
	int32 Active = 0;
	for (int32 i : Asked) Active += Of.Members[i].InParty != 0;
	Asked.StableSort([&](int32 A, int32 B) { return Of.Members[A].InParty > Of.Members[B].InParty; });
	const bool bSplit = Active && Active < Asked.Num() && Asked.Num() * 62 <= H - Head0 - 68;
	const float SectionGap = bSplit ? 34 : 0;
	const float Low = H - Head0 - 2 * SectionGap;
	const int32 Across1 = Asked.Num() * 62 > Low ? 2 : 1, Rows = FMath::DivideAndRoundUp(Asked.Num(), Across1);
	constexpr float Gap = 14;
	const float Wide1 = (W - (Across1 - 1) * Gap) / Across1, Step = FMath::Min(76.f, Low / Rows), Tall = Step - 6, R = Tall / 2 - 5;
	if (bSplit)
	{
		for (int32 Group = 0; Group < 2; Group++)
		{
			const float LineY = Y + Head0 + Group * (SectionGap + Step * Active);
			Head(Group ? TEXT("Bench") : TEXT("Party"), X, LineY + 4, 18, Faded(Glint, Shown));
			Fill(X + 84, LineY + 10, W - 298, 1, Faded(Brass, 0.5f * Shown));
			if (!Group)
			{
				Say(TEXT("Worn"), X + W - 196, LineY, 11, Faded(Brass, Shown), 0.5f);
				Say(TEXT("Stat changes"), X + W - 14, LineY, 11, Faded(Brass, Shown), 1);
			}
		}
	}
	const bool bLow = Tall < 48; // a big guild
	for (int32 n = 0; n < Asked.Num(); n++)
	{
		const int32 i = Asked[n];
		const RfMember& Who = Of.Members[i];
		const RfGain& Gain = Gains[i];
		const FString Class = FRules::Text(Who.Class), Called = FRules::Text(Who.Name);
		const float Left = X + n / Rows * (Wide1 + Gap), Top = Y + Head0 + n % Rows * Step + (n < Active ? 1 : 2) * SectionGap, Middle = Top + Tall / 2;
		const bool bOver = Spot(Left, Top, Wide1, Tall, [Do, i] { Do(i); }), bOn = i == Chosen;
		if (Get) Land(Left, Top, Wide1, Tall, Kind, [Get, i](int32 Which) { Get(i, Which); });
		Slab(Left, Top, Wide1, Tall, 7, bOn ? ESlab::Chosen : ESlab::Dull, bOn ? Glint : bOver ? Brass : FLinearColor::Transparent, Shown);
		const bool bWide = Wide1 >= 540 && !bLow;
		if (bWide)
		{
			Swash(Left + 44, Top, Wide1 * 0.53f, Tall, Faded(ClassColour(Class), (bOver ? 0.38f : 0.19f) * Shown));
			Fill(Left + 3, Top + 2, 3, Tall - 4, Faded(ClassColour(Class), Shown));
		}
		if (!bWide || !Illustration(Who.Id, Left + 7, Top + 2, 84, Tall - 4, Shown))
			Face(Who.Id, Class, Left + R + 10, Middle, R, ClassColour(Class), false, Shown);
		if (bWide)
		{
			const TCHAR* Roles[] = { TEXT("Tank"), TEXT("Healer"), TEXT("Melee"), TEXT("Ranged") };
			const float Job = Left + Wide1 - 340;
			Symbol(FString::Printf(TEXT("role/%d"), Who.Role), Job, Middle, 23, Faded(ClassColour(Class), Shown));
			Say(Roles[FMath::Clamp(Who.Role, 0, 3)], Job + 20, Middle - 11, 12, Faded(White, Shown));
		}
		const float Far = Left + Wide1 - 14;
		const float ChangesWidth = bWide ? 150.f : 126.f;
		DrawStatChanges(Who, Gain, Far, Middle, ChangesWidth, Tall);
		const float Old = FMath::Min(52.f, Tall - 12), OX = Far - ChangesWidth - 6 - Old;
		const RfItem* Has = Of.Worn[i].FindByPredicate([&](const RfItem& One) { return One.Slot == Item.Slot; });
		Slab(OX, Middle - Old / 2, Old, Old, 5, ESlab::Hollow, Has ? QualityColour(Has->Quality) : FLinearColor::Transparent, Shown);
		if (Has) Treasure(*Has, OX + 3, Middle - Old / 2 + 3, Old - 6, Old - 6, Old * 0.8f);
		else Symbol(FString::Printf(TEXT("slot/%d"), Item.Slot), OX + Old / 2, Middle, Old * 0.55f, Faded(White, 0.15f * Shown));
		if (Has && Over(OX, Middle - Old / 2, Old, Old)) ItemTip(*Has, OX + Old / 2 - 170, Middle + Old / 2 + 8);
		else if (Over(Left, Top, OX - Left, Tall) && Load.Kind.IsNone()) Inspect(Who, Of.Worn[i], Item.Slot, X - 80 - InspectW, 1038 - 100 - InspectH); // beside the sheet
		const float NX = Left + (bWide ? 106 : 2 * R + 24);
		const float Space = (bWide ? Left + Wide1 - 360 : OX) - NX - 6;
		const FString Detail = Gain.Trade ? FRules::Text(Gain.Trade) : FString::Printf(TEXT("Lv %d   Gear %.1f"), Who.Level, Who.GearTenths / 10.f);
		Say(Cut(Called, bLow ? 12 : 14, Space), NX, Middle - (bLow ? 18 : 21), bLow ? 12 : 14, Faded(FLinearColor::White, Shown));
		Say(Cut(Detail, 11, Space), NX, Middle + (bLow ? -1 : 3), 11, Faded(Gain.Trade ? Glint : Grey, Shown), 0, false);
		if (Over(OX + Old, Top, Far - OX - Old + 14, Tall))
		{
			TArray<FString> Changes;
			const auto Add = [&Changes](int32 Much, const TCHAR* Stat) { if (Much) Changes.Add(FString::Printf(TEXT("%+d%ls%ls"), Much, Stat[0] == '%' ? TEXT("") : TEXT(" "), Stat)); };
			const TCHAR* MainNames[] = { TEXT("main"), TEXT("Strength"), TEXT("Agility"), TEXT("Intellect") };
			Add(Gain.Power, MainNames[FMath::Clamp(Who.Main, 0, 3)]); Add(Gain.Crit, TEXT("% crit")); Add(Gain.Haste, TEXT("% haste")); Add(Gain.Stamina, TEXT("stamina")); Add(Gain.Spirit, TEXT("spirit")); Add(Gain.Armour, TEXT("% base health from armour"));
			Tip(Called, Detail + TEXT("\n") + FString::Join(Changes, TEXT("   ")), Left - 350, Top);
		}
	}
}

void APaintedHud::DrawHandout(FHandout& Of, float X, float W, float SheetX, float SheetW, bool bDrag, TFunction<void()> Back)
{
	const bool bBack = (bool)Back;
	// ---- what there is ----
	Section(TEXT("Raid spoils"), X, 118, W);
	if (Of.LastPage() == 0 && Of.Chest.Num())
		Say(FString::Printf(TEXT("%d to assign"), Of.Chest.Num()), X + W, 113, 14, Faded(Glint, Shown), 1);
	const int32 Pages = Of.LastPage() + 1;
	for (int32 i = 0; Pages > 1 && i < Pages; i++)
	{
		const float DX = X + W - 14 - (Pages - 1 - i) * 30;
		const bool bOver = Spot(DX - 15, 112, 30, 36, [&Of, i] { Of.Page = i; });
		Diamond(DX, 130, 7, Faded(i == Of.Page || bOver ? Glint : Bronze, Shown));
	}
	constexpr float Gap = 18;
	const float CW = (W - (FHandout::Columns - 1) * Gap) / FHandout::Columns, Tall = CardHigh(CW);
	const RfItem* Now = Of.Item();
	for (int32 n = 0; n < FHandout::Seen && Of.Page * FHandout::Seen + n < Of.Chest.Num(); n++)
	{
		const RfItem& One = Of.Chest[Of.Page * FHandout::Seen + n];
		const float CX = X + n % FHandout::Columns * (CW + Gap), Y = 170 + n / FHandout::Columns * (Tall + Gap);
		const bool bOn = &One == Now, bOver = Spot(CX, Y, CW, Tall, [&Of, Id = One.Id] { Of.Pick(Id); });
		ItemCard(One, CX, Y, CW, Tall, bOn);
		if (bDrag) Lift(CX, Y, CW, Tall, TEXT("loot"), One.Id, [this, One](float MX, float MY) { DrawPiece(One, MX, MY); });
		if (bOver && !bOn) Slab(CX, Y, CW, Tall, 12, ESlab::Rim, Glint, Shown);
	}
	if (Of.Chest.IsEmpty()) Say(TEXT("All handed out"), X + W / 2, 420, 18, Faded(Grey, Shown), 0.5f);

	// at the foot of the page, as everywhere
	struct FWay { const TCHAR* Name; bool bMain; TFunction<void()> Do; };
	TArray<FWay> Ways;
	if (Back) Ways.Add({ TEXT("Back"), false, MoveTemp(Back) });
	if (Of.bUndo) Ways.Add({ TEXT("Undo last"), false, [&Of] { Of.Undo(); } });
	if (Of.Chest.Num()) Ways.Add({ TEXT("Auto-assign"), false, [&Of] { Of.Share(); } });
	constexpr float High = 76, Y = 1038 - High;
	const float Each = (W - 2 * Gap) / 3;
	float Right = X + W;
	for (int32 i = Ways.Num() - 1; i >= 0; i--)
	{
		const bool bFirst = !i && bBack;
		const float Wide1 = Ways[i].bMain ? W - (Each + Gap) * (Ways.Num() - 1) : Each, Left = bFirst ? X : Right - Wide1;
		Press(Left, Y, Wide1, High, Ways[i].Name, Spot(Left, Y, Wide1, High, Ways[i].Do), true, Ways[i].bMain);
		Right = Left - Gap;
	}
	if (!Of.Thanks.IsEmpty()) { Fill(X, Y - 50, 3, 26, Faded(Brass, Shown)); Say(Of.Thanks, X + 16, Y - 49, Fit(Of.Thanks, 13, W - 20), Faded(White, Shown), 0, false); }

	// ---- who gets it ----
	if (!Now) return;
	const float In = SheetX + 40, Room = SheetW - 80;
	Sheet(SheetX, 118, SheetW, 920);
	DrawGains(*Now, Of, Of.Gains, INDEX_NONE, In, 158, Room, 780, [&Of](int32 To) { Of.Give(To); }, TEXT("loot"), bDrag ? TFunction<void(int32, int32)>([&Of](int32 To, int32 Which) { Of.Pick(Which); Of.Give(To); }) : nullptr);
	Fill(In, 940, Room, 1, Faded(Brass, 0.5f * Shown));
	const FString Hint = bDrag ? TEXT("Choose a raider or drag the item to them.") : TEXT("Choose a raider to receive this item.");
	Say(Hint, In, 957, Fit(Hint, 13, Room - 206), Faded(White, Shown));
	Say(TEXT("Binds on award. You can undo the last award."), In, 985, 11, Faded(Grey, Shown));
	Priced(In + Room - 190, 956, 190, 54, TEXT("Sell"), Now->Price, Spot(In + Room - 190, 956, 190, 54, [&Of] { Of.Sell(); }));
}
