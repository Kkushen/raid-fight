#include "PracticeGame.h"

#include "Async/Async.h"
#include "Engine/Canvas.h"
#include "Engine/World.h"
#include "FightDirector.h"
#include "Fighter.h"
#include "GameFramework/WorldSettings.h"
#include "Kismet/GameplayStatics.h"
#include "Misc/App.h"
#include "Misc/CommandLine.h"
#include "Misc/Parse.h"
#include "RaidGame.h"
#include "Rules.h"

using namespace Paints;

namespace
{
	const TCHAR* Roles[] = { TEXT("Tank"), TEXT("Healer"), TEXT("Melee"), TEXT("Ranged") };
	const FLinearColor Green(0.45f, 0.95f, 0.35f);
}

// ---- the yard ----

APracticeGame::APracticeGame()
{
	PlayerControllerClass = APracticePlayer::StaticClass();
	DefaultPawnClass = AFightCamera::StaticClass();
	HUDClass = APracticeHud::StaticClass();
}

void APracticeGame::BeginPlay()
{
	Super::BeginPlay();
	Classes = FPractice::Classes();
	if (Classes.IsEmpty()) return;
	const TCHAR* Line = FCommandLine::Get();
	FString Who;
	int32 Does = -2;
	FParse::Value(Line, TEXT("-Hero="), Who);
	FParse::Value(Line, TEXT("-Targets="), Targets);
	FParse::Value(Line, TEXT("-Does="), Does);
	Targets = FMath::Clamp(Targets, 1, Many);
	FParse::Value(Line, TEXT("-View="), View);
	Bring(FMath::Max(0, Classes.IndexOfByPredicate([&](const RfClass& C) { return FRules::Text(C.Id) == Who; })));
	if (FParse::Param(Line, TEXT("Again"))) Repeat(true);
	if (Does == -1) Rotate(true);
	else if (Does >= 0) Do(Does);
	if (APracticePlayer* Player = Cast<APracticePlayer>(GetWorld()->GetFirstPlayerController()); Player && FParse::Param(Line, TEXT("Compare"))) { Player->bCompares = true; Compare(); }
}

float APracticeGame::Way() const
{
	const TArray<RfUnit>& Units = Director->Rules()->Units;
	const RfUnit& Dummy = Units[Director->RaidSize()];
	return FMath::RadiansToDegrees(FMath::Atan2(Dummy.Y - Units[0].Y, Dummy.X - Units[0].X));
}

void APracticeGame::Tick(float Seconds)
{
	Super::Tick(Seconds);
	const APlayerController* Player = GetWorld()->GetFirstPlayerController();
	AFightCamera* Eye = Player ? Cast<AFightCamera>(Player->GetPawn()) : nullptr;
	if (!Eye || View == 2 || !Director || !Director->Rules()) return;
	// they walk around the dummy, and the camera comes along
	const float Turn = FMath::FindDeltaAngleDegrees(Faced, Way()) * FMath::Min(1.f, Seconds * 2.5f);
	Faced += Turn;
	Eye->Yaw += Turn;
}

float APracticeGame::Now() const { return Director ? Director->Now() : 0; }

void APracticeGame::Bring(int32 InHero)
{
	if (!Classes.IsValidIndex(InHero)) return;
	if (InHero != Hero || Talents.IsEmpty()) { Chosen.Reset(); Talents = FPractice::Talents(FRules::Text(Classes[InHero].Id)); }
	Hero = InHero;
	Last = -1;
	Start();
}

FString APracticeGame::ChosenText() const
{
	TArray<FString> Ids;
	for (const RfTalent& Talent : Talents) if (Chosen.Contains(Talent.Id)) Ids.Add(FRules::Text(Talent.Id));
	return FString::Join(Ids, TEXT(","));
}

void APracticeGame::Start()
{
	if (Director) { Director->Clear(); Director->Destroy(); }
	Director = GetWorld()->SpawnActor<AFightDirector>();
	if (!Director->BeginPractice(FRules::Text(Classes[Hero].Id), ChosenText(), Targets)) return;
	Director->OnHappening.AddUObject(this, &APracticeGame::Happened);
	Actions = Director->Rules()->Actions();
	Forget();
	if (bRotates) Director->Rotate(true);
	else if (bAgain && Actions.IsValidIndex(Last)) Director->Perform(Last, true);
	Look(View);
}

void APracticeGame::SetTargets(int32 Count) { Targets = Count; Start(); }

void APracticeGame::Choose(const RfTalent& Talent)
{
	const bool bHad = Chosen.Contains(Talent.Id);
	for (const RfTalent& Other : Talents) if (Other.Row == Talent.Row) Chosen.Remove(Other.Id);
	if (!bHad) Chosen.Add(Talent.Id);
	Last = -1; // a talent can bring a spell, and all numbers move
	Start();
}

void APracticeGame::Do(int32 Action)
{
	if (!Director || !Actions.IsValidIndex(Action)) return;
	if (bRotates) Forget();
	bRotates = false;
	Last = Action;
	Director->Perform(Action, bAgain);
}

void APracticeGame::Rotate(bool bOn)
{
	if (!Director) return;
	bRotates = bOn;
	Last = -1;
	Director->Rotate(bOn);
	Forget();
}

void APracticeGame::Repeat(bool bOn)
{
	bAgain = bOn;
	if (Director && !bRotates && Actions.IsValidIndex(Last)) Director->Perform(bAgain ? Last : -1, bAgain);
}

void APracticeGame::Slower()
{
	Pace = Pace == 100 ? 50 : Pace == 50 ? 25 : 100;
	GetWorldSettings()->SetTimeDilation(Pace / 100.f);
}

void APracticeGame::Look(int32 From)
{
	View = From % 3;
	const bool bClose = View < 2;
	const APlayerController* Player = GetWorld()->GetFirstPlayerController();
	AFightCamera* Eye = Player ? Cast<AFightCamera>(Player->GetPawn()) : nullptr;
	if (!Eye || !Director || !Director->Rules()) return;
	Eye->Director = Director;
	Eye->Star = bClose ? Director->Find(Director->Rules()->Units[0].Id) : nullptr;
	Eye->Fixed = bClose ? 560 : 0;
	Eye->Pitch = View == 0 ? -10 : View == 1 ? -16 : -24;
	Faced = Way();
	Eye->Yaw = bClose ? Faced + (View == 0 ? 128 : 28) : 0; // from ahead and a little to the side, or over the shoulder
	Eye->Zoom = 1;
}

void APracticeGame::Forget() { Done.Reset(); Began = -1; }

void APracticeGame::Happened(const RfEvent& Event)
{
	const EHappening Kind = (EHappening)Event.Kind;
	const bool bHeal = Kind == EHappening::Heal;
	if ((Kind != EHappening::Damage && !bHeal) || Event.Source != Director->Rules()->Units[0].Id || Event.Amount <= 0) return;
	if (Began < 0) Began = FMath::Max(0.f, Now() - 1);
	FDone* Row = Done.FindByPredicate([&](const FDone& D) { return D.Name == Event.Text; });
	if (!Row) Row = &Done.Add_GetRef({ Event.Text, 0, 0, bHeal });
	Row->Amount += Event.Amount;
	Row->Hits++;
	Done.StableSort([](const FDone& A, const FDone& B) { return A.Amount > B.Amount; });
	APracticeHud* Hud = Cast<APracticeHud>(GetWorld()->GetFirstPlayerController()->GetHUD());
	if (const AFighter* On = Director->Find(Event.Target); On && Hud) Hud->Float(On->Chest(), FString::Printf(TEXT("%ls%.0f"), bHeal ? TEXT("+") : TEXT(""), Event.Amount), bHeal ? Green : AFightDirector::ColourOf(Event.School));
}

void APracticeGame::Compare()
{
	const FString Class = FRules::Text(Classes[Hero].Id), Wearing = ChosenText();
	const int32 Question = ++Asked;
	auto Ask = [this](const FString& Who, const FString& With1, TFunction<void(APracticeGame&, const FWorth&)> Tell)
	{
		TWeakObjectPtr<APracticeGame> Weak(this);
		Async(EAsyncExecution::ThreadPool, [Weak, Who, With1, Tell = MoveTemp(Tell)]
		{
			FWorth Found;
			Found.bKnown = FPractice::Measure(Who, With1, 1, Found.One) && FPractice::Measure(Who, With1, Many, Found.Many);
			AsyncTask(ENamedThreads::GameThread, [Weak, Found, Tell] { if (APracticeGame* Game = Weak.Get()) Tell(*Game, Found); });
		});
	};
	if (Worth.IsEmpty())
	{
		Worth.SetNum(Classes.Num());
		for (int32 i = 0; i < Classes.Num(); i++) Ask(FRules::Text(Classes[i].Id), FString(), [i](APracticeGame& Game, const FWorth& Found) { Game.Worth[i] = Found; });
	}
	if (Known == Class + Wearing) return;
	Known = Class + Wearing;
	Mine = FWorth();
	With.Reset();
	With.SetNum(Talents.Num());
	Ask(Class, Wearing, [Question](APracticeGame& Game, const FWorth& Found) { if (Game.Asked == Question) Game.Mine = Found; });
	for (int32 i = 0; i < Talents.Num(); i++)
		Ask(Class, FRules::Text(Talents[i].Id), [i, Question](APracticeGame& Game, const FWorth& Found) { if (Game.Asked == Question && Game.With.IsValidIndex(i)) Game.With[i] = Found; });
}

// ---- the player ----

void APracticePlayer::PlayerTick(float Seconds)
{
	Super::PlayerTick(Seconds);
	APracticeGame* Game = GetWorld()->GetAuthGameMode<APracticeGame>();
	APracticeHud* Hud = Cast<APracticeHud>(GetHUD());
	if (!Game || !Hud || bTaken || Game->Classes.IsEmpty()) return;
	if (WasInputKeyJustPressed(EKeys::LeftMouseButton)) Hud->Click(Mouse);
	if (WasInputKeyJustPressed(EKeys::RightMouseButton)) TurnFrom = Mouse;
	if (AFightCamera* Eye = Cast<AFightCamera>(GetPawn()); Eye && IsInputKeyDown(EKeys::RightMouseButton)) { Eye->Turn((Mouse - TurnFrom) * 0.18); TurnFrom = Mouse; }
	if (WasInputKeyJustPressed(EKeys::Tab)) bCompares = !bCompares;
	if (WasInputKeyJustPressed(EKeys::Escape)) bCompares = false;
	if (WasInputKeyJustPressed(EKeys::BackSpace)) { UGameplayStatics::OpenLevel(this, TEXT("/Game/Raid/Lounge")); return; }
	const int32 Heroes = Game->Classes.Num();
	if (WasInputKeyJustPressed(EKeys::Q)) Game->Bring((Game->Hero + Heroes - 1) % Heroes);
	if (WasInputKeyJustPressed(EKeys::E)) Game->Bring((Game->Hero + 1) % Heroes);
	if (bCompares) { Game->Compare(); return; }
	const FKey Numbers[] = { EKeys::One, EKeys::Two, EKeys::Three, EKeys::Four, EKeys::Five, EKeys::Six, EKeys::Seven, EKeys::Eight, EKeys::Nine, EKeys::Zero };
	for (int32 i = 0; i < UE_ARRAY_COUNT(Numbers); i++) if (WasInputKeyJustPressed(Numbers[i])) Game->Do(i);
	if (WasInputKeyJustPressed(EKeys::R)) Game->Rotate(!Game->bRotates);
	if (WasInputKeyJustPressed(EKeys::G)) Game->Repeat(!Game->bAgain);
	if (WasInputKeyJustPressed(EKeys::T)) Game->Slower();
	if (WasInputKeyJustPressed(EKeys::C)) Game->Look(Game->View + 1);
}

// ---- the screen ----

void APracticeHud::Float(const FVector& Where, const FString& Text, const FLinearColor& Colour)
{
	if (Floaters.Num() > 24) Floaters.RemoveAt(0);
	Floaters.Add({ Where, Text, FMath::Lerp(Colour, FLinearColor::White, 0.3f), 0, FMath::FRandRange(-34.f, 34.f) });
}

void APracticeHud::DrawHUD()
{
	Super::DrawHUD();
	Game = GetWorld()->GetAuthGameMode<APracticeGame>();
	Player = Cast<APracticePlayer>(PlayerOwner);
	if (!Canvas || !Game || !Player || !Game->Director || !Game->Director->Rules()) return;
	Measure();
	Spots.Reset();
	const float Moves = GetWorld()->GetDeltaSeconds();
	for (int32 i = Floaters.Num() - 1; i >= 0; i--)
	{
		FFloater& F = Floaters[i];
		if ((F.Age += Moves) > 1.2f) { Floaters.RemoveAt(i); continue; }
		const FVector On = Canvas->Project(F.Where, false);
		if (On.Z > 0) Say(F.Text, On.X / Unit + F.Drift, On.Y / Unit - 30 - F.Age * 70, 19, Faded(F.Colour, (1.2f - F.Age) * 2.5f), 0.5f);
	}
	if (Player->bCompares) DrawTable();
	else { DrawHeroes(); DrawTalents(); DrawDone(); DrawSpells(); }
	if (Player->bOptions) DrawOptions(Player->Mouse);
}

void APracticeHud::Key(float X, float Y, const TCHAR* Letter, const FString& Name, bool bOn, TFunction<void()> Do, float W)
{
	Box(X, Y, W, 34, Ink);
	Row(X, Y, W, 34, bOn, MoveTemp(Do));
	if (!bOn) Outline(X, Y, W, 34, 1, Edge);
	Say(Letter, X + 12, Y + 7, 12, Gold);
	Say(Name, X + 24 + Wide(Letter, 12), Y + 7, 12, Paper);
}

void APracticeHud::DrawHeroes()
{
	constexpr float X = 28, W = 230;
	Say(TEXT("Training yard"), X, 24, 22, Gold);
	Say(TEXT("Q and E  change the hero"), X, 62, 11, Dim, 0, false);
	const float Tall = FMath::Min(46.f, 800.f / Game->Classes.Num());
	for (int32 i = 0; i < Game->Classes.Num(); i++)
	{
		const RfClass& One = Game->Classes[i];
		const float Y = 90 + i * Tall;
		Box(X, Y, W, Tall - 5, Ink);
		Row(X, Y, W, Tall - 5, i == Game->Hero, [this, i] { Game->Bring(i); });
		Box(X, Y, 4, Tall - 5, ClassColour(FRules::Text(One.Id)));
		Say(FRules::Text(One.Name), X + 16, Y + Tall / 2 - 14, 14, i == Game->Hero ? Paper : ClassColour(FRules::Text(One.Id)));
		Say(Roles[FMath::Clamp(One.Role, 0, 3)], X + W - 10, Y + Tall / 2 - 12, 11, Dim, 1, false);
	}
	const float Y = 90 + Game->Classes.Num() * Tall + 14;
	Say(TEXT("Dummies"), X, Y + 7, 12, Dim);
	const int32 Counts[] = { 1, 3, 5 };
	for (int32 i = 0; i < 3; i++)
	{
		const float At = X + 92 + i * 46;
		Box(At, Y, 40, 34, Ink);
		Row(At, Y, 40, 34, Game->Targets == Counts[i], [this, Count = Counts[i]] { Game->SetTargets(Count); });
		Say(FString::FromInt(Counts[i]), At + 20, Y + 7, 13, Paper, 0.5f);
	}
}

void APracticeHud::DrawTalents()
{
	const float W = 330, X = Across - W - 28;
	const RfClass& One = Game->Classes[Game->Hero];
	Say(FRules::Text(One.Name), X, 24, 22, ClassColour(FRules::Text(One.Id)));
	float Y = Tell(FRules::Text(One.Text), X, 62, W, 12, Paper) + 10;
	Say(TEXT("Talents, one of each pair"), X, Y, 11, Dim, 0, false);
	Y += 24;
	for (int32 i = 0; i < Game->Talents.Num(); i++)
	{
		const RfTalent& Talent = Game->Talents[i];
		if (i && Talent.Row != Game->Talents[i - 1].Row) Y += 8;
		Box(X, Y, W, 64, Ink);
		Row(X, Y, W, 64, Game->IsChosen(Talent), [this, Talent] { Game->Choose(Talent); });
		Say(FRules::Text(Talent.Name), X + 12, Y + 5, 12, Game->IsChosen(Talent) ? Gold : Paper);
		Tell(FRules::Text(Talent.Text), X + 12, Y + 26, W - 20, 9, Dim);
		Y += 68;
	}
}

void APracticeHud::DrawDone()
{
	const float W = 330, X = Across - W - 28, Y = 590;
	float Damage = 0, Healing = 0;
	for (const APracticeGame::FDone& D : Game->Done) (D.bHeal ? Healing : Damage) += D.Amount;
	const float Gone = Game->Began < 0 ? 0 : FMath::Max(1.f, Game->Now() - Game->Began);
	Box(X, Y, W, 250, Ink); Outline(X, Y, W, 250, 1, Edge);
	Say(Game->bRotates ? TEXT("Normal rotation") : TEXT("One spell at a time"), X + 14, Y + 10, 13, Gold);
	Say(FString::Printf(TEXT("%.0f s"), Gone), X + W - 14, Y + 11, 11, Dim, 1);
	if (Game->bRotates) Say(FString::Printf(TEXT("%.1f damage%ls a second"), Damage / FMath::Max(1.f, Gone), Healing > 0 ? *FString::Printf(TEXT(", %.1f healing"), Healing / FMath::Max(1.f, Gone)) : TEXT("")), X + 14, Y + 34, 12, Paper);
	for (int32 i = 0; i < FMath::Min(7, Game->Done.Num()); i++)
	{
		const APracticeGame::FDone& D = Game->Done[i];
		const float At = Y + 64 + i * 26;
		Box(X + 14, At, (W - 28) * D.Amount / Game->Done[0].Amount, 21, D.bHeal ? FLinearColor(0.16f, 0.42f, 0.14f, 0.9f) : FLinearColor(0.50f, 0.17f, 0.05f, 0.9f));
		Say(FRules::Text(D.Name), X + 20, At + 1, 11, Paper);
		Say(FString::Printf(TEXT("%.0f in %d"), D.Amount, D.Hits), X + W - 18, At + 1, 11, Paper, 1);
	}
	if (Game->Done.IsEmpty()) Say(TEXT("Nothing has landed yet."), X + 14, Y + 66, 12, Dim, 0, false);
}

void APracticeHud::DrawSpells()
{
	const RfUnit& Hero = Game->Director->Rules()->Units[0];
	const int32 Count = Game->Actions.Num();
	const float W = FMath::Min(180.f, (Across - 56 - (Count - 1) * 8) / Count), Y = 940, Left = (Across - Count * (W + 8) + 8) / 2;
	for (int32 i = 0; i < Count; i++)
	{
		const RfAction& Spell = Game->Actions[i];
		const float X = Left + i * (W + 8);
		const bool bNow = Spell.Id && Hero.Casting == Spell.Id;
		const FLinearColor Colour = Spell.Id ? AFightDirector::ColourOf(Spell.School) : Dim;
		Box(X, Y, W, 76, Ink);
		Row(X, Y, W, 76, Game->Last == i, [this, i] { Game->Do(i); });
		if (bNow && Hero.CastEnd > Hero.CastStart) Box(X, Y, W * FMath::Clamp((Game->Now() - Hero.CastStart) / (Hero.CastEnd - Hero.CastStart), 0.f, 1.f), 76, Faded(Colour, 0.35f));
		Box(X, Y, W, 4, Colour);
		if (Game->Last != i) Outline(X, Y, W, 76, 1, Edge);
		if (i < 10) Say(FString::FromInt((i + 1) % 10), X + 10, Y + 12, 12, Gold);
		const FString Name = FRules::Text(Spell.Name);
		Say(Name, X + 28, Y + 11, Fit(Name, 13, W - 36), Paper);
		TArray<FString> Facts;
		if (Spell.Amount > 0) Facts.Add(FString::Printf(TEXT("%ls for %.0f"), Spell.Heals ? TEXT("heals") : TEXT("hits"), Spell.Amount));
		if (Spell.CastTime > 0) Facts.Add(FString::Printf(TEXT("%.1f s cast"), Spell.CastTime));
		Say(FString::Join(Facts, TEXT(", ")), X + 10, Y + 36, 10, Game->Last == i ? Paper : Dim, 0, false);
		Say(Spell.Cooldown > 0 ? FString::Printf(TEXT("every %.0f s"), Spell.Cooldown) : Spell.Id ? FString(TEXT("any time")) : FString(), X + 10, Y + 53, 10, Game->Last == i ? Paper : Dim, 0, false);
	}
	float X = (Across - 1140) / 2;
	auto One = [&](const TCHAR* Letter, const FString& Name, bool bOn, float Room, TFunction<void()> Do) { Key(X, 1030, Letter, Name, bOn, MoveTemp(Do), Room); X += Room + 10; };
	One(TEXT("R"), TEXT("Normal rotation"), Game->bRotates, 190, [this] { Game->Rotate(!Game->bRotates); });
	One(TEXT("G"), TEXT("Repeat the spell"), Game->bAgain, 190, [this] { Game->Repeat(!Game->bAgain); });
	One(TEXT("T"), FString::Printf(TEXT("Speed %d%%"), Game->Pace), Game->Pace < 100, 150, [this] { Game->Slower(); });
	One(TEXT("C"), Game->View == 0 ? TEXT("From the front") : Game->View == 1 ? TEXT("Over the shoulder") : TEXT("From afar"), false, 200, [this] { Game->Look(Game->View + 1); });
	One(TEXT("Tab"), TEXT("Compare classes"), false, 200, [this] { Player->bCompares = true; });
	One(TEXT("Back"), TEXT("Lounge"), false, 150, [this] { UGameplayStatics::OpenLevel(this, TEXT("/Game/Raid/Lounge")); });
}

void APracticeHud::DrawTable()
{
	const float W = 1640, H = 960, PX = (Across - W) / 2, PY = 60, Split = PX + 900;
	Box(PX, PY, W, H, FLinearColor(0.016f, 0.012f, 0.011f, 0.95f)); Outline(PX, PY, W, H, 2, Edge);
	Say(TEXT("How much every class does"), PX + 32, PY + 22, 24, Gold);
	Say(TEXT("A second, over six fights of three minutes in the normal rotation, without talents and gear. Healers always have hurt friends, as many as targets."), PX + 33, PY + 62, 11, Dim, 0, false);
	Say(TEXT("Tab  Close"), PX + W - 30, PY + 30, 11, Dim, 1);
	Say(TEXT("One target"), PX + 250, PY + 100, 12, Dim); Say(TEXT("Five targets"), PX + 555, PY + 100, 12, Dim);
	TArray<int32> Order;
	for (int32 i = 0; i < Game->Worth.Num(); i++) Order.Add(i);
	auto Best = [](const RfMeasured& M) { return FMath::Max(M.Damage, M.Healing); };
	Order.StableSort([&](int32 A, int32 B)
	{
		const int32 RA = Game->Classes[A].Role, RB = Game->Classes[B].Role, KA = RA == 0 ? 2 : RA == 1 ? 1 : 0, KB = RB == 0 ? 2 : RB == 1 ? 1 : 0; // damage dealers first, then healers, then tanks
		return KA != KB ? KA < KB : Best(Game->Worth[A].One) > Best(Game->Worth[B].One);
	});
	float Most = 1;
	for (const APracticeGame::FWorth& One : Game->Worth) if (One.bKnown) Most = FMath::Max(Most, FMath::Max(Best(One.One), Best(One.Many)));
	const float Tall = FMath::Min(58.f, 800.f / FMath::Max(1, Order.Num()));
	for (int32 n = 0; n < Order.Num(); n++)
	{
		const int32 i = Order[n];
		const RfClass& Class = Game->Classes[i];
		const float Y = PY + 128 + n * Tall;
		Row(PX + 24, Y, Split - PX - 44, Tall - 6, i == Game->Hero, [this, i] { Game->Bring(i); });
		Say(FRules::Text(Class.Name), PX + 40, Y + Tall / 2 - 23, 14, ClassColour(FRules::Text(Class.Id)));
		Say(Roles[FMath::Clamp(Class.Role, 0, 3)], PX + 40, Y + Tall / 2 - 2, 10, Dim, 0, false);
		if (!Game->Worth[i].bKnown) { Say(TEXT("fighting..."), PX + 250, Y + Tall / 2 - 13, 12, Dim, 0, false); continue; }
		auto Show = [&](const RfMeasured& M, float X)
		{
			const bool bHeals = Class.Role == RoleHealer;
			const float Big = bHeals ? M.Healing : M.Damage, Small = bHeals ? M.Damage : M.Healing;
			Bar(X, Y + Tall / 2 - 13, 180, 18, Big / Most, bHeals ? FLinearColor(0.20f, 0.55f, 0.16f) : FLinearColor(0.62f, 0.20f, 0.05f));
			Say(FString::Printf(TEXT("%.1f"), Big), X + 194, Y + Tall / 2 - 16, 15, Paper);
			if (Small > 0.05f) Say(FString::Printf(TEXT("%.1f %ls"), Small, bHeals ? TEXT("damage") : TEXT("healing")), X + 238, Y + Tall / 2 - 11, 10, Dim, 0, false);
		};
		Show(Game->Worth[i].One, PX + 250); Show(Game->Worth[i].Many, PX + 555);
	}
	Box(Split, PY + 100, 1, H - 130, Faded(Edge, 0.6f));
	// the hero in detail
	const RfClass& Hero = Game->Classes[Game->Hero];
	const float X = Split + 28, Room = PX + W - X - 30;
	Say(FRules::Text(Hero.Name) + TEXT(", as they stand in the yard"), X, PY + 98, 15, ClassColour(FRules::Text(Hero.Id)));
	if (!Game->Mine.bKnown) { Say(TEXT("fighting..."), X, PY + 134, 12, Dim, 0, false); return; }
	auto Detail = [&](const RfMeasured& M, const FString& Title, float Y)
	{
		Say(Title, X, Y, 12, Gold);
		Say(FString::Printf(TEXT("%.1f damage, %.1f healing"), M.Damage, M.Healing), X + Room, Y, 12, Paper, 1);
		const float All = FMath::Max(0.1f, M.Damage + M.Healing);
		for (int32 i = 0; i < FMath::Min(8, M.Count); i++)
		{
			const float At = Y + 26 + i * 24;
			Box(X, At, Room * M.Amounts[i] / All, 20, FLinearColor(0.42f, 0.20f, 0.05f, 0.75f));
			Say(FRules::Text(M.Names[i]), X + 6, At + 1, 11, Paper);
			Say(FString::Printf(TEXT("%.1f    %.0f%%"), M.Amounts[i], M.Amounts[i] / All * 100), X + Room - 130, At + 1, 11, Paper, 1);
			if (M.Uses[i] > 0) Say(FString::Printf(TEXT("%.1f a minute"), M.Uses[i]), X + Room - 6, At + 1, 11, Dim, 1, false);
		}
	};
	Detail(Game->Mine.One, TEXT("One target"), PY + 134);
	Detail(Game->Mine.Many, TEXT("Five targets"), PY + 372);
	float Y = PY + 612;
	Say(TEXT("What each talent changes by itself"), X, Y, 12, Gold);
	Say(TEXT("one target"), X + Room - 130, Y + 1, 11, Dim, 1, false); Say(TEXT("five targets"), X + Room - 6, Y + 1, 11, Dim, 1, false);
	const bool bHeals = Hero.Role == RoleHealer;
	auto Worth = [&](const RfMeasured& M) { return bHeals ? M.Healing : M.Damage; };
	for (int32 i = 0; i < Game->Talents.Num() && i < Game->With.Num(); i++)
	{
		Y += 30;
		Say(FRules::Text(Game->Talents[i].Name), X + 6, Y, 12, Game->IsChosen(Game->Talents[i]) ? Gold : Paper);
		if (!Game->With[i].bKnown || !Game->Worth[Game->Hero].bKnown) continue;
		auto Change = [&](const RfMeasured& Now, const RfMeasured& Before, float At)
		{
			const float By = (Worth(Now) / FMath::Max(0.1f, Worth(Before)) - 1) * 100;
			Say(FMath::Abs(By) < 1 ? FString(TEXT("no change")) : FString::Printf(TEXT("%+.0f%%"), By), At, Y, 12, FMath::Abs(By) < 1 ? Dim : By > 0 ? Green : FLinearColor(1, 0.35f, 0.2f), 1);
		};
		Change(Game->With[i].One, Game->Worth[Game->Hero].One, X + Room - 130);
		Change(Game->With[i].Many, Game->Worth[Game->Hero].Many, X + Room - 6);
	}
	Say(TEXT("Defences and talents that protect do not show here, because nobody hits back."), X, PY + H - 44, 11, Dim, 0, false);
}
