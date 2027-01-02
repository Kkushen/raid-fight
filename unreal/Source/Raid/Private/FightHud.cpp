#include "FightHud.h"

#include "LoungeGame.h"
#include "Engine/Canvas.h"
#include "Engine/World.h"
#include "FightDirector.h"
#include "GameFramework/WorldSettings.h"
#include "FightKeys.h"
#include "Misc/App.h"
#include "Options.h"
#include "RaidCommander.h"
#include "Rules.h"

using namespace Paints;

namespace
{
	const TCHAR* Shouts[] = { TEXT("Dodge incoming!"), TEXT("Brace yourselves!"), TEXT("Kick is coming!"), TEXT("Adds incoming!"), TEXT("Get ready to gather!") };

	/** The buttons that say something to the raid. Their number is that of their drawing: call/0 to call/4, then order/5 and so on. */
	const struct { const TCHAR* Name; EOrder Kind; } Acts[] = {
		{ TEXT("Dodge"), EOrder::Move }, { TEXT("Brace"), EOrder::Move }, { TEXT("Kick"), EOrder::Move },
		{ TEXT("Adds"), EOrder::Move }, { TEXT("Gather"), EOrder::Move },
		{ TEXT("War drums"), EOrder::Burst },
		{ TEXT("Interrupt"), EOrder::Interrupt }, { TEXT("Defensive"), EOrder::Defensive }, { TEXT("Focus"), EOrder::Focus },
		{ TEXT("Taunt"), EOrder::Taunt }, { TEXT("Spread"), EOrder::Spread }, { TEXT("Stack"), EOrder::Stack },
		{ TEXT("Turn boss"), EOrder::TurnBoss }, { TEXT("Move boss"), EOrder::DragBoss },
		{ TEXT("Go left"), EOrder::Shift }, { TEXT("Go right"), EOrder::Shift }, { TEXT("Get in"), EOrder::GetIn },
		{ TEXT("Get out"), EOrder::GetOut }, { TEXT("Behind"), EOrder::Behind }, { TEXT("Hold"), EOrder::Hold },
		{ TEXT("Your spots"), EOrder::Home },
		{ TEXT("All in"), EOrder::Burn }, { TEXT("Play safe"), EOrder::PlaySafe }, { TEXT("Heal up"), EOrder::HealUp },
		{ TEXT("Rally"), EOrder::Calm }, { TEXT("Hype"), EOrder::Hype },
		{ TEXT("Dispel"), EOrder::Dispel },
	};
	constexpr int32 DispelAct = 26;
	int32 ActOf(EButton What) { return What == EButton::Dispel ? DispelAct : What >= EButton::Turn ? 12 + ((int32)What - (int32)EButton::Turn) : (int32)What - (int32)EButton::Dodge; }
	// the squares below the main bar, from left to right
	const EButton Moods[] = { EButton::Dispel, EButton::AllIn, EButton::Safe }, Orders[] = { EButton::Taunt },
		Commands[] = { EButton::Left, EButton::Right, EButton::Out, EButton::Behind, EButton::Drag, EButton::Hold, EButton::Home };
	constexpr float SquareSize = 44, SquareStep = 52, SquareGap = 24, SquareTop = 994;
	constexpr float BigStep = 78; // of the main bar
	FString KeyFor(EButton What) { return FFightKeys::Get().Label(What); }
}

void AFightHud::Watch(AFightDirector* InDirector)
{
	Director = InDirector;
	PinnedRaider = 0;
	RaidLabels.Reset();
	AuraTime = -1;
	MeterKind = -1;
	// Large raids first show portraits on the results screen. Decode sheets during loading.
	if (const FRules* Fight = Director->Rules())
		for (int32 i = 0; i < Director->RaidSize() && i < Fight->Units.Num(); ++i)
			Meet(Fight->Units[i].Id, Director->Find(Fight->Units[i].Id));
	SecondCalls.Init(0, (int32)ECall::Count);
	Leader = Cast<ARaidCommander>(PlayerOwner);
	if (Director->IsGuild()) for (const RfLeader& One : FGuild::Leaders()) if (One.Hired && One.Comes)
	{
		SecondName = FRules::Text(One.Name);
		BestCall = One.Best;
		WeakCall = One.Blind;
		SecondFocus = FString::Printf(TEXT("Level %d    /    %ls"), One.Level, *FRules::Text(One.Temper));
	}
	Director->OnHappening.AddUObject(this, &AFightHud::Happened);
}

EButton AFightHud::Under(const FVector2D& Pixel) const
{
	for (const FPlace& Place : Places) if (Place.Where.IsInside(Pixel)) return Place.What;
	return EButton::None;
}

// ---- what happened ----

void AFightHud::Yell(const FString& Words, const FLinearColor& Colour) { if (Hush < 1) Shout = { Words, Colour, 0 }; } // the very words that cost the voice do not cover the news of it
void AFightHud::Called(ECall Kind) { Yell(Shouts[(int32)Kind], Glint); }

bool AFightHud::IsCalled(const FComing& Next) const { return FMath::Abs(Next.At - Due[(int32)Next.Call]) < 3; }

void AFightHud::Commanded(EOrder Kind)
{
	static const TCHAR* Words[] = { TEXT("Turn the boss!"), TEXT("Bring him here!"), TEXT("Move over!"), TEXT("Get in!"), TEXT("Get out!"), TEXT("Get behind him!"), TEXT("Hold your ground!"), TEXT("Back to your spots!"),
		TEXT("DPS or death!"), TEXT("Play it safe!"), TEXT("Heal them up!"), TEXT("Calm down!"), TEXT("Come on, we've got this!"), TEXT("Specials, now!") };
	const int32 Which = (int32)Kind - (int32)EOrder::TurnBoss;
	if (Which < 0 || Which >= UE_ARRAY_COUNT(Words)) return;
	Yell(Words[Which], White);
	Verdict.Age = 100;
	FollowSum = 0;
	Followed = 0;
	Heard.Reset();
}

void AFightHud::Decided(const FString& Words)
{
	Yell(Words, White);
	Verdict.Age = 100;
	FollowSum = 0;
	Followed = 0;
	Heard.Reset();
}

void AFightHud::Hint(const FString& Text) { Verdict = { Text, White, 0 }; }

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
	auto NameSecond = [this] { if (SecondName.IsEmpty()) for (const RfLeader& One : FGuild::Leaders()) if (One.Hired && One.Comes) SecondName = FRules::Text(One.Name); };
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
			if (To && Target && To->Role < RoleBoss && Event.Amount > To->MaxHp * 0.24f) Float(Target->Chest(), FString::Printf(TEXT("-%.0f"), Event.Amount), Worse, 15);
			break;
		case EHappening::Interrupted:
			if (Target) Float(Target->Chest(), TEXT("Interrupted"), Glint, 20);
			if (From) Tell(FRules::Text(From->Name) + TEXT(" stopped the cast"), Glint);
			break;
		case EHappening::Defensive: if (Source) Float(Source->Chest(), TEXT("Shielded"), Stops, 12); break;
		case EHappening::Death:
			if (From && From->Role < RoleBoss) Falls.Add({ From->Id, Event.Time, Director->Rules()->Recap(FRules::Text(From->Id)) });
			if (From && From->Role < RoleBoss) { Tell(FRules::Text(From->Name) + TEXT(" has fallen"), Worse); if (Source) Float(Source->Chest(), TEXT("Dead"), Danger, 18); }
			break;
		case EHappening::OrderFollowed:
			if (Shout.Age > 2 || Event.Duration < 0) break;
			if (Heard.Contains(Event.Source)) break; // one shout can hold several orders
			Heard.Add(Event.Source);
			FollowSum += Event.Amount;
			Followed++;
			Verdict = { FString::Printf(TEXT("%d followed, %.0f%% exactly"), Followed, FollowSum / Followed * 100), FMath::Lerp(Worse, Better, FollowSum / Followed), 0 };
			break;
		case EHappening::Called:
		{
			const FRules& Now = *Director->Rules();
			int32 Which = 0;
			while (Which < (int32)ECall::Count && FRules::Text(Event.Text) != Acts[Which].Name) Which++;
			if (Which == (int32)ECall::Count) break;
			const bool bGood = Now.IsGood(Event.Amount);
			if (bGood || (Event.Duration >= 0 && Event.Duration < Now.Best)) Due[Which] = Event.Time + Event.Duration; // called too early, it can be called again
			if (FRules::Text(Event.Source) != TEXT("raid"))
			{
				NameSecond();
				++SecondCalls[Which];
				++CallTotal;
				const int32 Elapsed = FMath::Max(0, FMath::FloorToInt(Event.Time - FMath::Max(0.f, Now.State.PulledAt)));
				LatestCall = Which;
				LastCallTime[Which] = Elapsed;
				LastSecondCall = FString::Printf(TEXT("%ls   %d:%02d"), Acts[Which].Name, Elapsed / 60, Elapsed % 60);
				OtherShout = { SecondName + TEXT(": ") + Shouts[Which], Brass, 0 };
			}
			else if (Director->bLead) break; // the autopilot needs no marks
			else if (bGood) Verdict = { TEXT("Perfect"), Better, 0 };
			else if (Event.Duration < 0) Verdict = { TEXT("Nothing like that is coming"), Grey, 0 };
			else if (Event.Duration < Now.Best) Verdict = { TEXT("Too late"), Worse, 0 };
			else Verdict = { TEXT("Too early"), Glint, 0 };
			break;
		}
		case EHappening::Raised: if (To) Tell(FRules::Text(To->Name) + TEXT(" is back"), Better); break;
		case EHappening::Overheated:
			if (Event.Amount <= 0) break; // the bar shows that it is over
			if (FRules::Text(Event.Source) == TEXT("raid")) { Shout = { TEXT("You lost your voice"), Danger, 0 }; Hush = 1; Verdict.Age = 100; }
			else { NameSecond(); OtherShout = { SecondName + TEXT(" went hoarse"), Worse, 0 }; }
			break;
		case EHappening::Ignored:
		{
			static const TCHAR* Shrugs[] = { TEXT("Pff."), TEXT("Nope."), TEXT("Not now.") };
			if (Source) Float(Source->Chest(), Shrugs[FMath::RandRange(0, 2)], Worse, 14);
			break;
		}
		case EHappening::Countdown: Count = FMath::RoundToInt(Event.Amount); CountAge = 0; break;
		case EHappening::Phase: if (Event.Text) Shout = { Pretty(FRules::Text(Event.Text)), Danger, -1 }; break;
		default: break;
	}
}

void AFightHud::PrepareRaid()
{
	const int32 RaidCount = FMath::Min(Director->RaidSize(), Rules->Units.Num());
	const bool bResize = LabelScale != Unit || RaidLabels.Num() != RaidCount;
	bool bFit = bResize;
	RaidLabels.SetNum(RaidCount);
	LabelScale = Unit;
	for (int32 i = 0; i < RaidCount; ++i)
	{
		const RfUnit& Who = Rules->Units[i];
		FRaidLabel& Label = RaidLabels[i];
		if (bResize || Label.NameId != Who.Name)
		{
			Label.NameId = Who.Name;
			Label.Name = FRules::Text(Who.Name);
			for (int32& Size : Label.NameSize) Size = 0;
		}
		if (Label.KindId != Who.Kind)
		{
			Label.KindId = Who.Kind;
			Label.Kind = FRules::Text(Who.Kind);
			Label.Colour = ClassColour(Label.Kind);
		}
		if (Label.SpecialId != Who.Special)
		{
			Label.SpecialId = Who.Special;
			Label.Special = FRules::Text(Who.Special);
			bFit = true;
		}
	}
	if (bFit)
	{
		SpecialSize = 11;
		for (const FRaidLabel& Label : RaidLabels)
			if (Label.SpecialId) SpecialSize = Fit(Label.Special, SpecialSize, (RaidCount > 5 ? (350.f - 3) / 2 : 350.f) - 84);
	}
	if (!bResize && AuraTime == Rules->State.Time) return;
	AuraTime = Rules->State.Time;
	// Copy the visible effects once per simulation step. The bridge replaces its arrays on read.
	TMap<int32, int32, TInlineSetAllocator<32>> Slots;
	for (int32 i = 0; i < RaidCount; ++i)
	{
		RaidLabels[i].Ills.Reset();
		Slots.Add(Rules->Units[i].Id, i);
	}
	for (const RfAura& One : Rules->Auras)
	{
		if (!One.Harmful) continue;
		const int32* Index = Slots.Find(One.Unit);
		if (!Index) continue;
		const FString& Id = FRules::Text(One.Id);
		if (Id == TEXT("last_shot") || Id.StartsWith(TEXT("shot_"))) continue;
		auto& Ills = RaidLabels[*Index].Ills;
		if (One.Cleansable) Ills.Insert(One, 0); else Ills.Add(One);
	}
}

// ---- where everything is ----

FBox2D AFightHud::MeterHome(int32& Rows) const
{
	// below the big abilities, or where there is still room
	const bool bMany = Director->RaidSize() > 10, bList = Leader->Knows(EButton::AllSpecials);
	Rows = !bMany || !bList ? 5 : IsTight() ? 8 : 4;
	const FVector2D At = !bMany || !bList ? FVector2D(Across - 358, bList ? 827 : 518) : IsTight() ? FVector2D(30, 150) : FVector2D(Across - 358, 866);
	return FBox2D(At, At + FVector2D(!bMany || !bList ? 350 : IsTight() ? 330 : 350, 27 + Rows * 23));
}

FBox2D AFightHud::HomeOf(EPart Part) const
{
	const float Middle = Across / 2;
	const int32 Raid = Director->RaidSize();
	const float Low = Raid > 10 ? 0 : 44;
	auto Is = [](float X, float Y, float X1, float Y1) { return FBox2D(FVector2D(X, Y), FVector2D(X1, Y1)); };
	auto Block = [&](int32 Which) // the three groups of squares share one row, as wide as what is there
	{
		const TConstArrayView<EButton> Groups[] = { Moods, Orders, Commands };
		float Wides[3], All = -SquareGap, X = Middle;
		for (int32 i = 0; i < 3; i++)
		{
			int32 Many = 0;
			for (const EButton One : Groups[i]) Many += Shows(One);
			Wides[i] = Many * SquareStep;
			if (Many) All += Wides[i] + SquareGap;
		}
		X -= All / 2;
		for (int32 i = 0; i < Which; i++) if (Wides[i] > 0) X += Wides[i] + SquareGap;
		return Is(X - 6, SquareTop - 6, X + FMath::Max(Wides[Which], SquareStep) - 2, SquareTop + SquareSize + 24);
	};
	switch (Part)
	{
		case EPart::Boss: return Is(Middle - 425, 4, Middle + 445, 182);
		case EPart::Shout: return Is(Middle - 280, 190, Middle + 280, 326);
		case EPart::Pull: return Is(Middle - 220, 218, Middle + 220, 440);
		case EPart::Raid:
		{
			const int32 Columns = FMath::DivideAndRoundUp(Raid, 5), Tall = FMath::Min(5, Raid);
			const float X = IsTight() ? 20 : 116;
			return Is(X, 672 - Tall * (Raid > 10 ? 46 : Raid > 5 ? 54 : 66) - 116, X + 20 + FMath::Max(280, Columns * (Raid > 10 ? 116 : Raid > 5 ? 215 : 300)), 680);
		}
		case EPart::Target: return Is(312, 592, 834, 792);
		case EPart::Coming: { const float X = FMath::Min(Middle + 416, Across - 334); return Is(X - 40, 128 + Low, X + 304, 424 + Low * 0.9f); }
		case EPart::Lust: return Is(Across - 380, 416 + Low, Across - 4, 480 + Low);
		case EPart::Specials: return Is(Across - 362, 482 + Low, Across - 4, 522 + Low + (Raid > 5 ? FMath::DivideAndRoundUp(FMath::Min(Raid, 20), 2) * 33 : 5 * 37));
		case EPart::Meter: { int32 Rows = 0; return MeterHome(Rows); }
		case EPart::Calls: { const float Half = FMath::Max(246.f, FFightKeys::Get().Main() * BigStep / 2); return Is(Middle - Half, 810, Middle + Half, 986); }
		case EPart::Orders: return Block(1);
		case EPart::Mood: return Block(0);
		case EPart::Moves: return Block(2);
		case EPart::Decision: return Is(Middle - 404, 870, Middle + 404, 1052);
		case EPart::News: return Is(24, 762, 420, 898);
		default: return IsTight() ? Is(Across - 284, 8, Across - 20, 82) : Is(Across - 414, 994, Across - 20, 1068);
	}
}

FVector2D AFightHud::ShiftOf(EPart Part) const
{
	const FBox2D Home = HomeOf(Part);
	const FVector2D By = FFightPlaces::Get().Of(Part);
	return FVector2D(FMath::Clamp(By.X, FMath::Min(0.0, -Home.Min.X), FMath::Max(0.0, Across - Home.Max.X)), FMath::Clamp(By.Y, FMath::Min(0.0, -Home.Min.Y), FMath::Max(0.0, 1080 - Home.Max.Y)));
}

bool AFightHud::IsThere(EPart Part) const
{
	if (Part == EPart::Specials) return Leader->Knows(EButton::AllSpecials);
	auto Any = [this](TConstArrayView<EButton> Whose) { for (const EButton One : Whose) if (Shows(One)) return true; return false; };
	if (Part == EPart::Mood) return Any(Moods);
	if (Part == EPart::Orders) return Any(Orders);
	if (Part == EPart::Moves) return Any(Commands);
	return Part != EPart::Lust || Leader->Knows(EButton::Bloodlust);
}

EPart AFightHud::PartAt(const FVector2D& Pixel) const
{
	EPart Best = EPart::Count;
	double Least = 1e9;
	for (int32 i = 0; i < (int32)EPart::Count; i++)
	{
		const FBox2D Where = PlaceOf((EPart)i);
		if (const double Area = Where.GetArea(); IsThere((EPart)i) && Area < Least && Where.IsInside(Pixel / Unit)) { Least = Area; Best = (EPart)i; }
	}
	return Best;
}

bool AFightHud::CanArrange() const { return Director && Leader && Director->Rules() && !Director->Rules()->State.Over; }
void AFightHud::StartArranging() { Leader->Arrange(true); }

void AFightHud::MoveParts(bool bPressed, bool bHeld, bool bBack)
{
	FFightPlaces& Kept = FFightPlaces::Get();
	if (bBack)
	{
		if (const EPart Part = PartAt(Leader->Mouse); Part != EPart::Count) { Kept.Move(Part, FVector2D::ZeroVector); Kept.Save(); }
		return;
	}
	if (bPressed)
	{
		Held = PartAt(Leader->Mouse);
		HeldFrom = Leader->Mouse;
		if (Held != EPart::Count) HeldWas = ShiftOf(Held);
	}
	if (Held == EPart::Count) return;
	if (!bHeld) { Held = EPart::Count; Kept.Save(); return; }
	const FVector2D To = HeldWas + (Leader->Mouse - HeldFrom) / Unit;
	Kept.Move(Held, FVector2D(FMath::RoundToDouble(To.X / 4) * 4, FMath::RoundToDouble(To.Y / 4) * 4)); // so that two things can be lined up
	Kept.Move(Held, ShiftOf(Held));
}

void AFightHud::DrawParts()
{
	Places.Reset(); // nothing else can be pressed now
	const EPart Lit = Held != EPart::Count ? Held : PartAt(Leader->Mouse);
	Fill(0, 0, Across, 1080, FLinearColor(0, 0, 0, 0.35f));
	for (int32 Pass = 0; Pass < 2; Pass++)
		for (int32 i = 0; i < (int32)EPart::Count; i++)
		{
			const bool bLit = Lit == (EPart)i;
			if (!IsThere((EPart)i) || bLit != (Pass == 1)) continue;
			const FBox2D Where = PlaceOf((EPart)i);
			const float X = Where.Min.X, Y = Where.Min.Y, W = Where.GetSize().X, H = Where.GetSize().Y;
			const FString Name = FFightPlaces::Name((EPart)i);
			Fill(X, Y, W, H, Faded(bLit ? Brass : FLinearColor::White, bLit ? 0.2f : 0.05f));
			Frame(X, Y, W, H, bLit ? 2 : 1, bLit ? Glint : Faded(Brass, 0.75f));
			Fill(X, Y, HeadWide(Name, 17) + 20, 26, Faded(Night, 0.9f));
			Head(Name, X + 10, Y + 7, 17, bLit ? FLinearColor::White : Glint);
		}
	const struct { EButton What; const TCHAR* Text; } Offers[] = { { EButton::Unmoved, TEXT("Reset") }, { EButton::Arranged, TEXT("Done") } };
	for (int32 i = 0; i < 2; i++)
	{
		constexpr float W = 190, H = 56;
		const float X = Across / 2 + (i ? 10 : -W - 10), Y = 500;
		const FBox2D Where(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + H) * Unit);
		Press(X, Y, W, H, Offers[i].Text, Held == EPart::Count && Where.IsInside(Leader->Mouse));
		Places.Add({ Where, Offers[i].What });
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
	Measure(Rules->State.Over ? 1920.f : 0.f);
	SecondTip.Reset();
	Places.Reset();
	Rolls = FBox2D(ForceInit);
	const float Seconds = FMath::Min(0.1f, (float)FApp::GetDeltaTime()); // the hand and the eye do not slow down with the fight
	Clock += Seconds;
	for (auto It = Flashes.CreateIterator(); It; ++It) if ((It->Value -= Seconds * 4) <= 0) It.RemoveCurrent();
	const float Moves = Leader->IsPaused() ? 0 : Seconds * GetWorld()->GetWorldSettings()->TimeDilation;
	for (int32 i = Bubbles.Num() - 1; i >= 0; i--) if ((Bubbles[i].Age += Moves) > 2.6f) Bubbles.RemoveAt(i);
	for (int32 i = Floaters.Num() - 1; i >= 0; i--) if ((Floaters[i].Age += Moves) > 1.2f) Floaters.RemoveAt(i);
	for (int32 i = News.Num() - 1; i >= 0; i--) if ((News[i].Age += Moves) > 7) News.RemoveAt(i);
	Shout.Age += Seconds; OtherShout.Age += Seconds; Hush = FMath::Max(0.f, Hush - Seconds / 1.2f); Verdict.Age += Seconds; CountAge += Seconds;

	if (Director->RaidSize() <= 10 || Rules->State.Over) // at the end everybody is on the screen
		for (int32 i = 0; i < Director->RaidSize() && i < Rules->Units.Num(); i++) if (Rules->Units[i].Alive || Rules->State.Over) Meet(Rules->Units[i].Id, Director->Find(Rules->Units[i].Id));
	if (const RfUnit* One = Alone()) if (One->Alive) Meet(One->Id, Director->Find(One->Id));
	if (!Rules->State.Over && Director->Arrived() && Rules->Units.IsValidIndex(Director->RaidSize())) Meet(Rules->Units[Director->RaidSize()].Id, Director->Find(Rules->Units[Director->RaidSize()].Id), true);
	if (!Rules->State.Over) // the end has the screen for itself
	{
		Fade(0, 800, Across, 280, FLinearColor(0, 0, 0, 0.6f)); // or bright ground swallows the names of the buttons
		DrawOverHeads(); DrawNamed();
		if (Director->Arrived() && Rules->Units.IsValidIndex(Director->RaidSize())) DrawBoss(Rules->Units[Director->RaidSize()]);
		PrepareRaid();
		DrawRaid();
		DrawComing();
		if (Director->Arrived()) { DrawTargets(); DrawButtons(); if (Leader->Knows(EButton::Bloodlust)) DrawLust(); }
		if (Director->Arrived()) { if (Rules->Choice.Options.IsEmpty()) DrawCommands(); if (Leader->Knows(EButton::AllSpecials)) DrawSpecials(); }
		if (Director->Arrived()) DrawRage(); // knows every button by now
		if (Rules->Engaged() && !Director->IsLesson())
		{
			int32 Rows = 0;
			MeterHome(Rows);
			const FBox2D Where = PlaceOf(EPart::Meter);
			DrawMeter(Where.Min.X, Where.Min.Y, Where.GetSize().X, Rows);
		}
		DrawNews();
		DrawPull();
		DrawChoice();
		DrawCard();
	}

	if (Leader->bBoxing)
	{
		const FVector2D A = FVector2D::Min(Leader->BoxStart, Leader->Mouse) / Unit, B = FVector2D::Max(Leader->BoxStart, Leader->Mouse) / Unit;
		if (FVector2D::Distance(A, B) > 6) { Fill(A.X, A.Y, B.X - A.X, B.Y - A.Y, Faded(Glint, 0.10f)); Frame(A.X, A.Y, B.X - A.X, B.Y - A.Y, 1.5f, Faded(Glint, 0.9f)); }
	}
	if (const EButton Taken = Leader->Carried != EButton::None ? Leader->Carried : Leader->Placing; Taken != EButton::None) // on its way to another place, or waiting for one
	{
		const FVector2D At = Leader->Mouse / Unit + (Taken == Leader->Placing ? FVector2D(34, 34) : FVector2D::ZeroVector); // the spot itself stays free
		Gem(At.X, At.Y, 32, FString::Printf(TEXT("%ls/%d"), ActOf(Taken) < 5 ? TEXT("call") : TEXT("order"), ActOf(Taken)), Glint);
	}
	if (Rules->State.Over) DrawEnd();
	else if (Leader->bArranges) DrawParts();
	DrawLoad();
	DrawTip();
	if (SecondTip.IsSet() && !Rules->State.Over && !Leader->bOptions) DrawSecondTip();
	if (Leader->bOptions) DrawOptions(Leader->Mouse);
	Rules = nullptr;
}

void AFightHud::DrawDrop(int32 Which, float X, float Y, float W, float H)
{
	const int32 Id = Director->Drops()[Which].Id;
	if (Waits(Id)) return;
	if (const int32 Recipient = Loot.Recipient(Id))
	{
		const RfMember* To = Loot.Members.FindByPredicate([Recipient](const RfMember& M) { return M.Id == Recipient; });
		const FString Label = Cut(To ? FRules::Text(To->Name) : Loot.Owner(Id), 12, W - 82);
		Say(Label, X + 4, Y + 3, 12, Better);
		const float At = X + W - 72;
		const bool bOver = Spot(At, Y, 72, H, [this, Id] { Loot.Undo(Id); });
		Slab(At, Y, 72, H, 5, bOver ? ESlab::Chosen : ESlab::Dull, bOver ? Glint : Brass, Shown);
		Say(TEXT("Undo"), At + 36, Y + 3, 12, Glint, .5f);
		return;
	}
	const FString Whose = Loot.Owner(Id), Text = Whose.IsEmpty() ? FString(TEXT("Sold")) : Whose;
	const float Left = X + W / 2 - Wide(Text, 13) / 2;
	Symbol(TEXT("key/packed"), Left - 8, Y + H / 2, 22, Faded(Better, Shown));
	Say(Text, Left + 10, Y + H / 2 - 13, 13, Faded(White, Shown));
}

bool AFightHud::Waits(int32 Item) const { return Loot.Chest.ContainsByPredicate([Item](const RfItem& One) { return One.Id == Item; }); }

void AFightHud::DrawTakers(float W, const TArray<FString>& Risen)
{
	// Click to compare, drag to award.
	TArray<int32> Party; // their places in Loot.Members
	for (int32 i = 0; i < Director->RaidSize() && i < Rules->Units.Num(); i++)
		if (const int32 At = Loot.Members.IndexOfByPredicate([&](const RfMember& One) { return FRules::Text(One.Id) == FRules::Text(Rules->Units[i].Id); }); At != INDEX_NONE) Party.Add(At);
	if (Party.IsEmpty()) return;
	const bool bRaid = Party.Num() > 5;
	const float Start = Party.Num() > 10 ? 132.f : bRaid ? 192.f : 310.f;
	const float Gap = Party.Num() > 10 ? 3.f : bRaid ? 6.f : 12.f;
	const float H = FMath::Min(74.f, (966 - Start + Gap) / Party.Num() - Gap);
	const float R = FMath::Min(26.f, H / 2 - 3);
	Section(bRaid ? TEXT("Raid") : TEXT("Party"), 40, Start - 48, W);
	const RfItem* Now = Loot.Item();
	if (Now && !Director->Drops().ContainsByPredicate([&](const RfItem& One) { return One.Id == Now->Id; })) Now = nullptr;
	for (int32 n = 0; n < Party.Num(); n++)
	{
		const int32 To = Party[n];
		const RfMember& Who = Loot.Members[To];
		const bool bCan = Now && Loot.Gains.IsValidIndex(To) && Loot.Gains[To].CanWear;
		const float X = 40, Top = Start + n * (H + Gap), Lit = Shown * (Now && !bCan ? 0.55f : 1);
		const float In = X + 2 * R + 20, Right = X + W - 12, Left = Right - In;
		const FString Class = FRules::Text(Who.Class), Name = FRules::Text(Who.Name);
		const bool bPinned = PinnedRaider == Who.Id;
		const bool bOver = Spot(X, Top, W, H, [this, Id = Who.Id] { PinnedRaider = PinnedRaider == Id ? 0 : Id; });
		Slab(X, Top, W, H, 7, bPinned || bOver ? ESlab::Chosen : ESlab::Dull, bPinned || bOver ? Glint : FLinearColor::Transparent, bPinned ? Shown : Lit);
		if (bPinned)
		{
			const float CenterX = Across / 2;
			Inspect(Who, Loot.Worn[To], Now ? Now->Slot : INDEX_NONE, CenterX - InspectW / 2, 16,
				bCan ? TFunction<void(int32)>([this, To, Id = Now->Id](int32 Which)
				{
					if (Which == Id && Loot.Item() && Loot.Item()->Id == Id) Loot.Give(To);
				}) : nullptr);
			const float At = 16 + InspectH + 10;
			Press(CenterX + 80, At, 180, 40, TEXT("Unpin"), Spot(CenterX + 80, At, 180, 40, [this] { PinnedRaider = 0; }));
			if (Now)
			{
				const bool bGive = bCan && Spot(CenterX - 260, At, 320, 40, [this, To] { Loot.Give(To); });
				Press(CenterX - 260, At, 320, 40, bCan ? TEXT("Equip selected") : TEXT("Cannot equip"), bGive, bCan, bCan);
			}
		}
		else if (!PinnedRaider && bOver && Load.Kind.IsNone()) Inspect(Who, Loot.Worn[To], Now ? Now->Slot : INDEX_NONE, (Across - InspectW) / 2, 30.f);
		if (bCan) Land(X, Top, W, H, TEXT("loot"), [this, To](int32 Which) { Loot.Pick(Which); Loot.Give(To); });
		Face(Who.Id, Class, X + R + 10, Top + H / 2, R, ClassColour(Class), false, Lit);
		const bool bRose = Risen.Contains(FRules::Text(Who.Id));
		const float Mid = Top + H / 2;
		const bool bTrade = H >= 64 && bCan && Loot.Gains[To].Trade;
		// Trinkets change at most the main stat, leaving more room for effect names.
		const float NameRoom = Left - (bCan ? (Now->Slot == 4 ? 72 : 154) : 0);
		Say(Cut(Name, 13, NameRoom), In, Mid - (bTrade ? 31 : 21), 13, Faded(FLinearColor::White, Lit));
		const FString Level = FString::Printf(TEXT("Level %d"), Who.Level);
		if (!bCan || bTrade || !Loot.Gains[To].Trade) Say(Level, In, Mid - (bTrade ? 9 : 0), 11, bRose ? Faded(Glint, Shown) : Faded(Grey, Lit));
		if (!bCan) continue;
		const RfGain& Gain = Loot.Gains[To];
		if (bTrade) Say(Cut(FRules::Text(Gain.Trade), 11, NameRoom), In, Mid + 10, 11, Glint);
		else if (Gain.Trade) Say(Cut(FRules::Text(Gain.Trade), 11, NameRoom), In, Mid, 11, Glint);
		DrawStatChanges(Who, Gain, Right, Mid, 146, H);
	}
}

void AFightHud::DrawEnd()
{
	Spots.Reset();
	Loads.Reset();
	Landings.Reset();
	if (EndedAt < 0) // the director has booked it by now
	{
		EndedAt = Clock;
		bRecap = !Rules->State.Won;
		bBooked = Director->IsGuild() && FGuild::Report(Report, Finished);
		if (bBooked) After = FGuild::Members();
		if (bBooked) Others = FGuild::Others();
		if (bBooked) Loot.Read();
		bNext = bBooked && Rules->State.Won && ALoungeGame::NextOf(Director->Whom(), Director->Hardness()) != INDEX_NONE;

	}
	if (bHanding) // the loot on a page of its own
	{
		const float All = FMath::Min(Across - 80, 1840.f), Left = (Across - All) / 2, Half = All * 0.52f;
		Places.Reset();
		Shown = 1;
		Wall(true);
		DrawHandout(Loot, Left, Half, Left + Half + 40, All - Half - 40, true, [this] { bHanding = false; });
		return;
	}
	if (bLog) { DrawLog(); return; }
	const float Age = Clock - EndedAt, Middle = Across / 2;
	auto In = [Age](float From) { return FMath::Clamp((Age - From) * 4, 0.f, 1.f); }; // one row after the other
	const TArray<RfItem>& Drops = Director->Drops();
	const bool bWon = Rules->State.Won != 0;
	const float Offset = Drops.Num() <= 6 ? 38.f : 0.f;
	Fill(0, 0, Across, Lowest, Faded(Night, 0.86f * In(0)));
	if (!PinnedRaider)
	{
		Shine(Middle, Offset + 115, 460, Faded(bWon ? Brass : Danger, 0.28f));
		Head(bWon ? TEXT("Victory") : TEXT("The raid has fallen"), Middle, Offset + 60, 68, bWon ? Glint : Danger, 0.5f);
		Fill(Middle - 230, Offset + 138, 460, 2, Faded(bWon ? Brass : Hurt, 0.8f));
		Diamond(Middle, Offset + 139, 8, bWon ? Brass : Hurt);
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
		Say(Line, Middle, Offset + 154, 15, White, 0.5f);
		FString Below;
		if (bBooked && Drops.Num()) Below = TEXT("Click a raider to inspect gear. Drag a drop to their slot or portrait.");
		if (bBooked && !bWon && Loot.Chest.Num()) Below = TEXT("No drops this pull. Earlier items are still in the guild chest.");
		if (!bWon && Falls.Num()) // what most of them died of, so that the next try can go differently
		{
			TMap<FString, int32> Causes;
			for (const FFall& Fall : Falls) if (Fall.Hits.Num()) Causes.FindOrAdd(FRules::Text(Fall.Hits.Last().What))++;
			Causes.ValueSort([](int32 A, int32 B) { return A > B; });
			if (const auto Worst = Causes.CreateConstIterator(); Worst && Worst->Value >= 3 && Worst->Value * 3 >= Falls.Num())
				Below = FString::Printf(TEXT("%ls killed %d of %d."), *Worst->Key, Worst->Value, Director->RaidSize());
		}
		if (!Below.IsEmpty()) Say(Below, Middle, Offset + 183, 12, Faded(bWon ? Glint : White, In(0.8f)), 0.5f, false);

	}
	constexpr float Side = 376;
	const float RightX = Across - Side - 40, Room = Across - 2 * (Side + 68);
	float Y = Offset + 217;
	TArray<FString> Risen;
	if (bBooked && Report.LevelUps) FRules::Text(Report.LevelUps).ParseIntoArray(Risen, TEXT(","));
	const float RewardHeight = bBooked ? (Report.Shared ? 88.f : 76.f) + (Report.ManagerLevel ? 24.f : 0.f) : 0.f;
	if (bBooked && !PinnedRaider)
	{
		// ---- what it paid, counted up ----
		const float Counted = FMath::SmoothStep(0.3f, 1.2f, Age);
		const int32 Paid = Report.Gold + Report.QuestGold + Report.Sold;
		const FString Xp = bWon && Report.Xp < 0.5f ? FString(TEXT("No XP, too easy")) : FString::Printf(TEXT("+%d XP"), FMath::RoundToInt(Report.Xp * Counted));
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
		FString Of;
		if (Report.Shared) Of += FString::Printf(TEXT("%ls%d for your co-leader"), Of.IsEmpty() ? TEXT("") : TEXT(", "), Report.Shared);
		if (!Of.IsEmpty()) Say(Of, Middle, Y + 50, 12, Report.Bounty ? Brass : Grey, 0.5f, false);
		if (Report.ManagerLevel)
		{
			Say(FString::Printf(TEXT("You are a level %d manager now, with a talent point to spend"), Report.ManagerLevel), Middle, Y + RewardHeight - 38, 14, Faded(Glint, In(0.8f)), 0.5f);
		}
	}
	Y += RewardHeight;
	if (Drops.Num() && Age > 0.4f)
	{
		constexpr float Gap = 14;
		const int32 Columns = Drops.Num() <= 6 ? Drops.Num() : FMath::DivideAndRoundUp(Drops.Num(), 2);
		const int32 Rows = FMath::DivideAndRoundUp(Drops.Num(), Columns);
		const float W = FMath::Min(236.f, (Room - (Columns - 1) * Gap) / Columns);
		const float H = FMath::Min(Rows > 1 ? 206.f : 262.f, CardHigh(W));
		// Inspection and the result share a header. Never move a drop under the cursor.
		Y = FMath::Max(348.f, Y + (Rows == 1 ? 62.f : 0.f));
		Shown = In(0.4f);
		if (bBooked && (!Loot.Item() || !Drops.ContainsByPredicate([this](const RfItem& One) { return One.Id == Loot.Item()->Id; })))
			if (const RfItem* First = Drops.FindByPredicate([this](const RfItem& One) { return Waits(One.Id); })) Loot.Pick(First->Id); // what fell here comes first
		const int32 Picked = bBooked && Loot.Item() ? Loot.Item()->Id : 0;
		for (int32 i = 0; i < Drops.Num(); i++)
		{
			const int32 Row = i / Columns, InRow = FMath::Min(Columns, Drops.Num() - Row * Columns);
			const float X = Middle - (InRow * (W + Gap) - Gap) / 2 + i % Columns * (W + Gap), Top = Y + Row * (H + 36);
			const bool bWaits = bBooked && Waits(Drops[i].Id), bOver = bWaits && Spot(X, Top, W, H, [this, Id = Drops[i].Id] { Loot.Pick(Id); });
			ItemCard(Drops[i], X, Top, W, H, bWaits && Drops[i].Id == Picked);
			if (Over(X, Top, W, H)) TipAbove(Top - 8); // below it stand those it is for
			if (bOver) Slab(X, Top, W, H, 12, ESlab::Rim, Glint, Shown);
			if (bWaits) Lift(X, Top, W, H, TEXT("loot"), Drops[i].Id, [this, One = Drops[i]](float MX, float MY) { DrawPiece(One, MX, MY); });
			if (bBooked) DrawDrop(i, X, Top + H + 4, W, 28);
		}
		Y += Rows * (H + 36) + (Rows == 1 ? 22 : 0);
		if (bBooked)
		{
			DrawTakers(Side, Risen);
			Risen.Reset(); // it stands with their names
		}
		Shown = 1;
	}
	if (bBooked && bWon && Age > 0.4f && (Loot.Chest.Num() || Loot.bUndo))
	{
		constexpr float W = 236, H = 46, Gap = 24;
		TArray<TPair<FString, TFunction<void()>>> Ways;
		if (const int32 Left = Loot.Chest.Num()) // also from the other groups, and from before
		{
			Ways.Add({ TEXT("Auto-assign"), [this] { Loot.Share(); } });
			Ways.Add({ FString::Printf(TEXT("Chest (%d)"), Left), [this] { bHanding = true; } });
		}
		if (Loot.bUndo) Ways.Add({ TEXT("Undo last"), [this] { Loot.Undo(); } });
		for (int32 i = 0; i < Ways.Num(); i++)
		{
			const float X = Middle - (Ways.Num() * (W + Gap) - Gap) / 2 + i * (W + Gap);
			Press(X, Y, W, H, Ways[i].Key, Spot(X, Y, W, H, Ways[i].Value));
		}
		Y += H + 24;
	}
	float SideY = 144;
	if (Finished.Num())
	{
		const float Lit = In(0.8f);
		Section(TEXT("Quests complete"), RightX, SideY, Side);
		SideY += 46;
		for (const RfQuest& Quest : Finished)
		{
			const FString Name = FRules::Text(Quest.Name);
			Slab(RightX, SideY, Side, 38, 6, ESlab::Dull, FLinearColor::Transparent, Lit);
			Symbol(TEXT("key/packed"), RightX + 18, SideY + 19, 17, Faded(Better, Lit));
			const float CoinW = Coins(Quest.Gold, RightX + Side - 12, SideY + 8, 12, Faded(Glint, Lit), 1);
			Say(Cut(Name, 12, Side - CoinW - 58), RightX + 34, SideY + 8, 12, Faded(White, Lit));
			if (Over(RightX, SideY, Side, 38)) Tip(Name, FRules::Text(Quest.Text), RightX, SideY + 42);
			SideY += 42;
		}
		SideY += 20;
	}
	if (Others.Num()) // what the other groups did
	{
		constexpr float H = 44;
		const float Lit = In(1), W = FMath::Min(300.f, (FMath::Min(Across - 920, 1000.f) + 12) / Others.Num() - 12); // between the meter and the fallen
		for (int32 i = 0; i < Others.Num(); i++)
		{
			const RfOther& One = Others[i];
			FString First, Second;
			Halves(FRules::Text(One.Name), First, Second);
			const float X = Middle - (Others.Num() * (W + 12) - 12) / 2 + i * (W + 12), Line1 = Y + 11;
			Slab(X, Y, W, H, 7, ESlab::Dull, FLinearColor::Transparent, Lit);
			Diamond(X + 24, Y + H / 2, 15, Faded(One.Won ? Brass : Hurt, Lit), 2);
			Say(FString::FromInt(One.Group), X + 24, Line1, 12, Faded(FLinearColor::White, Lit), 0.5f);
			float Right = X + W - 12;
			if (One.Won)
			{
				if (One.Gold) Right -= Coins(One.Gold, Right, Line1, 12, Faded(Glint, Lit), 1) + 10;
				if (One.Items) { Say(FString::FromInt(One.Items), Right, Line1, 12, Faded(White, Lit), 1); Symbol(TEXT("key/chest"), Right - 22, Y + H / 2, 20, Faded(White, Lit)); Right -= 40; }
			}
			else { const FString Has = FString::Printf(TEXT("%.0f%%"), FMath::CeilToFloat(100 * One.Left)); Say(Has, Right, Line1, 12, Faded(Hurt, Lit), 1); Right -= Wide(Has, 12) + 10; }
			Say(First, X + 46, Line1, Fit(First, 12, Right - X - 48), Faded(One.Won ? FLinearColor::White : Grey, Lit));
		}
		Y += H + 20;
	}
	if (Risen.Num())
	{
		const float Lit = In(1.2f), Step = FMath::Min(190.f, Room / Risen.Num()), R = FMath::Min(FMath::Clamp((950 - Y - 60) / 2, 34.f, 58.f), Step / 2 - 4);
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
	if (Age > 0.8f)
	{
		const int32 Rows = FMath::Clamp(Director->RaidSize(), 3, 10);
		const float MeterTop = 935.f - Rows * 23;
		DrawMeter(bWon ? RightX : 40, MeterTop, Side, Rows);
		if (!Falls.IsEmpty())
		{
			const bool bOver = Spot(RightX, SideY, Side, 42, [this] { bRecap = !bRecap; });
			Press(RightX, SideY, Side, 42, FString(), bOver);
			KeyBox(RightX + 12, SideY + 9, TEXT("D"), White);
			Head(FString::Printf(TEXT("Death recap (%d)"), Falls.Num()), RightX + 52, SideY + 14, 19, White);
			Say(bRecap ? TEXT("Hide") : TEXT("Show"), RightX + Side - 14, SideY + 10, 12, Glint, 1);
			SideY += 50;
			if (bRecap)
			{
				const float End = bWon ? MeterTop - 14 : 970.f;
				for (int32 i = 0; i < Falls.Num(); i++)
				{
					const float Height = 48 + FMath::Min(3, Falls[i].Hits.Num()) * 24;
					if (SideY + Height + (i + 1 < Falls.Num() ? 38 : 0) > End)
					{
						const bool bMore = Spot(RightX, SideY, Side, 38, [this] { bLog = true; TurnLog(3); });
						Press(RightX, SideY, Side, 38, TEXT("All deaths in fight log"), bMore);
						break;
					}
					SideY = DrawFall(Falls[i], RightX, SideY, Side, 3);
				}
			}
		}
	}
	const struct { EButton What; const TCHAR* Key; const TCHAR* Text; } Offers[] = { { EButton::Again, TEXT("Enter"), TEXT("Run again") }, { EButton::Next, TEXT("N"), TEXT("Next boss") }, { EButton::Leave, TEXT("Backspace"), TEXT("Leave") } };
	{
		constexpr float H = 60, Top = 996, W = 260;
		const float X = Middle - W - 12, Long = HeadWide(TEXT("Fight log"), 22), Left = X + (W - Long - 36) / 2;
		const bool bOver = Spot(X, Top, W, H, [this] { bLog = true; });
		Press(X, Top, W, H, FString(), bOver);
		KeyBox(Left, Top + 18, TEXT("L"), White);
		Head(TEXT("Fight log"), Left + 36, Top + 23, 22, bOver ? FLinearColor::White : White);
	}
	for (int32 i = 0; i < 3; i++)
	{
		if (Offers[i].What == EButton::Next && !bNext) continue;
		constexpr float W = 280, H = 60;
		const float X = i == 2 ? 40 : i == 1 ? Across - W - 40 : Middle + 12, Top = 996, First = Wide(Offers[i].Key, 10) + 14, Long = First + 14 + HeadWide(Offers[i].Text, 24), Left = X + (W - Long) / 2;
		const FBox2D Where(FVector2D(X, Top) * Unit, FVector2D(X + W, Top + H) * Unit);
		const bool bOver = Where.IsInside(Leader->Mouse);
		const bool bMain = Offers[i].What == (bNext ? EButton::Next : EButton::Again);
		Press(X, Top, W, H, FString(), bOver, true, bMain);
		KeyBox(Left, Top + 18, Offers[i].Key, bMain ? OnGold : White);
		Head(Offers[i].Text, Left + First + 14, Top + 22, 24, bMain ? OnGold : bOver ? FLinearColor::White : White);
		Places.Insert({ Where, Offers[i].What }, 0);
	}
}

void AFightHud::DrawBoss(const RfUnit& Boss)
{
	constexpr float W = 720, H = 30, R = 56;
	const FVector2D By = ShiftOf(EPart::Boss);
	const float X = (Across - W) / 2 + 34 + By.X, Y = 62 + By.Y, PX = X - 34, PY = Y + H / 2, Now = Rules->State.Time, Part = FMath::Clamp(Boss.Hp / Boss.MaxHp, 0.f, 1.f), Gone1 = 1 - Part;
	const FString Kind = FRules::Text(Boss.Kind);
	const FLinearColor Of = ClassColour(Kind);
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
	Fill(X, Y, W, H, Faded(Night, 0.92f));
	Molten(X, Y, W, H, Foe);
	const float Has = W * Part, Had = W * Lost;
	Fill(X + Has, Y, W - Has, H, Night); // what is gone
	if (Had - Has > 0.5f) Fill(X + Has, Y, Had - Has, H, Faded(Glint, 0.85f));
	if (Part > 0 && Part < 1) { Fill(X + Has - 2, Y, 2, H, Glint); Shine(X + Has, Y + H / 2, 34, Faded(Hurt, 0.5f)); }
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
	const int32 Gone = Rules->Clock(), Rages = FMath::RoundToInt(Rules->State.EnrageAt);
	float ClockEnd = X + W - 4;
	if (Rages > 0) // when he loses patience, next to how long it has been
	{
		const float Leaves = Rules->State.EnrageAt - Rules->Clock();
		const FString When = FString::Printf(TEXT("/ %d:%02d"), Rages / 60, Rages % 60);
		const bool bClose = Leaves < 20;
		const FLinearColor Shade = bClose ? Faded(Hurt, Leaves > 0 ? 0.65f + 0.35f * FMath::Sin(Clock * 6) : 1.f) : Brass;
		Head(When, ClockEnd, Y - 26, 18, Shade, 1, false);
		ClockEnd -= HeadWide(When, 18) + 8;
	}
	Head(FString::Printf(TEXT("%d:%02d"), Gone / 60, Gone % 60), ClockEnd, Y - 31, 24, Rages > 0 && Gone >= Rages ? Hurt : White, 1, false);
	for (int32 n = 0; n < Boss.Poison; n++) Diamond(NameAt + 6 + n * 18, Y + H + 18, 6, Better); // venom of the rogues
	ShieldWas = Boss.Shield > 0 ? FMath::Max(ShieldWas, Boss.Shield) : 0;
	if (!Boss.Casting || Boss.CastEnd <= Boss.CastStart) return;
	const float Beat = 0.6f + 0.4f * FMath::Sin(Clock * 12), CW = 420, CX = (Across - CW) / 2 + 50 + By.X, CY = 160 + By.Y;
	const FString Cast = FRules::Text(Boss.Casting);
	const FComing* Same = Rules->Coming.FindByPredicate([&](const FComing& T) { return T.Spell == FName(*Cast); });
	const FString Name = Same ? Same->Name : Pretty(Cast); // the name the timers use
	Slant(CX, CY - 20, CW, 40, Faded(Night, 0.88f));
	Say(Name, CX + 44, CY - 15, 14, FLinearColor::White);
	Thin(CX + 30, CY + 13, CW - 50, (Now - Boss.CastStart) / (Boss.CastEnd - Boss.CastStart), Boss.CanStop ? Stops : Hurt, 0, 5);
	if (ShieldWas > 0) Thin(CX + 30, CY - 27, CW - 50, Boss.Shield / ShieldWas, FLinearColor::White, 0, 5); // it has to break before anybody can kick
	if (Boss.CanStop) Diamond(CX, CY, 34, Faded(Glint, Beat), 0, 16);
	Sign(Name, CX, CY, 34, Boss.CanStop ? Glint : Brass, Boss.CanStop ? TEXT("call/2") : TEXT("call/1"));
	if (Boss.CanStop) KeyBox(CX + CW - 56, CY - 14, KeyFor(EButton::Kick), Faded(Glint, Beat));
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
	// whom the orders are for, and above them the enemy last clicked on
	const RfUnit* Mine = Alone();
	const RfUnit* Enemy = Rules->Units.FindByPredicate([this](const RfUnit& U) { return U.Id == Leader->Target && U.Role == RoleAdd && U.Alive; });
	if (!Enemy) Enemy = Rules->Units.FindByPredicate([](const RfUnit& U) { return U.Role == RoleAdd && U.Alive; });
	if (Leader->Card) return;
	constexpr float W = 330, H = 44, R = 42;
	const FVector2D By = ShiftOf(EPart::Target);
	const float X = 500 + By.X, Low = 736 + By.Y;
	const float Now = Rules->State.Time;
	auto Show = [&](const RfUnit& Who, float Y, const FString& Kind, const FLinearColor& Of, bool bFoe)
	{
		const float Part = Who.Alive ? FMath::Clamp(Who.Hp / Who.MaxHp, 0.f, 1.f) : 0, CX = X + R, CY = Y + H / 2, In = CX + R + 8;
		Slant(CX, Y, W - R, H, Faded(Night, 0.92f));
		Slant(CX, Y, (W - R) * Part, H, bFoe ? Faded(Foe, 0.85f) : Dulled(Of));
		if (Who.Alive && Who.Shield > 0) Fill(CX, Y, (W - R - 14) * FMath::Min(1.f, Who.Shield / Who.MaxHp), 4, Faded(FLinearColor::White, 0.85f));
		Fill(CX, Y - 2, W - R, 2, bFoe ? Hurt : Brass);
		if (Who.Resource)
			Thin(CX + R * 0.6f, Y + H + 2, W - R * 1.6f - 14, Who.Fuel / 100, FuelColour(Who.Resource), 0, 5);
		Face(Who.Id, Kind, CX, CY, R, bFoe ? Hurt : Of, false, Who.Alive ? 1 : 0.4f);
		const FString Name = FRules::Text(Who.Name), Has = Who.Alive ? FString::Printf(TEXT("%.0f / %.0f"), FMath::CeilToFloat(Who.Hp), FMath::CeilToFloat(Who.MaxHp)) : FString(TEXT("Dead"));
		const float Room = X + W - In - 26 - Wide(Has, 11);
		Say(Name, In, CY - 14, Fit(Name, 14, Room - 8), FLinearColor::White);
		Say(Has, X + W - 26, CY - 11, 11, White, 1);
		for (int32 n = 0; n < Who.MostCharges; n++) { Diamond(In + 5 + n * 16, Y - 10, 7, Faded(Night, 0.9f)); if (n < Who.Charges) Diamond(In + 5 + n * 16, Y - 10, 6, Glint); }
		if (Who.Alive && Who.Casting && Who.CastEnd > Who.CastStart && Now < Who.CastEnd)
		{
			const FString Spell = Pretty(FRules::Text(Who.Casting));
			Slant(In, Y - 38, W - R - 50, 24, Faded(Night, 0.88f));
			Slant(In, Y - 38, (W - R - 50) * FMath::Clamp((Now - Who.CastStart) / (Who.CastEnd - Who.CastStart), 0.f, 1.f), 24, Faded(bFoe && Who.CanStop ? Dulled(Stops) : Bronze, 0.8f));
			Say(Spell, In + 10, Y - 35, Fit(Spell, 11, W - R - 80), FLinearColor::White);
		}
	};
	if (Enemy) Show(*Enemy, Low - 92, TEXT("boss/") + FRules::Text(Enemy->Kind), ClassColour(FRules::Text(Enemy->Kind)), true);
	if (!Mine) return;
	const FString Kind = FRules::Text(Mine->Kind);
	Show(*Mine, Low, Kind, ClassColour(Kind), false);
	if (!Mine->Alive) return;
	// what they can do right now. A click does it
	const int32 Index = (int32)(Mine - Rules->Units.GetData());
	const struct { FString Drawn; float At; EButton What; const TCHAR* Name; bool bHas; } Can[] = {
		{ FRules::Text(Mine->Special), Mine->SpecialAt, (EButton)((int32)EButton::Special + Index), TEXT("Special"), Mine->Special != 0 && Leader->Knows(EButton::AllSpecials) },
		{ TEXT("call/2"), Mine->InterruptAt, EButton::Kick, TEXT("Kick"), Mine->Role != RoleHealer && Leader->Knows(EButton::Kick) },
		{ TEXT("order/26"), Mine->DispelAt, EButton::Dispel, TEXT("Dispel"), Mine->Role == RoleHealer && Leader->Knows(EButton::Dispel) },
		{ TEXT("order/9"), Mine->TauntAt, EButton::Taunt, TEXT("Taunt"), Mine->Role == RoleTank && Leader->Knows(EButton::Taunt) } };
	float At = X - 26;
	for (const auto& One : Can)
	{
		if (!One.bHas) continue;
		constexpr float Small = 21;
		const float Wait = One.At - Now, MY = Low + H / 2;
		const FBox2D Where(FVector2D(At - Small, MY - Small) * Unit, FVector2D(At + Small, MY + Small) * Unit);
		const bool bOver = Where.IsInside(Leader->Mouse);
		Diamond(At, MY, Small, Night);
		Gem(At, MY, Small, One.Drawn, Wait > 0 ? Grey : bOver ? Glint : Brass, false, Wait <= 0 ? 1 : 0.3f);
		if (Wait > 0) Head(FString::Printf(TEXT("%.0f"), FMath::CeilToFloat(Wait)), At, MY - 6, 17, FLinearColor::White, 0.5f, false);
		if (bOver) Tip(One.What == (EButton)((int32)EButton::Special + Index) ? FRules::Text(Mine->Special) : FString(One.Name), FString(), At - 170, MY - 90);
		Places.Insert({ Where, One.What }, 0);
		At -= 46;
	}
}

void AFightHud::DrawRaid()
{
	// a face for everybody in a small raid, a grid of groups in a big one
	const int32 Raid = Director->RaidSize(), Tall = FMath::Min(5, Raid);
	const bool bSmall = Raid > 10;
	const float R = bSmall ? 0 : Raid > 5 ? 23 : 30, H = bSmall ? 38 : Raid > 5 ? 32 : 38, Step = bSmall ? 46 : Raid > 5 ? 54 : 66, W = bSmall ? 109 : Raid > 5 ? 178 : 250, Now = Rules->State.Time;
	const FVector2D By = ShiftOf(EPart::Raid);
	const float Top = 672 - Tall * Step + By.Y, Side0 = IsTight() ? 30 : 126;
	const RfUnit& Boss = Rules->Units[Raid];
	for (int32 i = 0; i < FMath::Min(Raid, Rules->Units.Num()); i++)
	{
		const RfUnit& Who = Rules->Units[i];
		FRaidLabel& Label = RaidLabels[i];
		const FString& Kind = Label.Kind;
		const float X = Side0 + By.X + R + i / 5 * (W + (bSmall ? 7 : R + 14)), Middle = Top + (i % 5 + 0.5f) * Step, Y = Middle - H / 2, Part = Who.Alive ? FMath::Clamp(Who.Hp / Who.MaxHp, 0.f, 1.f) : 0;
		const FLinearColor Class = Label.Colour;
		const bool bChosen = Leader->Selected.Contains(Who.Id), bOver = Leader->Hovered == Who.Id, bAimed = Boss.Casting && Boss.CastTarget == Who.Id;
		Slant(X, Y, W, H, Faded(Night, 0.86f));
		Slant(X, Y, W * Part, H, Dulled(Class));
		if (Director->IsFrozen(Who.Id) && Who.Alive) Slant(X, Y, W, H, Faded(AFightDirector::ColourOf(2), 0.45f));
		if (Who.Alive && Part < 0.35f) Slant(X, Y, W, H, Faded(Danger, 0.28f + 0.2f * FMath::Sin(Clock * 9)));
		if (Who.Alive && Who.Shield > 0) Fill(X, Y, (W - 12) * FMath::Min(1.f, Who.Shield / Who.MaxHp), 4, Faded(FLinearColor::White, 0.85f));
		if (Who.Alive && Who.Resource)
			Thin(X + R * 0.6f, Y + H + 2, W - R * 0.6f - 12, Who.Fuel / 100, FuelColour(Who.Resource), 0, 3);
		if (Who.Alive && Who.Missing) // everybody else is on the way
		{
			const float From = bSmall ? X - 3 : X + R + 2;
			Frame(From, Y - 3, X + W + 3 - From, H + 6, 3, Faded(Glint, 0.45f + 0.55f * FMath::Abs(FMath::Sin(Clock * 6))));
		}
		if (Who.Alive && Who.Stress > 0.05f) Fill(X + W + 4, Y + H * (1 - FMath::Min(1.f, Who.Stress)), 3, H * FMath::Min(1.f, Who.Stress), AFightDirector::ColourOf(5));
		if (Raid <= 5 && Illustration(Who.Id, X - 26, Middle - 26, 52, 52, Who.Alive ? 1 : 0.35f))
			Frame(X - 27, Middle - 27, 54, 54, 2, bAimed ? Danger : bChosen ? Glint : bOver ? Brass : Class);
		else if (!bSmall) Face(Who.Id, Kind, X, Middle, R, bAimed ? Danger : bOver ? Brass : Class, bChosen, Who.Alive ? 1 : 0.35f);
		else Fill(X, Y, 3, H, Who.Alive ? Class : Grey);
		if (bSmall && (bChosen || bAimed || bOver)) Frame(X - 2, Y - 2, W + 4, H + 4, 2, bAimed ? Danger : bChosen ? Glint : Brass);
		const auto& Sick = Label.Ills;
		const int32 Shows = Who.Alive ? FMath::Min(Sick.Num(), bSmall ? 2 : 3) : 0;
		// In two columns the next portrait occupies the usual debuff slot.
		const bool bFirstColumn = Raid > 5 && !bSmall && i < 5;
		const bool bInset = bFirstColumn && X - R < 12 + Shows * 34;
		const float In = X + (bSmall ? 10 : R + 10);
		int32& NameSize = Label.NameSize[Shows];
		if (!NameSize) NameSize = Fit(Label.Name, bSmall ? 10 : 13, X + W - In - (bSmall ? 18 + Shows * 19 : bFirstColumn ? FMath::Max(62, 12 + Shows * 30) : 62));
		Say(Label.Name, In, Middle - (bSmall ? 17 : 12), NameSize, Who.Alive ? FLinearColor::White : Grey);
		const float End = X + W - (bSmall ? 20 : 24), Line = bSmall ? Middle + 9 : Middle; // of the lamps
		if (!Who.Alive) Symbol(Rules->State.Raises > 0 ? TEXT("role/1") : TEXT("key/dead"), End, Middle, 20, Rules->State.Raises > 0 ? Better : Grey);
		else
		{
			// what is ready: the special gold, the interrupt blue, the defensive white
			const bool bCan[] = { Who.Special && Who.SpecialAt <= Now, Who.Role != RoleHealer && Who.InterruptAt <= Now, Who.DefensiveAt <= Now };
			const FLinearColor Lamps[] = { Glint, Stops, White };
			const float Small = bSmall ? 4 : 6;
			for (int32 n = 0; n < 3; n++) if (bCan[n] && !(bInset && Shows)) Diamond(End - n * Small * 2.4f, Line, Small, Lamps[n]);
			for (int32 n = 0; n < Who.MostCharges; n++) Diamond(In + 4 + n * (bSmall ? 9 : 12), bSmall ? Line : Y - 3, bSmall ? 3.5f : 5, n < Who.Charges ? Glint : Faded(Night, 0.8f));
			if (const AFightDirector::FNamed* N = Director->NamedOnes().FindByPredicate([&](const AFightDirector::FNamed& One) { return One.Who == Who.Id && One.At > Now; }))
			{
				const float Side = X + W + (bSmall ? 0 : 22);
				if (N->bLast)
				{
					const float From = bSmall ? X - 3 : X + R + 2;
					Frame(From, Y - 3, X + W + 3 - From, H + 6, 3, Danger);
					const float On = bSmall ? X + W - 36 : Side, Low = bSmall ? Line : Middle;
					Fill(On - 22, Low - 13, 44, 26, Foe);
					Say(FString::Printf(TEXT("%.1f"), N->At - Now), On, Low - 11, 13, FLinearColor::White, 0.5f);
				}
				else if (!bSmall) Say(FString::FromInt(N->Number), Side, Middle - 11, 13, Stops, 0.5f);
			}
		}
		// what the enemy has put on them
		const bool bNumber = !bSmall && Director->NamedOnes().ContainsByPredicate([&](const AFightDirector::FNamed& One) { return One.Who == Who.Id && One.At > Now; });
		for (int32 n = 0; n < Shows; n++)
		{
			const RfAura& Ill = Sick[n];
			const float Size = bSmall ? 10 : 15, IX = bSmall ? X + W - 20 - n * 19 :
				bInset ? X + W - 20 - n * 30 : bFirstColumn ? X - R - 22 - n * 34 : X + W + (bNumber ? 58 : 20) + n * 34, IY = bSmall ? Y + 11 : Middle, Left = Ill.Duration > 0 ? Ill.ExpiresAt - Now : 1e6f;
			const FLinearColor School = AFightDirector::ColourOf(Ill.School);
			// Affliction order in the rules. Other debuffs keep their own symbol.
			static const TCHAR* Icons[] = { TEXT(""), TEXT("spore_rot"), TEXT("fireball"), TEXT("blood_scent"), TEXT("holy_fire"), TEXT("frost_cut"), TEXT("slow_death"), TEXT("deep_poison"), TEXT("blood_drinker") };
			static const TCHAR* Hints[] = {
				TEXT(""), TEXT("Poison damage rises every 2s."), TEXT("Dispel before it explodes on the raid."),
				TEXT("Leaves fire within 3m for 12s on dispel or expiry."), TEXT("Dispelling hits allies within 6m."),
				TEXT("Stacks every 4s. Slows per stack and freezes for 2s at five."), TEXT("Healing received is halved."),
				TEXT("The first carrier spreads this within 5m every 3s."), TEXT("Heal above 90% to stop bleeding.") };
			const int32 Effect = FMath::Clamp(Ill.Effect, 0, (int32)UE_ARRAY_COUNT(Icons) - 1);
			const FLinearColor Edge = Ill.Unsafe ? Hurt : Ill.Cleansable ? Better : FMath::Lerp(School, FLinearColor::White, 0.2f);
			Diamond(IX, IY, Size, FLinearColor(School.R * 0.25f + 0.01f, School.G * 0.25f + 0.01f, School.B * 0.25f + 0.01f));
			Symbol(Effect ? FString(Icons[Effect]) : FRules::Text(Ill.Id), IX, IY, Size * 1.18f, White, FString::Printf(TEXT("school/%d"), Ill.School));
			Diamond(IX, IY, Size, Edge, 2);
			if (Ill.Stacks > 1) Say(FString::FromInt(Ill.Stacks), IX + Size * 0.77f, IY - Size, bSmall ? 9 : 11, White, 0.5f);
			if (Left < 1000 && Ill.Duration > 0)
			{
				Fill(IX - Size, IY + Size, 2 * Size * FMath::Clamp(Left / Ill.Duration, 0.f, 1.f), 2, Edge);
				Say(FString::FromInt(FMath::CeilToInt(FMath::Max(0.f, Left))), IX, IY + Size + 1, bSmall ? 8 : 10, Left <= 2 ? Worse : White, 0.5f);
			}
			Places.Add({ FBox2D(FVector2D(IX - Size, IY - Size) * Unit, FVector2D(IX + Size, IY + Size) * Unit), (EButton)((int32)EButton::Frame + i) });
			if (!Over(IX - Size, IY - Size, 2 * Size, 2 * Size)) continue;
			FString Details = Effect == 8 ? FString() : Left < 1000 ? FString::Printf(TEXT("%.0fs left. "), FMath::CeilToFloat(FMath::Max(0.f, Left))) : FString(TEXT("Until the end. "));
			if (Ill.Stacks > 1) Details += FString::Printf(TEXT("%d stacks. "), Ill.Stacks);
			Details += Hints[Effect];
			Details += Ill.Unsafe ? TEXT(" Allies too close. Spread first.") : Ill.Cleansable ? TEXT(" Can be dispelled.") : TEXT(" Cannot be dispelled.");
			Tip(FRules::Text(Ill.Name), Details, IX + 24, IY - 30);
		}
		if (bOver && !Who.Alive) if (const FFall* Fall = LastFall(Who.Id)) DrawFall(*Fall, FMath::Clamp<double>(Side0 + 490 + By.X, 20, Across - 420), FMath::Min(Y, 560.f), 400);
		Places.Add({ FBox2D(FVector2D(X - R, Middle - Step / 2) * Unit, FVector2D(X + W, Middle + Step / 2) * Unit), (EButton)((int32)EButton::Frame + i) });
	}
	if (Director->IsLesson()) return;
	if (Director->IsGuild())
	{
		const float X = Side0 + By.X, Y = Top - 110;
		const bool bActive = !SecondName.IsEmpty();
		Slab(X, Y, 276, 60, 7, ESlab::Dull, bActive ? Bronze : Hair);
		Symbol(TEXT("key/leader"), X + 22, Y + 20, 23, bActive ? Glint : Grey);
		const FString Label = bActive ? FString(TEXT("Co-leader   ")) + SecondName : FString(TEXT("No co-leader"));
		Say(Label, X + 42, Y + 6, Fit(Label, 14, 224), bActive ? Glint : Grey);
		const FString Status = !bActive ? FString(TEXT("Assign at the war table")) : !CallTotal ? FString(TEXT("Ready to call")) :
			FString::Printf(TEXT("%d %ls    Last   %ls"), CallTotal, CallTotal == 1 ? TEXT("call") : TEXT("calls"), *LastSecondCall);
		Say(Status, X + 14, Y + 32, Fit(Status, 12, 250), CallTotal && OtherShout.Age < 2.4f ? Better : White);
		if (bActive && Over(X, Y, 276, 60)) SecondTip = FVector2D(X, Y);
	}
	const TCHAR* Names[] = { TEXT("All"), TEXT("Tank"), TEXT("Heal"), TEXT("Melee"), TEXT("Range") };
	for (int32 i = 0; i < 5; i++) Tab((EButton)((int32)EButton::All + i), Side0 + By.X + i * 56, Top - 42, 52, Names[i], false);
}

void AFightHud::DrawSecondTip()
{
	constexpr float W = 414, H = 398;
	const FVector2D At = SecondTip.GetValue();
	const float X = At.X + W + 302 < Across ? At.X + 288 : FMath::Max(12., At.X - W - 12);
	const float Y = FMath::Clamp((float)At.Y, 12.f, Lowest - H - 12);
	Sheet(X, Y, W, H);
	Gem(X + 47, Y + 49, 29, TEXT("key/leader"), Brass);
	Head(SecondName, X + 92, Y + 24, 23, White);
	Say(SecondFocus, X + 92, Y + 52, 12, Glint);
	Fill(X + 20, Y + 88, W - 40, 1, Bronze);
	Say(TEXT("Call"), X + 24, Y + 100, 12, Grey);
	Say(TEXT("Count"), X + 292, Y + 100, 12, Grey, 1);
	Say(TEXT("Last"), X + W - 24, Y + 100, 12, Grey, 1);
	for (int32 i = 0; i < (int32)ECall::Count; ++i)
	{
		const float Row = Y + 130 + i * 44;
		const int32 When = LastCallTime[i];
		const FLinearColor Ink = When >= 0 ? White : Grey;
		if (i == LatestCall) Fill(X + 18, Row, W - 36, 40, Faded(Better, .14f));
		Tile(FString::Printf(TEXT("call/%d"), i), X + 42, Row + 20, 32, i == LatestCall ? Better : Bronze);
		Say(Acts[i].Name, X + 70, Row + 9, 13, Ink);
		if (i == BestCall || i == WeakCall)
			Say(i == BestCall ? TEXT("Strong") : TEXT("Weak"), X + 163, Row + 10, 11, i == BestCall ? Better : Hurt);
		Say(FString::FromInt(SecondCalls[i]), X + 292, Row + 9, 13, Ink, 1);
		Say(When < 0 ? FString(TEXT("-")) : FString::Printf(TEXT("%d:%02d"), When / 60, When % 60), X + W - 24, Row + 9, 13, Ink, 1);
	}
	Say(TEXT("Voice strain"), X + 24, Y + 360, 12, Grey);
	Thin(X + 148, Y + 370, W - 176, Rules->State.CoLeaderRage, Rules->State.CoLeaderRage >= FRules::HotFrom ? Hurt : Brass, 0, 6);
}

void AFightHud::Tab(EButton What, float X, float Y, float W, const FString& Text, bool bOn)
{
	const FBox2D Where(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + 28) * Unit);
	const bool bOver = Where.IsInside(Leader->Mouse);
	Slab(X, Y, W, 28, 7, bOn ? ESlab::Chosen : ESlab::Button, bOver ? Glint : FLinearColor::Transparent, 0.92f);
	if (const float Lit = Flashes.FindRef((int32)What); Lit > 0) Fill(X, Y, W, 28, Faded(Brass, Lit));
	// "O  Settings" is a key and what it does
	FString Key, Name;
	if (!Text.Split(TEXT("  "), &Key, &Name)) Name = Text;
	const float First = Key.IsEmpty() ? 0 : FMath::Max(24.f, Wide(Key, 10) + 14) + 7, Room = W - 14 - First;
	const int32 Size = Fit(Name, 11, Room);
	const float At = X + (W - First - Wide(Name, Size)) / 2;
	if (!Key.IsEmpty()) KeyBox(At, Y + 4, Key, White, 20);
	Say(Name, At + First, Y + 14 - Size * 0.8f, Size, bOver || bOn ? FLinearColor::White : White);
	Places.Add({ Where, What });
}

void AFightHud::DrawComing()
{
	constexpr float W = 300, H = 36, Step = 42, R = 21; // five of them end where Bloodlust begins
	const FVector2D By = ShiftOf(EPart::Coming);
	const float X = FMath::Min(Across / 2 + 416, Across - W - 34) + By.X, Now = Rules->State.Time;
	const float Y0 = (Director->RaidSize() > 10 ? 206 : 246) + By.Y;
	if (Rules->Coming.IsEmpty() || Rules->State.Over) return;
	Slant(X + 2, Y0 - 71, HeadWide(TEXT("Coming up"), 20) + 34, 32, Faded(Night, 0.8f));
	Head(TEXT("Coming up"), X + 14, Y0 - 62, 20, Brass);
	// every spell keeps its place, also from one time to the next, so nobody has to look for it again
	const FComing* Here[Timers] = {};
	TArray<const FComing*> New;
	int32 Listed = 0;
	for (const FComing& Next : Rules->Coming)
	{
		int32 Old = 0;
		while (Old < Timers && TimerOf[Old] != Next.Name) Old++;
		const float In = Next.At - Now;
		if (In < -0.5f || In > (Old < Timers ? 33 : 30) || ++Listed > Timers) continue; // a little longer for what is there, or it would come and go
		if (Old < Timers) Here[Old] = &Next; else New.Add(&Next);
	}
	for (const FComing* Next : New)
	{
		int32 Free = 0;
		while (Free < Timers && !TimerOf[Free].IsEmpty()) Free++;
		if (Free == Timers) for (Free = 0; Here[Free];) Free++; // there is one, because no more than five are listed
		Here[Free] = Next;
		TimerOf[Free] = Next->Name;
	}
	for (int32 i = 0; i < Timers; i++)
	{
		if (!Here[i]) continue;
		const FComing& Next = *Here[i];
		const float In = Next.At - Now, Y = Y0 + i * Step;
		const EButton Call = (EButton)((int32)EButton::Dodge + (int32)Next.Call);
		const bool bCalled = IsCalled(Next), bWindow = !bCalled && Rules->IsTime(In), bSoon = In < Rules->Late, bCall = bWindow && !Rules->IsSilent() && Leader->Knows(Call) && Rules->CallAt[(int32)Next.Call] <= Now;
		const float Beat = 0.7f + 0.3f * FMath::Sin(Clock * 8), Middle = Y + H / 2;
		const FLinearColor School = AFightDirector::ColourOf(Next.School);
		Slant(X, Y, W, H, Faded(Night, 0.86f));
		if (bSoon) Slant(X, Y, W, H, Faded(Danger, 0.35f * Beat));
		constexpr float Track = W - R - 10;
		if (FOptions::Get().bCurve) DrawCurve(X + 2, Y, W - 2 - H * 0.32f, H, In, bCalled); // behind the name and the seconds
		else
		{
			Thin(X + R - 6, Y + H - 5, Track, 1 - In / 20, FMath::Lerp(School, FLinearColor::White, 0.05f));
			Fill(X + R - 6 + Track * (1 - Rules->Early / 20), Y + H - 8, Track * (Rules->Early - Rules->Late) / 20, 3, Faded(Glint, bWindow ? 1 : 0.4f)); // where a call works
		}
		if (bWindow) Diamond(X, Middle, R, Faded(Glint, Beat), 0, 10);
		Sign(Next.Name, X, Middle, R, bWindow ? Glint : Bronze, FString::Printf(TEXT("call/%d"), (int32)Next.Call));
		Say(Next.Name, X + R + 6, Y + 1, Fit(Next.Name, 12, W - R - (bCall || bCalled ? 98 : 66)), FLinearColor::White);
		Head(In < 10 ? FString::Printf(TEXT("%.1f"), FMath::Max(0.f, In)) : FString::Printf(TEXT("%.0f"), In), X + W - 20, Y + 1, 20, bSoon ? Worse : FLinearColor::White, 1, false);
		if (bCall) KeyBox(X + W - 88, Y + 1, KeyFor(Call), Glint, 20);
		else if (bCalled) Symbol(TEXT("key/packed"), X + W - 74, Y + 11, 18, Better);
	}
}

void AFightHud::DrawCurve(float X, float Y, float W, float H, float In, bool bCalled)
{
	// how well a call would get through, from twelve seconds ahead on the left to the moment itself on the right
	constexpr float Span = 12;
	constexpr int32 Parts = 60;
	const float Each = W / Parts, Floor = Y + H - 2, Most = H - 8;
	const bool bGood = Rules->IsTime(In);
	float Before = 0;
	for (int32 i = 0; i < Parts; i++)
	{
		const float Ahead = Span * (1 - (i + 0.5f) / Parts), High = Rules->Fits(Ahead) * Most, Left = X + i * Each;
		const bool bGone = Ahead > In;
		const FLinearColor Colour = Rules->IsTime(Ahead) ? Better : Glint;
		Fill(Left, Floor - High, Each, High, Faded(Colour, bCalled ? 0.10f : bGone ? 0.09f : 0.26f));
		const float Up = FMath::Max(High, Before), Low = FMath::Min(High, Before); // the line has no gaps where it is steep
		Fill(Left, Floor - Up - 1, Each, Up - Low + 1.5f, Faded(Colour, bCalled || bGone ? 0.3f : 0.85f));
		Before = High;
	}
	Fill(X, Floor, W, 2, Faded(Bronze, 0.8f));
	if (In > Span) return;
	const float At = X + W * (1 - FMath::Max(0.f, In) / Span), Top = Floor - Rules->Fits(In) * Most;
	Fill(At - 1, Top, 2, Floor - Top, Faded(FLinearColor::White, 0.55f)); // not up into the seconds
	Diamond(At, Top, 5, bGood && !bCalled ? Better : FLinearColor::White);
}

void AFightHud::Sign(const FString& Name, float X, float Y, float R, const FLinearColor& Line, const FString& Else)
{
	Diamond(X, Y, R, Night);
	Gem(X, Y, R, IsPainted(Name) ? Name : Else, Line);
}

void AFightHud::Button(EButton What, int32 Icon, float X, float Y, float Size, const FString& Key, const FString& Name, float Cool, float Lit, bool bSquare)
{
	const FBox2D Where(Snap(X, Y), Snap(X + Size, Y + Size));
	const bool bOver = Where.IsInside(Leader->Mouse), bReady = Cool <= 0;
	const float MX = X + Size / 2, MY = Y + Size / 2, R = Size * 0.56f, Flash = Flashes.FindRef((int32)What);
	const FString Drawn = FString::Printf(TEXT("%ls/%d"), Icon < 5 ? TEXT("call") : TEXT("order"), Icon);
	Places.Add({ Where, What });
	if (bSquare)
	{
		if (Lit > 0) Shine(MX, MY, Size * 1.5f, Faded(Glint, Lit));
		Fill(X, Y, Size, Size, Night);
		Tile(Drawn, MX, MY, Size, bReady ? Bronze : Faded(Grey, 0.5f), bReady ? 1 : 0.3f);
		if (Lit > 0) Fill(X, Y, Size, Size, Faded(Glint, 0.28f * Lit));
		if (Lit > 0 || bOver) Frame(X, Y, Size, Size, Lit > 0 ? 3 : 2, Glint);
		if (Flash > 0) Fill(X, Y, Size, Size, Faded(FLinearColor::White, 0.7f * Flash));
		const float Long = Wide(Key, 9) + 8; // the key sits in the corner
		if (!Key.IsEmpty()) { Fill(X + 1, Y + 1, Long, 16, Night); Say(Key, X + 1 + Long / 2, Y + 1, 9, Lit > 0 ? Glint : Brass, 0.5f); }
		Say(Name, MX, Y + Size + 2, Fit(Name, 9, Size + 7), bOver || Lit > 0 ? FLinearColor::White : White, 0.5f);
		return;
	}
	if (Lit > 0) Diamond(MX, MY, R, Faded(Glint, Lit), 0, R * 0.5f); // wanted now: light around it and over it
	Diamond(MX, MY, R, Night);
	Gem(MX, MY, R, Drawn, bOver ? Glint : bReady ? Bronze : Grey, false, bReady ? 1 : 0.3f);
	if (Lit > 0) { Diamond(MX, MY, R, Faded(Glint, 0.3f * Lit)); Diamond(MX, MY, R, Glint, 3.5f); }
	if (Flash > 0) Diamond(MX, MY, R, Faded(FLinearColor::White, 0.7f * Flash));
	KeyBox(MX - FMath::Max(24.f, Wide(Key, 10) + 14) / 2, MY - R - 14, Key, Lit > 0 ? Glint : White);
	Say(Name, MX, MY + R + 1, Fit(Name, 11, Size + 8), bOver || Lit > 0 ? FLinearColor::White : White, 0.5f);
}

bool AFightHud::Shows(EButton Place) const
{
	const EButton What = FFightKeys::Get().At(Place);
	if (What == EButton::None || !Leader->Knows(What)) return false;
	if (What != EButton::Taunt) return true;
	int32 Tanks = 0; // one alone has the boss anyway
	for (const RfUnit& U : Director->Rules()->Units) Tanks += U.Role == RoleTank;
	return Tanks > 1;
}

void AFightHud::Squares(EPart Part, TConstArrayView<EButton> Whose)
{
	TArray<EButton> Here;
	for (const EButton One : Whose) if (Shows(One)) Here.Add(One);
	const FBox2D Where = PlaceOf(Part);
	float X = Where.GetCenter().X - (Here.Num() * SquareStep - (SquareStep - SquareSize)) / 2;
	for (const EButton One : Here) { Slot(One, X, Where.Min.Y + 6, SquareSize, true); X += SquareStep; }
}

void AFightHud::Slot(EButton Place, float X, float Y, float Size, bool bSquare)
{
	const EButton What = FFightKeys::Get().At(Place);
	const float Now = Rules->State.Time;
	const int32 Which = ActOf(What);
	const bool bSilent = Rules->IsSilent();
	float Cool = bSilent ? 1 : 0, Lit = 0;
	if (What <= EButton::Gather) // a call
	{
		if (Leader->Card) Lit = Leader->Card->Answer == What ? 0.6f + 0.4f * FMath::Sin(Clock * 7) : 0;
		else if (!bSilent && Rules->Coming.ContainsByPredicate([&](const FComing& C) { return (int32)C.Call == Which && !IsCalled(C) && Rules->IsTime(C.At - Now); })) Lit = 0.7f + 0.3f * FMath::Sin(Clock * 8);
		if (What == EButton::Kick && !bSilent && Rules->CanStop()) // now it is the order to somebody
		{
			const bool bAny = Rules->Units.ContainsByPredicate([&](const RfUnit& U) { return U.Role != RoleHealer && U.Role < RoleBoss && U.Alive && U.InterruptAt <= Now && (Leader->Selected.IsEmpty() || Leader->Selected.Contains(U.Id)); });
			Cool = bAny ? 0 : 1;
			if (!Leader->Card) Lit = bAny ? 0.75f + 0.25f * FMath::Sin(Clock * 12) : 0;
		}
	}
	else if (What <= EButton::Dispel && !bSilent) // an order, as long as somebody can follow it
	{
		bool bAny = What != EButton::Taunt && What != EButton::Dispel;
		for (const RfUnit& U : Rules->Units)
		{
			if (bAny) break;
			if (U.Role >= RoleBoss || !U.Alive || (What != EButton::Dispel && Leader->Selected.Num() && !Leader->Selected.Contains(U.Id))) continue;
			bAny = What == EButton::Dispel ? U.Role == RoleHealer && U.DispelAt <= Now : U.Role == RoleTank && U.TauntAt <= Now;
		}
		Cool = bAny ? 0 : 1;
		if (What == EButton::Dispel && bAny && Rules->Auras.ContainsByPredicate([](const RfAura& A) { return A.Cleansable != 0; })) Lit = 0.7f + 0.3f * FMath::Sin(Clock * 6);
	}
	if (Leader->Placing == What) Lit = 0.75f + 0.25f * FMath::Sin(Clock * 8);
	Button(What, Which, X, Y, Size, KeyFor(What), Acts[Which].Name, Cool, Lit, bSquare);
	if (Leader->IsNew(What) && !Rules->Engaged()) { Shine(X + Size - 4, Y + 4, 22, Faded(Glint, 0.6f)); Diamond(X + Size - 4, Y + 4, 8, Night); Diamond(X + Size - 4, Y + 4, 6, Glint); }
}

void AFightHud::DrawButtons()
{
	const FVector2D Calls = ShiftOf(EPart::Calls), Menu = ShiftOf(EPart::Menu);
	const float Middle = Across / 2, Corner = (IsTight() ? 48 : 1034) + Menu.Y, Edge1 = Across + Menu.X;
	if (Rules->Choice.Options.IsEmpty())
	{
		// the main bar, with an empty place where one was added and nobody stands
		TArray<EButton> Bar;
		static constexpr EButton Main[] = { EButton::Dodge, EButton::Brace, EButton::Kick, EButton::Adds, EButton::HealUp, EButton::Spread, EButton::Gather };
		static_assert(UE_ARRAY_COUNT(Main) == FFightKeys::Least);
		for (EButton Place : Main) if (Shows(Place)) Bar.Add(Place);
		for (int32 i = 0; i < FFightKeys::Get().Main() - FFightKeys::Least; i++) if (const EButton Place = (EButton)((int32)EButton::Extra + i); Shows(Place) || FFightKeys::Get().At(Place) == EButton::None) Bar.Add(Place);
		const bool bLesson = Director->IsLesson();
		const float Big = bLesson ? 84 : 58, Step = Big + BigStep - 66, Y = (bLesson ? 894 : 900) + Calls.Y;
		float X = Middle + Calls.X - (Bar.Num() * Step - (Step - Big)) / 2;
		for (const EButton Place : Bar)
		{
			if (Shows(Place)) Slot(Place, X, Y, Big, false);
			else if (!bLesson)
			{
				const FBox2D Where(Snap(X, Y), Snap(X + Big, Y + Big));
				Diamond(X + Big / 2, Y + Big / 2, Big * 0.56f, Faded(Night, 0.5f));
				Diamond(X + Big / 2, Y + Big / 2, Big * 0.56f, Leader->Carried != EButton::None && Where.IsInside(Leader->Mouse) ? Glint : Faded(Bronze, 0.6f), 1.5f);
				Places.Add({ Where, Place });
			}
			X += Step;
		}
		Squares(EPart::Orders, Orders);
	}

	if (Leader->Selected.Num() > 1) Head(FString::Printf(TEXT("%d raiders"), Leader->Selected.Num()), Middle + Calls.X, 814 + Calls.Y, 20, Glint, 0.5f);
	// two over two, or in one row as long as there are only three
	constexpr float TabW = 122, TabStep = TabW + 8;
	const bool bPilot = !Director->IsLesson() && Leader->Knows(EButton::Lead), bRow = !bPilot && !IsTight();
	const float Last = Edge1 - 26 - TabW, Above = bRow ? Corner : Corner - 34;
	Tab(EButton::Options, Last - (bRow ? 2 : 1) * TabStep, Above, TabW, TEXT("Esc  Settings"), false);
	Tab(EButton::Pause, Last - TabStep, Corner, TabW, KeyFor(EButton::Pause) + TEXT("  Pause"), Leader->IsPaused());
	if (bPilot) Tab(EButton::Lead, Last, Corner, TabW, KeyFor(EButton::Lead) + TEXT("  Autopilot"), Director->bLead);
	Tab(EButton::Abandon, Last, Above, TabW, Leader->IsSure() ? TEXT("Really?") : TEXT("Abandon"), Leader->IsSure());
	if (Leader->IsPaused() && !Leader->bOptions) Head(TEXT("Paused"), Across / 2, 250, 48, FLinearColor::White, 0.5f);
}

void AFightHud::DrawLust()
{
	// once a fight, so it lies with the big things. Before the pull it is only set, and goes off with the first blow
	constexpr float W = 350, H = 44;
	const FVector2D By = ShiftOf(EPart::Lust);
	const float X = Across - W - 8 + By.X, Y = (Director->RaidSize() > 10 ? 426 : 470) + By.Y, Lasts = Rules->State.BurstUntil - Rules->State.Time, Again = Rules->State.BurstAt - Rules->State.Time, Middle = Y + H / 2;
	const bool bRuns = Lasts > 0, bGone = !bRuns && Again > 0, bSet = Rules->State.BurstArmed != 0, bOver = Over(X, Y, W, H);
	const FLinearColor Red = Foe;
	Slant(X, Y, W, H, Faded(Night, 0.88f));
	if (!bGone) Slant(X, Y, W * (bRuns ? FMath::Min(1.f, Lasts / 27) : 1), H, Faded(Red, bRuns ? 0.8f : bSet ? 0.6f : bOver ? 0.42f : 0.22f));
	if (const float Lit = Flashes.FindRef((int32)EButton::Bloodlust); Lit > 0) Slant(X, Y, W, H, Faded(FLinearColor::White, 0.5f * Lit));
	Fill(X, Y, W - H * 0.32f, 2, bGone ? Faded(Grey, 0.5f) : bSet || bRuns ? Glint : Red);
	if (bSet || bRuns) Diamond(X + 8, Middle, 28, Faded(Glint, 0.6f + 0.4f * FMath::Sin(Clock * 5)), 0, 12);
	Diamond(X + 8, Middle, 28, Night);
	Gem(X + 8, Middle, 28, TEXT("order/5"), bGone ? Grey : bSet || bRuns ? Glint : Red, false, bGone ? 0.3f : 1);
	Head(TEXT("War drums"), X + 48, Y + 15, 21, bGone ? Grey : FLinearColor::White);
	if (bRuns) Head(FString::Printf(TEXT("%.0f"), FMath::CeilToFloat(Lasts)), X + W - 24, Y + 13, 25, FLinearColor::White, 1, false);
	else if (!bGone)
	{
		const FString Key = KeyFor(EButton::Bloodlust);
		const float Long = FMath::Max(24.f, Wide(Key, 10) + 14);
		KeyBox(X + W - 26 - Long, Y + 10, Key, White);
		if (!Rules->Engaged()) Say(bSet ? TEXT("With the pull") : TEXT("Off"), X + W - 38 - Long, Y + 12, 11, bSet ? Glint : Grey, 1);
	}
	else Say(TEXT("Used"), X + W - 26, Y + 12, 11, Grey, 1);
	Places.Add({ FBox2D(FVector2D(X - 20, Y) * Unit, FVector2D(X + W, Y + H) * Unit), EButton::Bloodlust });
}

void AFightHud::DrawCommands()
{
	Squares(EPart::Mood, Moods);
	Squares(EPart::Moves, Commands);
}

float AFightHud::PriceOf(EButton What) const
{
	if (!Rules->Engaged() || Rules->IsSilent() || What == EButton::None) return 0;
	if (What == Leader->Placing) What = What == EButton::Gather ? EButton::Stack : What; // the click that is still to come
	else What = Leader->Means(What);
	if (What == EButton::Kick && Rules->CanStop()) return Rules->Price(EOrder::Interrupt) * (Leader->Selected.Num() ? FRules::OneRaider : 1);
	if (What <= EButton::Gather) return Rules->Price((ECall)((int32)What - (int32)EButton::Dodge));
	if ((int32)What >= (int32)EButton::Special) return Rules->Price(EOrder::Special) * FRules::OneRaider;
	EOrder Kind = EOrder::Move;
	switch (What)
	{
		case EButton::AllSpecials: Kind = EOrder::Special; break;
		case EButton::Save: Kind = EOrder::Save; break;
		case EButton::Raise: Kind = EOrder::Raise; break;
		default:
			if ((What > EButton::Dispel && What < EButton::Turn) || What > EButton::Hype) return 0;
			Kind = Acts[ActOf(What)].Kind;
	}
	const bool bWhole = What == EButton::Bloodlust || What == EButton::Dispel || What == EButton::Turn || What == EButton::Drag; // whoever is selected
	const int32 Asked = What == EButton::Taunt ? 1 : bWhole ? 0 : Leader->Selected.Num();
	return Rules->Price(Kind) * (Asked ? FMath::Min(1.f, Asked * FRules::OneRaider) : 1);
}

void AFightHud::DrawRage()
{
	const FVector2D By = ShiftOf(EPart::Calls);
	constexpr float W = 414, H = 12;
	const float X = Across / 2 - W / 2 + By.X, Y = 846 + By.Y, Rage = Rules->State.Rage, Notch = X + W * FRules::HotFrom;
	const FLinearColor Warm = Brass, Hot = Danger;
	const bool bSilent = Rules->IsSilent(), bHot = Rage >= FRules::HotFrom;
	const float Beat = 0.5f + 0.5f * FMath::Sin(Clock * (bSilent ? 14 : 8)), Adds = PriceOf(Leader->Placing != EButton::None ? Leader->Placing : Under(Leader->Mouse));
	Fill(X - 2, Y - 2, W + 4, H + 4, Faded(Night, 0.88f));
	Fill(Notch, Y, X + W - Notch, H, Faded(Hot, 0.16f)); // where it gets hot
	constexpr int32 Parts = 46;
	const float Part = W / Parts;
	for (int32 i = 0; i < Parts && i < Rage * Parts; i++)
	{
		const float From = X + i * Part, Long = FMath::Min(Part, X + W * Rage - From);
		Fill(From, Y, Long, H, FMath::Lerp(FMath::Lerp(Warm, Hot, (i + 0.5f) / Parts), FLinearColor::White, bHot ? 0.18f * Beat : 0));
	}
	if (Adds > 0)
	{
		const float To = FMath::Min(1.f, Rage + Adds);
		const bool bFull = Rage + Adds >= 1;
		Fill(X + W * Rage, Y, W * (To - Rage), H, bFull ? Faded(Hot, 0.45f + 0.4f * Beat) : Faded(FLinearColor::White, 0.42f));
		Fill(X + W * To - 1, Y - 3, 2, H + 6, bFull ? Hot : FLinearColor::White);
	}
	Frame(X - 2, Y - 2, W + 4, H + 4, 1, bSilent || bHot ? FMath::Lerp(Bronze, Hot, 0.5f + 0.5f * Beat) : Bronze);
	Fill(Notch - 1, Y - 2, 2, H + 4, Brass);
	Diamond(Notch, Y - 3, 5, bHot ? Hot : Brass);
	Symbol(bSilent ? TEXT("key/hush") : TEXT("key/rage"), X - 20, Y + H / 2, 30, bSilent || bHot ? FMath::Lerp(Hot, FLinearColor::White, 0.3f * Beat) : FMath::Lerp(Grey, Warm, Rage / FRules::HotFrom));
	if (Rules->State.CoLeaderRage > 0.01f) // whoever leads next to the player has a head of their own
	{
		const float Theirs = Rules->State.CoLeaderRage;
		Fill(X, Y + H + 4, W, 4, Faded(Night, 0.88f));
		Fill(X, Y + H + 4, W * Theirs, 4, FMath::Lerp(Bronze, Hot, Rules->State.CoLeaderRage >= FRules::HotFrom ? Theirs : 0));
	}
	if (!bSilent) return;
	// nobody hears the player: the place of the calls says so, and for how long
	const float Left = Rules->State.SilentUntil - Rules->State.Time;
	Head(FString::Printf(TEXT("%.0f"), FMath::CeilToFloat(Left)), X + W + 12, Y - 4, 28, FLinearColor::White, 0, false);
}

const AFightHud::FFall* AFightHud::LastFall(int32 Who) const
{
	for (int32 i = Falls.Num() - 1; i >= 0; i--) if (Falls[i].Who == Who) return &Falls[i];
	return nullptr;
}

float AFightHud::DrawFall(const FFall& Fall, float X, float Y, float W, int32 Most)
{
	// who fell when, and what hit them last
	const RfUnit* Who = Rules->Units.FindByPredicate([&](const RfUnit& U) { return U.Id == Fall.Who; });
	if (!Who) return Y;
	const int32 Rows = FMath::Min(Most, Fall.Hits.Num());
	const float H = 34 + Rows * 24 + (Rows ? 6 : 0);
	const FLinearColor Class = ClassColour(FRules::Text(Who->Kind));
	Fill(X, Y, W, H, Faded(Night, 0.93f));
	Fill(X, Y, 3, H, Class);
	Symbol(TEXT("key/dead"), X + 20, Y + 17, 20, Hurt);
	const int32 At = FMath::Max(0, FMath::FloorToInt(Fall.At - FMath::Max(0.f, Rules->State.PulledAt)));
	Say(FRules::Text(Who->Name), X + 38, Y + 6, 13, FMath::Lerp(Class, FLinearColor::White, 0.3f));
	Say(FString::Printf(TEXT("%d:%02d"), At / 60, At % 60), X + W - 12, Y + 7, 12, White, 1);
	for (int32 i = 0; i < Rows; i++)
	{
		const RfHit& Hit = Fall.Hits[Fall.Hits.Num() - Rows + i];
		const float Line = Y + 34 + i * 24, Most1 = FMath::Max(1.f, Who->MaxHp), Left = FMath::Clamp(Hit.HpAfter / Most1, 0.f, 1.f), Part = FMath::Min(1 - Left, Hit.Amount / Most1);
		const bool bLast = i == Rows - 1;
		// what they had left, and what this took
		Fill(X + 12, Line, (W - 24) * Left, 22, FLinearColor(Class.R * 0.2f, Class.G * 0.2f, Class.B * 0.2f, 0.9f));
		Fill(X + 12 + (W - 24) * Left, Line, (W - 24) * Part, 22, Faded(Hurt, bLast ? 0.7f : 0.45f));
		const FString What = FRules::Text(Hit.What);
		Symbol(What, X + 26, Line + 11, 17, FLinearColor::White, FString::Printf(TEXT("school/%d"), Hit.School));
		FString First, Second;
		Halves(FRules::Text(Hit.Source), First, Second);
		if (Hit.Source == Who->Name) First = FString();
		Say(What, X + 42, Line + 2, Fit(What, 11, W - 190), bLast ? FLinearColor::White : White);
		Say(First, X + W - 66, Line + 3, 10, Grey, 1, false);
		Say(FString::Printf(TEXT("%.0f"), Hit.Amount), X + W - 16, Line + 2, 12, FLinearColor::White, 1);
	}
	return Y + H + 8;
}

int32 AFightHud::Roll(float X, float Y, float W, int32 Rows, int32 All)
{
	const int32 Most = FMath::Max(0, All - Rows);
	if (Most)
	{
		const float Tall = Rows * 23 - 2;
		Rolls = FBox2D(FVector2D(X, Y - 27) * Unit, FVector2D(X + W + 8, Y + Tall) * Unit);
		if (Rolls.IsInside(Leader->Mouse) && !Leader->bOptions) MeterFrom += (Leader->WasInputKeyJustPressed(EKeys::MouseScrollDown) ? 1 : 0) - (Leader->WasInputKeyJustPressed(EKeys::MouseScrollUp) ? 1 : 0);
		MeterFrom = FMath::Clamp(MeterFrom, 0, Most);
		Fill(X + W + 2, Y, 3, Tall, Faded(Night, 0.84f));
		Fill(X + W + 2, Y + Tall * MeterFrom / All, 3, Tall * Rows / All, Brass);
	}
	else MeterFrom = 0;
	return MeterFrom;
}

void AFightHud::DrawDeaths(float X, float Y, float W, int32 Rows)
{
	const int32 From = Roll(X, Y, W, Rows, Falls.Num());
	const FFall* Over = nullptr;
	float OverAt = 0;
	for (int32 i = From; i < FMath::Min(From + Rows, Falls.Num()); i++)
	{
		const FFall& Fall = Falls[Falls.Num() - 1 - i];
		const RfUnit* Who = Rules->Units.FindByPredicate([&](const RfUnit& U) { return U.Id == Fall.Who; });
		if (!Who) continue;
		const float Top = Y + (i - From) * 23;
		const FLinearColor Class = ClassColour(FRules::Text(Who->Kind));
		const FString Name = FRules::Text(Who->Name);
		const int32 At = FMath::Max(0, FMath::FloorToInt(Fall.At - FMath::Max(0.f, Rules->State.PulledAt)));
		const bool bOver = FBox2D(FVector2D(X, Top) * Unit, FVector2D(X + W, Top + 23) * Unit).IsInside(Leader->Mouse);
		if (bOver) { Over = &Fall; OverAt = Top; }
		Fill(X, Top, W, 21, Faded(Night, 0.84f));
		Fill(X, Top, W, 21, Dulled(Class, bOver ? 0.95f : 0.6f));
		Say(FString::Printf(TEXT("%d:%02d"), At / 60, At % 60), X + 8, Top + 1, 11, White);
		Say(Name, X + 48, Top + 1, Fit(Name, 11, 92), FLinearColor::White);
		if (Fall.Hits.IsEmpty()) continue;
		const RfHit& Hit = Fall.Hits.Last();
		const FString What = FRules::Text(Hit.What);
		Symbol(What, X + 154, Top + 10, 16, FLinearColor::White, FString::Printf(TEXT("school/%d"), Hit.School));
		Say(What, X + 168, Top + 1, Fit(What, 11, W - 228), White);
		Say(FString::Printf(TEXT("%.0f"), Hit.Amount), X + W - 8, Top + 1, 11, Worse, 1);
	}
	if (Falls.IsEmpty())
	{
		Fill(X, Y, W, 21, Faded(Night, 0.84f));
		Say(TEXT("Nobody so far"), X + 8, Y + 1, 11, Grey);
	}
	if (Over) DrawFall(*Over, X > Across / 2 ? X - 412 : X + W + 16, FMath::Min(OverAt, Rules->State.Over ? 900.f : 680.f), 400); // above the buttons
}

void AFightHud::DrawMeter(float X, float Y, float W, int32 Rows)
{
	static const TCHAR* Kinds[] = { TEXT("Damage"), TEXT("Healing"), TEXT("Taken"), TEXT("Kicks"), TEXT("Deaths") };
	constexpr int32 Many = UE_ARRAY_COUNT(Kinds);
	float Along = X, Air = W - (Many - 1) * 3;
	for (const TCHAR* Kind : Kinds) Air -= Wide(Kind, 11);
	Air = FMath::Clamp(Air / Many, 6.f, 22.f); // so that all of them fit side by side
	for (int32 i = 0; i < Many; i++)
	{
		const EButton What = (EButton)((int32)EButton::Meter + i);
		const float Long = Wide(Kinds[i], 11) + Air;
		const FBox2D Where(FVector2D(Along, Y) * Unit, FVector2D(Along + Long, Y + 24) * Unit);
		const bool bOn = i == Meter, bOver = Where.IsInside(Leader->Mouse);
		Fill(Along, Y, Long, 24, Faded(Night, 0.84f));
		Say(Kinds[i], Along + Long / 2, Y + 3, 11, bOn ? Glint : bOver ? FLinearColor::White : Grey, 0.5f);
		if (bOn) Fill(Along + Air / 2, Y + 22, Long - Air, 2, Brass);
		Places.Insert({ Where, What }, 0);
		Along += Long + 3;
	}
	if (Meter < 0) return;
	if (Meter == 4) { DrawDeaths(X, Y + 27, W, Rows); return; }
	// Keep scrolling and hover live between snapshots. Never hold pointers into Units.
	auto& List = MeterRows;
	const float Now = Rules->State.Time;
	if (MeterKind != Meter || Now < MeterTime || Now - MeterTime >= 0.15f || bFinalMeter != !!Rules->State.Over)
	{
		MeterKind = Meter;
		MeterTime = Now;
		bFinalMeter = !!Rules->State.Over;
		TArray<RfMeter> Counted = Rules->Meters();
		for (RfMeter& One : Counted) One.Avoidable = FMath::Min(One.Avoidable, One.Taken); // the last blow can be larger than what was left
		List.Reset();
		float All = 0;
		for (int32 i = 0; i < Director->RaidSize() && i < Rules->Units.Num(); i++)
		{
			const RfUnit& Who = Rules->Units[i];
			const RfMeter* Of = Counted.FindByPredicate([&](const RfMeter& One) { return One.Unit == Who.Id; });
			if (!Of) continue;
			const float Much = Meter == 0 ? Of->Damage : Meter == 1 ? Of->Healing : Meter == 2 ? Of->Taken : Of->Kicks + Of->Dispels;
			if (Much < 0.5f) continue;
			List.Add({ Who.Id, Much, *Of, FRules::Text(Who.Name), {}, {}, {}, ClassColour(FRules::Text(Who.Kind)) });
			All += Much;
		}
		List.Sort([](const FMeterRow& A, const FMeterRow& B) { return A.Much > B.Much; });
		const float Seconds = FMath::Max(1.f, Rules->Clock());
		for (FMeterRow& Row : List)
		{
			Row.Amount = FString::FormatAsNumber(FMath::RoundToInt(Row.Much));
			Row.Rate = Meter < 2 ? FString::Printf(TEXT("%.1f"), Row.Much / Seconds) : FString::FormatAsNumber(FMath::RoundToInt(Row.Of.Avoidable));
			Row.Share = FString::Printf(TEXT("%.0f%%"), 100 * Row.Much / FMath::Max(1.f, All));
		}
	}
	const int32 From = Roll(X, Y + 27, W, Rows, List.Num());
	const RfUnit* Asked = nullptr;
	float AskedAt = 0;
	for (int32 i = From; i < FMath::Min(From + Rows, List.Num()); i++)
	{
		const FMeterRow& Row = List[i];
		const float Top = Y + 27 + (i - From) * 23;
		const bool bOver = Meter < 3 && Over(X, Top, W, 23);
		if (bOver) { Asked = Rules->Units.FindByPredicate([&](const RfUnit& U) { return U.Id == Row.Unit; }); AskedAt = Top; }
		const FLinearColor Class = Row.Colour;
		Fill(X, Top, W, 21, Faded(Night, 0.84f));
		Fill(X, Top, W * Row.Much / List[0].Much, 21, Dulled(Class));
		Say(FString::FromInt(i + 1), X + 8, Top + 2, 10, White);
		Say(Row.Name, X + 26, Top + 1, Fit(Row.Name, 11, W - 190), FLinearColor::White);
		if (Meter == 3)
		{
			// kicks, then dispels
			Symbol(TEXT("order/6"), X + W - 104, Top + 10, 15, Faded(White, Row.Of.Kicks ? 1 : 0.3f));
			Say(FString::FromInt(Row.Of.Kicks), X + W - 90, Top + 1, 11, Row.Of.Kicks ? FLinearColor::White : Grey);
			Symbol(TEXT("order/26"), X + W - 48, Top + 10, 15, Faded(White, Row.Of.Dispels ? 1 : 0.3f));
			Say(FString::FromInt(Row.Of.Dispels), X + W - 34, Top + 1, 11, Row.Of.Dispels ? FLinearColor::White : Grey);
			continue;
		}
		Say(Row.Amount, X + W - 98, Top + 1, 11, White, 1);
		if (Meter < 2) Say(Row.Rate, X + W - 52, Top + 1, 11, FLinearColor::White, 1);
		else // what nobody had to stand in
		{
			Fill(X, Top + 18, W * Row.Of.Avoidable / List[0].Much, 3, Hurt);
			if (Row.Of.Avoidable >= 0.5f) Say(Row.Rate, X + W - 52, Top + 1, 11, Worse, 1);
		}
		Say(Row.Share, X + W - 8, Top + 1, 11, White, 1);
		if (bOver) Frame(X, Top, W, 21, 1, Glint);
	}
	if (Asked) DrawWork(*Asked, X > Across / 2 ? X - 392 : X + W + 16, AskedAt, 380);
}

void AFightHud::DrawSpecials()
{
	const int32 Raid = FMath::Min(Director->RaidSize(), 20);
	const bool bTwo = Raid > 5;
	const int32 Tall = bTwo ? FMath::DivideAndRoundUp(Raid, 2) : 5;
	constexpr float Full = 350, Gap = 3;
	const FVector2D By = ShiftOf(EPart::Specials);
	const float H = bTwo ? 30 : 34, W = bTwo ? (Full - Gap) / 2 : Full, Left = Across - Full - 8 + By.X, Top = (Raid > 10 ? 518 : 562) + By.Y, Now = Rules->State.Time;
	int32 Saving = 0, Alive = 0;
	for (int32 i = 0; i < Raid; i++) if (Rules->Units[i].Alive) { Alive++; Saving += Rules->Units[i].Saves; }
	Tab(EButton::AllSpecials, Left, Top - 34, 100, KeyFor(EButton::AllSpecials) + TEXT("  All now"), false);
	Tab(EButton::Save, Left + 106, Top - 34, 118, KeyFor(EButton::Save) + TEXT("  Save them"), Alive && Saving * 2 >= Alive);
	Tab(EButton::Raise, Left + 230, Top - 34, 120, Rules->State.Raises > 0 ? FString::Printf(TEXT("%ls  Raise (%d)"), *KeyFor(EButton::Raise), Rules->State.Raises) : FString::Printf(TEXT("Raise in %.0f"), Rules->State.RaiseAt - Now), false);
	const int32 Size = SpecialSize;
	for (int32 i = 0; i < Raid; i++)
	{
		const RfUnit& Who = Rules->Units[i];
		if (!Who.Special) continue;
		const EButton What = (EButton)((int32)EButton::Special + i);
		const float X = Left + (i / Tall) * (W + Gap), Y = Top + (i % Tall) * (H + Gap), Wait = Who.SpecialAt - Now;
		const FBox2D Where(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + H) * Unit);
		const bool bOver = Where.IsInside(Leader->Mouse), bReady = Who.Alive && Wait <= 0 && !Rules->IsSilent();
		const FLinearColor Class = RaidLabels[i].Colour;
		const bool bWaits = Who.Alive && Wait > 0;
		Slant(X, Y, W, H, Faded(Night, 0.84f));
		if (bWaits) Slant(X, Y, W * (1 - FMath::Clamp(Wait / FMath::Max(1.f, Who.SpecialCool), 0.f, 1.f)), H, Faded(Class, 0.14f));
		else if (bReady) Slant(X, Y, W, H, Faded(Class, bOver ? 0.45f : 0.26f));
		if (const float Flash = Flashes.FindRef((int32)What); Flash > 0) Slant(X, Y, W, H, Faded(FLinearColor::White, 0.5f * Flash));
		Fill(X, Y, 3, H, Who.Alive ? Class : Grey);
		const FString& Special = RaidLabels[i].Special;
		Tile(Special, X + 21, Y + H / 2, FMath::Min(28.f, H - 6), Faded(Bronze, 0.6f), bReady ? 1 : 0.5f);
		Say(Special, X + 42, Y + 1, Size, bReady ? FLinearColor::White : Grey);
		Say(RaidLabels[i].Name, X + 42, Y + H - 16, 9, Who.Alive ? FMath::Lerp(Class, White, 0.35f) : Grey, 0, false);
		if (bWaits) Head(FString::Printf(TEXT("%.0f"), FMath::CeilToFloat(Wait)), X + W - 14, Y + H / 2 - 8, 22, White, 1, false);
		else if (Who.Alive && Who.Saves) Diamond(X + W - 24, Y + H / 2, 7, Glint); // kept for later
		Places.Add({ Where, What });
	}
}

void AFightHud::DrawChoice()
{
	const FChoice& Choice = Rules->Choice;
	const int32 Options = Choice.Options.Num();
	if (!Options || Rules->State.Over) return;
	// in the place of the buttons, so nothing of the fight is covered
	const float In = FMath::Clamp((1 - Leader->Thinking) * 25, 0.f, 1.f), Left = Leader->Thinking;
	constexpr float W = 252, H = 116, Gap = 10, Pad = 16;
	const FVector2D By = ShiftOf(EPart::Decision);
	const float All = Options * (W + Gap) - Gap, X = (Across - All) / 2 + By.X, Y = 918 + By.Y + 16 * (1 - In);
	Fill(X - Pad, Y - 46, All + 2 * Pad, H + 46 + Pad, Faded(Night, 0.93f * In));
	Frame(X - Pad, Y - 46, All + 2 * Pad, H + 46 + Pad, 1, Faded(Bronze, In));
	Fill(X - Pad, Y - 46, (All + 2 * Pad) * Left, 3, Faded(FMath::Lerp(Hurt, Glint, FMath::Min(1.f, Left * 1.6f)), In)); // the time to think
	Head(Choice.Title, X + 2, Y - 28, 22, Faded(FLinearColor::White, In));
	Head(FString::Printf(TEXT("%.0f"), FMath::CeilToFloat(Left * 10)), X + All - 2, Y - 29, 24, Faded(Glint, In), 1, false);
	TArray<FPlace> Cards;
	Cards.Add({ FBox2D(FVector2D(X - Pad, Y - 46) * Unit, FVector2D(X + All + Pad, Y + H + Pad) * Unit), EButton::Covered }); // nothing behind it
	for (int32 i = 0; i < Options; i++)
	{
		const float CX = X + i * (W + Gap);
		const FBox2D Where(FVector2D(CX, Y) * Unit, FVector2D(CX + W, Y + H) * Unit);
		const bool bOver = Where.IsInside(Leader->Mouse);
		Slab(CX, Y, W, H, 14, bOver ? ESlab::Chosen : ESlab::Button, FLinearColor::Transparent, In);
		KeyBox(CX + 12, Y + 12, FString::FromInt(i + 1), Faded(White, In));
		const FString Name = Choice.Options[i].Key;
		const float Long = HeadWide(Name, 19), Size = Long > W - 66 ? 19 * (W - 66) / Long : 19;
		Head(Name, CX + 46, Y + 24 - Size * 0.35f, Size, Faded(FLinearColor::White, In));
		Tell(Choice.Options[i].Value, CX + 14, Y + 46, W - 26, 11, Faded(White, In));
		Cards.Insert({ Where, (EButton)((int32)EButton::Option + i) }, 0);
	}
	Places.Insert(Cards, 0);
}

void AFightHud::DrawCard()
{
	if (!Leader->Card) return;
	const FLessonCard& Lesson = *Leader->Card;
	if (Lesson.Shows) // what it is about stays bright
	{
		const FBox2D Part = PlaceOf(*Lesson.Shows);
		const float L = FMath::Max(4.0, Part.Min.X), T = FMath::Max(4.0, Part.Min.Y), R1 = FMath::Min<float>(Across - 4, Part.Max.X), B = FMath::Min(1076.0, Part.Max.Y);
		const FLinearColor Dark = Faded(Night, 0.35f);
		Fill(0, 0, Across, T, Dark); Fill(0, B, Across, 1080 - B, Dark);
		Fill(0, T, L, B - T, Dark); Fill(R1, T, Across - R1, B - T, Dark);
		Frame(L, T, R1 - L, B - T, 2, Glint);
	}
	const bool bOn = Lesson.Answer == EButton::Continue, bPull = Lesson.Answer == EButton::Pull;
	const int32 Call = (int32)Lesson.Answer - (int32)EButton::Dodge;
	const FString Key = bOn ? FString(TEXT("Enter")) : KeyFor(Lesson.Answer), Does = bOn ? FString(TEXT("Go on")) : bPull ? FString(TEXT("Pull")) : FString(Acts[Call].Name);
	constexpr float W = 680, R = 56;
	const float X = (Across - W) / 2 + 28, Y = 206, Beat = 0.6f + 0.4f * FMath::Sin(Clock * 7), In = X + R + 30, Room = W - R - 60;
	const TArray<FString> Lines = Broken(Lesson.Text, 15, Room);
	const float H = 132 + Lines.Num() * 25;
	Fill(X, Y, W, H, Faded(Night, 0.94f));
	Frame(X, Y, W, H, 1, Hair);
	Fill(X, Y, W, 3, Brass);
	Gem(X, Y + H / 2, R, bOn ? FString(TEXT("key/leader")) : bPull ? FString(TEXT("role/2")) : FString::Printf(TEXT("call/%d"), Call), Brass);
	Head(Lesson.Title, In, Y + 26, 28, FLinearColor::White);
	for (int32 i = 0; i < Lines.Num(); i++) Say(Lines[i], In, Y + 62 + i * 25, 15, White, 0, false);
	const float Foot = Y + H - 48, Long = KeyBox(In, Foot, Key, Faded(Glint, Beat));
	Head(Does, In + Long + 14, Foot + 3, 24, Glint);
	const float SkipX = X + W - 228;
	Press(SkipX, Foot - 6, 208, 38, TEXT("Skip tutorial tips"), Over(SkipX, Foot - 6, 208, 38));
	Places.Insert({ FBox2D(FVector2D(SkipX, Foot - 6) * Unit, FVector2D(SkipX + 208, Foot + 32) * Unit), EButton::SkipTips }, 0);
	Places.Insert({ FBox2D(FVector2D(In - 8, Foot - 8) * Unit, FVector2D(In + Long + 30 + HeadWide(Does, 24), Foot + 34) * Unit), Lesson.Answer }, 0); // or with the mouse
}

void AFightHud::DrawPull()
{
	if (Rules->State.Over) return;
	const FVector2D By = ShiftOf(EPart::Pull);
	const float Centre = Across / 2 + By.X;
	if (CountAge < 1)
	{
		// the same diamond as everything else, struck once a second
		const float Hit = FMath::Square(1 - CountAge), Lit = FMath::Min(1.f, (1 - CountAge) * 4), MX = Centre, MY = 330 + By.Y, R = 74 + 14 * Hit;
		const FLinearColor Line = Count ? Glint : Danger;
		if (Count)
		{
			Shine(MX, MY, R * 2.2f, Faded(Brass, 0.5f * Hit));
			Diamond(MX, MY, 74, Faded(Night, 0.86f * Lit));
			Diamond(MX, MY, 74, Faded(Line, Lit), 3);
			Diamond(MX, MY, 62, Faded(Bronze, 0.8f * Lit), 1);
			for (int32 i = 0; i < 3; i++) Diamond(MX + (i - 1) * 22, MY + 100, 7, i < 4 - Count ? Faded(Glint, Lit) : Faded(Night, 0.8f * Lit));
			Head(FString::FromInt(Count), MX, MY - 76 * 0.355f, 76, Faded(FLinearColor::White, Lit), 0.5f, false);
		}
		else
		{
			Shine(MX, MY, 320, Faded(Hurt, 0.7f * Lit));
			const float Long = HeadWide(TEXT("Pull"), 64) / 2;
			Head(TEXT("Pull"), MX, MY - 23, 64, Faded(FLinearColor::White, Lit), 0.5f);
			for (const float Side : { -1.f, 1.f }) { Fill(Side < 0 ? MX - Long - 150 : MX + Long + 30, MY - 1, 120, 2, Faded(Line, Lit)); Diamond(MX + Side * (Long + 30), MY, 8, Faded(Line, Lit)); }
		}
	}
	if (Rules->Engaged() || Rules->State.PullAt >= 0 || !Director->Arrived() || Leader->Card) return;
	constexpr float W = 330, H = 78, Point = 40;
	const float X = Centre - W / 2, Y = 226 + By.Y, MY = Y + H / 2, Beat = 0.6f + 0.4f * FMath::Sin(Clock * 3);
	const FBox2D Where(FVector2D(X - Point, Y) * Unit, FVector2D(X + W + Point, Y + H) * Unit);
	const bool bOver = Where.IsInside(Leader->Mouse);
	auto Plate1 = [&](float Out, const FLinearColor& Colour, float Thick, float Glow = 0) { Shape({ FVector2D(X - Out * 0.4f, Y - Out), FVector2D(X + W + Out * 0.4f, Y - Out), FVector2D(X + W + Point + Out * 1.4f, MY), FVector2D(X + W + Out * 0.4f, Y + H + Out), FVector2D(X - Out * 0.4f, Y + H + Out), FVector2D(X - Point - Out * 1.4f, MY) }, Colour, Thick, Glow); };
	Plate1(7, Faded(bOver ? Glint : Hurt, bOver ? 0.7f : 0.55f * Beat), 0, 34);
	Plate1(7, Faded(Night, 0.92f), 0);
	Plate1(0, Dulled(Foe, 1), 0);
	if (bOver) Plate1(0, Faded(Danger, 0.3f), 0);
	Shine(Centre, MY, 130, Faded(Danger, bOver ? 0.5f : 0.3f * Beat));
	Plate1(7, bOver ? Glint : Brass, 2);
	Plate1(0, Faded(Bronze, 0.9f), 1);
	for (const float Side : { -1.f, 1.f }) { const float PX = Centre + Side * (W / 2 + Point + 10); Diamond(PX, MY, 10, Night); Diamond(PX, MY, 10, bOver ? Glint : Brass, 2); }
	Head(TEXT("Pull"), Centre, MY - 15, 42, FLinearColor::White, 0.5f);
	const FString Key = KeyFor(EButton::Pull);
	KeyBox(Centre - FMath::Max(24.f, Wide(Key, 10) + 14) / 2, Y + H + 14, Key, White);
	Places.Insert({ Where, EButton::Pull }, 0);
	if (!Director->HasPlaced()) return;
	// they went where they stood the last time, and this sends them back to the usual spots
	constexpr float BW = 190, BH = 38;
	const float BX = Centre - BW / 2, BY = Y + H + 50;
	const FBox2D Back(FVector2D(BX, BY) * Unit, FVector2D(BX + BW, BY + BH) * Unit);
	Press(BX, BY, BW, BH, TEXT("Usual spots"), Back.IsInside(Leader->Mouse));
	Places.Insert({ Back, EButton::Home }, 0);
}

void AFightHud::DrawOverHeads()
{
	// whoever is picked first, then everybody whose name still finds room
	TArray<FBox2D> Named; // not behind the lists
	for (const EPart One : { EPart::Raid, EPart::Coming, EPart::Lust, EPart::Specials, EPart::Meter }) if (IsThere(One)) Named.Add(PlaceOf(One));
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
			const bool bAdd = U.Role == RoleAdd, bLate = U.Role < RoleBoss && U.Missing, bPicked = U.Role < RoleBoss && (bLate || Leader->Selected.Contains(U.Id) || Leader->Hovered == U.Id);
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
			Say(Name, At.X, At.Y - 20, 10, Faded(bAdd ? Worse : FMath::Lerp(ClassColour(FRules::Text(U.Kind)), FLinearColor::White, 0.25f), Pass ? 0.85f : 1), 0.5f);
			auto Little = [&](float Down, float H, float Part1, const FLinearColor& Colour) { Fill(At.X - 31, At.Y + Down - 1, 62, H + 2, Faded(Night, 0.85f)); Fill(At.X - 30, At.Y + Down, 60 * FMath::Clamp(Part1, 0.f, 1.f), H, Colour); };
			if (bLate) // not where everybody is wanted
			{
				Diamond(At.X, At.Y - 42, 17, Faded(Night, 0.9f));
				Diamond(At.X, At.Y - 42, 17, Faded(Glint, 0.45f + 0.55f * FMath::Abs(FMath::Sin(Clock * 6))), 2);
				Symbol(TEXT("call/4"), At.X, At.Y - 42, 20, FLinearColor::White);
			}
			if (bAdd || bPicked || Part < 0.9f) Little(0, bAdd ? 5 : 4, Part, bAdd ? Danger : Part < 0.35f ? Worse : Better);
			if (bAdd && U.Casting && U.CastEnd > U.CastStart) Little(9, 4, (Rules->State.Time - U.CastStart) / (U.CastEnd - U.CastStart), U.CanStop ? Stops : Hurt);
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
		Where = Where.ShiftBy(FVector2D(FMath::Min(0.0, Across - 416 - Where.Max.X), 0)); // not over the lists on the right
		for (const FBox2D& Other : Taken) if (Where.Intersect(Other)) Where = Where.ShiftBy(FVector2D(0, Other.Min.Y - Where.Max.Y - 4));
		Taken.Add(Where);
		Fill(Where.Min.X, Where.Min.Y, W, 26, Faded(Night, 0.88f * Part));
		Fill(Where.Min.X, Where.Max.Y - 2, W, 2, Faded(Brass, Part));
		Say(Bubble.Text, Where.GetCenter().X, Where.Min.Y + 4, 11, Faded(White, Part), 0.5f);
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
		if (!Who || !Above(Who, N.bLast ? 96 : 50, At)) continue;
		if (!N.bLast)
		{
			Diamond(At.X, At.Y, 17, Faded(Night, 0.9f));
			Diamond(At.X, At.Y, 17, Stops, 2);
			Say(FString::FromInt(N.Number), At.X, At.Y - 12, 14, FLinearColor::White, 0.5f);
			continue;
		}
		// a mark that burns down: the ring is the time left, and it gets restless when the call is due
		const float Left = N.At - Now, Beat = Left < 2.5f ? 0.5f + 0.5f * FMath::Sin(Clock * 14) : 0;
		constexpr float R = 38;
		const FLinearColor Hot = FMath::Lerp(Danger, Glint, Beat);
		Shine(At.X, At.Y, R * 2, Faded(Danger, 0.45f + 0.35f * Beat));
		Diamond(At.X, At.Y, R + 6, Faded(Night, 0.94f));
		Shine(At.X, At.Y, R * 0.95f, Faded(Foe, 0.9f));
		Symbol(TEXT("key/dead"), At.X, At.Y, R * 1.1f, Faded(Worse, 0.22f));
		Diamond(At.X, At.Y, R + 6, Hot, 2.5f);
		Diamond(At.X, At.Y, R - 2, Faded(Hot, 0.45f), 1);
		for (const FVector2D& Way : { FVector2D(0, -1), FVector2D(1, 0), FVector2D(-1, 0) }) { const FVector2D On = At + Way * (R + 6); Diamond(On.X, On.Y, 6, Night); Diamond(On.X, On.Y, 6, Hot, 1.5f); } // four claws, one points down
		Shape({ FVector2D(At.X - 9, At.Y + R + 1), FVector2D(At.X + 9, At.Y + R + 1), FVector2D(At.X, At.Y + R + 17) }, Hot);
		Head(FString::Printf(TEXT("%.1f"), Left), At.X, At.Y - 28 * 0.355f, 28, FLinearColor::White, 0.5f, false);
	}
}

void AFightHud::DrawNews()
{
	const FVector2D Loud = ShiftOf(EPart::Shout), By = ShiftOf(EPart::News);
	const float Centre = Across / 2 + Loud.X;
	if (Hush > 0) { Fade(0, 0, Across, 220, Faded(Foe, 0.7f * Hush), true); Fade(0, 860, Across, 220, Faded(Foe, 0.7f * Hush)); }
	const float Big = FMath::Min(46.f, 46 * 740 / FMath::Max(1.f, HeadWide(Shout.Text, 46))); // a long one gets smaller, or it runs into the timers
	if (Shout.Age < 1.8f) Head(Shout.Text, Centre, 206 + Loud.Y - 12 * FMath::Clamp(Shout.Age, 0.f, 1.f), Big, Faded(FMath::Lerp(Shout.Colour, FLinearColor::White, 0.25f), (1.8f - Shout.Age) * 3), 0.5f);
	if (Verdict.Age < 1.8f) Say(Verdict.Text, Centre, 262 + Loud.Y, 14, Faded(Verdict.Colour, (1.8f - Verdict.Age) * 3), 0.5f);
	if (OtherShout.Age < 2.4f) Head(OtherShout.Text, Centre, 300 + Loud.Y, 20, Faded(FMath::Lerp(OtherShout.Colour, FLinearColor::White, 0.35f), (2.4f - OtherShout.Age) * 3), 0.5f);
	float Y = 878 + By.Y;
	for (int32 i = News.Num() - 1; i >= 0; i--, Y -= 22) Say(News[i].Text, 30 + By.X, Y, 12, Faded(News[i].Colour, 7 - News[i].Age));
}
