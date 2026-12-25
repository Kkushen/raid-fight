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
	Read();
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

void FHandout::Undo()
{
	if (!FGuild::Undo()) return;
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

FString FHandout::Step(float Percent, const TCHAR* Of)
{
	if (FMath::Abs(Percent) < 0.05f) return FString::Printf(TEXT("0%% %ls"), Of);
	return FMath::Abs(Percent) < 1 ? FString::Printf(TEXT("%+.1f%% %ls"), Percent, Of) : FString::Printf(TEXT("%+.0f%% %ls"), Percent, Of);
}

// ---- drawing it ----

void APaintedHud::DrawPiece(const RfItem& Item, float X, float Y)
{
	Slab(X - 60, Y - 60, 120, 120, 8, ESlab::Hollow, QualityColour(Item.Quality));
	Treasure(Item, X - 56, Y - 56, 112, 112, 100);
}

void APaintedHud::DrawGains(const RfItem& Item, const FHandout& Of, const TArray<RfGain>& Gains, int32 Chosen, float X, float Y, float W, float H, TFunction<void(int32)> Do, FName Kind, TFunction<void(int32, int32)> Get)
{
	// ---- the item ----
	constexpr float Large = 120, Head0 = Large + 40;
	const FLinearColor Colour = QualityColour(Item.Quality);
	Slab(X, Y, Large, Large, 9, ESlab::Hollow, Colour, Shown);
	Treasure(Item, X + 4, Y + 4, Large - 8, Large - 8, Large * 0.84f);
	const FString Name = FRules::Text(Item.Name);
	const float Beside = X + Large + 24, Room = W - Large - 24, Long = HeadWide(Name, 28);
	Head(Name, Beside, Y + 10, Long > Room ? 28 * Room / Long : 28, Faded(FLinearColor::White, Shown));
	Say(FGuild::Says(Item), Beside, Y + 48, 14, Faded(White, Shown), 0, false);
	if (Item.Text) Tell(FRules::Text(Item.Text), Beside, Y + 74, Room, 12, Faded(Glint, Shown));

	// ---- everybody who can use it, in the order of the roster. Nobody is marked as the best choice ----
	TArray<int32> Asked;
	for (int32 i = 0; i < FMath::Min(Of.Members.Num(), Gains.Num()); i++) if (Gains[i].CanWear) Asked.Add(i);
	if (Asked.IsEmpty()) { Say(TEXT("Nobody can use it"), X + W / 2, Y + Head0 + 60, 16, Faded(Grey, Shown), 0.5f); return; }
	const float Low = H - Head0;
	const int32 Across1 = Asked.Num() * 62 > Low ? 2 : 1, Rows = FMath::DivideAndRoundUp(Asked.Num(), Across1);
	constexpr float Gap = 14;
	const float Wide1 = (W - (Across1 - 1) * Gap) / Across1, Step = FMath::Min(76.f, Low / Rows), Tall = Step - 6, R = Tall / 2 - 5;
	const bool bLow = Tall < 48; // a big guild
	for (int32 n = 0; n < Asked.Num(); n++)
	{
		const int32 i = Asked[n];
		const RfMember& Who = Of.Members[i];
		const RfGain& Gain = Gains[i];
		const FString Class = FRules::Text(Who.Class), Called = FRules::Text(Who.Name);
		const float Left = X + n / Rows * (Wide1 + Gap), Top = Y + Head0 + n % Rows * Step, Middle = Top + Tall / 2;
		const bool bOver = Spot(Left, Top, Wide1, Tall, [Do, i] { Do(i); }), bOn = i == Chosen;
		if (Get) Land(Left, Top, Wide1, Tall, Kind, [Get, i](int32 Which) { Get(i, Which); });
		Slab(Left, Top, Wide1, Tall, 7, bOn ? ESlab::Chosen : ESlab::Dull, bOn ? Glint : bOver ? Brass : FLinearColor::Transparent, Shown);
		Face(Who.Id, Class, Left + R + 10, Middle, R, ClassColour(Class), false, Shown);
		const bool bHeals = FMath::Abs(Gain.Healing) > FMath::Abs(Gain.Damage);
		const struct { float Much; const TCHAR* What; } Lines[] = { { bHeals ? Gain.Healing : Gain.Damage, bHeals ? TEXT("healing") : TEXT("damage") }, { Gain.Survival, TEXT("survival") } };
		const float Far = Left + Wide1 - 14;
		for (int32 k = 0; k < 2; k++)
		{
			const float Much = Lines[k].Much;
			Say(FHandout::Step(Much, Lines[k].What), Far, Middle + (bLow ? k ? -1 : -18 : k ? 2 : -21), bLow ? 11 : 13, Faded(FMath::Abs(Much) < 0.05f ? Grey : Much > 0 ? Better : Worse, Shown), 1);
		}
		// what would go
		const float Old = FMath::Min(52.f, Tall - 12), OX = Far - 142 - Old;
		const RfItem* Has = Of.Worn[i].FindByPredicate([&](const RfItem& One) { return One.Slot == Item.Slot; });
		Slab(OX, Middle - Old / 2, Old, Old, 5, ESlab::Hollow, Has ? QualityColour(Has->Quality) : FLinearColor::Transparent, Shown);
		if (Has) Treasure(*Has, OX + 3, Middle - Old / 2 + 3, Old - 6, Old - 6, Old * 0.8f);
		else Symbol(FString::Printf(TEXT("slot/%d"), Item.Slot), OX + Old / 2, Middle, Old * 0.55f, Faded(White, 0.15f * Shown));
		if (Has && Over(OX, Middle - Old / 2, Old, Old)) Tip(FRules::Text(Has->Name), FGuild::Says(*Has), OX + Old / 2 - 170, Middle + Old / 2 + 8);
		const float NX = Left + 2 * R + 24;
		Say(Called, NX, Middle - (bLow ? 11 : 21), Fit(Called, bLow ? 13 : 14, OX - NX - 8), Faded(FLinearColor::White, Shown));
		if (!bLow) Say(FString::Printf(TEXT("Level %d"), Who.Level), NX, Middle + 3, 11, Faded(Grey, Shown), 0, false);
	}
}

void APaintedHud::DrawHandout(FHandout& Of, float X, float W, float SheetX, float SheetW, bool bDrag, TFunction<void()> Back)
{
	const bool bBack = (bool)Back;
	// ---- what there is ----
	Section(TEXT("Loot"), X, 118, W);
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
	if (Of.bUndo) Ways.Add({ TEXT("Undo"), false, [&Of] { Of.Undo(); } });
	if (Of.Chest.Num()) Ways.Add({ TEXT("Share evenly"), true, [&Of] { Of.Share(); } });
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
	Priced(In + Room - 190, 956, 190, 54, TEXT("Sell"), Now->Price, Spot(In + Room - 190, 956, 190, 54, [&Of] { Of.Sell(); }));
}
