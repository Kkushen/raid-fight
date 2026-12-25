#include "PracticeGame.h"

#include "Async/Async.h"
#include "Engine/Canvas.h"
#include "Engine/World.h"
#include "FightDirector.h"
#include "Fighter.h"
#include "GameFramework/WorldSettings.h"
#include "LookGame.h"
#include "LoungeGame.h"
#include "Misc/App.h"
#include "Misc/CommandLine.h"
#include "Misc/Parse.h"
#include "RaidGame.h"
#include "Rules.h"

using namespace Paints;

namespace
{
	const FLinearColor Green(0.45f, 0.95f, 0.35f);

	FString ClassSymbol(const RfClass& Class) { return TEXT("class/") + FRules::Text(Class.Id); }
	FString RoleSymbol(const RfClass& Class) { return FString::Printf(TEXT("role/%d"), FMath::Clamp(Class.Role, 0, 3)); }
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
	if (FString Knows; FParse::Value(Line, TEXT("-Knows="), Knows)) // a talent, and the spell it teaches
	{
		for (const RfTalent& Talent : Talents) if (FRules::Text(Talent.Id) == Knows) Chosen.Add(Talent.Id);
		Start();
		if (FString Spell; FParse::Value(Line, TEXT("-Spell="), Spell)) Does = Actions.IndexOfByPredicate([&](const RfAction& A) { return FRules::Text(A.Id) == Spell; });
	}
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
	if (WasInputKeyJustPressed(EKeys::BackSpace)) { ALoungeGame::GoHome(this); return; }
	if (WasInputKeyJustPressed(EKeys::F)) { ALookGame::Open(this); return; }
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
	DrawNav();
	DrawTip();
	if (Player->bOptions) DrawOptions(Player->Mouse);
}

void APracticeHud::DrawNav()
{
	Strip();
	float X = 40;
	X = NavTab(X, Player->bCompares ? TEXT("Tab") : TEXT(""), TEXT("Training"), !Player->bCompares, [this] { Player->bCompares = false; });
	X = NavTab(X, Player->bCompares ? TEXT("") : TEXT("Tab"), TEXT("Compare"), Player->bCompares, [this] { Player->bCompares = true; });
	NavTab(X, TEXT("F"), TEXT("Figures"), false, [this] { ALookGame::Open(this); });
	X = NavTab(Across - 40, TEXT("O"), TEXT("Settings"), false, [this] { Player->ShowOptions(true); }, true);
	NavTab(X, TEXT("Back"), TEXT("Lounge"), false, [this] { ALoungeGame::GoHome(this); }, true);
}

float APracticeHud::Key(float X, float Y, const TCHAR* Letter, const FString& Name, bool bOn, TFunction<void()> Do)
{
	const float Room = FMath::Max(24.f, Wide(Letter, 10) + 14) + 10 + Wide(Name, 12);
	const bool bOver = Spot(X - 10, Y - 6, Room + 20, 36, MoveTemp(Do));
	if (bOn) Fill(X - 10, Y - 6, Room + 20, 36, Faded(Brass, 0.22f));
	const float W = KeyBox(X, Y, Letter, bOn ? Glint : Brass);
	Say(Name, X + W + 10, Y + 1, 12, bOn || bOver ? FLinearColor::White : White);
	return X + Room + 34;
}

void APracticeHud::DrawHeroes()
{
	constexpr float X = 40, W = 250;
	const int32 Count = Game->Classes.Num();
	const float Tall = FMath::Min(76.f, 700.f / Count), R = Tall * 0.42f;
	KeyBox(X, 112, TEXT("Q"), Brass); KeyBox(X + 32, 112, TEXT("E"), Brass);
	for (int32 i = 0; i < Count; i++)
	{
		const RfClass& One = Game->Classes[i];
		const float Y = 150 + i * Tall, Middle = Y + Tall / 2;
		const bool bOn = i == Game->Hero, bOver = Spot(X, Y, W, Tall, [this, i] { Game->Bring(i); });
		Slant(X + R, Middle - Tall * 0.27f, W - R, Tall * 0.54f, Faded(Night, bOn || bOver ? 0.92f : 0.78f));
		if (bOn) Slant(X + R, Middle - Tall * 0.27f, W - R, Tall * 0.54f, Faded(ClassColour(FRules::Text(One.Id)), 0.35f));
		Gem(X + R, Middle, R, ClassSymbol(One), ClassColour(FRules::Text(One.Id)), bOn);
		Say(FRules::Text(One.Name), X + 2 * R + 10, Middle - 13, 14, bOn || bOver ? FLinearColor::White : White);
		Symbol(RoleSymbol(One), X + W - 32, Middle, 20, Grey);
	}
	// how many dummies
	const float Y = 150 + Count * Tall + 34;
	const int32 Counts[] = { 1, 3, 5 };
	Symbol(TEXT("key/one_target"), X + R, Y + 4, 32, Grey);
	for (int32 i = 0; i < 3; i++)
	{
		const float At = X + 2 * R + 34 + i * 58;
		const bool bOn = Game->Targets == Counts[i], bOver = Spot(At - 26, Y - 24, 52, 56, [this, Each = Counts[i]] { Game->SetTargets(Each); });
		Diamond(At, Y + 4, 25, Faded(Night, 0.85f));
		Diamond(At, Y + 4, 25, bOn ? Glint : bOver ? Brass : Bronze, bOn ? 2.5f : 1.5f);
		Head(FString::FromInt(Counts[i]), At, Y - 3, 20, bOn ? FLinearColor::White : Grey, 0.5f, false);
	}
}

void APracticeHud::DrawTalents()
{
	constexpr float W = 340;
	const float X = Across - W - 40;
	Sheet(X, 104, W, 512);
	Section(TEXT("Talents"), X + 20, 124, W - 40);
	TArray<FTwig> Twigs;
	for (const RfTalent& Talent : Game->Talents) Twigs.Add({ FRules::Text(Talent.Name), FRules::Text(Talent.Text), Talent.Row, Game->IsChosen(Talent), true, 0, [this, Talent] { Game->Choose(Talent); } });
	Tree(Twigs, X + 10, 172, W - 20, 438, X);
}

void APracticeHud::DrawDone()
{
	constexpr float W = 340, H = 300;
	const float X = Across - W - 40, Y = 632;
	float Damage = 0, Healing = 0;
	for (const APracticeGame::FDone& D : Game->Done) (D.bHeal ? Healing : Damage) += D.Amount;
	const float Gone = Game->Began < 0 ? 0 : FMath::Max(1.f, Game->Now() - Game->Began);
	Sheet(X, Y, W, H);
	float At = X + 20;
	auto Total = [&](float Amount, const TCHAR* What, const FLinearColor& Colour)
	{
		const FString Text = FString::Printf(TEXT("%.1f"), Amount / FMath::Max(1.f, Gone));
		Symbol(What, At + 11, Y + 34, 22, Colour);
		Head(Text, At + 30, Y + 22, 34, White, 0, false);
		At += HeadWide(Text, 34, false) + 54;
	};
	if (Damage > 0 || Healing <= 0) Total(Damage, TEXT("role/2"), Hurt);
	if (Healing > 0) Total(Healing, TEXT("role/1"), Better);
	Say(FString::Printf(TEXT("%.0f s"), Gone), X + W - 18, Y + 24, 12, Grey, 1, false);
	for (int32 i = 0; i < FMath::Min(6, Game->Done.Num()); i++)
	{
		const APracticeGame::FDone& D = Game->Done[i];
		const float Down = Y + 70 + i * 37;
		const FString Name = FRules::Text(D.Name);
		Symbol(Name, X + 32, Down + 13, 24, White, D.bHeal ? TEXT("role/1") : TEXT("role/2"));
		Say(Name, X + 54, Down, Fit(Name, 11, W - 140), White, 0, false);
		Say(FString::Printf(TEXT("%.0f"), D.Amount), X + W - 18, Down, 11, White, 1);
		Thin(X + 54, Down + 23, W - 72, D.Amount / Game->Done[0].Amount, D.bHeal ? Better : Hurt, 0, 3);
	}
}

void APracticeHud::DrawSpells()
{
	const RfUnit& Hero = Game->Director->Rules()->Units[0];
	const int32 Count = Game->Actions.Num();
	const float Step = FMath::Min(124.f, (Across - 160) / FMath::Max(1, Count)), R = FMath::Min(44.f, Step * 0.42f), Y = 922, Left = Across / 2 - (Count - 1) * Step / 2;
	Fade(0, 800, Across, 280, FLinearColor(0, 0, 0, 0.7f));
	for (int32 i = 0; i < Count; i++)
	{
		const RfAction& Spell = Game->Actions[i];
		const float X = Left + i * Step;
		const FString Name = FRules::Text(Spell.Name);
		const bool bNow = Spell.Id && Hero.Casting == Spell.Id, bOver = Spot(X - Step / 2, Y - R, Step, 2 * R + 26, [this, i] { Game->Do(i); });
		Gem(X, Y, R, Name, bOver ? Brass : Spell.Id ? AFightDirector::ColourOf(Spell.School) : Bronze, bNow || Game->Last == i);
		if (bNow && Hero.CastEnd > Hero.CastStart) Thin(X - R, Y + R + 24, 2 * R, (Game->Now() - Hero.CastStart) / (Hero.CastEnd - Hero.CastStart), Glint);
		if (i < 10) KeyBox(X - 12, Y - R - 14, FString::FromInt((i + 1) % 10), Brass);
		Say(Name, X, Y + R + 2, Fit(Name, 11, Step - 6), Game->Last == i || bOver ? FLinearColor::White : White, 0.5f);
		if (!bOver) continue;
		TArray<FString> Facts;
		if (Spell.Amount > 0) Facts.Add(FString::Printf(TEXT("%ls %.0f"), Spell.Heals ? TEXT("Heals") : TEXT("Hits"), Spell.Amount));
		if (Spell.CastTime > 0) Facts.Add(FString::Printf(TEXT("%.1f s cast"), Spell.CastTime));
		if (Spell.Cooldown > 0) Facts.Add(FString::Printf(TEXT("%.0f s cooldown"), Spell.Cooldown));
		Tip(Name, FString::Join(Facts, TEXT(", ")), X - 170, Y - R - 118);
	}
	const FString Views[] = { TEXT("Front"), TEXT("Shoulder"), TEXT("Afar") }, Pace = FString::Printf(TEXT("%d%% speed"), Game->Pace);
	const float Wider = 4 * 34 + 4 * 34 + Wide(TEXT("Rotation"), 12) + Wide(TEXT("Repeat"), 12) + Wide(Pace, 12) + Wide(Views[FMath::Clamp(Game->View, 0, 2)], 12);
	float X = (Across - Wider + 34) / 2;
	X = Key(X, 1034, TEXT("R"), TEXT("Rotation"), Game->bRotates, [this] { Game->Rotate(!Game->bRotates); });
	X = Key(X, 1034, TEXT("G"), TEXT("Repeat"), Game->bAgain, [this] { Game->Repeat(!Game->bAgain); });
	X = Key(X, 1034, TEXT("T"), Pace, Game->Pace < 100, [this] { Game->Slower(); });
	Key(X, 1034, TEXT("C"), Views[FMath::Clamp(Game->View, 0, 2)], false, [this] { Game->Look(Game->View + 1); });
}

void APracticeHud::DrawTable()
{
	Curtain();
	const float Page = FMath::Min(Across - 80, 1840.f), PX = (Across - Page) / 2, Left = Page * 0.5f - 40, First = PX + Left * 0.40f, BarW = Left * 0.24f, Second = First + Left * 0.32f, Top = 116;
	auto Best = [](const RfMeasured& M) { return FMath::Max(M.Damage, M.Healing); };
	auto Dots = [&](float X, float Y) { for (int32 i = 0; i < 3; i++) Diamond(X + i * 16, Y, 5, Faded(Brass, 0.35f + 0.65f * FMath::Square(FMath::Sin(GetWorld()->GetTimeSeconds() * 3 - i * 0.7f)))); }; // still being worked out

	// ---- every class ----
	Section(TEXT("Classes"), PX, Top, Left);
	for (int32 i = 0; i < 2; i++)
	{
		const float At = i ? Second : First;
		Symbol(i ? TEXT("key/five_targets") : TEXT("key/one_target"), At + 11, Top + 10, 22, Brass);
		Head(i ? FString::Printf(TEXT("%d targets"), APracticeGame::Many) : FString(TEXT("1 target")), At + 30, Top + 4, 19, Brass);
	}
	TArray<int32> Order;
	for (int32 i = 0; i < Game->Worth.Num(); i++) Order.Add(i);
	Order.StableSort([&](int32 A, int32 B)
	{
		const int32 RA = Game->Classes[A].Role, RB = Game->Classes[B].Role, KA = RA == 0 ? 2 : RA == 1 ? 1 : 0, KB = RB == 0 ? 2 : RB == 1 ? 1 : 0; // damage dealers first, then healers, then tanks
		return KA != KB ? KA < KB : Best(Game->Worth[A].One) > Best(Game->Worth[B].One);
	});
	float MostOne = 1, MostMany = 1;
	for (const APracticeGame::FWorth& One : Game->Worth) if (One.bKnown) { MostOne = FMath::Max(MostOne, Best(One.One)); MostMany = FMath::Max(MostMany, Best(One.Many)); }
	const float Tall = FMath::Min(112.f, 850.f / FMath::Max(1, Order.Num())), R = FMath::Min(40.f, Tall * 0.40f);
	for (int32 n = 0; n < Order.Num(); n++)
	{
		const int32 i = Order[n];
		const RfClass& Class = Game->Classes[i];
		const float Y = Top + 48 + n * Tall, Middle = Y + Tall / 2;
		const bool bOn = i == Game->Hero, bOver = Spot(PX, Y, Left, Tall - 4, [this, i] { Game->Bring(i); });
		if (bOn) { Fill(PX, Y, Left, Tall - 4, Faded(Brass, 0.13f)); Fill(PX, Y, 3, Tall - 4, Brass); }
		else if (bOver) Fill(PX, Y, Left, Tall - 4, Faded(FLinearColor::White, 0.05f));
		Gem(PX + 20 + R, Middle - 2, R, ClassSymbol(Class), ClassColour(FRules::Text(Class.Id)), bOn);
		Head(FRules::Text(Class.Name), PX + 34 + 2 * R, Middle - 10, 22, bOn || bOver ? FLinearColor::White : White);
		if (!Game->Worth[i].bKnown) { Dots(First + 6, Middle); continue; }
		const bool bHeals = Class.Role == RoleHealer;
		auto Show = [&](const RfMeasured& M, float X, float Most)
		{
			const float Big = bHeals ? M.Healing : M.Damage;
			Head(FString::Printf(TEXT("%.1f"), Big), X, Middle - 22, 26, White, 0, false);
			if (bHeals) Symbol(TEXT("role/1"), X + BarW - 9, Middle - 13, 16, Better);
			Thin(X, Middle + 8, BarW, Big / Most, bHeals ? Better : ClassColour(FRules::Text(Class.Id)), 0, 5);
		};
		Show(Game->Worth[i].One, First, MostOne); Show(Game->Worth[i].Many, Second, MostMany);
	}

	// ---- one of them ----
	const RfClass& Hero = Game->Classes[Game->Hero];
	const FLinearColor Colour = ClassColour(FRules::Text(Hero.Id));
	const float X = PX + Page * 0.5f, W = Page * 0.5f, In = X + 32, Room = W - 64, ColumnA = In + Room * 0.50f, ColumnB = In + Room * 0.77f, Each = Room * 0.23f;
	Sheet(X, Top, W, 920);
	Shine(In + 50, Top + 74, 130, Faded(Colour, 0.35f));
	Gem(In + 50, Top + 74, 50, ClassSymbol(Hero), Colour);
	Head(FRules::Text(Hero.Name), In + 122, Top + 48, 34, FLinearColor::White);
	Symbol(RoleSymbol(Hero), In + 132, Top + 98, 20, Grey);
	if (!Game->Mine.bKnown) { Dots(ColumnA, Top + 74); return; }
	const RfMeasured& One = Game->Mine.One; const RfMeasured& Five = Game->Mine.Many;
	const bool bHeals = Hero.Role == RoleHealer;
	auto Sum = [&](const RfMeasured& M, float At, const TCHAR* What, const FString& Number)
	{
		Symbol(What, At + 10, Top + 46, 20, Brass);
		Head(Number, At + 28, Top + 39, 17, Brass);
		Head(FString::Printf(TEXT("%.1f"), bHeals ? M.Healing : M.Damage), At, Top + 66, 44, bHeals ? Better : FLinearColor::White, 0, false);
		const float Other = bHeals ? M.Damage : M.Healing;
		if (Other > 0.05f) { Symbol(bHeals ? TEXT("role/2") : TEXT("role/1"), At + 9, Top + 121, 16, bHeals ? Hurt : Better); Say(FString::Printf(TEXT("%.1f"), Other), At + 24, Top + 110, 12, Grey); }
	};
	Sum(One, ColumnA, TEXT("key/one_target"), TEXT("1 target")); Sum(Five, ColumnB, TEXT("key/five_targets"), FString::Printf(TEXT("%d targets"), APracticeGame::Many));

	// each spell once, with both numbers
	struct FPart { int32 Name; float One, Many, Uses, ManyUses; };
	TArray<FPart> Parts;
	auto Take = [&](const RfMeasured& M, bool bMany)
	{
		for (int32 i = 0; i < M.Count; i++)
		{
			FPart* Part = Parts.FindByPredicate([&](const FPart& P) { return P.Name == M.Names[i]; });
			if (!Part) { Parts.Add({ M.Names[i], 0, 0, 0, 0 }); Part = &Parts.Last(); }
			(bMany ? Part->Many : Part->One) = M.Amounts[i];
			(bMany ? Part->ManyUses : Part->Uses) = M.Uses[i];
		}
	};
	Take(One, false); Take(Five, true);
	Parts.RemoveAll([](const FPart& P) { return P.One + P.Many < 0.05f; });
	Parts.StableSort([](const FPart& A, const FPart& B) { return A.One + A.Many > B.One + B.Many; });
	float HighOne = 0.1f, HighMany = 0.1f;
	for (const FPart& Part : Parts) { HighOne = FMath::Max(HighOne, Part.One); HighMany = FMath::Max(HighMany, Part.Many); }
	const float SpellTop = Top + 160;
	for (int32 i = 0; i < FMath::Min(8, Parts.Num()); i++)
	{
		const FPart& Part = Parts[i];
		const float Y = SpellTop + i * 50;
		const FString Name = FRules::Text(Part.Name);
		const RfAction* Spell = Game->Actions.FindByPredicate([&](const RfAction& A) { return A.Name == Part.Name; });
		const bool bOver = Over(In, Y, Room, 50);
		if (bOver) Fill(In - 12, Y + 1, Room + 24, 48, Faded(FLinearColor::White, 0.05f));
		Gem(In + 21, Y + 25, 21, Name, Spell && Spell->Id ? AFightDirector::ColourOf(Spell->School) : Bronze);
		Say(Name, In + 56, Y + 14, Fit(Name, 13, ColumnA - In - 70), White);
		const FLinearColor Of = Spell && Spell->Heals ? Better : bHeals && !Spell ? Better : Hurt;
		auto Column = [&](float Amount, float Uses, float High, float At)
		{
			Say(Amount > 0.05f ? FString::Printf(TEXT("%.1f"), Amount) : FString(TEXT("0")), At, Y + 8, 13, Amount > 0.05f ? White : Grey);
			if (bOver && Uses > 0) Say(FString::Printf(TEXT("%.1f / min"), Uses), At + Each, Y + 10, 10, Brass, 1, false);
			Thin(At, Y + 34, Each, Amount / High, Of);
		};
		Column(Part.One, Part.Uses, HighOne, ColumnA); Column(Part.Many, Part.ManyUses, HighMany, ColumnB);
	}

	// what each talent changes by itself
	const float TalentTop = Top + 586;
	Section(TEXT("Talents"), In, TalentTop, Room);
	auto Worth = [&](const RfMeasured& M) { return bHeals ? M.Healing : M.Damage; };
	TMap<int32, int32> Count;
	for (const RfTalent& Talent : Game->Talents) Count.FindOrAdd(Talent.Row)++;
	const float Deep = FMath::Min(80.f, 270.f / FMath::Max(1, Count.Num()) - 6), Radius = FMath::Min(30.f, Deep / 2 - 1);
	int32 Side = 0;
	for (int32 i = 0; i < Game->Talents.Num() && i < Game->With.Num(); i++)
	{
		const RfTalent& Talent = Game->Talents[i];
		Side = i && Talent.Row == Game->Talents[i - 1].Row ? Side + 1 : 0;
		const float Half = (Room - 12 * (Count[Talent.Row] - 1)) / Count[Talent.Row], TX = In + Side * (Half + 12), Y = TalentTop + 50 + Talent.Row * (Deep + 6), SX = TX + 2 * Radius + 20;
		const FString Name = FRules::Text(Talent.Name);
		const bool bOn = Game->IsChosen(Talent), bOver = Spot(TX, Y, Half, Deep, [this, Talent] { Game->Choose(Talent); });
		Fill(TX, Y, Half, Deep, Faded(FLinearColor::White, bOver ? 0.07f : 0.03f));
		Frame(TX, Y, Half, Deep, 1, bOn ? Glint : bOver ? Bronze : Faded(Hair, 0.5f));
		Gem(TX + Radius + 8, Y + Deep / 2, Radius, Name, bOver ? Brass : Bronze, bOn);
		Say(Name, SX, Y + Deep * 0.5f - 18, Fit(Name, 12, Half - 2 * Radius - 26), bOn ? Glint : White);
		if (bOver) Tip(Name, FRules::Text(Talent.Text), TX - 352, Y);
		if (!Game->With[i].bKnown || !Game->Worth[Game->Hero].bKnown) { Dots(SX + 6, Y + Deep * 0.5f + 12); continue; }
		auto Change = [&](const RfMeasured& Now, const RfMeasured& Before, float At, const TCHAR* What)
		{
			const float By = (Worth(Now) / FMath::Max(0.1f, Worth(Before)) - 1) * 100;
			const bool bSame = FMath::Abs(By) < 1;
			Symbol(What, At + 8, Y + Deep * 0.5f + 11, 15, Grey);
			Say(bSame ? FString(TEXT("0%")) : FString::Printf(TEXT("%+.0f%%"), By), At + 20, Y + Deep * 0.5f + 1, 12, bSame ? Grey : By > 0 ? Better : Worse);
		};
		Change(Game->With[i].One, Game->Worth[Game->Hero].One, SX, TEXT("key/one_target"));
		Change(Game->With[i].Many, Game->Worth[Game->Hero].Many, SX + FMath::Min(90.f, (Half - 2 * Radius - 20) / 2), TEXT("key/five_targets"));
	}
}
