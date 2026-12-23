#include "FightHud.h"

#include "Engine/Canvas.h"
#include "Engine/World.h"
#include "FightDirector.h"
#include "GameFramework/WorldSettings.h"
#include "Misc/App.h"
#include "RaidCommander.h"
#include "Rules.h"

using namespace Paints;

namespace
{
	const struct { const TCHAR* Name; const TCHAR* Shout; const TCHAR* Key; FLinearColor Colour; } Calls[] = {
		{ TEXT("Dodge"), TEXT("Dodge incoming!"), TEXT("1"), FLinearColor(1, 0.40f, 0.06f) },
		{ TEXT("Brace"), TEXT("Brace yourselves!"), TEXT("2"), FLinearColor(0.95f, 0.70f, 0.18f) },
		{ TEXT("Kick"), TEXT("Kick is coming!"), TEXT("3"), FLinearColor(0.25f, 0.62f, 1) },
		{ TEXT("Adds"), TEXT("Adds incoming!"), TEXT("4"), FLinearColor(0.62f, 0.22f, 1) },
		{ TEXT("Gather"), TEXT("Get ready to gather!"), TEXT("5"), FLinearColor(0.16f, 0.85f, 0.75f) },
	};

}

void AFightHud::Watch(AFightDirector* InDirector)
{
	Director = InDirector;
	Leader = Cast<ARaidCommander>(PlayerOwner);
	Director->OnHappening.AddUObject(this, &AFightHud::Happened);
}

EButton AFightHud::Under(const FVector2D& Pixel) const
{
	for (const FPlace& Place : Places) if (Place.Where.IsInside(Pixel)) return Place.What;
	return EButton::None;
}

// ---- what happened ----

void AFightHud::Called(ECall Kind, float Ahead)
{
	const auto& Call = Calls[(int32)Kind];
	Shout = { Call.Shout, Call.Colour, 0 };
	// the window of sim/Calls.cs: best from eight to two seconds ahead
	if (Ahead < 2) Verdict = { TEXT("Late, but better than nothing"), FLinearColor(1, 0.6f, 0.2f), 0 };
	else if (Ahead <= 8) Verdict = { TEXT("Perfect timing"), FLinearColor(0.4f, 1, 0.35f), 0 };
	else if (Ahead < 11) Verdict = { TEXT("A little early"), FLinearColor(1, 0.8f, 0.3f), 0 };
	else Verdict = { Ahead < 100 ? TEXT("Too early, they will forget it") : TEXT("Nothing like that is coming"), Dim, 0 };
}

void AFightHud::Commanded(EOrder Kind)
{
	static const TCHAR* Words[] = { TEXT("Turn the boss!"), TEXT("Bring him here!"), TEXT("Move over!"), TEXT("Get in!"), TEXT("Get out!"), TEXT("Get behind him!"), TEXT("Hold your ground!"), TEXT("Back to your spots!"),
		TEXT("DPS or death!"), TEXT("Play it safe!"), TEXT("Heal them up!"), TEXT("Calm down!"), TEXT("Come on, we've got this!"), TEXT("Specials, now!") };
	const int32 Which = (int32)Kind - (int32)EOrder::TurnBoss;
	if (Which < 0 || Which >= UE_ARRAY_COUNT(Words)) return;
	Shout = { Words[Which], Paper, 0 };
	Verdict.Age = 100;
	FollowSum = 0;
	Followed = 0;
	Heard.Reset();
}

void AFightHud::Decided(const FString& Words)
{
	Shout = { Words, Paper, 0 };
	Verdict.Age = 100;
	FollowSum = 0;
	Followed = 0;
	Heard.Reset();
}

float AFightHud::RageAt(const FVector2D& Pixel) const { return FMath::Clamp((Pixel.X - RageBar.Min.X) / FMath::Max(1.0, RageBar.GetSize().X), 0.0, 1.0); }

void AFightHud::Hint(const FString& Text) { Verdict = { Text, Paper, 0 }; }

void AFightHud::Happened(const RfEvent& Event)
{
	const AFighter* Source = Director->Find(Event.Source);
	const AFighter* Target = Director->Find(Event.Target);
	const RfUnit* From = Director->Rules()->Units.FindByPredicate([&](const RfUnit& U) { return U.Id == Event.Source; });
	const RfUnit* To = Director->Rules()->Units.FindByPredicate([&](const RfUnit& U) { return U.Id == Event.Target; });
	auto Float = [this](const FVector& Where, const FString& Text, const FLinearColor& Colour, int32 Size)
	{
		if (Floaters.Num() > 24) Floaters.RemoveAt(0);
		Floaters.Add({ Where, Text, Colour, 0, FMath::FRandRange(-26.f, 26.f), Size });
	};
	auto Tell = [this](const FString& Text, const FLinearColor& Colour) { if (News.Num() > 5) News.RemoveAt(0); News.Add({ Text, Colour, 0 }); };
	switch ((EHappening)Event.Kind)
	{
		case EHappening::Callout:
			if (!From || From->Role >= RoleBoss || Event.Text == 0) break;
		{
			// one voice at a time, nobody twice in a row, and nothing again that was just said
			if (Clock - Spoken < 3 || Clock - Spoke.FindRef(Event.Source) < 14 || Clock - Said.FindRef(Event.Text) < 40) break;
			Spoken = Clock;
			Spoke.Add(Event.Source, Clock);
			Said.Add(Event.Text, Clock);
			if (Bubbles.Num() >= 2) Bubbles.RemoveAt(0);
			Bubbles.Add({ Event.Source, FRules::Text(Event.Text), 0 });
			break;
		}
		case EHappening::Damage: // only what hurts: with twenty raiders everything else is noise
			if (To && Target && To->Role < RoleBoss && Event.Amount > To->MaxHp * 0.24f) Float(Target->Chest(), FString::Printf(TEXT("-%.0f"), Event.Amount), Blood, 15);
			break;
		case EHappening::Interrupted:
			if (Target) Float(Target->Chest(), TEXT("Interrupted"), Gold, 20);
			if (From) Tell(FRules::Text(From->Name) + TEXT(" stopped the cast"), Gold);
			break;
		case EHappening::Defensive: if (Source) Float(Source->Chest(), TEXT("Shielded"), FLinearColor(0.35f, 0.7f, 1), 12); break;
		case EHappening::Death:
			if (From && From->Role < RoleBoss) { Tell(FRules::Text(From->Name) + TEXT(" has fallen"), Blood); if (Source) Float(Source->Chest(), TEXT("Dead"), Blood, 18); }
			break;
		case EHappening::OrderFollowed:
			if (Shout.Age > 2 || Event.Duration < 0) break;
			if (Heard.Contains(Event.Source)) break; // one shout can hold several orders
			Heard.Add(Event.Source);
			FollowSum += Event.Amount;
			Followed++;
			Verdict = { FString::Printf(TEXT("%d followed, %.0f%% exactly"), Followed, FollowSum / Followed * 100), FMath::Lerp(FLinearColor(1, 0.45f, 0.15f), FLinearColor(0.4f, 1, 0.35f), FollowSum / Followed), 0 };
			break;
		case EHappening::Raised: if (To) Tell(FRules::Text(To->Name) + TEXT(" is back"), FLinearColor(0.4f, 1, 0.5f)); break;
		case EHappening::Countdown: Count = FMath::RoundToInt(Event.Amount); CountAge = 0; break;
		case EHappening::Phase: if (Event.Text) Shout = { Pretty(FRules::Text(Event.Text)), Blood, -1 }; break;
		default: break;
	}
}

// ---- drawing ----

bool AFightHud::Above(const AFighter* Who, float Up, FVector2D& At) const
{
	const FVector On = Canvas->Project(Who->GetActorLocation() + FVector(0, 0, Who->Height() * 1.08f), false);
	At = FVector2D(On.X / Unit, On.Y / Unit - Up);
	return On.Z > 0;
}

void AFightHud::DrawHUD()
{
	Super::DrawHUD();
	Rules = Director ? Director->Rules() : nullptr;
	if (!Rules || !Canvas || !Leader) return;
	Measure();
	Places.Reset();
	const float Seconds = FMath::Min(0.1f, (float)FApp::GetDeltaTime()); // the hand and the eye do not slow down with the fight
	Clock += Seconds;
	for (auto It = Flashes.CreateIterator(); It; ++It) if ((It->Value -= Seconds * 4) <= 0) It.RemoveCurrent();
	const float Moves = Leader->IsPaused() ? 0 : Seconds * GetWorld()->GetWorldSettings()->TimeDilation;
	for (int32 i = Bubbles.Num() - 1; i >= 0; i--) if ((Bubbles[i].Age += Moves) > 2.6f) Bubbles.RemoveAt(i);
	for (int32 i = Floaters.Num() - 1; i >= 0; i--) if ((Floaters[i].Age += Moves) > 1.2f) Floaters.RemoveAt(i);
	for (int32 i = News.Num() - 1; i >= 0; i--) if ((News[i].Age += Moves) > 7) News.RemoveAt(i);
	Shout.Age += Seconds; Verdict.Age += Seconds; CountAge += Seconds;

	if (Director->RaidSize() <= 10)
		for (int32 i = 0; i < Director->RaidSize() && i < Rules->Units.Num(); i++) if (Rules->Units[i].Alive) Meet(Rules->Units[i].Id, Director->Find(Rules->Units[i].Id));
	if (const RfUnit* One = Alone()) if (One->Alive) Meet(One->Id, Director->Find(One->Id));
	if (Director->Arrived() && Rules->Units.IsValidIndex(Director->RaidSize())) Meet(Rules->Units[Director->RaidSize()].Id, Director->Find(Rules->Units[Director->RaidSize()].Id), true);
	if (!Rules->State.Over) // the end has the screen for itself
	{
		Fade(0, 800, Across, 280, FLinearColor(0, 0, 0, 0.6f)); // or bright ground swallows the names of the buttons
		DrawOverHeads(); DrawNamed();
		if (Director->Arrived() && Rules->Units.IsValidIndex(Director->RaidSize())) DrawBoss(Rules->Units[Director->RaidSize()]);
		DrawRaid();
		DrawComing();
		if (Director->Arrived()) { DrawTargets(); DrawButtons(); }
		if (Director->Arrived() && Leader->Knows(EButton::AllIn)) { DrawCommands(); DrawSpecials(); }
		DrawNews();
		DrawPull();
		DrawChoice();
		DrawCard();
	}

	if (Leader->bBoxing)
	{
		const FVector2D A = FVector2D::Min(Leader->BoxStart, Leader->Mouse) / Unit, B = FVector2D::Max(Leader->BoxStart, Leader->Mouse) / Unit;
		if (FVector2D::Distance(A, B) > 6) { Box(A.X, A.Y, B.X - A.X, B.Y - A.Y, FLinearColor(0.2f, 0.6f, 1, 0.12f)); Outline(A.X, A.Y, B.X - A.X, B.Y - A.Y, 1.5f, FLinearColor(0.5f, 0.85f, 1, 0.9f)); }
	}
	if (Rules->State.Over) DrawEnd();
	DrawTip();
	if (Leader->bOptions) DrawOptions(Leader->Mouse);
	Rules = nullptr;
}

void AFightHud::DrawEnd()
{
	if (EndedAt < 0) // the director has booked it by now
	{
		EndedAt = Clock;
		bBooked = Director->IsGuild() && FGuild::Report(Report, Finished);
		if (bBooked) After = FGuild::Members();
	}
	const float Age = Clock - EndedAt, Middle = Across / 2;
	auto In = [Age](float From) { return FMath::Clamp((Age - From) * 4, 0.f, 1.f); }; // one row after the other
	const TArray<RfItem>& Drops = Director->Drops();
	const bool bWon = Rules->State.Won != 0;
	Fill(0, 0, Across, 1080, Faded(Night, 0.8f * In(0)));
	Shine(Middle, 170, 520, Faded(bWon ? Brass : Blood, 0.28f));
	Head(bWon ? TEXT("Victory") : TEXT("The raid has fallen"), Middle, 96, 84, bWon ? Glint : Hex(TEXT("e2492f")), 0.5f);
	Fill(Middle - 260, 192, 520, 2, Faded(bWon ? Brass : Hurt, 0.8f));
	Diamond(Middle, 193, 8, bWon ? Brass : Hurt);
	const int32 Took = Rules->Clock();
	FString Line = FString::Printf(TEXT("%d:%02d"), Took / 60, Took % 60);
	if (Rules->Units.IsValidIndex(Director->RaidSize()))
	{
		const RfUnit& Boss = Rules->Units[Director->RaidSize()];
		FString First, Second;
		Halves(FRules::Text(Boss.Name), First, Second);
		Line = First + (bWon ? FString() : FString::Printf(TEXT(" %.0f%%"), FMath::CeilToFloat(100 * Boss.Hp / Boss.MaxHp))) + TEXT("   ") + Line;
	}
	if (bBooked && Report.First) Line = TEXT("First kill   ") + Line;
	Say(Line, Middle, 212, 15, White, 0.5f);

	float Y = 270;
	if (bBooked)
	{
		// ---- what it paid, counted up ----
		const float Counted = FMath::SmoothStep(0.3f, 1.2f, Age);
		const int32 Paid = Report.Gold + Report.QuestGold + Report.Sold;
		const FString Xp = FString::Printf(TEXT("+%d XP"), FMath::RoundToInt(Report.Xp * Counted));
		constexpr int32 Size = 26;
		const float XpWide = 52 + Wide(Xp, Size);
		if (Paid)
		{
			const float GoldWide = Size * 1.9f + 6 + Wide(FString::FormatAsNumber(Paid), Size), Left = Middle - (GoldWide + 70 + XpWide) / 2;
			Coins(FMath::RoundToInt(Paid * Counted), Left, Y, Size, Glint);
			Symbol(TEXT("key/xp"), Left + GoldWide + 70 + 20, Y + 22, 42, Brass);
			Say(Xp, Left + GoldWide + 70 + 52, Y, Size, FLinearColor::White);
		}
		else
		{
			Symbol(TEXT("key/xp"), Middle - XpWide / 2 + 20, Y + 22, 42, Brass);
			Say(Xp, Middle - XpWide / 2 + 52, Y, Size, FLinearColor::White);
		}
		Y += 76;
	}
	if (Drops.Num() && Age > 0.4f)
	{
		constexpr float W = 236, H = 278, Gap = 24;
		Shown = In(0.4f);
		for (int32 i = 0; i < Drops.Num(); i++) ItemCard(Drops[i], Middle - (Drops.Num() * (W + Gap) - Gap) / 2 + i * (W + Gap), Y + 20 * (1 - Shown), W, H, false);
		Shown = 1;
		Y += H + 34;
	}
	if (Finished.Num())
	{
		const float Lit = In(0.8f), W = FMath::Min(470.f, (Across - 120) / Finished.Num() - 20);
		for (int32 i = 0; i < Finished.Num(); i++)
		{
			const FString Name = FRules::Text(Finished[i].Name);
			const float X = Middle - (Finished.Num() * (W + 20) - 20) / 2 + i * (W + 20);
			Fill(X, Y, W, 56, Faded(Plate, Lit));
			Frame(X, Y, W, 56, 1.5f, Faded(Brass, Lit));
			Symbol(TEXT("key/packed"), X + 30, Y + 28, 28, Faded(Better, Lit));
			const float Costs = 30 + Wide(FString::FromInt(Finished[i].Gold), 14) + 26;
			Say(Name, X + 56, Y + 15, Fit(Name, 14, W - 70 - Costs), Faded(FLinearColor::White, Lit));
			Coins(Finished[i].Gold, X + W - 20, Y + 15, 14, Faded(Glint, Lit), 1);
		}
		Y += 56 + 34;
	}
	TArray<FString> Risen;
	if (bBooked && Report.LevelUps) FRules::Text(Report.LevelUps).ParseIntoArray(Risen, TEXT(","));
	if (Risen.Num())
	{
		const float Lit = In(1.2f), R = FMath::Clamp((960 - Y - 60) / 2, 34.f, 58.f), Step = FMath::Min(190.f, (Across - 80) / Risen.Num());
		for (int32 i = 0; i < Risen.Num(); i++)
			if (const RfMember* Who = After.FindByPredicate([&](const RfMember& One) { return FRules::Text(One.Id) == Risen[i]; }))
			{
				const float X = Middle + (i - (Risen.Num() - 1) / 2.f) * Step;
				const FString Class = FRules::Text(Who->Class), Name = FRules::Text(Who->Name);
				Shine(X, Y + R, R * 1.8f, Faded(Glint, 0.35f * Lit * (1 - FMath::Clamp((Age - 1.4f) * 0.6f, 0.f, 0.7f))));
				Face(Who->Id, Class, X, Y + R, R, ClassColour(Class), false, Lit);
				Say(Name, X, Y + 2 * R + 4, Fit(Name, 12, Step - 8), Faded(White, Lit), 0.5f);
				Say(FString::Printf(TEXT("Level %d"), Who->Level), X, Y + 2 * R + 25, 13, Faded(Glint, Lit), 0.5f);
			}
	}
	auto Offer = [&](const TCHAR* Key, const TCHAR* Text, float X)
	{
		const float First = Wide(Key, 10) + 14;
		KeyBox(X, 1010, Key, Brass);
		Head(Text, X + First + 12, 1015, 22, FLinearColor::White);
	};
	Offer(TEXT("Enter"), TEXT("Again"), Middle - 220);
	Offer(TEXT("Backspace"), TEXT("Lounge"), Middle + 40);
}

void AFightHud::DrawBoss(const RfUnit& Boss)
{
	constexpr float W = 720, H = 30, R = 56;
	const float X = (Across - W) / 2 + 34, Y = 62, PX = X - 34, PY = Y + H / 2, Now = Rules->State.Time, Part = FMath::Clamp(Boss.Hp / Boss.MaxHp, 0.f, 1.f), Gone1 = 1 - Part;
	const FString Kind = FRules::Text(Boss.Kind);
	const FLinearColor Track = Hex(TEXT("0b0c0f"), 0.92f), Of = ClassColour(Kind);
	FString First, Second;
	Halves(FRules::Text(Boss.Name), First, Second);
	Fade(0, 0, Across, 190, FLinearColor(0, 0, 0, 0.7f), true);

	// what he has just lost stays bright for a moment
	if (LostOf != Boss.Id || Part > Lost) { LostOf = Boss.Id; Lost = Part; }
	Lost = FMath::Max(Part, Lost - (float)FMath::Min(0.1, FApp::GetDeltaTime()) * (0.04f + (Lost - Part) * 1.2f));

	// a frame of two lines, with a point at the end
	const float Tip1 = H * 0.8f;
	auto Bar1 = [&](float Out, const FLinearColor& Colour, float Thick) { Shape({ FVector2D(X - Out, Y - Out), FVector2D(X + W + Out * 0.4f, Y - Out), FVector2D(X + W + Tip1 + Out * 1.4f, Y + H / 2), FVector2D(X + W + Out * 0.4f, Y + H + Out), FVector2D(X - Out, Y + H + Out) }, Colour, Thick); };
	Bar1(7, Faded(Night, 0.8f), 0);
	Bar1(7, Brass, 2);
	Bar1(2, Faded(Bronze, 0.9f), 1);
	Fill(X, Y, W, H, Track);
	Molten(X, Y, W, H, Hex(TEXT("c22c1a")));
	const float Has = W * Part, Had = W * Lost;
	Fill(X + Has, Y, W - Has, H, Hex(TEXT("0b0c0f"))); // what is gone
	if (Had - Has > 0.5f) Fill(X + Has, Y, Had - Has, H, Hex(TEXT("ffd9a0"), 0.85f));
	if (Part > 0 && Part < 1) { Fill(X + Has - 2, Y, 2, H, Hex(TEXT("ffc9a8"))); Shine(X + Has, Y + H / 2, 34, Hex(TEXT("ff7a4a"), 0.5f)); }
	Fade(X, Y, W, H * 0.5f, FLinearColor(1, 1, 1, 0.16f), true);
	for (int32 i = 1; i < 4; i++) Fill(X + W * i / 4, Y + H - 8, 1, 8, FLinearColor(0, 0, 0, 0.55f));
	if (Rules->State.NextPhase > 0) // where he changes
	{
		const float At = X + W * Rules->State.NextPhase;
		const bool bNear = Part - Rules->State.NextPhase < 0.05f;
		Fill(At - 1, Y - 6, 2, H + 12, Glint);
		if (bNear) Diamond(At, Y + H + 8, 9, Faded(Glint, 0.6f + 0.4f * FMath::Sin(Clock * 8)), 0, 10);
		Diamond(At, Y + H + 8, 8, Night); Diamond(At, Y + H + 8, 8, Glint, 2);
	}
	Diamond(X + W + Tip1 + 8, Y + H / 2, 9, Night); Diamond(X + W + Tip1 + 8, Y + H / 2, 9, Brass, 2);

	// his face, larger than everything around it
	Shine(PX, PY, R * 1.9f, Faded(Of, 0.45f));
	Diamond(PX, PY, R + 9, Faded(Night, 0.9f));
	Diamond(PX, PY, R + 9, Brass, 2);
	for (const float Side : { -1.f, 1.f }) { Diamond(PX, PY + Side * (R + 9), 8, Night); Diamond(PX, PY + Side * (R + 9), 8, Brass, 2); }
	Face(Boss.Id, TEXT("boss/") + Kind, PX, PY, R, Of, false, Boss.Alive ? 1 : 0.4f);

	const float NameAt = X + R + 6, Long = HeadWide(First, 30);
	Head(First, NameAt, Y - 34, 30, FLinearColor::White);
	if (!Second.IsEmpty()) Head(Second, NameAt + Long + 14, Y - 27, 18, Brass);
	Head(FString::Printf(TEXT("%.0f%%"), FMath::CeilToFloat((1 - Gone1) * 100)), X + W - 10, Y + 6, 26, FLinearColor::White, 1, false);
	const int32 Gone = Rules->Clock();
	Head(FString::Printf(TEXT("%d:%02d"), Gone / 60, Gone % 60), X + W - 4, Y - 31, 24, White, 1, false);
	for (int32 n = 0; n < Boss.Poison; n++) Diamond(NameAt + 6 + n * 18, Y + H + 18, 6, Hex(TEXT("7fe04a"))); // venom of the rogues
	if (!Boss.Casting || Boss.CastEnd <= Boss.CastStart) return;
	const float Beat = 0.6f + 0.4f * FMath::Sin(Clock * 12), CW = 420, CX = (Across - CW) / 2 + 50, CY = 146;
	const FString Cast = FRules::Text(Boss.Casting);
	const FComing* Same = Rules->Coming.FindByPredicate([&](const FComing& T) { return T.Spell == FName(*Cast); });
	const FString Name = Same ? Same->Name : Pretty(Cast); // the name the timers use
	Slant(CX, CY - 20, CW, 40, Faded(Night, 0.88f));
	Say(Name, CX + 44, CY - 15, 14, FLinearColor::White);
	Thin(CX + 30, CY + 13, CW - 50, (Now - Boss.CastStart) / (Boss.CastEnd - Boss.CastStart), Boss.CanStop ? Hex(TEXT("5aa9ff")) : Hurt, 0, 5);
	if (Boss.CanStop) Diamond(CX, CY, 34, Faded(Glint, Beat), 0, 16);
	Diamond(CX, CY, 34, Boss.CanStop ? Hex(TEXT("1d4f86")) : Hex(TEXT("a8481c")));
	Diamond(CX, CY, 34, Boss.CanStop ? Glint : Brass, 2);
	Symbol(Name, CX, CY, 34, FLinearColor::White, Boss.CanStop ? TEXT("call/2") : TEXT("call/1"));
	if (Boss.CanStop) KeyBox(CX + CW - 56, CY - 14, TEXT("Q"), Faded(Glint, Beat));
	else if (const RfUnit* On = Rules->Units.FindByPredicate([&](const RfUnit& U) { return Boss.CastTarget && U.Id == Boss.CastTarget && U.Role < RoleBoss; }))
		Say(FRules::Text(On->Name), CX + CW - 24, CY - 15, 13, ClassColour(FRules::Text(On->Kind)), 1);
}

const RfUnit* AFightHud::Alone() const
{
	if (Leader->Selected.Num() != 1) return nullptr;
	return Rules->Units.FindByPredicate([this](const RfUnit& U) { return U.Id == Leader->Selected[0]; });
}

void AFightHud::DrawTargets()
{
	// whom the orders are for, and the enemy last pointed at
	const RfUnit* Mine = Alone();
	if (const RfUnit* On = Rules->Units.FindByPredicate([this](const RfUnit& U) { return Leader->Hovered && U.Id == Leader->Hovered && U.Role == RoleAdd; })) EnemyId = On->Id;
	const RfUnit* Enemy = Rules->Units.FindByPredicate([this](const RfUnit& U) { return U.Id == EnemyId && U.Role == RoleAdd && U.Alive; });
	if (!Enemy) Enemy = Rules->Units.FindByPredicate([](const RfUnit& U) { return U.Role == RoleAdd && U.Alive; });
	if (Leader->Card || (!Mine && !Enemy)) return;
	constexpr float W = 330, H = 44, R = 42;
	const float Now = Rules->State.Time, Middle = IsTight() && Leader->Knows(EButton::AllIn) ? (664 + CommandsLeft()) / 2 : Across / 2 + 20, Y = 736;
	auto Show = [&](const RfUnit& Who, float X, const FString& Kind, const FLinearColor& Of, bool bFoe)
	{
		const float Part = Who.Alive ? FMath::Clamp(Who.Hp / Who.MaxHp, 0.f, 1.f) : 0, CX = X + R, CY = Y + H / 2, In = CX + R + 8;
		Slant(CX, Y, W - R, H, Faded(Night, 0.92f));
		Slant(CX, Y, (W - R) * Part, H, bFoe ? Hex(TEXT("8c2417")) : FLinearColor(Of.R * 0.34f, Of.G * 0.34f, Of.B * 0.34f, 0.95f));
		if (Who.Alive && Who.Shield > 0) Fill(CX, Y, (W - R - 14) * FMath::Min(1.f, Who.Shield / Who.MaxHp), 4, Faded(FLinearColor::White, 0.85f));
		Fill(CX, Y - 2, W - R, 2, bFoe ? Hurt : Brass);
		if (Who.Resource)
		{
			static const TCHAR* Fuels[] = { TEXT("a3a7ab"), TEXT("5aa9ff"), TEXT("ffd84a"), TEXT("ff9a4a"), TEXT("e0503c") }; // mana, energy, focus, rage
			Thin(CX + R * 0.6f, Y + H + 2, W - R * 1.6f - 14, Who.Fuel / 100, Hex(Fuels[FMath::Clamp(Who.Resource, 0, 4)]), 0, 5);
		}
		Face(Who.Id, Kind, CX, CY, R, bFoe ? Hurt : Of, false, Who.Alive ? 1 : 0.4f);
		const FString Name = FRules::Text(Who.Name), Has = Who.Alive ? FString::Printf(TEXT("%.0f / %.0f"), FMath::CeilToFloat(Who.Hp), Who.MaxHp) : FString(TEXT("Dead"));
		const float Room = X + W - In - 26 - Wide(Has, 11);
		Say(Name, In, CY - 14, Fit(Name, 14, Room - 8), FLinearColor::White);
		Say(Has, X + W - 26, CY - 11, 11, White, 1);
		for (int32 n = 0; n < Who.MostCharges; n++) { Diamond(In + 5 + n * 16, Y - 10, 7, Faded(Night, 0.9f)); if (n < Who.Charges) Diamond(In + 5 + n * 16, Y - 10, 6, Glint); }
		if (Who.Alive && Who.Casting && Who.CastEnd > Who.CastStart && Now < Who.CastEnd)
		{
			const FString Spell = Pretty(FRules::Text(Who.Casting));
			Slant(In, Y - 38, W - R - 50, 24, Faded(Night, 0.88f));
			Slant(In, Y - 38, (W - R - 50) * FMath::Clamp((Now - Who.CastStart) / (Who.CastEnd - Who.CastStart), 0.f, 1.f), 24, Faded(bFoe && Who.CanStop ? Hex(TEXT("2f6fb4")) : Bronze, 0.8f));
			Say(Spell, In + 10, Y - 35, Fit(Spell, 11, W - R - 80), FLinearColor::White);
		}
	};
	const bool bBoth = Mine && Enemy;
	if (Enemy) Show(*Enemy, bBoth ? Middle + 34 : Middle - W / 2, TEXT("boss/") + FRules::Text(Enemy->Kind), ClassColour(FRules::Text(Enemy->Kind)), true);
	if (!Mine) return;
	const float X = bBoth ? Middle - W - 6 : Middle - W / 2;
	const FString Kind = FRules::Text(Mine->Kind);
	Show(*Mine, X, Kind, ClassColour(Kind), false);
	if (!Mine->Alive) return;
	// what they can do right now. A click does it
	const int32 Index = (int32)(Mine - Rules->Units.GetData());
	const struct { FString Drawn; float At; EButton What; const TCHAR* Name; bool bHas; } Can[] = {
		{ FRules::Text(Mine->Special), Mine->SpecialAt, (EButton)((int32)EButton::Special + Index), TEXT("Special"), Mine->Special != 0 && Leader->Knows(EButton::AllIn) },
		{ TEXT("order/7"), Mine->DefensiveAt, EButton::Defensive, TEXT("Defensive"), Leader->Knows(EButton::Defensive) },
		{ TEXT("order/6"), Mine->InterruptAt, EButton::Interrupt, TEXT("Interrupt"), Mine->Role != RoleHealer && Leader->Knows(EButton::Interrupt) },
		{ TEXT("order/9"), Mine->TauntAt, EButton::Taunt, TEXT("Taunt"), Mine->Role == RoleTank && Leader->Knows(EButton::Taunt) } };
	float At = X - 26;
	for (const auto& One : Can)
	{
		if (!One.bHas) continue;
		constexpr float Small = 21;
		const float Wait = One.At - Now, MY = Y + H / 2;
		const FBox2D Where(FVector2D(At - Small, MY - Small) * Unit, FVector2D(At + Small, MY + Small) * Unit);
		const bool bOver = Where.IsInside(Leader->Mouse);
		Diamond(At, MY, Small, Faded(Night, 0.92f));
		if (Wait <= 0) Diamond(At, MY, Small, Faded(Brass, bOver ? 0.5f : 0.2f));
		Diamond(At, MY, Small, Wait <= 0 ? (bOver ? Glint : Brass) : Faded(Grey, 0.5f), 1.5f);
		Symbol(One.Drawn, At, MY, 21, Faded(FLinearColor::White, Wait <= 0 ? 1 : 0.2f), TEXT("key/talent"));
		if (Wait > 0) Head(FString::Printf(TEXT("%.0f"), FMath::CeilToFloat(Wait)), At, MY - 6, 17, FLinearColor::White, 0.5f, false);
		if (bOver) Tip(One.What == (EButton)((int32)EButton::Special + Index) ? FRules::Text(Mine->Special) : FString(One.Name), FString(), At - 170, MY - 90);
		Places.Insert({ Where, One.What }, 0);
		At -= 46;
	}
}

void AFightHud::DrawRaid()
{
	// a face for everybody in a small raid, and two columns of bars in a big one
	const int32 Raid = Director->RaidSize(), Tall = FMath::Min(10, Raid);
	const bool bSmall = Raid > 10;
	const float R = bSmall ? 0 : Raid > 5 ? 23 : 30, H = bSmall ? 30 : Raid > 5 ? 32 : 38, Step = bSmall ? 37 : Raid > 5 ? 50 : 66, W = bSmall ? 128 : 250, Now = Rules->State.Time;
	const float Top = 1080 - 34 - Tall * Step;
	const RfUnit& Boss = Rules->Units[Raid];
	for (int32 i = 0; i < FMath::Min(Raid, Rules->Units.Num()); i++)
	{
		const RfUnit& Who = Rules->Units[i];
		const FString Kind = FRules::Text(Who.Kind);
		const float X = 30 + R + i / 10 * (W + 12), Middle = Top + (i % 10 + 0.5f) * Step, Y = Middle - H / 2, Part = Who.Alive ? FMath::Clamp(Who.Hp / Who.MaxHp, 0.f, 1.f) : 0;
		const FLinearColor Class = ClassColour(Kind);
		const bool bChosen = Leader->Selected.Contains(Who.Id), bOver = Leader->Hovered == Who.Id, bAimed = Boss.Casting && Boss.CastTarget == Who.Id;
		Slant(X, Y, W, H, Faded(Night, 0.86f));
		Slant(X, Y, W * Part, H, FLinearColor(Class.R * 0.34f, Class.G * 0.34f, Class.B * 0.34f, 0.95f));
		if (Director->IsFrozen(Who.Id) && Who.Alive) Slant(X, Y, W, H, Faded(Hex(TEXT("a8e4ff")), 0.45f));
		if (Who.Alive && Part < 0.35f) Slant(X, Y, W, H, Faded(Blood, 0.28f + 0.2f * FMath::Sin(Clock * 9)));
		if (Who.Alive && Who.Shield > 0) Fill(X, Y, (W - 12) * FMath::Min(1.f, Who.Shield / Who.MaxHp), 4, Faded(FLinearColor::White, 0.85f));
		if (Who.Alive && Who.Resource)
		{
			static const FLinearColor Fuels[] = { Dim, Hex(TEXT("5aa9ff")), Hex(TEXT("ffd84a")), Hex(TEXT("ff9a4a")) }; // mana, energy, focus
			Thin(X + R * 0.6f, Y + H + 2, W - R * 0.6f - 12, Who.Fuel / 100, Fuels[FMath::Clamp(Who.Resource, 0, 3)], 0, 3);
		}
		if (Who.Alive && Who.Stress > 0.05f) Fill(X + W + 4, Y + H * (1 - FMath::Min(1.f, Who.Stress)), 3, H * FMath::Min(1.f, Who.Stress), Hex(TEXT("c04aff")));
		if (!bSmall) Face(Who.Id, Kind, X, Middle, R, bAimed ? Hex(TEXT("ff4a2a")) : bOver ? Brass : Class, bChosen, Who.Alive ? 1 : 0.35f);
		else Fill(X, Y, 3, H, Who.Alive ? Class : Grey);
		if (bSmall && (bChosen || bAimed || bOver)) Frame(X - 2, Y - 2, W + 4, H + 4, 2, bAimed ? Hex(TEXT("ff4a2a")) : bChosen ? Glint : Brass);
		const float In = X + (bSmall ? 10 : R + 10);
		Say(FRules::Text(Who.Name), In, Middle - (bSmall ? Who.MostCharges ? 12 : 9 : 12), Fit(FRules::Text(Who.Name), bSmall ? 10 : 13, X + W - In - (bSmall ? 50 : 62)), Who.Alive ? FLinearColor::White : Grey);
		const float End = X + W - 24;
		if (!Who.Alive) Symbol(Rules->State.Raises > 0 ? TEXT("role/1") : TEXT("key/dead"), End, Middle, 20, Rules->State.Raises > 0 ? Better : Grey);
		else
		{
			// what is ready: the special gold, the interrupt blue, the defensive white
			const bool bCan[] = { Who.Special && Who.SpecialAt <= Now, Who.Role != RoleHealer && Who.InterruptAt <= Now, Who.DefensiveAt <= Now };
			const FLinearColor Lamps[] = { Glint, Hex(TEXT("5aa9ff")), White };
			const float Small = bSmall ? 4 : 6;
			for (int32 n = 0; n < 3; n++) if (bCan[n]) Diamond(End - n * Small * 2.4f, Middle, Small, Lamps[n]);
			for (int32 n = 0; n < Who.MostCharges; n++) Diamond(In + 4 + n * (bSmall ? 9 : 12), bSmall ? Y + H - 4 : Y - 3, bSmall ? 3.5f : 5, n < Who.Charges ? Glint : Faded(Night, 0.8f));
			if (const AFightDirector::FNamed* N = Director->NamedOnes().FindByPredicate([&](const AFightDirector::FNamed& One) { return One.Who == Who.Id && One.At > Now; }))
			{
				const float Side = X + W + (bSmall ? 0 : 22);
				if (N->bLast)
				{
					const float From = bSmall ? X - 3 : X + R + 2;
					Frame(From, Y - 3, X + W + 3 - From, H + 6, 3, Hex(TEXT("ff3a1c")));
					Fill(Side - 22, Middle - 13, 44, 26, Hex(TEXT("a01208")));
					Say(FString::Printf(TEXT("%.1f"), N->At - Now), Side, Middle - 11, 13, FLinearColor::White, 0.5f);
				}
				else if (!bSmall) Say(FString::FromInt(N->Number), Side, Middle - 11, 13, Hex(TEXT("7fd0ff")), 0.5f);
			}
			else if (Who.Harm > 1) Say(FString::FromInt(Who.Harm), X + W + 12, Middle - 11, 12, Hex(TEXT("ff5ae0")));
		}
		Places.Add({ FBox2D(FVector2D(X - R, Middle - Step / 2) * Unit, FVector2D(X + W, Middle + Step / 2) * Unit), (EButton)((int32)EButton::Frame + i) });
	}
	if (Director->IsLesson()) return;
	const TCHAR* Names[] = { TEXT("All"), TEXT("Tank"), TEXT("Heal"), TEXT("Melee"), TEXT("Range") };
	for (int32 i = 0; i < 5; i++) Tab((EButton)((int32)EButton::All + i), 30 + i * 56, Top - 42, 52, Names[i], false);
}

void AFightHud::Tab(EButton What, float X, float Y, float W, const FString& Text, bool bOn)
{
	const FBox2D Where(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + 28) * Unit);
	const bool bOver = Where.IsInside(Leader->Mouse);
	Fill(X, Y, W, 28, Faded(Night, 0.82f));
	if (const float Lit = FMath::Max(Flashes.FindRef((int32)What), bOn ? 0.3f : 0); Lit > 0) Fill(X, Y, W, 28, Faded(Brass, Lit));
	Frame(X, Y, W, 28, 1, bOver || bOn ? Glint : Faded(Bronze, 0.8f));
	// "O  Settings" is a key and what it does
	FString Key, Name;
	if (!Text.Split(TEXT("  "), &Key, &Name)) Name = Text;
	const float First = Key.IsEmpty() ? 0 : Wide(Key, 10) + 8, Room = W - 10 - First;
	const int32 Size = Fit(Name, 10, Room);
	const float At = X + (W - First - Wide(Name, Size)) / 2;
	if (!Key.IsEmpty()) Say(Key, At, Y + 6, 10, Brass);
	Say(Name, At + First, Y + 14 - Size * 0.8f, Size, bOver || bOn ? FLinearColor::White : White);
	Places.Add({ Where, What });
}

void AFightHud::DrawComing()
{
	constexpr float W = 300, H = 42, R = 32;
	const float X = Across - W - 34, Now = Rules->State.Time;
	float Y = 206;
	if (Rules->Coming.IsEmpty() || Rules->State.Over) return;
	Slant(X + 2, Y - 71, HeadWide(TEXT("Coming up"), 20) + 34, 32, Faded(Night, 0.8f));
	Head(TEXT("Coming up"), X + 14, Y - 62, 20, Brass);
	int32 Listed = 0;
	for (const FComing& Next : Rules->Coming)
	{
		const float In = Next.At - Now;
		if (In < -0.5f || In > 30 || ++Listed > (Leader->Knows(EButton::AllIn) ? 3 : 5)) continue; // the specials begin below
		const auto& Call = Calls[(int32)Next.Call];
		const bool bWindow = In >= 2 && In <= 8, bSoon = In < 2, bCall = bWindow && Rules->CallAt[(int32)Next.Call] <= Now;
		const float Beat = 0.7f + 0.3f * FMath::Sin(Clock * 8), Middle = Y + H / 2;
		const FLinearColor School = AFightDirector::ColourOf(Next.School);
		Slant(X, Y, W, H, Faded(Night, 0.86f));
		if (bSoon) Slant(X, Y, W, H, Faded(Blood, 0.35f * Beat));
		Thin(X + R - 6, Y + H - 5, W - R - 10, 1 - In / 20, FMath::Lerp(School, FLinearColor::White, 0.05f));
		Fill(X + R - 6 + (W - R - 10) * (1 - 8 / 20.f), Y + H - 8, (W - R - 10) * 6 / 20, 3, Faded(Glint, bWindow ? 1 : 0.4f)); // where a call works best
		if (bWindow) Diamond(X, Middle, R, Faded(Glint, Beat), 0, 14);
		Diamond(X, Middle, R, FLinearColor(School.R * 0.35f + 0.01f, School.G * 0.35f + 0.01f, School.B * 0.35f + 0.01f));
		Diamond(X, Middle, R, bWindow ? Glint : FMath::Lerp(School, FLinearColor::White, 0.05f), 2);
		Symbol(Next.Name, X, Middle, 32, FLinearColor::White, FString::Printf(TEXT("call/%d"), (int32)Next.Call));
		Say(Next.Name, X + R + 8, Y + 6, Fit(Next.Name, 13, W - R - (bCall ? 104 : 72)), FLinearColor::White);
		Head(In < 10 ? FString::Printf(TEXT("%.1f"), FMath::Max(0.f, In)) : FString::Printf(TEXT("%.0f"), In), X + W - 20, Y + 9, 24, bSoon ? Hex(TEXT("ff7a5a")) : FLinearColor::White, 1, false);
		if (bCall) KeyBox(X + W - 92, Y + 6, Call.Key, Faded(Glint, Beat));
		Y += 72;
	}
}

void AFightHud::Button(EButton What, int32 Icon, float X, float Y, float Size, const TCHAR* Key, const TCHAR* Name, const FLinearColor& Colour, float Cool, float Lit, float Left)
{
	const FBox2D Where(Snap(X, Y), Snap(X + Size, Y + Size));
	const bool bOver = Where.IsInside(Leader->Mouse), bReady = Cool <= 0;
	const float MX = X + Size / 2, MY = Y + Size / 2, R = Size * 0.56f, Flash = Flashes.FindRef((int32)What);
	const FString Drawn = FString::Printf(TEXT("%ls/%d"), Icon < 5 ? TEXT("call") : TEXT("order"), Icon);
	if (Lit > 0)
	{
		Diamond(MX, MY, R, Faded(Glint, Lit), 0, R * 0.5f);
		Diamond(MX, MY, R, FLinearColor::White);
		Diamond(MX, MY, R, Brass, 2.5f);
		Symbol(Drawn, MX, MY, R * 1.02f, Night);
	}
	else
	{
		Diamond(MX, MY, R, Faded(Night, 0.88f));
		if (bOver) Diamond(MX, MY, R, Faded(Colour, 0.3f));
		Diamond(MX, MY, R, bOver ? Glint : bReady ? FMath::Lerp(Colour, FLinearColor::White, 0.15f) : Faded(Grey, 0.5f), bOver ? 2.5f : 1.5f);
		Symbol(Drawn, MX, MY, R * 1.02f, Faded(FLinearColor::White, bReady ? 1 : 0.22f));
	}
	if (Flash > 0) Diamond(MX, MY, R, Faded(FLinearColor::White, 0.7f * Flash));
	if (Left > 0.05f) Head(FString::Printf(TEXT("%.0f"), FMath::CeilToFloat(Left)), MX, MY - R * 0.27f, R * 0.76f, Lit > 0 ? Night : FLinearColor::White, 0.5f, false);
	KeyBox(MX - FMath::Max(24.f, Wide(Key, 10) + 14) / 2, MY - R - 14, Key, Lit > 0 ? Glint : Brass);
	Say(Name, MX, MY + R + 1, Fit(Name, Size < 60 ? 10 : 11, Size + 8), bOver || Lit > 0 ? FLinearColor::White : White, 0.5f);
	Places.Add({ Where, What });
}

void AFightHud::DrawButtons()
{
	const float Now = Rules->State.Time, Middle = IsTight() && Leader->Knows(EButton::AllIn) ? (664 + CommandsLeft()) / 2 : Across / 2 + 20, Corner = IsTight() ? 14 : 1034;

	// calls and Bloodlust
	const float Big = Director->IsLesson() ? 84 : 66;
	constexpr float Lust = 84, Between = 12;
	const bool bLust = Leader->Knows(EButton::Bloodlust);
	auto Call = [](int32 i) { return (EButton)((int32)EButton::Dodge + i); };
	int32 Known = 0;
	for (int32 i = 0; i < (int32)ECall::Count; i++) Known += Leader->Knows(Call(i));
	float X = Middle - (Known * Big + (Known - 1) * Between + (bLust ? Between + 14 + Lust : 0)) / 2, Y = 868;
	const float Low = Y - (Big - 66);
	auto Wanted = [this](EButton What) { return Leader->Card && Leader->Card->Answer == What ? 0.6f + 0.4f * FMath::Sin(Clock * 7) : 0.f; };
	for (int32 i = 0; i < (int32)ECall::Count; i++)
	{
		if (!Leader->Knows(Call(i))) continue;
		const float Left = Rules->CallAt[i] - Now;
		const bool bNow = Left <= 0 && Rules->Coming.ContainsByPredicate([&](const FComing& C) { return (int32)C.Call == i && C.At - Now >= 2 && C.At - Now <= 8; });
		Button(Call(i), i, X, Low, Big, Calls[i].Key, Calls[i].Name, Calls[i].Colour, Left / 15, Leader->Card ? Wanted(Call(i)) : bNow ? 0.7f + 0.3f * FMath::Sin(Clock * 8) : 0, Left);
		X += Big + Between;
	}
	const float Lasts = Rules->State.BurstUntil - Now, Again = Rules->State.BurstAt - Now;
	if (bLust) Button(EButton::Bloodlust, 5, X + 14, Y - 12, Lust, TEXT("F"), TEXT("Bloodlust"), FLinearColor(1, 0.06f, 0.03f), Lasts > 0 ? 0 : Again > 0 ? Again / 300 : 0, Lasts > 0 ? 1 : 0, Lasts > 0 ? Lasts : Again);

	// orders
	static const struct { EButton What; const TCHAR* Key; const TCHAR* Name; FLinearColor Colour; } Orders[] = {
		{ EButton::Interrupt, TEXT("Q"), TEXT("Interrupt"), FLinearColor(0.25f, 0.62f, 1) }, { EButton::Defensive, TEXT("W"), TEXT("Defensive"), FLinearColor(0.95f, 0.70f, 0.18f) },
		{ EButton::Focus, TEXT("E"), TEXT("Focus"), FLinearColor(1, 0.20f, 0.10f) }, { EButton::Taunt, TEXT("R"), TEXT("Taunt"), FLinearColor(1, 0.42f, 0.10f) },
		{ EButton::Spread, TEXT("A"), TEXT("Spread"), FLinearColor(0.35f, 0.9f, 0.35f) }, { EButton::Stack, TEXT("S"), TEXT("Stack"), FLinearColor(0.16f, 0.85f, 0.75f) } };
	constexpr float Small = 54;
	Known = 0;
	for (const auto& Order : Orders) Known += Leader->Knows(Order.What);
	X = Middle - (Known * Small + (Known - 1) * Between) / 2, Y = 984;
	const RfUnit& Boss = Rules->Units[Director->RaidSize()];
	int32 Kicks = 0, Shields = 0, Taunts = 0;
	for (const RfUnit& U : Rules->Units)
	{
		if (U.Role >= RoleBoss || !U.Alive || (Leader->Selected.Num() && !Leader->Selected.Contains(U.Id))) continue;
		if (U.Role != RoleHealer && U.InterruptAt <= Now) Kicks++;
		if (U.DefensiveAt <= Now) Shields++;
		if (U.Role == RoleTank && U.TauntAt <= Now) Taunts++;
	}
	for (int32 i = 0; i < 6; i++)
	{
		if (!Leader->Knows(Orders[i].What)) continue;
		const bool bSpent = (i == 0 && !Kicks) || (i == 1 && !Shields) || (i == 3 && !Taunts);
		Button(Orders[i].What, 6 + i, X, Y, Small, Orders[i].Key, Orders[i].Name, Orders[i].Colour, bSpent ? 1 : 0, i == 0 && Boss.Casting && Boss.CanStop && Kicks ? 0.75f + 0.25f * FMath::Sin(Clock * 12) : 0);
		X += Small + Between;
	}

	if (Leader->Selected.Num() > 1)
	{
		Head(FString::Printf(TEXT("%d raiders"), Leader->Selected.Num()), Middle, 812, 20, Glint, 0.5f);
	}
	Tab(EButton::Options, Across - 344, Corner, 98, TEXT("O  Settings"), false);
	Tab(EButton::Pause, Across - 240, Corner, 108, TEXT("Space  Pause"), Leader->IsPaused());
	if (!Director->IsLesson()) Tab(EButton::Lead, Across - 126, Corner, 100, TEXT("L  Autopilot"), Director->bLead);
	if (Leader->IsPaused() && !Leader->bOptions) Head(TEXT("Paused"), Across / 2, 250, 48, FLinearColor::White, 0.5f);
}

void AFightHud::DrawCommands()
{
	static const struct { EButton What; EOrder Kind; const TCHAR* Key; const TCHAR* Name; FLinearColor Colour; float X, Y; } All[] = {
		{ EButton::AllIn, EOrder::Burn, TEXT("6"), TEXT("All in"), FLinearColor(1, 0.22f, 0.04f), 0, 1 }, { EButton::Safe, EOrder::PlaySafe, TEXT("7"), TEXT("Play safe"), FLinearColor(0.45f, 0.75f, 1), 1, 1 },
		{ EButton::HealUp, EOrder::HealUp, TEXT("8"), TEXT("Heal up"), FLinearColor(0.3f, 0.95f, 0.3f), 2, 1 }, { EButton::Calm, EOrder::Calm, TEXT("9"), TEXT("Calm down"), FLinearColor(0.35f, 0.75f, 0.85f), 3, 1 },
		{ EButton::Hype, EOrder::Hype, TEXT("0"), TEXT("Hype"), FLinearColor(1, 0.72f, 0.15f), 4, 1 },
		{ EButton::Left, EOrder::Shift, TEXT("X"), TEXT("Go left"), FLinearColor(0.75f, 0.85f, 0.6f), 10, 0 }, { EButton::Right, EOrder::Shift, TEXT("C"), TEXT("Go right"), FLinearColor(0.75f, 0.85f, 0.6f), 11, 0 },
		{ EButton::In, EOrder::GetIn, TEXT("V"), TEXT("Get in"), FLinearColor(0.75f, 0.85f, 0.6f), 12, 0 }, { EButton::Out, EOrder::GetOut, TEXT("B"), TEXT("Get out"), FLinearColor(0.75f, 0.85f, 0.6f), 13, 0 },
		{ EButton::Behind, EOrder::Behind, TEXT("D"), TEXT("Behind"), FLinearColor(0.75f, 0.85f, 0.6f), 14, 0 },
		{ EButton::Turn, EOrder::TurnBoss, TEXT("T"), TEXT("Turn boss"), FLinearColor(1, 0.35f, 0.15f), 10, 1 }, { EButton::Drag, EOrder::DragBoss, TEXT("M"), TEXT("Drag boss"), FLinearColor(1, 0.35f, 0.15f), 11, 1 },
		{ EButton::Hold, EOrder::Hold, TEXT("G"), TEXT("Hold"), FLinearColor(0.95f, 0.85f, 0.65f), 12, 1 }, { EButton::Home, EOrder::Home, TEXT("H"), TEXT("Your spots"), FLinearColor(0.95f, 0.85f, 0.65f), 13, 1 },
	};
	constexpr float Size = 54, Step = 66, Left = 346;
	const float Right = CommandsLeft();
	for (const auto& One : All)
	{
		static const float Lasts[] = { 45, 35, 40, 25, 40 };
		const float Wait = Rules->OrderAt[(int32)One.Kind] - Rules->State.Time;
		const float X = One.X < 10 ? Left + One.X * Step : Right + (One.X - 10) * Step, Y = One.Y > 0 ? 984 : 882;
		Button(One.What, 12 + ((int32)One.What - (int32)EButton::Turn), X, Y, Size, One.Key, One.Name, One.Colour, One.Kind >= EOrder::Burn ? Wait / Lasts[(int32)One.Kind - (int32)EOrder::Burn] : 0, 0, Wait);
	}
	DrawRage(Left, 918, 4 * Step + Size);
}

void AFightHud::DrawRage(float X, float Y, float W)
{
	const float Rage = Rules->State.Rage;
	RageBar = FBox2D(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + 20) * Unit);
	Places.Add({ FBox2D(FVector2D(X - 6, Y - 8) * Unit, FVector2D(X + W + 6, Y + 28) * Unit), EButton::Rage });
	Symbol(TEXT("order/9"), X - 22, Y + 10, 28, FMath::Lerp(Grey, Hex(TEXT("ff5a2a")), Rage));
	constexpr int32 Parts = 20;
	for (int32 i = 0; i < Parts; i++)
	{
		const float At = (i + 0.5f) / Parts, Part = W / Parts;
		const FLinearColor Colour = FMath::Lerp(Hex(TEXT("e0a94a")), Hex(TEXT("ff2a10")), At) * (0.85f + 0.15f * FMath::Sin(Clock * (4 + 8 * Rage) + i) * Rage);
		Fill(X + i * Part + 1, Y + 4, Part - 2, 12, At < Rage ? FLinearColor(Colour.R, Colour.G, Colour.B, 1) : Faded(Night, 0.8f));
	}
	Diamond(X + W * Rage, Y + 10, 11, Night);
	Diamond(X + W * Rage, Y + 10, 11, Glint, 2);
	const TCHAR* Mood = Rage < 0.2f ? TEXT("They use their own heads") : Rage < 0.45f ? TEXT("Friendly reminders") : Rage < 0.65f ? TEXT("Firm") : Rage < 0.85f ? TEXT("Shouting") : TEXT("To the letter, or else");
	if (Over(X - 6, Y - 8, W + 12, 36)) Tip(TEXT("Rage"), Mood, X, Y - 112);
}

void AFightHud::DrawSpecials()
{
	const int32 Raid = FMath::Min(Director->RaidSize(), 20);
	const bool bTwo = Raid > 10;
	constexpr float Full = 350, H = 34, Gap = 3;
	const float W = bTwo ? (Full - Gap) / 2 : Full, Left = Across - Full - 26, Top = 480, Now = Rules->State.Time;
	int32 Saving = 0, Alive = 0;
	for (int32 i = 0; i < Raid; i++) if (Rules->Units[i].Alive) { Alive++; Saving += Rules->Units[i].Saves; }
	Tab(EButton::AllSpecials, Left, Top - 34, 100, TEXT("J  All now"), false);
	Tab(EButton::Save, Left + 106, Top - 34, 118, TEXT("K  Save them"), Alive && Saving * 2 >= Alive);
	Tab(EButton::Raise, Left + 230, Top - 34, 120, Rules->State.Raises > 0 ? FString::Printf(TEXT("U  Raise (%d)"), Rules->State.Raises) : FString::Printf(TEXT("Raise in %.0f"), Rules->State.RaiseAt - Now), false);
	int32 Size = 11; // the same for all of them
	for (int32 i = 0; i < Raid; i++) if (Rules->Units[i].Special) Size = Fit(FRules::Text(Rules->Units[i].Special), Size, W - 84);
	for (int32 i = 0; i < Raid; i++)
	{
		const RfUnit& Who = Rules->Units[i];
		if (!Who.Special) continue;
		const EButton What = (EButton)((int32)EButton::Special + i);
		const float X = Left + (i / 10) * (W + Gap), Y = Top + (i % 10) * (H + Gap), Wait = Who.SpecialAt - Now;
		const FBox2D Where(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + H) * Unit);
		const bool bOver = Where.IsInside(Leader->Mouse), bReady = Who.Alive && Wait <= 0;
		const FLinearColor Class = ClassColour(FRules::Text(Who.Kind));
		const bool bWaits = Who.Alive && Wait > 0;
		Slant(X, Y, W, H, Faded(Night, 0.84f));
		if (bWaits) Slant(X, Y, W * (1 - FMath::Clamp(Wait / FMath::Max(1.f, Who.SpecialCool), 0.f, 1.f)), H, Faded(Class, 0.14f));
		else if (bReady) Slant(X, Y, W, H, Faded(Class, bOver ? 0.45f : 0.26f));
		if (const float Flash = Flashes.FindRef((int32)What); Flash > 0) Slant(X, Y, W, H, Faded(FLinearColor::White, 0.5f * Flash));
		Fill(X, Y, 3, H, Who.Alive ? Class : Grey);
		const FString Special = FRules::Text(Who.Special);
		Symbol(Special, X + 22, Y + H / 2, 24, Faded(FLinearColor::White, bReady ? 1 : 0.35f));
		Say(Special, X + 42, Y + 1, Size, bReady ? FLinearColor::White : Grey);
		Say(FRules::Text(Who.Name), X + 42, Y + 17, 9, Who.Alive ? FMath::Lerp(Class, White, 0.35f) : Grey, 0, false);
		if (bWaits) Head(FString::Printf(TEXT("%.0f"), FMath::CeilToFloat(Wait)), X + W - 14, Y + 9, 22, White, 1, false);
		else if (Who.Alive && Who.Saves) Diamond(X + W - 24, Y + H / 2, 7, Glint); // kept for later
		Places.Add({ Where, What });
	}
}

void AFightHud::DrawChoice()
{
	const FChoice& Choice = Rules->Choice;
	const int32 Options = Choice.Options.Num();
	if (!Options || Rules->State.Over) return;
	const float In = FMath::Clamp((1 - Leader->Thinking) * 25, 0.f, 1.f);
	Fill(0, 0, Across, 1080, FLinearColor(0, 0, 0, 0.25f * In));
	Fill(0, 600, Across, 480, Faded(Night, 0.9f * In)); // over the buttons, so the fight stays in view
	Fill(0, 600, Across, 2, Faded(Brass, In));
	Head(Choice.Title, Across / 2, 630, 42, Faded(FLinearColor::White, In), 0.5f);
	Say(Choice.Text, Across / 2, 680, 14, Faded(Grey, In), 0.5f, false);
	constexpr float W = 400, H = 210, Gap = 28;
	float X = (Across - Options * W - (Options - 1) * Gap) / 2;
	const float Y = 740 + 24 * (1 - In);
	TArray<FPlace> Cards;
	for (int32 i = 0; i < Options; i++, X += W + Gap)
	{
		const FBox2D Where(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + H) * Unit);
		const bool bOver = Where.IsInside(Leader->Mouse);
		Card(X, Y, W, H, 26, Faded(Hex(bOver ? TEXT("241c15") : TEXT("121416")), In));
		if (bOver) Shine(X + W / 2, Y + H / 2, 180, Faded(Brass, 0.3f * In));
		Card(X, Y, W, H, 26, Faded(bOver ? Glint : Bronze, In), bOver ? 3 : 1.5f);
		KeyBox(X + 24, Y + 26, FString::FromInt(i + 1), Faded(Brass, In));
		const FString Name = Choice.Options[i].Key;
		const float Long = HeadWide(Name, 26), Size = Long > W - 88 ? 26 * (W - 88) / Long : 26;
		Head(Name, X + 62, Y + 38 - Size * 0.35f, Size, Faded(FLinearColor::White, In));
		Fill(X + 24, Y + 68, W - 48, 1, Faded(Hair, In));
		Tell(Choice.Options[i].Value, X + 24, Y + 84, W - 48, 13, Faded(White, In));
		Cards.Add({ Where, (EButton)((int32)EButton::Option + i) });
	}
	Places.Insert(Cards, 0);
	const float Left = Leader->Thinking, Wider = 620;
	Fill((Across - Wider) / 2, 1000, Wider, 5, Faded(Hair, In));
	Fill((Across - Wider * Left) / 2, 1000, Wider * Left, 5, Faded(FMath::Lerp(Hurt, Glint, FMath::Min(1.f, Left * 1.6f)), In));
	Head(FString::Printf(TEXT("%.0f"), FMath::CeilToFloat(Left * 10)), Across / 2, 1022, 28, Faded(FLinearColor::White, In), 0.5f, false);
}

void AFightHud::DrawCard()
{
	if (!Leader->Card) return;
	const FLessonCard& Lesson = *Leader->Card;
	const bool bPull = Lesson.Answer == EButton::Pull, bStop = Lesson.Answer == EButton::Interrupt;
	const int32 Call = (int32)Lesson.Answer - (int32)EButton::Dodge;
	const TCHAR* Key = bPull ? TEXT("Enter") : bStop ? TEXT("Q") : Calls[Call].Key;
	const TCHAR* Does = bPull ? TEXT("Pull") : bStop ? TEXT("Interrupt") : Calls[Call].Name;
	constexpr float W = 620, H = 124, R = 56;
	const float X = (Across - W) / 2 + 48, Y = 684, Beat = 0.6f + 0.4f * FMath::Sin(Clock * 7), In = X + R + 30;
	Fill(X, Y, W, H, Faded(Night, 0.94f));
	Frame(X, Y, W, H, 1, Hair);
	Fill(X, Y, W, 3, Brass);
	Gem(X, Y + H / 2, R, bPull ? FString(TEXT("role/2")) : bStop ? FString(TEXT("order/6")) : FString::Printf(TEXT("call/%d"), Call), Brass);
	Head(Lesson.Title, In, Y + 28, 28, FLinearColor::White);
	const float Room = KeyBox(In, Y + H - 52, Key, Faded(Glint, Beat));
	Head(Does, In + Room + 14, Y + H - 49, 24, Glint);
}

void AFightHud::DrawPull()
{
	if (Rules->State.Over) return;
	if (CountAge < 1)
	{
		const float Big = 1 - CountAge;
		Head(Count ? FString::FromInt(Count) : FString(TEXT("Pull!")), Across / 2, 350 - 40 * Big, 90 + 60 * Big, Faded(Count ? Glint : Hex(TEXT("ff4a2a")), Big * 3), 0.5f);
	}
	if (Rules->Engaged() || Rules->State.PullAt >= 0 || !Director->Arrived()) return;
	constexpr float W = 300, H = 76;
	const float X = Across - W - 34, Y = 240;
	const FBox2D Where(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + H) * Unit);
	const float Beat = 0.6f + 0.4f * FMath::Sin(Clock * 4);
	Shine(X + W / 2, Y + H / 2, 210, Faded(Hurt, 0.5f * Beat));
	Press(X, Y, W, H, TEXT("Pull"), Where.IsInside(Leader->Mouse));
	KeyBox(X + W - 66, Y + H / 2 - 12, TEXT("Enter"), Brass);
	Places.Insert({ Where, EButton::Pull }, 0);
}

void AFightHud::DrawOverHeads()
{
	// whoever is picked first, then everybody whose name still finds room
	TArray<FBox2D> Named;
	FBox2D Large(ForceInit); // where the boss is
	if (const RfUnit* Boss = Rules->Units.FindByPredicate([](const RfUnit& U) { return U.Role == RoleBoss; }))
		if (const AFighter* Body = Director->Find(Boss->Id))
		{
			FVector2D Top;
			const FVector Feet = Canvas->Project(Body->GetActorLocation(), false);
			if (Above(Body, 0, Top) && Feet.Z > 0)
			{
				const float Half = FMath::Abs(Feet.Y / Unit - Top.Y) * 0.42f;
				Large = FBox2D(FVector2D(Top.X - Half, Top.Y), FVector2D(Top.X + Half, Feet.Y / Unit));
			}
		}
	for (int32 Pass = 0; Pass < 2; Pass++)
		for (const RfUnit& U : Rules->Units)
		{
			const bool bAdd = U.Role == RoleAdd, bPicked = U.Role < RoleBoss && (Leader->Selected.Contains(U.Id) || Leader->Hovered == U.Id);
			const AFighter* Who = U.Alive && U.Role != RoleBoss && (bAdd || bPicked) == (Pass == 0) ? Director->Find(U.Id) : nullptr;
			FVector2D At;
			if (!Who || !Above(Who, 14, At)) continue;
			const FString Name = FRules::Text(U.Name);
			const float Half = Wide(Name, 10) / 2 + 3, Part = FMath::Clamp(U.Hp / U.MaxHp, 0.f, 1.f);
			FBox2D Where(FVector2D(At.X - Half, At.Y - 20), FVector2D(At.X + Half, At.Y + 4));
			if (Large.bIsValid && !bAdd && Where.Intersect(Large)) // not across the boss: under their feet, or not at all
			{
				const FVector Feet = Canvas->Project(Who->GetActorLocation(), false);
				const FVector2D Down(0, Feet.Y / Unit + 30 - At.Y);
				if (!Where.ShiftBy(Down).Intersect(Large)) { At += Down; Where = Where.ShiftBy(Down); }
				else if (Pass) continue;
			}
			if (Pass && Named.ContainsByPredicate([&](const FBox2D& Other) { return Where.Intersect(Other); })) continue;
			Named.Add(Where);
			Say(Name, At.X, At.Y - 20, 10, Faded(bAdd ? Hex(TEXT("ff8a72")) : FMath::Lerp(ClassColour(FRules::Text(U.Kind)), FLinearColor::White, 0.25f), Pass ? 0.85f : 1), 0.5f);
			auto Little = [&](float Down, float H, float Part1, const FLinearColor& Colour) { Fill(At.X - 31, At.Y + Down - 1, 62, H + 2, Faded(Night, 0.85f)); Fill(At.X - 30, At.Y + Down, 60 * FMath::Clamp(Part1, 0.f, 1.f), H, Colour); };
			if (bAdd || bPicked || Part < 0.9f) Little(0, bAdd ? 5 : 4, Part, bAdd ? Hex(TEXT("d23a22")) : Part < 0.35f ? Hex(TEXT("ff5a3a")) : Better);
			if (bAdd && U.Casting && U.CastEnd > U.CastStart) Little(9, 4, (Rules->State.Time - U.CastStart) / (U.CastEnd - U.CastStart), U.CanStop ? Hex(TEXT("5aa9ff")) : Hurt);
		}
	for (const FFloater& F : Floaters)
	{
		const FVector On = Canvas->Project(F.Where, false);
		if (On.Z > 0) Say(F.Text, On.X / Unit + F.Drift * (0.5f + F.Age), On.Y / Unit - 30 - 70 * FMath::Sqrt(F.Age), F.Size, Faded(F.Colour, (1.2f - F.Age) * 2.5f), 0.5f);
	}
	TArray<FBox2D> Taken;
	for (const FBubble& Bubble : Bubbles)
	{
		const AFighter* Who = Director->Find(Bubble.Who);
		FVector2D At;
		if (!Who || !Above(Who, 40, At)) continue;
		const float W = Wide(Bubble.Text, 11) + 20, Part = FMath::Min(1.f, FMath::Min(Bubble.Age * 8, (2.6f - Bubble.Age) * 3));
		FBox2D Where(FVector2D(At.X - W / 2, At.Y - 26), FVector2D(At.X + W / 2, At.Y));
		Where = Where.ShiftBy(FVector2D(FMath::Min(0.0, Across - 384 - Where.Max.X), 0)); // not over the lists on the right
		for (const FBox2D& Other : Taken) if (Where.Intersect(Other)) Where = Where.ShiftBy(FVector2D(0, Other.Min.Y - Where.Max.Y - 4));
		Taken.Add(Where);
		Fill(Where.Min.X, Where.Min.Y, W, 26, Faded(Night, 0.88f * Part));
		Fill(Where.Min.X, Where.Max.Y - 2, W, 2, Faded(Brass, Part));
		Say(Bubble.Text, Where.GetCenter().X, Where.Min.Y + 4, 11, Faded(Paper, Part), 0.5f);
	}
}

void AFightHud::DrawNamed()
{
	// Numbers for the first shots. The last one kills, so it is large, red and counts down
	const float Now = Rules->State.Time;
	for (const AFightDirector::FNamed& N : Director->NamedOnes())
	{
		const RfUnit* U = Rules->Units.FindByPredicate([&](const RfUnit& One) { return One.Id == N.Who; });
		const AFighter* Who = U && U->Alive && N.At > Now ? Director->Find(N.Who) : nullptr;
		FVector2D At;
		if (!Who || !Above(Who, N.bLast ? 78 : 50, At)) continue;
		if (!N.bLast)
		{
			Diamond(At.X, At.Y, 17, Faded(Night, 0.9f));
			Diamond(At.X, At.Y, 17, Hex(TEXT("7fd0ff")), 2);
			Say(FString::FromInt(N.Number), At.X, At.Y - 12, 14, FLinearColor::White, 0.5f);
			continue;
		}
		const float Left = N.At - Now, Beat = Left < 2.5f ? 0.5f + 0.5f * FMath::Sin(Clock * 14) : 0; // now is the time
		const float R = 34 + 5 * Beat;
		Diamond(At.X, At.Y, R + 5, Faded(Night, 0.92f));
		Diamond(At.X, At.Y, R, FMath::Lerp(Hex(TEXT("a01208")), Hex(TEXT("ff3a1c")), Beat));
		Diamond(At.X, At.Y, R + 5, Hex(TEXT("ffb08a")), 2.5f);
		Head(FString::Printf(TEXT("%.1f"), Left), At.X, At.Y - 17, 25, FLinearColor::White, 0.5f);
	}
}

void AFightHud::DrawNews()
{
	if (Shout.Age < 1.8f) Head(Shout.Text, Across / 2, 206 - 12 * FMath::Clamp(Shout.Age, 0.f, 1.f), 46, Faded(FMath::Lerp(Shout.Colour, FLinearColor::White, 0.25f), (1.8f - Shout.Age) * 3), 0.5f);
	if (Verdict.Age < 1.8f) Say(Verdict.Text, Across / 2, 262, 14, Faded(Verdict.Colour, (1.8f - Verdict.Age) * 3), 0.5f);
	const float X = Across - (IsTight() ? 390 : 30);
	float Y = IsTight() ? 690 : 990;
	for (int32 i = News.Num() - 1; i >= 0; i--, Y -= 22) Say(News[i].Text, X, Y, 12, Faded(News[i].Colour, 7 - News[i].Age), 1);
}
