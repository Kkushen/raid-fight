#include "LoungeGame.h"

#include "Camera/CameraComponent.h"
#include "Camera/PlayerCameraManager.h"
#include "Components/PointLightComponent.h"
#include "Components/SkeletalMeshComponent.h"
#include "Engine/Canvas.h"
#include "Engine/StaticMeshActor.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "Fighter.h"
#include "Kismet/GameplayStatics.h"
#include "Looks.h"
#include "Rules.h"
#include "TimerManager.h"

using namespace Paints;

DEFINE_LOG_CATEGORY_STATIC(LogLounge, Log, All);

namespace
{
	constexpr int32 RaidSize = 5;
	const TCHAR* Difficulties[] = { TEXT("Normal"), TEXT("Heroic"), TEXT("Mythic") };

	/** What somebody says when they get something. */
	FString Thank(const FString& Temper, bool bBetter)
	{
		if (!bBetter) return TEXT("If you say so. I liked my old one.");
		static const TMap<FString, const TCHAR*> All = {
			{ TEXT("Rock"), TEXT("Good.") }, { TEXT("Perfectionist"), TEXT("I had already worked out that it should be mine.") }, { TEXT("Brawler"), TEXT("Ha! Now where is that boss?") },
			{ TEXT("Diva"), TEXT("Finally. Did everybody see that?") }, { TEXT("Nervous wreck"), TEXT("For me? Are you sure? I'll be careful with it.") }, { TEXT("Hothead"), TEXT("Let me try it. Now.") },
			{ TEXT("Joker"), TEXT("I'll name it after you. No refunds.") }, { TEXT("Newcomer"), TEXT("My first real one! Thank you!") }, { TEXT("Meter-watcher"), TEXT("This is going to look good in the numbers.") } };
		const TCHAR* const* Found = All.Find(Temper);
		return Found ? *Found : TEXT("Thank you. I'll make it count.");
	}

	/** What somebody says when the raid leader comes over. */
	FString Line(const FString& Temper)
	{
		static const TMap<FString, const TCHAR*> All = {
			{ TEXT("Veteran"), TEXT("I have seen worse bosses than this one. Tell me where to stand.") },
			{ TEXT("Hothead"), TEXT("Can we go? I want to hit something.") },
			{ TEXT("Soldier"), TEXT("Your call, my feet. That's how it works.") },
			{ TEXT("Daydreamer"), TEXT("Hm? Oh. Were you talking to me the whole time?") },
			{ TEXT("Diva"), TEXT("Just make sure everybody sees my numbers afterwards.") },
			{ TEXT("Nervous wreck"), TEXT("The big swing. How big is it, exactly? Never mind. Don't tell me.") },
			{ TEXT("Joker"), TEXT("If I die first, tell them it was a tactic.") },
			{ TEXT("Rock"), TEXT("Ready.") },
			{ TEXT("Perfectionist"), TEXT("We lost four seconds in the last phase. I wrote it down.") },
			{ TEXT("Newcomer"), TEXT("I read everything about this fight. Twice!") },
			{ TEXT("Meter-watcher"), TEXT("Who did the most last time? I'm only asking.") },
			{ TEXT("Night owl"), TEXT("Is it evening already? Good. Now I'm awake.") },
			{ TEXT("Brawler"), TEXT("Less talking. More boss.") },
		};
		const TCHAR* const* Found = All.Find(Temper);
		return Found ? *Found : TEXT("Good to see you.");
	}
}

const ALoungeGame::FGoal ALoungeGame::Bosses[7] = {
	{ TEXT("brannoch"), TEXT("Brannoch, the Gatebreaker"), TEXT("Your five. Slow and forgiving, start here"), 5 },
	{ TEXT("ashka"), TEXT("Ashka, Mother of the Pack"), TEXT("Your five. Her pups hunt together"), 5 },
	{ TEXT("morvane"), TEXT("Morvane, the Ashbound"), TEXT("20 raiders, borrowed for now"), 20 }, { TEXT("ysolde"), TEXT("Ysolde, the Hoarfrost Queen"), TEXT("20 raiders, borrowed for now"), 20 },
	{ TEXT("gravemaw"), TEXT("Gravemaw, the Bone Colossus"), TEXT("20 raiders, borrowed for now"), 20 }, { TEXT("voltharax"), TEXT("Voltharax, the Hollow Storm"), TEXT("20 raiders, borrowed for now"), 20 },
	{ TEXT("dummy"), TEXT("Training yard"), TEXT("Watch one hero perform every spell, and compare classes"), 1 } };

// ---- the room ----

ALoungeGame::ALoungeGame()
{
	PlayerControllerClass = ALoungePlayer::StaticClass();
	DefaultPawnClass = ALoungeCamera::StaticClass();
	HUDClass = ALoungeHud::StaticClass();
	Things = { { TEXT("Chest"), TEXT("Loot"), EKeys::L }, { TEXT("Book"), TEXT("Roster"), EKeys::R }, { TEXT("Board"), TEXT("Notice board"), EKeys::N }, { TEXT("Table"), TEXT("War table"), EKeys::B } };
}

void ALoungeGame::BeginPlay()
{
	Super::BeginPlay();
	for (TActorIterator<AActor> It(GetWorld()); It; ++It)
	{
		for (FThing& Thing : Things)
			if (It->ActorHasTag(Thing.Tag))
				if (UPrimitiveComponent* Part = Cast<UPrimitiveComponent>(It->GetRootComponent()))
				{
					Thing.Parts.Add(Part);
					Thing.Room += Part->Bounds.GetBox();
				}
		if (UPointLightComponent* Lamp = It->FindComponentByClass<UPointLightComponent>()) Flames.Add({ Lamp, Lamp->Intensity, FMath::FRand() * 100 });
	}
	for (const FThing& Thing : Things) if (Thing.Parts.IsEmpty()) UE_LOGF(LogLounge, Error, "The lounge has no %ls. Run make_lounge.py.", Thing.Tag);

	Rules = MakeShareable(FRules::StartGuild(Bosses[0].Id, 0, 1, true).Release());
	if (!Rules) return;
	Reread();
	Persons = Rules->People();
	// centimetres, then where they look. Between its two places somebody walks in a straight line, so nothing may stand there.
	Guests = {
		{ 0, { { -170, -330 }, { -170, -330 } }, { { 0.4f, -1 }, { 0.4f, -1 } } },
		{ 1, { { -110, 70 }, { -110, 70 } }, { { 1, -0.1f }, { 1, -0.1f } } },
		{ 2, { { 262, 120 }, { 200, 380 } }, { { 1, -0.35f }, { -0.7f, -0.6f } } },
		{ 3, { { 130, -300 }, { 130, -300 } }, { { -1, -0.1f }, { -1, -0.1f } } },
		{ 4, { { -400, 200 }, { -170, 330 } }, { { -1, -0.8f }, { 1, -0.3f } } },
	};
	TMap<FString, int32> Seen;
	TArray<int32> Picks;
	for (const RfUnit& Unit : Rules->Units) Picks.Add(Seen.FindOrAdd(FRules::Text(Unit.Kind))++);
	for (FGuest& Guest : Guests)
	{
		if (!Rules->Units.IsValidIndex(Guest.Index)) continue;
		const RfUnit& Unit = Rules->Units[Guest.Index];
		AFighter* Body = GetWorld()->SpawnActor<AFighter>();
		FFighterLook Look = LoadLook(CastFor(FRules::Text(Unit.Kind), Unit.Role, Picks[Guest.Index]));
		if (Look.Rest) Look.Idle = Look.Rest;
		Body->Dress(Look, 1);
		Guest.Now = Guest.Spots[0];
		Guest.Until = FMath::FRandRange(6.f, 20.f);
		Body->Place(Guest.Now, Guest.Looks[0], false);
		Body->Snap();
		Bodies.Add(Body);
	}
}

void ALoungeGame::Reread()
{
	Members = FGuild::Members();
	Chest = FGuild::Chest();
	Worn.Reset();
	for (const RfMember& One : Members) Worn.Add(FGuild::Worn(FRules::Text(One.Id)));
	Picked = FMath::Clamp(Picked, 0, FMath::Max(0, Chest.Num() - 1));
	Above0 = FMath::Clamp(Above0, 0, LastAbove());
	Gains = Chest.IsEmpty() ? TArray<RfGain>() : FGuild::Gains(FRules::Text(Chest[Picked].Id));
}

void ALoungeGame::Give(int32 To)
{
	if (!Chest.IsValidIndex(Picked) || !Members.IsValidIndex(To)) return;
	const bool bBetter = Gains.IsValidIndex(To) && Gains[To].Gain > 0;
	const FString Who = FRules::Text(Members[To].Name), What = FRules::Text(Chest[Picked].Name);
	if (!FGuild::Give(FRules::Text(Chest[Picked].Id), FRules::Text(Members[To].Id))) return;
	Thanks = FString::Printf(TEXT("%ls takes %ls. \u201C%ls\u201D"), *Who, *What, *Thank(Persons.IsValidIndex(To) ? FRules::Text(Persons[To].Temper) : FString(), bBetter));
	Reread();
}

void ALoungeGame::Tick(float Seconds)
{
	Super::Tick(Seconds);
	const float Beat = GetWorld()->GetTimeSeconds();
	for (const FFlame& Flame : Flames)
		if (UPointLightComponent* Lamp = Flame.Lamp.Get())
			Lamp->SetIntensity(Flame.Power * (1 + 0.13f * FMath::PerlinNoise1D((Beat + Flame.Offset) * 3.1f) + 0.08f * FMath::PerlinNoise1D((Beat + Flame.Offset) * 9.7f)));

	constexpr float Pace = 260; // cm a second
	for (Left += Seconds; Left >= FRules::StepSeconds; Left -= FRules::StepSeconds)
		for (int32 i = 0; i < Bodies.Num(); i++)
		{
			FGuest& Guest = Guests[i];
			if ((Guest.Until -= FRules::StepSeconds) <= 0 && !Guest.bWalks)
			{
				Guest.bWalks = Guest.Spots[0] != Guest.Spots[1];
				Guest.At = 1 - Guest.At;
				Guest.Until = FMath::FRandRange(12.f, 30.f);
			}
			const FVector2D To = Guest.Spots[Guest.At] - Guest.Now;
			const float Step = Pace * FRules::StepSeconds;
			if (Guest.bWalks && To.Size() > Step) Guest.Now += To.GetSafeNormal() * Step;
			else { Guest.Now = Guest.Spots[Guest.At]; Guest.bWalks = false; }
			Bodies[i]->Place(Guest.Now, Guest.Looks[Guest.At].GetSafeNormal(), Guest.bWalks);
		}
	for (AFighter* Body : Bodies) Body->Show(Left / FRules::StepSeconds, Seconds);
}

EPlace ALoungeGame::Under(const FVector& From, const FVector& Way) const
{
	const FVector To = From + Way * 5000;
	EPlace Best = EPlace::Nothing;
	double Nearest = TNumericLimits<double>::Max();
	auto Try = [&](const FBox& Room, EPlace What)
	{
		FVector At, Normal;
		float Part;
		if (Room.IsValid && FMath::LineExtentBoxIntersection(Room, From, To, FVector::ZeroVector, At, Normal, Part) && Part < Nearest) { Nearest = Part; Best = What; }
	};
	for (int32 i = 0; i < Things.Num(); i++) Try(Things[i].Room.ExpandBy(4), (EPlace)i);
	for (int32 i = 0; i < Bodies.Num(); i++)
	{
		const FVector Feet = Bodies[i]->GetActorLocation();
		Try(FBox(Feet - FVector(38, 38, 0), Feet + FVector(38, 38, Bodies[i]->Height())), (EPlace)((int32)EPlace::Raider + Guests[i].Index));
	}
	return Best;
}

void ALoungeGame::Light(EPlace What, bool bOn)
{
	auto Mark = [bOn](UPrimitiveComponent* Part) { if (Part) { Part->SetCustomDepthStencilValue(1); Part->SetRenderCustomDepth(bOn); } };
	if (Things.IsValidIndex((int32)What)) for (const auto& Part : Things[(int32)What].Parts) Mark(Part.Get());
	for (int32 i = 0; i < Bodies.Num(); i++) if ((int32)What == (int32)EPlace::Raider + Guests[i].Index) Mark(Bodies[i]->Body);
}

FVector ALoungeGame::Above(EPlace What) const
{
	if (Things.IsValidIndex((int32)What)) { const FBox& Room = Things[(int32)What].Room; return FVector(Room.GetCenter().X, Room.GetCenter().Y, Room.Max.Z + 25); }
	for (int32 i = 0; i < Bodies.Num(); i++) if ((int32)What == (int32)EPlace::Raider + Guests[i].Index) return Bodies[i]->GetActorLocation() + FVector(0, 0, Bodies[i]->Height() + 25);
	return FVector::ZeroVector;
}

AFighter* ALoungeGame::Body(int32 Index) const
{
	for (int32 i = 0; i < Bodies.Num(); i++) if (Guests[i].Index == Index) return Bodies[i];
	return nullptr;
}

const RfUnit* ALoungeGame::Who(EPlace What) const
{
	const int32 Index = (int32)What - (int32)EPlace::Raider;
	return Rules && Index >= 0 && Index < RaidSize && Rules->Units.IsValidIndex(Index) ? &Rules->Units[Index] : nullptr;
}

void ALoungeGame::SetOut()
{
	if (bLeaving) return;
	bLeaving = true;
	if (APlayerController* Player = GetWorld()->GetFirstPlayerController()) Player->PlayerCameraManager->StartCameraFade(0, 1, 0.7f, FLinearColor::Black, false, true);
	FTimerHandle Go;
	GetWorldTimerManager().SetTimer(Go, FTimerDelegate::CreateWeakLambda(this, [this]
	{
		if (Bosses[Boss].Size == 1) { UGameplayStatics::OpenLevel(this, TEXT("/Game/Raid/Arena"), true, TEXT("game=/Script/Raid.PracticeGame")); return; }
		UGameplayStatics::OpenLevel(this, TEXT("/Game/Raid/Arena"), true, FString::Printf(TEXT("Boss=%ls?Size=%d?Difficulty=%d%ls"), Bosses[Boss].Id, Bosses[Boss].Size, Bosses[Boss].Size == 5 ? Difficulty : 0, Bosses[Boss].Size == 5 ? TEXT("?Guild") : TEXT("")));
	}), 0.75f, false);
}

// ---- the player ----

void ALoungePlayer::Open(EPlace What)
{
	if (What == EPlace::Roster && (int32)Opened >= (int32)EPlace::Raider) What = Opened; // the same page
	Opened = Opened == What ? EPlace::Nothing : What;
	Since = 0;
}

void ALoungePlayer::PlayerTick(float Seconds)
{
	Super::PlayerTick(Seconds);
	ALoungeGame* Game = GetWorld()->GetAuthGameMode<ALoungeGame>();
	ALoungeHud* Hud = Cast<ALoungeHud>(GetHUD());
	if (!Game || !Hud) return;
	Since += Seconds;
	if (bTaken) return;

	EPlace Now = EPlace::Nothing;
	FVector From, Way;
	if (!Hud->Covers(Mouse) && DeprojectScreenPositionToWorld(Mouse.X, Mouse.Y, From, Way)) Now = Game->Under(From, Way);
	if (Now != Hovered) { Game->Light(Hovered, false); Game->Light(Now, true); Hovered = Now; }
	CurrentMouseCursor = Hovered == EPlace::Nothing ? EMouseCursor::Default : EMouseCursor::Hand;

	if (WasInputKeyJustPressed(EKeys::LeftMouseButton))
	{
		if (Hud->Click(Mouse) || Hud->Covers(Mouse)) {}
		else if (Hovered != EPlace::Nothing) Open(Hovered);
		else Opened = EPlace::Nothing;
	}
	for (int32 i = 0; i < Game->Things.Num(); i++) if (WasInputKeyJustPressed(Game->Things[i].Key)) Open((EPlace)i);
	if (WasInputKeyJustPressed(EKeys::Escape)) Opened = EPlace::Nothing;
	if (Opened == EPlace::Loot)
	{
		const int32 By = (WasInputKeyJustPressed(EKeys::MouseScrollDown) ? 1 : 0) - (WasInputKeyJustPressed(EKeys::MouseScrollUp) ? 1 : 0);
		Game->Above0 = FMath::Clamp(Game->Above0 + By * ALoungeGame::ChestAcross, 0, Game->LastAbove());
	}
	if (Opened == EPlace::War)
	{
		if (WasInputKeyJustPressed(EKeys::D)) Game->Difficulty = (Game->Difficulty + 1) % 3;
		const FKey Numbers[] = { EKeys::One, EKeys::Two, EKeys::Three, EKeys::Four, EKeys::Five, EKeys::Six, EKeys::Seven, EKeys::Eight, EKeys::Nine };
		for (int32 i = 0; i < FMath::Min<int32>(UE_ARRAY_COUNT(Numbers), UE_ARRAY_COUNT(ALoungeGame::Bosses)); i++) if (WasInputKeyJustPressed(Numbers[i])) Game->Boss = i;
		if (WasInputKeyJustPressed(EKeys::Enter)) Game->SetOut();
	}
}

ALoungeCamera::ALoungeCamera()
{
	PrimaryActorTick.bCanEverTick = true;
	Camera = CreateDefaultSubobject<UCameraComponent>(TEXT("Camera"));
	RootComponent = Camera;
	Camera->FieldOfView = 58;
}

void ALoungeCamera::Tick(float Seconds)
{
	Super::Tick(Seconds);
	FVector2D Want = FVector2D::ZeroVector;
	if (const ALoungePlayer* Player = Cast<ALoungePlayer>(GetController()))
	{
		int32 W = 0, H = 0;
		Player->GetViewportSize(W, H);
		if (W > 0 && H > 0 && !Player->Mouse.IsZero()) Want = FVector2D(FMath::Clamp(Player->Mouse.X / W, 0.0, 1.0) - 0.5, FMath::Clamp(Player->Mouse.Y / H, 0.0, 1.0) - 0.5);
	}
	Lean = FMath::Vector2DInterpTo(Lean, Want, Seconds, 2.5f);
	const FVector From(Lean.X * 90, 1110 + Lean.Y * 40, 1080), At(Lean.X * 40, -95, 40);
	SetActorLocationAndRotation(From, (At - From).Rotation());
}

// ---- the screens ----

namespace
{
	FString ClassOf(const RfMember& Who) { return FRules::Text(Who.Class); }

	FLinearColor MoodColour(float Mood) { return Mood < 0.4f ? Worse : Mood > 0.7f ? Better : White; }

	const TCHAR* StatSymbols[] = { TEXT("stat/power"), TEXT("stat/crit"), TEXT("stat/toughness"), TEXT("stat/spirit") };
}

FString ALoungeHud::Named(int32 Member) const { return Game->Members.IsValidIndex(Member) ? FRules::Text(Game->Members[Member].Name) : FString(); }

void ALoungeHud::Page()
{
	Shown = FMath::InterpEaseOut(0.f, 1.f, FMath::Clamp(Player->Since / 0.22f, 0.f, 1.f), 3.f);
	bFull = true;
	const float All = FMath::Min(Across - 80, 1840.f);
	PX = (Across - All) / 2;
	LW = All * 0.52f;
	SX = PX + LW + 40;
	SW = All - LW - 40;
	Curtain();
}

void ALoungeHud::DrawNav()
{
	const float Was = Shown;
	Shown = 1;
	Strip();
	float X = 40;
	for (int32 i = 0; i < Game->Things.Num(); i++)
	{
		const FThing& Thing = Game->Things[i];
		const bool bOn = Player->Opened == (EPlace)i || (i == (int32)EPlace::Roster && (int32)Player->Opened >= (int32)EPlace::Raider);
		const FString Name = i == (int32)EPlace::Loot && Game->Chest.Num() ? FString::Printf(TEXT("Loot %d"), Game->Chest.Num()) : FString(Thing.Name);
		X = NavTab(X, Thing.Key.GetDisplayName().ToString(), Name, bOn, [this, i] { Player->Open((EPlace)i); });
	}
	X = NavTab(Across - 40, TEXT("O"), TEXT("Settings"), false, [this] { Player->ShowOptions(true); }, true);
	if (bFull) NavTab(X, TEXT("Esc"), TEXT("Close"), false, [this] { Player->Opened = EPlace::Nothing; }, true);
	Shown = Was;
}

void ALoungeHud::DrawChest()
{
	Page();
	const TArray<RfItem>& Chest = Game->Chest;
	const RfItem& Item = Chest[Game->Picked];
	const int32 Raid = FMath::Min(Game->Members.Num(), Game->Gains.Num());

	// ---- what is in it ----
	Section(TEXT("Loot"), PX, 118, LW);
	constexpr float Gap = 18, Tall = 268;
	const float W = (LW - (ALoungeGame::ChestAcross - 1) * Gap) / ALoungeGame::ChestAcross;
	const int32 Rows = Game->LastAbove() / ALoungeGame::ChestAcross + 1;
	for (int32 i = 0; Rows > 1 && i < Rows; i++) Diamond(PX + LW - 8 - (Rows - 1 - i) * 18, 130, 5, Faded(i == Game->Above0 / ALoungeGame::ChestAcross ? Glint : Bronze, Shown));
	for (int32 n = 0; n < ALoungeGame::ChestSeen && Game->Above0 + n < Chest.Num(); n++)
	{
		const int32 i = Game->Above0 + n;
		const float X = PX + n % ALoungeGame::ChestAcross * (W + Gap), Y = 170 + n / ALoungeGame::ChestAcross * (Tall + Gap);
		const bool bOver = Spot(X, Y, W, Tall, [this, i] { Game->Pick(i); });
		ItemCard(Chest[i], X, Y, W, Tall, i == Game->Picked);
		if (bOver && i != Game->Picked) Card(X, Y, W, Tall, 22, Faded(Brass, Shown), 2);
		if (bOver) Tip(FRules::Text(Chest[i].Name), Chest[i].Text ? FGuild::Says(Chest[i]) + TEXT(". ") + FRules::Text(Chest[i].Text) : FGuild::Says(Chest[i]), X + W / 2 - 170, n < ALoungeGame::ChestAcross ? Y + Tall + 6 : Y - 116);
	}

	// ---- who gets it ----
	int32 Most = 0, Same = 0, Best = INDEX_NONE;
	for (int32 i = 0; i < Raid; i++) if (Game->Gains[i].CanWear && (Best == INDEX_NONE || Game->Gains[i].Gain > Most)) { Most = Game->Gains[i].Gain; Best = i; }
	for (int32 i = 0; i < Raid; i++) if (Game->Gains[i].CanWear && Game->Gains[i].Gain == Most) Same++;
	if (TakerOf != Item.Id || !Game->Members.IsValidIndex(Taker)) { TakerOf = Item.Id; Taker = FMath::Max(0, Best); }
	const float GiveTop = 758;
	Section(TEXT("Give to"), PX, GiveTop, LW);
	const float Step = LW / FMath::Max(1, Raid), R = FMath::Min(58.f, Step * 0.38f);
	for (int32 i = 0; i < Raid; i++)
	{
		const RfGain& Gain = Game->Gains[i];
		const float X = PX + (i + 0.5f) * Step, Y = GiveTop + 110, Lit = Shown * (Gain.CanWear ? 1 : 0.35f);
		const FString Name = Named(i);
		const bool bOver = Spot(X - Step / 2, Y - R, Step, 2 * R + 60, [this, i] { Taker = i; });
		Face(i, ClassOf(Game->Members[i]), X, Y, R, bOver ? Brass : ClassColour(ClassOf(Game->Members[i])), i == Taker, Lit);
		Say(Name, X, Y + R + 5, Fit(Name, 12, Step - 8), Faded(i == Taker ? FLinearColor::White : White, Lit), 0.5f);
		if (!Gain.CanWear) continue;
		const float Under = Y + R + 38;
		if (Gain.Gain == Most && Most > 0 && Same < 3) Say(TEXT("Best"), X, Under - 11, 12, Faded(Better, Shown), 0.5f);
		else if (Gain.Gain > 0) Shape({ FVector2D(X, Under - 5), FVector2D(X + 7, Under + 5), FVector2D(X - 7, Under + 5) }, Faded(Better, Shown));
		else if (Gain.Gain < 0) Shape({ FVector2D(X - 7, Under - 5), FVector2D(X + 7, Under - 5), FVector2D(X, Under + 5) }, Faded(Worse, Shown));
		else Fill(X - 7, Under - 1, 14, 2, Faded(Grey, Shown));
	}
	if (!Game->Thanks.IsEmpty()) { Fill(PX, 1012, 3, 24, Faded(Brass, Shown)); Say(Game->Thanks, PX + 16, 1012, Fit(Game->Thanks, 12, LW - 20), Faded(White, Shown), 0, false); }

	// ---- the piece on them ----
	if (!Game->Members.IsValidIndex(Taker) || !Game->Gains.IsValidIndex(Taker)) return;
	const RfMember& Who = Game->Members[Taker];
	const RfGain& Gain = Game->Gains[Taker];
	const bool bCan = Gain.CanWear != 0;
	const FLinearColor Of = ClassColour(ClassOf(Who));
	const float In = SX + 40, Room = SW - 80;
	Sheet(SX, 118, SW, 920);
	Shine(In + 76, 224, 170, Faded(Of, 0.3f * Shown));
	Face(Taker, ClassOf(Who), In + 76, 224, 76, Of, false, Shown);
	Head(Named(Taker), In + 180, 196, 38, Faded(FLinearColor::White, Shown), 0, false);
	Say(Pretty(ClassOf(Who)), In + 181, 234, 13, Faded(Of, Shown), 0, false);

	// before and after
	const RfItem* Old = Game->Worn[Taker].FindByPredicate([&](const RfItem& Has) { return Has.Slot == Item.Slot; });
	const float Swap = 334;
	auto Piece = [&](const RfItem* It, float X, float Wide1)
	{
		Fill(X, Swap, 76, 76, Faded(Plate, Shown));
		if (It) { Shine(X + 38, Swap + 38, 38, Faded(QualityColour(It->Quality), 0.5f * Shown)); Symbol(FRules::Text(It->Name), X + 38, Swap + 38, 48, Faded(White, Shown), FString::Printf(TEXT("slot/%d"), It->Slot)); }
		else Symbol(FString::Printf(TEXT("slot/%d"), Item.Slot), X + 38, Swap + 38, 44, Faded(White, 0.15f * Shown));
		Frame(X, Swap, 76, 76, 1.5f, Faded(It ? QualityColour(It->Quality) : Hair, Shown));
		const FString Name = It ? FRules::Text(It->Name) : FString(TEXT("Empty"));
		Say(Name, X + 90, Swap + 26, Fit(Name, 12, Wide1 - 92), Faded(It ? White : Grey, Shown));
	};
	const float Half = Room / 2 - 26;
	Piece(Old, In, Half);
	Shape({ FVector2D(In + Room / 2 - 8, Swap + 26), FVector2D(In + Room / 2 + 6, Swap + 38), FVector2D(In + Room / 2 - 8, Swap + 50) }, Faded(Brass, Shown));
	Piece(&Item, In + Room / 2 + 26, Half);

	const struct { const TCHAR* Name; int32 Has, More; const TCHAR* Sign; } Lines[] = {
		{ TEXT("Damage, healing, health"), Who.Power, Gain.Power, TEXT("%") }, { TEXT("Crit"), Who.Crit, Gain.Crit, TEXT("%") }, { TEXT("Toughness"), Who.Toughness, Gain.Toughness, TEXT("%") }, { TEXT("Spirit"), Who.Spirit, Gain.Spirit, TEXT("") } };
	int32 High = 10;
	for (const auto& Stat : Lines) High = FMath::Max(High, Stat.Has + FMath::Max(0, Stat.More) + 2);
	for (int32 i = 0; i < 4; i++)
	{
		const auto& Stat = Lines[i];
		const float Y = 466 + i * 72;
		const int32 More = bCan ? Stat.More : 0;
		Symbol(StatSymbols[i], In + 14, Y + 12, 26, Faded(White, Shown));
		Say(Stat.Name, In + 42, Y, 14, Faded(White, Shown), 0, false);
		Say(FString::Printf(TEXT("%d%ls"), Stat.Has, Stat.Sign), In + Room - 84, Y, 14, Faded(White, Shown), 1);
		if (More) Say(FString::Printf(TEXT("%+d%ls"), More, Stat.Sign), In + Room, Y, 14, Faded(More > 0 ? Better : Worse, Shown), 1);
		Thin(In, Y + 34, Room, (float)Stat.Has / High, Faded(White, Shown), (float)More / High);
	}
	if (Item.Text && bCan)
	{
		const float End = Tell(FRules::Text(Item.Text), In + 18, 768, Room - 20, 12, Faded(Glint, Shown));
		Fill(In, 768, 3, End - 768, Faded(Brass, Shown));
	}
	const float Y = 918, H = 76;
	const bool bOver = Over(In, Y, Room, H) && bCan;
	if (bCan) Spot(In, Y, Room, H, [this] { Game->Give(Taker); TakerOf = 0; });
	Press(In, Y, Room, H, bCan ? TEXT("Give to ") + Named(Taker) : FString(TEXT("Cannot use it")), bOver, bCan);
}

void ALoungeHud::DrawRoster(int32 Index)
{
	Page();
	const int32 Count = Game->Members.Num();
	if (!Game->Members.IsValidIndex(Index)) return;
	Section(TEXT("Raiders"), PX, 118, LW);
	const int32 Columns = Count > 6 ? 4 : 3;
	constexpr float Gap = 30;
	const float Size = (LW - (Columns - 1) * Gap) / Columns;
	for (int32 i = 0; i < Count; i++)
	{
		const RfMember& Who = Game->Members[i];
		const float X = PX + i % Columns * (Size + Gap), Y = 172 + i / Columns * (Size + 74);
		const bool bOver = Spot(X, Y, Size, Size + 34, [this, i] { Player->Opened = (EPlace)((int32)EPlace::Raider + i); });
		const FLinearColor Of = ClassColour(ClassOf(Who));
		Painting(i, ClassOf(Who), X, Y, Size, Shown * (i == Index || bOver ? 1 : 0.8f));
		Fill(X, Y + Size - 54, Size, 54, Faded(Night, 0.85f * Shown));
		Symbol(TEXT("class/") + ClassOf(Who), X + 30, Y + Size - 27, 28, Faded(Of, Shown));
		Say(Named(i), X + 56, Y + Size - 41, Fit(Named(i), 15, Size - 66), Faded(White, Shown));
		Frame(X, Y, Size, Size, i == Index ? 3 : 1.5f, Faded(i == Index ? FLinearColor::White : bOver ? Brass : Hair, Shown));
		Fill(X, Y + Size + 8, Size * FMath::Clamp(Who.Mood, 0.f, 1.f), 3, Faded(MoodColour(Who.Mood), Shown));
		if (Who.Power) Symbol(StatSymbols[0], X + Size - 62, Y + Size + 28, 18, Faded(Brass, Shown));
		if (Who.Power) Say(FString::Printf(TEXT("+%d%%"), Who.Power), X + Size, Y + Size + 17, 12, Faded(Brass, Shown), 1);
		Say(Who.Mood < 0.4f ? TEXT("Unhappy") : Who.Mood > 0.7f ? TEXT("Happy") : TEXT("Fine"), X, Y + Size + 17, 12, Faded(MoodColour(Who.Mood), Shown), 0, false);
	}

	// ---- one of them ----
	const RfMember& Who = Game->Members[Index];
	const FLinearColor Of = ClassColour(ClassOf(Who));
	const float In = SX + 40, Room = SW - 80;
	Sheet(SX, 118, SW, 920);
	Shine(In + 80, 236, 180, Faded(Of, 0.22f * Shown));
	Ring(In + 80, 236, 76, 7, 1, Faded(Hair, Shown));
	Ring(In + 80, 236, 76, 7, Who.Mood, Faded(MoodColour(Who.Mood), Shown));
	Head(FString::Printf(TEXT("%.0f%%"), Who.Mood * 100), In + 80, 214, 42, Faded(FLinearColor::White, Shown), 0.5f, false);
	Say(TEXT("Mood"), In + 80, 250, 11, Faded(Grey, Shown), 0.5f, false);
	Head(Named(Index), In + 196, 178, 42, Faded(FLinearColor::White, Shown), 0, false);
	const RfUnit* Unit1 = Game->Raid()->Units.FindByPredicate([&](const RfUnit& U) { return U.Name == Who.Name; });
	const RfPerson* Person = Game->People().IsValidIndex(Index) ? &Game->People()[Index] : nullptr;
	Say(Pretty(ClassOf(Who)), In + 197, 218, 14, Faded(Of, Shown), 0, false);
	if (Person) Say(FRules::Text(Person->Temper), In + 212 + Wide(Pretty(ClassOf(Who)), 14), 218, 14, Faded(Grey, Shown), 0, false);
	Symbol(TEXT("role/2"), In + 206, 268, 20, Faded(Grey, Shown)); Say(FString::FromInt(Who.Kills), In + 224, 256, 13, Faded(White, Shown));
	Symbol(TEXT("key/dead"), In + 282, 268, 20, Faded(Grey, Shown)); Say(FString::FromInt(Who.Deaths), In + 300, 256, 13, Faded(White, Shown));
	if (Person)
	{
		Fill(In, 346, 3, 24, Faded(Of, Shown));
		const FString Words = TEXT("\u201C") + Line(FRules::Text(Person->Temper)) + TEXT("\u201D");
		Say(Words, In + 18, 346, Fit(Words, 13, Room - 20), Faded(White, Shown), 0, false);
		const struct { const TCHAR* Name; const TCHAR* Symbol; float Value; } Traits[] = { { TEXT("Awareness"), TEXT("trait/awareness"), Person->Awareness }, { TEXT("Composure"), TEXT("trait/composure"), Person->Composure }, { TEXT("Discipline"), TEXT("trait/discipline"), Person->Discipline }, { TEXT("Greed"), TEXT("trait/greed"), Person->Greed } };
		Section(TEXT("Character"), In, 410, Room);
		for (int32 i = 0; i < 4; i++)
		{
			const float X = In + i % 2 * (Room / 2 + 16), W = Room / 2 - 16, Y = 466 + i / 2 * 70;
			Symbol(Traits[i].Symbol, X + 14, Y + 12, 26, Faded(White, Shown));
			Say(Traits[i].Name, X + 40, Y, 14, Faded(White, Shown), 0, false);
			Say(FString::Printf(TEXT("%.0f"), Traits[i].Value * 10), X + W, Y, 14, Faded(White, Shown), 1);
			Thin(X, Y + 34, W, Traits[i].Value, Faded(i == 3 ? Hurt : White, Shown));
		}
	}
	if (Unit1 && Unit1->Special)
	{
		const FString Special = FRules::Text(Unit1->Special);
		Section(TEXT("Special"), In, 622, Room);
		Gem(In + 34, 706, 34, Special, Faded(Of, Shown), false, Shown);
		Say(Special, In + 84, 694, 16, Faded(White, Shown));
	}
	Section(TEXT("Gear"), In, 776, Room);
	const float Step = Room / 5, Box1 = FMath::Min(108.f, Step - 18);
	if (!Game->Worn.IsValidIndex(Index)) return;
	for (int32 Slot = 0; Slot < 5; Slot++)
	{
		const RfItem* Has = Game->Worn[Index].FindByPredicate([&](const RfItem& Item) { return Item.Slot == Slot; });
		const float X = In + Slot * (Room - Box1) / 4, Y = 834;
		const FString SlotSymbol = FString::Printf(TEXT("slot/%d"), Slot);
		Fill(X, Y, Box1, Box1, Faded(Plate, Shown));
		if (Has) { Shine(X + Box1 / 2, Y + Box1 / 2, Box1 / 2, Faded(QualityColour(Has->Quality), 0.5f * Shown)); Symbol(FRules::Text(Has->Name), X + Box1 / 2, Y + Box1 / 2, Box1 * 0.62f, Faded(White, Shown), SlotSymbol); }
		else Symbol(SlotSymbol, X + Box1 / 2, Y + Box1 / 2, Box1 * 0.5f, Faded(White, 0.12f * Shown));
		Frame(X, Y, Box1, Box1, 1.5f, Faded(Has ? QualityColour(Has->Quality) : Hair, Shown));
		if (Has) ItemStats(*Has, X + Box1 / 2, Y + Box1 + 12);
		if (Has && Over(X, Y, Box1, Box1)) Tip(FRules::Text(Has->Name), Has->Text ? FRules::Text(Has->Text) : FGuild::Says(*Has), X + Box1 / 2 - 170, Y - 116);
	}
}

void ALoungeHud::DrawWar()
{
	Page();
	constexpr int32 Count = UE_ARRAY_COUNT(ALoungeGame::Bosses);
	Section(TEXT("War table"), PX, 118, LW);
	const float Tall = FMath::Min(112.f, 860.f / Count), R = FMath::Min(42.f, Tall * 0.4f);
	auto Symbols = [](int32 i) { return FString(TEXT("boss/")) + ALoungeGame::Bosses[i].Id; };
	for (int32 i = 0; i < Count; i++)
	{
		const float Y = 166 + i * Tall, Middle = Y + Tall / 2;
		const bool bOn = Game->Boss == i, bOver = Spot(PX, Y, LW, Tall - 4, [this, i] { Game->Boss = i; });
		if (bOn) { Fill(PX, Y, LW, Tall - 4, Faded(Brass, 0.13f * Shown)); Fill(PX, Y, 3, Tall - 4, Faded(Brass, Shown)); }
		else if (bOver) Fill(PX, Y, LW, Tall - 4, Faded(FLinearColor::White, 0.05f * Shown));
		FString First, Second;
		Halves(ALoungeGame::Bosses[i].Name, First, Second);
		Gem(PX + 24 + R, Middle - 2, R, Symbols(i), Bronze, bOn, Shown);
		Head(First, PX + 48 + 2 * R, Middle - (Second.IsEmpty() ? 10 : 20), 24, Faded(bOn || bOver ? FLinearColor::White : White, Shown));
		if (!Second.IsEmpty()) Head(Second, PX + 48 + 2 * R, Middle + 9, 15, Faded(Brass, Shown));
		if (i < 9) KeyBox(PX + LW - 40, Middle - 14, FString::FromInt(i + 1), Faded(Brass, Shown));
		if (ALoungeGame::Bosses[i].Size < 2) continue;
		Symbol(TEXT("key/roster"), PX + LW - 110, Middle - 2, 24, Faded(Grey, Shown));
		Say(FString::FromInt(ALoungeGame::Bosses[i].Size), PX + LW - 92, Middle - 13, 13, Faded(Grey, Shown));
	}

	const ALoungeGame::FGoal& Goal = ALoungeGame::Bosses[Game->Boss];
	const float In = SX + 40, Room = SW - 80, Middle = SX + SW / 2;
	FString First, Second;
	Halves(Goal.Name, First, Second);
	Sheet(SX, 118, SW, 920);
	Shine(Middle, 370, 330, Faded(Hurt, 0.4f * Shown));
	Diamond(Middle, 370, 190, Faded(Bronze, 0.7f * Shown), 1);
	Ring(Middle, 370, 150, 1, 1, Faded(Bronze, 0.6f * Shown));
	Gem(Middle, 370, 120, Symbols(Game->Boss), Brass, false, Shown);
	Head(First, Middle, 592, 46, Faded(FLinearColor::White, Shown), 0.5f);
	if (!Second.IsEmpty()) Head(Second, Middle, 646, 22, Faded(Brass, Shown), 0.5f);
	if (Goal.Size == 5)
		for (int32 i = 0; i < 3; i++)
		{
			const float W = (Room - 32) / 3, X = In + i * (W + 16), Y = 742;
			const bool bOn = Game->Difficulty == i, bOver = Spot(X, Y, W, 84, [this, i] { Game->Difficulty = i; });
			Fill(X, Y, W, 84, Faded(bOn ? Brass : FLinearColor::White, (bOn ? 0.16f : bOver ? 0.07f : 0.03f) * Shown));
			Frame(X, Y, W, 84, bOn ? 2 : 1, Faded(bOn ? Glint : bOver ? Brass : Hair, Shown));
			for (int32 n = 0; n <= i; n++) Diamond(X + W / 2 + (n - i / 2.f) * 22, Y + 26, 8, Faded(bOn ? Hurt : Bronze, Shown));
			Head(Difficulties[i], X + W / 2, Y + 49, 20, Faded(bOn ? FLinearColor::White : White, Shown), 0.5f);
		}
	const float Y = 918, H = 76;
	const bool bOver = Spot(In, Y, Room, H, [this] { Game->SetOut(); });
	Press(In, Y, Room, H, TEXT("Set out"), bOver);
	KeyBox(In + Room - 74, Y + H / 2 - 12, TEXT("Enter"), Faded(Brass, Shown));
}

void ALoungeHud::DrawEmpty(const FString& What, const FString& Text)
{
	Page();
	const float Middle = Across / 2;
	Shine(Middle, 470, 260, Faded(Brass, 0.18f * Shown));
	Gem(Middle, 470, 110, What, Bronze, false, Shown);
	Head(Text, Middle, 616, 28, Faded(White, Shown), 0.5f);
	if (!Game->Thanks.IsEmpty() && What == TEXT("key/chest")) Say(Game->Thanks, Middle, 660, 13, Faded(Grey, Shown), 0.5f, false);
}

void ALoungeHud::DrawNames()
{
	if (bFull || Player->Hovered == EPlace::Nothing || Player->Hovered == Player->Opened) return;
	const FVector On = Canvas->Project(Game->Above(Player->Hovered), false);
	if (On.Z <= 0) return;
	const RfUnit* Who = Game->Who(Player->Hovered);
	const FThing* Thing = Who ? nullptr : &Game->Things[(int32)Player->Hovered];
	const FString Name = Who ? FRules::Text(Who->Name) : FString(Thing->Name), Class = Who ? FRules::Text(Who->Kind) : FString();
	const float Room = HeadWide(Name, 22) + 84, Left = FMath::Clamp(On.X / Unit - Room / 2, 8.0, Across - Room - 8.0), Top = FMath::Max(96.0, On.Y / Unit - 50);
	Slant(Left + 26, Top, Room - 26, 44, Faded(Night, 0.9f));
	Gem(Left + 28, Top + 22, 28, Who ? TEXT("class/") + Class : FString(TEXT("key/")) + FString(Thing->Tag), Who ? ClassColour(Class) : Brass);
	Head(Name, Left + 66, Top + 14, 22, FLinearColor::White);
}

void ALoungeHud::DrawHUD()
{
	Super::DrawHUD();
	Game = GetWorld()->GetAuthGameMode<ALoungeGame>();
	Player = Cast<ALoungePlayer>(PlayerOwner);
	if (!Canvas || !Game || !Player || !Game->Raid()) return;
	Measure();
	Spots.Reset();
	bFull = false;
	Shown = 1;
	for (int32 i = 0; i < Game->Members.Num(); i++) Meet(i, Game->Body(i));
	if ((int32)Player->Opened >= (int32)EPlace::Raider) DrawRoster((int32)Player->Opened - (int32)EPlace::Raider);
	else if (Player->Opened == EPlace::Roster) DrawRoster(0);
	else if (Player->Opened == EPlace::War) DrawWar();
	else if (Player->Opened == EPlace::Loot && Game->Chest.Num()) DrawChest();
	else if (Player->Opened == EPlace::Loot) DrawEmpty(TEXT("key/chest"), TEXT("Empty"));
	else if (Player->Opened == EPlace::Notices) DrawEmpty(TEXT("key/board"), TEXT("No news"));
	DrawNames();
	DrawNav();
	DrawTip();
	if (Player->bOptions) DrawOptions(Player->Mouse);
}
