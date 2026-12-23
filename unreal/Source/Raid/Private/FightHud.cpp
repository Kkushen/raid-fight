#include "FightHud.h"

#include "CanvasItem.h"
#include "Engine/Canvas.h"
#include "Engine/World.h"
#include "FightDirector.h"
#include "GameFramework/WorldSettings.h"
#include "Misc/App.h"
#include "Materials/MaterialInstanceDynamic.h"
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
	UMaterialInterface* Paint = LoadObject<UMaterialInterface>(nullptr, TEXT("/Game/Raid/M_Icon.M_Icon"));
	for (int32 i = 0; Paint && i < 27; i++)
	{
		UMaterialInstanceDynamic* Icon = UMaterialInstanceDynamic::Create(Paint, this);
		Icon->SetScalarParameterValue(TEXT("Icon"), i);
		Icons.Add(i, Icon);
	}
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
			Bubbles.RemoveAll([&](const FBubble& B) { return B.Who == Event.Source; });
			if (Bubbles.Num() >= 4) Bubbles.RemoveAt(0);
			Bubbles.Add({ Event.Source, FRules::Text(Event.Text), 0 });
			break;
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

	DrawOverHeads();
	if (Director->Arrived() && Rules->Units.IsValidIndex(Director->RaidSize())) DrawBoss(Rules->Units[Director->RaidSize()]);
	DrawRaid();
	DrawComing();
	if (Director->Arrived()) DrawButtons();
	if (Director->Arrived() && Leader->Knows(EButton::AllIn)) { DrawCommands(); DrawSpecials(); }
	DrawNews();
	DrawPull();
	DrawChoice();
	DrawCard();

	if (Leader->bBoxing)
	{
		const FVector2D A = FVector2D::Min(Leader->BoxStart, Leader->Mouse) / Unit, B = FVector2D::Max(Leader->BoxStart, Leader->Mouse) / Unit;
		if (FVector2D::Distance(A, B) > 6) { Box(A.X, A.Y, B.X - A.X, B.Y - A.Y, FLinearColor(0.2f, 0.6f, 1, 0.12f)); Outline(A.X, A.Y, B.X - A.X, B.Y - A.Y, 1.5f, FLinearColor(0.5f, 0.85f, 1, 0.9f)); }
	}
	if (Rules->State.Over)
	{
		const TArray<RfItem>& Drops = Director->Drops();
		const float Deep = Drops.IsEmpty() ? 160 : 210 + Drops.Num() * 62;
		Box(0, 288, Across, Deep, FLinearColor(0, 0, 0, Drops.IsEmpty() ? 0.5f : 0.72f));
		for (int32 i = 0; i < Drops.Num(); i++)
		{
			const RfItem& Item = Drops[i];
			constexpr float W = 560;
			const float X = (Across - W) / 2, Y = 456 + i * 62;
			const FLinearColor Colour = QualityColour(Item.Quality);
			Box(X, Y, W, 54, Ink); Box(X, Y, 4, 54, Colour); Outline(X, Y, W, 54, 1, Faded(Colour, 0.6f));
			Say(FRules::Text(Item.Name), X + 18, Y + 4, 16, Colour);
			Say(FString::Printf(TEXT("%ls, %ls"), FGuild::Slot(Item.Slot), *FGuild::Says(Item)), X + 18, Y + 29, 12, Paper, 0, false);
		}
		if (Drops.Num()) Say(TEXT("It is in the chest in the lounge. Who gets it is up to you."), Across / 2, 456 + Drops.Num() * 62 + 6, 13, Dim, 0.5f, false);
		Say(Rules->State.Won ? TEXT("Victory") : TEXT("The raid has fallen"), Across / 2, 300, 44, Rules->State.Won ? FLinearColor(1, 0.75f, 0.25f) : FLinearColor(0.8f, 0.1f, 0.05f), 0.5f);
		Say(TEXT("Enter  Pull again        Backspace  Back to the lounge"), Across / 2, 370, 15, Paper, 0.5f);
		if (Director->IsLesson()) Say(Rules->State.Won ? TEXT("Dodge, kick, brace: that is most of raid leading. The others are waiting on the war table.") : TEXT("That happens to everybody. Watch the list on the right and call a little earlier."), Across / 2, 412, 14, Gold, 0.5f);
	}
	if (Leader->bOptions) DrawOptions(Leader->Mouse);
	Rules = nullptr;
}

void AFightHud::DrawBoss(const RfUnit& Boss)
{
	constexpr float W = 620;
	const float X = (Across - W) / 2, Now = Rules->State.Time;
	Say(FRules::Text(Boss.Name), Across / 2, 26, 17, Paper, 0.5f);
	Bar(X, 60, W, 24, Boss.Hp / Boss.MaxHp, FLinearColor(0.48f, 0.035f, 0.02f));
	if (Rules->State.NextPhase > 0) Box(X + W * Rules->State.NextPhase - 1, 57, 3, 30, Gold); // where he changes
	Say(FString::Printf(TEXT("%.0f%%"), FMath::Max(0.f, Boss.Hp) / Boss.MaxHp * 100), Across / 2, 62, 12, Paper, 0.5f);
	const int32 Gone = Rules->Clock();
	Say(FString::Printf(TEXT("%d:%02d"), Gone / 60, Gone % 60), X + W + 16, 62, 12, Dim);
	for (int32 n = 0; n < Boss.Poison; n++) Box(X + n * 13, 88, 10, 5, FLinearColor(0.35f, 0.95f, 0.12f)); // venom of the rogues
	if (!Boss.Casting || Boss.CastEnd <= Boss.CastStart) return;
	const float Beat = 0.75f + 0.25f * FMath::Sin(Clock * 12);
	Bar(X + 90, 100, W - 180, 22, (Now - Boss.CastStart) / (Boss.CastEnd - Boss.CastStart), Boss.CanStop ? FLinearColor(0.12f, 0.42f, 0.85f) : FLinearColor(0.80f, 0.34f, 0.04f));
	if (Boss.CanStop) Outline(X + 86, 96, W - 172, 30, 2, Faded(Gold, Beat));
	Say(Pretty(FRules::Text(Boss.Casting)), Across / 2, 101, 12, Paper, 0.5f);
	if (Boss.CanStop) Say(TEXT("Q  Interrupt it!"), Across / 2, 130, 14, Faded(Gold, Beat), 0.5f);
}

void AFightHud::DrawRaid()
{
	// up to ten below each other, then more columns
	const int32 Raid = Director->RaidSize();
	const bool bSmall = Raid > 10;
	const float W = bSmall ? 118 : 190, H = bSmall ? 32 : 38, Gap = 7, Now = Rules->State.Time;
	const float Top = 1080 - 30 - 10 * (H + Gap);
	const RfUnit& Boss = Rules->Units[Raid];
	for (int32 i = 0; i < FMath::Min(Raid, Rules->Units.Num()); i++)
	{
		const RfUnit& Who = Rules->Units[i];
		const int32 Row = i % 10, Column = i / 10, Below = 10 - FMath::Min(10, Raid);
		const float X = 28 + Column * (W + Gap), Y = Top + (Row + Below) * (H + Gap), Part = Who.Hp / Who.MaxHp;
		const FLinearColor Class = ClassColour(FRules::Text(Who.Kind));
		Bar(X, Y, W, H, Who.Alive ? Part : 0, FLinearColor(Class.R * 0.42f, Class.G * 0.42f, Class.B * 0.42f));
		Box(X, Y, 3, H, Who.Alive ? Class : Dim);
		if (Who.Alive && Who.Shield > 0) Box(X, Y, W * FMath::Min(1.f, Who.Shield / Who.MaxHp), 4, FLinearColor(0.9f, 0.95f, 1, 0.8f));
		if (Who.Alive && Who.Stress > 0.05f) { const float Tall = H * FMath::Min(1.f, Who.Stress); Box(X + W + 1, Y + H - Tall, 3, Tall, FLinearColor(0.75f, 0.15f, 0.9f, 0.9f)); }
		if (Who.Alive && Who.Resource)
		{
			static const FLinearColor Fuels[] = { Dim, FLinearColor(0.20f, 0.50f, 1), FLinearColor(1, 0.85f, 0.20f), FLinearColor(1, 0.48f, 0.18f) }; // mana, energy, focus
			Box(X, Y + H - 4, W, 4, FLinearColor(0, 0, 0, 0.75f));
			Box(X, Y + H - 4, W * FMath::Clamp(Who.Fuel / 100, 0.f, 1.f), 4, Fuels[FMath::Clamp(Who.Resource, 0, 3)]);
		}
		if (Who.Alive) for (int32 n = 0; n < Who.MostCharges; n++) Box(X + 10 + n * 9, Y + H - 11, 7, 4, n < Who.Charges ? FLinearColor(1, 0.82f, 0.35f) : FLinearColor(0, 0, 0, 0.55f));
		if (Who.Alive && Part < 0.35f) Box(X, Y, W, H, Faded(Blood, 0.25f + 0.2f * FMath::Sin(Clock * 9)));
		Say(FRules::Text(Who.Name), X + 9, Y + (bSmall ? 6 : 8), Fit(FRules::Text(Who.Name), bSmall ? 10 : 13, W - 30), Who.Alive ? Paper : Dim);
		if (!Who.Alive) Say(Rules->State.Raises > 0 ? TEXT("raise") : TEXT("dead"), X + W - 6, Y + (bSmall ? 7 : 10), 10, Rules->State.Raises > 0 ? FLinearColor(0.4f, 1, 0.5f) : Dim, 1);
		else
		{
			if (Who.Harm > 1) Say(FString::FromInt(Who.Harm), X + W - 6, Y + 6, 11, FLinearColor(1, 0.35f, 0.9f), 1);
			// small lamps for what is ready: interrupt blue, defensive gold
			if (Who.Role != RoleHealer && Who.InterruptAt <= Now) Box(X + W - 9, Y + H - 13, 5, 5, FLinearColor(0.3f, 0.7f, 1));
			if (Who.DefensiveAt <= Now) Box(X + W - 17, Y + H - 13, 5, 5, Gold);
		}
		if (Boss.Casting && Boss.CastTarget == Who.Id) Outline(X - 3, Y - 3, W + 6, H + 6, 2, Blood);
		if (Leader->Selected.Contains(Who.Id)) Outline(X - 3, Y - 3, W + 6, H + 6, 2, FLinearColor(1, 0.95f, 0.75f));
		else if (Leader->Hovered == Who.Id) Outline(X - 3, Y - 3, W + 6, H + 6, 1, Faded(Paper, 0.6f));
		Places.Add({ FBox2D(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + H) * Unit), (EButton)((int32)EButton::Frame + i) });
	}
	if (Director->IsLesson()) return;
	const float Row = 1080 - 30 - FMath::Min(10, Raid) * (H + Gap) - 34;
	const TCHAR* Names[] = { TEXT("All"), TEXT("Tank"), TEXT("Heal"), TEXT("Melee"), TEXT("Range") };
	for (int32 i = 0; i < 5; i++) Tab((EButton)((int32)EButton::All + i), 26 + i * 56, Row, 52, Names[i], false);
}

void AFightHud::Tab(EButton What, float X, float Y, float W, const FString& Text, bool bOn)
{
	const FBox2D Where(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + 24) * Unit);
	const bool bOver = Where.IsInside(Leader->Mouse);
	const float Flash = Flashes.FindRef((int32)What);
	Box(X, Y, W, 24, FMath::Lerp(bOver ? FLinearColor(0.16f, 0.12f, 0.07f, 0.95f) : Ink, Gold, FMath::Max(Flash, bOn ? 0.35f : 0) * 0.6f));
	Outline(X, Y, W, 24, 1.5f, bOver || bOn ? Gold : Edge);
	const int32 Size = Fit(Text, 10, W - 6);
	Say(Text, X + W / 2, Y + 12 - Size * 0.85f, Size, Paper, 0.5f);
	Places.Add({ Where, What });
}

void AFightHud::DrawComing()
{
	constexpr float W = 290, H = 38;
	const float X = Across - W - 30, Now = Rules->State.Time;
	float Y = 190;
	if (Rules->Coming.IsEmpty() || Rules->State.Over) return;
	Say(TEXT("Coming up"), X - 44, Y - 38, 15, Paper);
	int32 Listed = 0;
	for (const FComing& Next : Rules->Coming)
	{
		const float In = Next.At - Now;
		if (In < -0.5f || In > 30 || ++Listed > 5) continue;
		const auto& Call = Calls[(int32)Next.Call];
		const bool bWindow = In >= 2 && In <= 8, bSoon = In < 2;
		const FLinearColor School = AFightDirector::ColourOf(Next.School);
		if (UMaterialInstanceDynamic* Icon = Icons.FindRef((int32)Next.Call))
		{
			FCanvasTileItem Item(Snap(X - 47, Y - 2), Icon->GetRenderProxy(), Snap(H + 4, H + 4));
			Canvas->DrawItem(Item);
		}
		Bar(X, Y, W, H, 1 - In / 20, FLinearColor(School.R * 0.55f, School.G * 0.55f, School.B * 0.55f));
		// the part of the bar in which a call works best
		Box(X + W * (1 - 8 / 20.f), Y + H - 5, W * 6 / 20, 3, Faded(Gold, bWindow ? 1 : 0.45f));
		if (bWindow || bSoon) Outline(X - 4, Y - 4, W + 8, H + 8, 2, bSoon ? Blood : Faded(Gold, 0.7f + 0.3f * FMath::Sin(Clock * 8)));
		Say(Next.Name, X + 10, Y + 7, Fit(Next.Name, 13, W - 140), Paper);
		Say(In < 10 ? FString::Printf(TEXT("%.1f"), FMath::Max(0.f, In)) : FString::Printf(TEXT("%.0f"), In), X + W - 10, Y + 5, 15, bSoon ? FLinearColor(1, 0.4f, 0.25f) : Paper, 1);
		if (bWindow && Rules->CallAt[(int32)Next.Call] <= Now) Say(FString::Printf(TEXT("press %ls"), Call.Key), X + W - 58, Y + 9, 11, Gold, 1);
		Y += H + 14;
	}
}

void AFightHud::Button(EButton What, int32 Icon, float X, float Y, float Size, const TCHAR* Key, const TCHAR* Name, const FLinearColor& Colour, float Cool, float Lit, float Left)
{
	X = FMath::RoundToFloat(X);
	const FBox2D Where(Snap(X, Y), Snap(X + Size, Y + Size));
	const bool bOver = Where.IsInside(Leader->Mouse);
	Box(X - 3, Y - 3, Size + 6, Size + 6, FLinearColor(0, 0, 0, 0.55f));
	if (UMaterialInstanceDynamic* Paint = Icons.FindRef(Icon))
	{
		Paint->SetVectorParameterValue(TEXT("Colour"), Colour);
		Paint->SetScalarParameterValue(TEXT("Cool"), FMath::Clamp(Cool, 0.f, 1.f));
		Paint->SetScalarParameterValue(TEXT("Lit"), FMath::Max(Lit, bOver ? 0.45f : 0));
		Paint->SetScalarParameterValue(TEXT("Pressed"), Flashes.FindRef((int32)What));
		FCanvasTileItem Item(Where.Min, Paint->GetRenderProxy(), Where.GetSize());
		Canvas->DrawItem(Item);
	}
	if (Lit > 0) Outline(X - 5, Y - 5, Size + 10, Size + 10, 3, Faded(Gold, Lit));
	if (Left > 0.05f) Say(FString::Printf(TEXT("%.0f"), FMath::CeilToFloat(Left)), X + Size / 2, Y + Size / 2 - 14, 17, Paper, 0.5f);
	Box(X + 3, Y + 3, 20, 20, FLinearColor(0, 0, 0, 0.8f));
	Say(Key, X + 13, Y + 4, 11, Gold, 0.5f);
	Say(Name, X + Size / 2, Y + Size + 4, Fit(Name, 11, Size + 11), bOver ? Gold : Paper, 0.5f);
	Places.Add({ Where, What });
}

void AFightHud::DrawButtons()
{
	const float Now = Rules->State.Time, Middle = Across / 2 + 20;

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

	const FString Whom = Leader->Selected.IsEmpty() ? FString(TEXT("Orders go to the whole raid")) : Leader->Selected.Num() == 1 ? TEXT("Orders go to ") + FRules::Text(Leader->Selected[0] ? Rules->Units.FindByPredicate([&](const RfUnit& U) { return U.Id == Leader->Selected[0]; })->Name : 0) : FString::Printf(TEXT("Orders go to %d raiders"), Leader->Selected.Num());
	if (!Director->IsLesson() || Leader->Selected.Num()) Say(Whom, Middle, 822, 12, Leader->Selected.IsEmpty() ? Dim : Paper, 0.5f);
	Tab(EButton::Options, Across - 344, 1034, 98, TEXT("O  Settings"), false);
	Tab(EButton::Pause, Across - 240, 1034, 108, TEXT("Space  Pause"), Leader->IsPaused());
	if (!Director->IsLesson()) Tab(EButton::Lead, Across - 126, 1034, 100, TEXT("L  Autopilot"), Director->bLead);
	if (Leader->IsPaused() && !Leader->bOptions) { Say(TEXT("Paused"), Across / 2, 250, 26, Paper, 0.5f); Say(TEXT("You can still give orders and calls"), Across / 2, 290, 13, Paper, 0.5f); }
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
	const float Right = Across - 660;
	for (const auto& One : All)
	{
		static const float Lasts[] = { 45, 35, 40, 25, 40 };
		const float Wait = Rules->OrderAt[(int32)One.Kind] - Rules->State.Time;
		const float X = One.X < 10 ? Left + One.X * Step : Right + (One.X - 10) * Step, Y = One.Y > 0 ? 984 : 900;
		Button(One.What, 12 + ((int32)One.What - (int32)EButton::Turn), X, Y, Size, One.Key, One.Name, One.Colour, One.Kind >= EOrder::Burn ? Wait / Lasts[(int32)One.Kind - (int32)EOrder::Burn] : 0, 0, Wait);
	}
	DrawRage(Left, 918, 4 * Step + Size);
}

void AFightHud::DrawRage(float X, float Y, float W)
{
	const float Rage = Rules->State.Rage;
	RageBar = FBox2D(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + 20) * Unit);
	Places.Add({ FBox2D(FVector2D(X - 6, Y - 8) * Unit, FVector2D(X + W + 6, Y + 28) * Unit), EButton::Rage });
	Box(X - 2, Y - 2, W + 4, 24, Edge);
	Box(X - 1, Y - 1, W + 2, 22, FLinearColor(Ink.R, Ink.G, Ink.B, 1));
	constexpr int32 Parts = 20;
	for (int32 i = 0; i < Parts; i++)
	{
		const float At = (i + 0.5f) / Parts, Part = W / Parts;
		const FLinearColor Colour = FMath::Lerp(FLinearColor(0.85f, 0.55f, 0.12f), FLinearColor(1, 0.03f, 0.01f), At) * (At < Rage ? 0.85f + 0.15f * FMath::Sin(Clock * (4 + 8 * Rage) + i) * Rage : 0.12f);
		Box(X + i * Part + 1, Y, Part - 2, 20, FLinearColor(Colour.R, Colour.G, Colour.B, 1));
	}
	Box(X + W * Rage - 2, Y - 6, 5, 32, Paper);
	Say(TEXT("Rage"), X, Y - 29, 12, Paper);
	const TCHAR* Mood = Rage < 0.2f ? TEXT("They use their own heads") : Rage < 0.45f ? TEXT("Friendly reminders") : Rage < 0.65f ? TEXT("Firm") : Rage < 0.85f ? TEXT("Shouting") : TEXT("To the letter, or else");
	Say(Mood, X + W, Y - 28, 11, FMath::Lerp(Dim, FLinearColor(1, 0.25f, 0.1f), Rage), 1);
}

void AFightHud::DrawSpecials()
{
	const int32 Raid = FMath::Min(Director->RaidSize(), 20);
	const bool bTwo = Raid > 10;
	constexpr float Full = 350, H = 36, Gap = 4;
	const float W = bTwo ? (Full - Gap) / 2 : Full, Left = Across - Full - 26, Top = 480, Now = Rules->State.Time;
	int32 Saving = 0, Alive = 0;
	for (int32 i = 0; i < Raid; i++) if (Rules->Units[i].Alive) { Alive++; Saving += Rules->Units[i].Saves; }
	Tab(EButton::AllSpecials, Left, Top - 34, 100, TEXT("J  All now"), false);
	Tab(EButton::Save, Left + 106, Top - 34, 118, TEXT("K  Save them"), Alive && Saving * 2 >= Alive);
	Tab(EButton::Raise, Left + 230, Top - 34, 120, Rules->State.Raises > 0 ? FString::Printf(TEXT("U  Raise (%d)"), Rules->State.Raises) : FString::Printf(TEXT("Raise in %.0f"), Rules->State.RaiseAt - Now), false);
	for (int32 i = 0; i < Raid; i++)
	{
		const RfUnit& Who = Rules->Units[i];
		if (!Who.Special) continue;
		const EButton What = (EButton)((int32)EButton::Special + i);
		const float X = Left + (i / 10) * (W + Gap), Y = Top + (i % 10) * (H + Gap), Wait = Who.SpecialAt - Now;
		const FBox2D Where(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + H) * Unit);
		const bool bOver = Where.IsInside(Leader->Mouse), bReady = Who.Alive && Wait <= 0;
		const FLinearColor Class = ClassColour(FRules::Text(Who.Kind));
		const float Deep = !Who.Alive ? 0.1f : bReady ? 0.5f : 0.22f;
		Box(X - 1, Y - 1, W + 2, H + 2, FLinearColor(Ink.R, Ink.G, Ink.B, 1));
		Box(X, Y, W * (Who.Alive ? 1 - FMath::Clamp(Wait / FMath::Max(1.f, Who.SpecialCool), 0.f, 1.f) : 0), H, FLinearColor(Class.R * Deep, Class.G * Deep, Class.B * Deep));
		if (const float Flash = Flashes.FindRef((int32)What); Flash > 0) Box(X, Y, W, H, Faded(FLinearColor(1, 1, 1, 0.5f), Flash));
		Outline(X - 1, Y - 1, W + 2, H + 2, 1, bOver && Who.Alive ? Gold : bReady && Who.Saves ? Faded(Gold, 0.65f) : Edge);
		const bool bWaits = Who.Alive && Wait > 0;
		Say(FRules::Text(Who.Special), X + 7, Y + 1, Fit(FRules::Text(Who.Special), 11, W - (bWaits ? 48 : 14)), bReady ? Paper : FMath::Lerp(Dim, Paper, 0.35f));
		Say(FRules::Text(Who.Name), X + 7, Y + 18, 9, Who.Alive ? FMath::Lerp(Class, Paper, 0.35f) : Dim, 0, false);
		if (bWaits) Say(FString::Printf(TEXT("%.0f"), FMath::CeilToFloat(Wait)), X + W - 7, Y + 6, 15, Paper, 1);
		else if (Who.Alive && Who.Saves) Say(TEXT("saved"), X + W - 7, Y + 18, 9, Gold, 1);
		Places.Add({ Where, What });
	}
}

void AFightHud::DrawChoice()
{
	const FChoice& Choice = Rules->Choice;
	const int32 Options = Choice.Options.Num();
	if (!Options || Rules->State.Over) return;
	const float In = FMath::Clamp((1 - Leader->Thinking) * 25, 0.f, 1.f);
	Box(0, 0, Across, 1080, FLinearColor(0, 0, 0, 0.22f * In));
	Box(0, 612, Across, 414, FLinearColor(0.02f, 0.012f, 0.01f, 0.86f * In)); // over the buttons, so the fight stays in view
	Box(0, 612, Across, 2, Faded(Gold, In)); Box(0, 1024, Across, 2, Faded(Gold, In));
	Say(Choice.Title, Across / 2, 628, 34, Faded(Paper, In), 0.5f);
	Say(Choice.Text, Across / 2, 688, 14, Faded(FMath::Lerp(Dim, Paper, 0.5f), In), 0.5f);
	constexpr float W = 370, H = 190, Gap = 26;
	float X = (Across - Options * W - (Options - 1) * Gap) / 2;
	const float Y = 738 + 24 * (1 - In);
	TArray<FPlace> Cards;
	for (int32 i = 0; i < Options; i++, X += W + Gap)
	{
		const FBox2D Where(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + H) * Unit);
		const bool bOver = Where.IsInside(Leader->Mouse);
		Box(X - 5, Y - 5, W + 10, H + 10, FLinearColor(0, 0, 0, 0.6f * In));
		Box(X, Y, W, H, bOver ? FLinearColor(0.30f, 0.11f, 0.05f, In) : FLinearColor(0.10f, 0.055f, 0.04f, 0.96f * In));
		Box(X, Y, W, 54, FLinearColor(1, 0.6f, 0.3f, (bOver ? 0.16f : 0.07f) * In));
		Outline(X, Y, W, H, bOver ? 3 : 2, Faded(bOver ? Gold : Edge, In));
		Box(X + 14, Y + 13, 28, 28, FLinearColor(0, 0, 0, 0.7f * In));
		Say(FString::FromInt(i + 1), X + 28, Y + 16, 14, Faded(Gold, In), 0.5f);
		Say(Choice.Options[i].Key, X + 56, Y + 14, 16, Faded(Paper, In));
		TArray<FString> Words;
		Choice.Options[i].Value.ParseIntoArray(Words, TEXT(" "));
		FString Line;
		float Down = Y + 74;
		for (const FString& Word : Words)
		{
			const FString Longer = Line.IsEmpty() ? Word : Line + TEXT(" ") + Word;
			if (Wide(Longer, 13) > W - 40) { Say(Line, X + 20, Down, 13, Faded(Paper, In * 0.9f)); Down += 27; Line = Word; }
			else Line = Longer;
		}
		Say(Line, X + 20, Down, 13, Faded(Paper, In * 0.9f));
		Cards.Add({ Where, (EButton)((int32)EButton::Option + i) });
	}
	Places.Insert(Cards, 0);
	const float Left = Leader->Thinking, Wider = 620;
	Box((Across - Wider) / 2, 966, Wider, 8, FLinearColor(0, 0, 0, 0.8f * In));
	Box((Across - Wider * Left) / 2, 966, Wider * Left, 8, Faded(FMath::Lerp(Blood, Gold, FMath::Min(1.f, Left * 1.6f)), In));
	Say(FString::Printf(TEXT("%.0f"), FMath::CeilToFloat(Left * 10)), Across / 2, 982, 14, Faded(Paper, In), 0.5f);
}

void AFightHud::DrawCard()
{
	if (!Leader->Card) return;
	const FLessonCard& Card = *Leader->Card;
	const bool bPull = Card.Answer == EButton::Pull;
	const TCHAR* Key = bPull ? TEXT("Enter") : Card.Answer == EButton::Interrupt ? TEXT("Q") : Calls[(int32)Card.Answer - (int32)EButton::Dodge].Key;
	const TCHAR* Does = bPull ? TEXT("to start the fight") : Card.Answer == EButton::Interrupt ? TEXT("to have somebody interrupt him") : TEXT("to call it out");
	constexpr float W = 760, H = 226;
	const float X = (Across - W) / 2 + 20, Y = 574;
	Box(0, 0, Across, 1080, FLinearColor(0, 0, 0, 0.12f));
	Box(X, Y, W, H, FLinearColor(0.02f, 0.013f, 0.011f, 0.94f));
	Box(X, Y, W, 4, Gold);
	Outline(X, Y, W, H, 1, Edge);
	Say(Card.Title, X + 32, Y + 22, 22, Gold);
	Tell(Card.Text, X + 32, Y + 68, W - 64, 14, Paper);
	const float Room = Wide(Key, 15) + 22, Bottom = Y + H - 48, Beat = 0.75f + 0.25f * FMath::Sin(Clock * 7);
	Say(TEXT("Press"), X + 32, Bottom + 3, 15, Paper);
	const float At = X + 40 + Wide(TEXT("Press"), 15);
	Box(At, Bottom, Room, 32, FLinearColor(0.36f, 0.18f, 0.04f));
	Outline(At, Bottom, Room, 32, 2, Faded(Gold, Beat));
	Say(Key, At + Room / 2, Bottom + 3, 15, Paper, 0.5f);
	Say(Does, At + Room + 10, Bottom + 3, 15, Paper);
}

void AFightHud::DrawPull()
{
	if (Rules->State.Over) return;
	if (CountAge < 1)
	{
		const float Big = 1 - CountAge;
		Say(Count ? FString::FromInt(Count) : FString(TEXT("PULL!")), Across / 2, 330 - 30 * Big, 60 + 40 * Big, Faded(Count ? Gold : Blood, Big * 3), 0.5f);
	}
	if (Rules->Engaged() || Rules->State.PullAt >= 0 || !Director->Arrived()) return;
	const float X = Across - 300, Y = 250;
	const FBox2D Where(FVector2D(X, Y) * Unit, FVector2D(X + 260, Y + 64) * Unit);
	const bool bOver = Where.IsInside(Leader->Mouse);
	const float Beat = 0.6f + 0.4f * FMath::Sin(Clock * 4);
	Box(X - 4, Y - 4, 268, 72, FLinearColor(0, 0, 0, 0.6f));
	Box(X, Y, 260, 64, bOver ? FLinearColor(0.75f, 0.10f, 0.03f) : FLinearColor(0.45f, 0.05f, 0.02f, 0.95f));
	Box(X, Y, 260, 26, FLinearColor(1, 1, 1, 0.06f));
	Outline(X, Y, 260, 64, 3, Faded(Gold, bOver ? 1 : Beat));
	Say(TEXT("PULL"), X + 130, Y + 8, 24, Paper, 0.5f);
	Say(TEXT("Enter"), X + 250, Y + 40, 10, Gold, 1);
	if (!Director->IsLesson()) { Say(TEXT("Send your raiders"), X + 130, Y - 58, 13, Paper, 0.5f); Say(TEXT("where you want them"), X + 130, Y - 35, 13, Paper, 0.5f); }
	Places.Insert({ Where, EButton::Pull }, 0);
}

void AFightHud::DrawOverHeads()
{
	for (const RfUnit& U : Rules->Units)
	{
		const bool bAdd = U.Role == RoleAdd, bPicked = U.Role < RoleBoss && (Leader->Selected.Contains(U.Id) || Leader->Hovered == U.Id);
		const AFighter* Who = U.Alive && (bAdd || bPicked) ? Director->Find(U.Id) : nullptr;
		FVector2D At;
		if (!Who || !Above(Who, 14, At)) continue;
		Bar(At.X - 32, At.Y, 64, 6, U.Hp / U.MaxHp, bAdd ? FLinearColor(0.7f, 0.06f, 0.03f) : FLinearColor(0.15f, 0.65f, 0.2f));
		if (bAdd && U.Casting && U.CastEnd > U.CastStart) Bar(At.X - 32, At.Y + 11, 64, 5, (Rules->State.Time - U.CastStart) / (U.CastEnd - U.CastStart), U.CanStop ? FLinearColor(0.2f, 0.6f, 1) : FLinearColor(0.9f, 0.4f, 0.05f));
		if (!bAdd && Leader->Hovered == U.Id) Say(FRules::Text(U.Name), At.X, At.Y - 20, 10, ClassColour(FRules::Text(U.Kind)), 0.5f);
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
		if (!Who || !Above(Who, 34, At)) continue;
		const float W = Wide(Bubble.Text, 11) + 20, Part = FMath::Min(1.f, FMath::Min(Bubble.Age * 8, (2.6f - Bubble.Age) * 3));
		FBox2D Where(FVector2D(At.X - W / 2, At.Y - 26), FVector2D(At.X + W / 2, At.Y));
		for (const FBox2D& Other : Taken) if (Where.Intersect(Other)) Where = Where.ShiftBy(FVector2D(0, Other.Min.Y - Where.Max.Y - 4));
		Taken.Add(Where);
		Box(Where.Min.X, Where.Min.Y, W, 26, Faded(FLinearColor(0.02f, 0.018f, 0.022f, 0.88f), Part));
		Outline(Where.Min.X, Where.Min.Y, W, 26, 1.5f, Faded(Edge, Part));
		Say(Bubble.Text, Where.GetCenter().X, Where.Min.Y + 4, 11, Faded(Paper, Part), 0.5f);
	}
}

void AFightHud::DrawNews()
{
	if (Shout.Age < 1.8f) Say(Shout.Text, Across / 2, 176 - 12 * FMath::Clamp(Shout.Age, 0.f, 1.f), 30, Faded(FMath::Lerp(Shout.Colour, FLinearColor::White, 0.25f), (1.8f - Shout.Age) * 3), 0.5f);
	if (Verdict.Age < 1.8f) Say(Verdict.Text, Across / 2, 216, 14, Faded(Verdict.Colour, (1.8f - Verdict.Age) * 3), 0.5f);
	float Y = 990;
	for (int32 i = News.Num() - 1; i >= 0; i--, Y -= 22) Say(News[i].Text, Across - 30, Y, 12, Faded(News[i].Colour, 7 - News[i].Age), 1);
}
