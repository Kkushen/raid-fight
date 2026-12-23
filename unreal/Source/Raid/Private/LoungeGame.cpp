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
	const TCHAR* Roles[] = { TEXT("Tank"), TEXT("Healer"), TEXT("Melee"), TEXT("Ranged") };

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

const ALoungeGame::FGoal ALoungeGame::Bosses[5] = {
	{ TEXT("brannoch"), TEXT("Brannoch, the Gatebreaker"), TEXT("Your five. Slow and forgiving, start here"), 5 },
	{ TEXT("morvane"), TEXT("Morvane, the Ashbound"), TEXT("20 raiders, borrowed for now"), 20 }, { TEXT("ysolde"), TEXT("Ysolde, the Hoarfrost Queen"), TEXT("20 raiders, borrowed for now"), 20 },
	{ TEXT("gravemaw"), TEXT("Gravemaw, the Bone Colossus"), TEXT("20 raiders, borrowed for now"), 20 }, { TEXT("voltharax"), TEXT("Voltharax, the Hollow Storm"), TEXT("20 raiders, borrowed for now"), 20 } };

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
	Above0 = FMath::Clamp(Above0, 0, FMath::Max(0, Chest.Num() - ChestRows));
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
		UGameplayStatics::OpenLevel(this, TEXT("/Game/Raid/Arena"), true, FString::Printf(TEXT("Boss=%ls?Size=%d?Difficulty=%d%ls"), Bosses[Boss].Id, Bosses[Boss].Size, Bosses[Boss].Size == 5 ? Difficulty : 0, Bosses[Boss].Size == 5 ? TEXT("?Guild") : TEXT("")));
	}), 0.75f, false);
}

// ---- the player ----

void ALoungePlayer::Open(EPlace What)
{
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
		Game->Above0 = FMath::Clamp(Game->Above0 + By, 0, FMath::Max(0, Game->Chest.Num() - ALoungeGame::ChestRows));
	}
	if (Opened == EPlace::War)
	{
		if (WasInputKeyJustPressed(EKeys::D)) Game->Difficulty = (Game->Difficulty + 1) % 3;
		const FKey Numbers[] = { EKeys::One, EKeys::Two, EKeys::Three, EKeys::Four, EKeys::Five };
		for (int32 i = 0; i < 5; i++) if (WasInputKeyJustPressed(Numbers[i])) Game->Boss = i;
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

bool ALoungeHud::Click(const FVector2D& Pixel)
{
	for (const FSpot& Spot : Spots) if (Spot.Where.IsInside(Pixel)) { const TFunction<void()> Do = Spot.Do; Do(); return true; }
	return false;
}

void ALoungeHud::Page(const FString& Title, const FString& Under, bool bLeft, float W, float H)
{
	Shown = FMath::InterpEaseOut(0.f, 1.f, FMath::Clamp(Player->Since / 0.22f, 0.f, 1.f), 3.f);
	PW = W; PH = H; PY = (1000 - H) / 2;
	PX = (bLeft ? 56 : Across - W - 56) + (bLeft ? -1 : 1) * (1 - Shown) * 60;
	Panel = FBox2D(FVector2D(PX, PY) * Unit, FVector2D(PX + PW, PY + PH) * Unit);
	Box(PX, PY, PW, PH, FLinearColor(0.016f, 0.012f, 0.011f, 0.93f * Shown));
	Outline(PX, PY, PW, PH, 2, Faded(Edge, Shown));
	Outline(PX + 6, PY + 6, PW - 12, PH - 12, 1, Faded(Edge, Shown * 0.35f));
	Say(Title, PX + 32, PY + 24, 25, Faded(Gold, Shown));
	Say(Under, PX + 33, PY + 66, 11, Faded(Dim, Shown), 0, false);
	Box(PX + 32, PY + 96, PW - 64, 1, Faded(Edge, Shown * 0.7f));
	Say(TEXT("Esc  Close"), PX + PW - 30, PY + 34, 10, Faded(Dim, Shown), 1);
}

bool ALoungeHud::Row(float X, float Y, float W, float H, bool bChosen, TFunction<void()> Do)
{
	const FBox2D Where(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + H) * Unit);
	const bool bOver = Where.IsInside(Player->Mouse);
	if (bChosen) { Box(X, Y, W, H, Faded(FLinearColor(0.42f, 0.20f, 0.05f, 0.75f), Shown)); Outline(X, Y, W, H, 1.5f, Faded(Gold, Shown)); }
	else if (bOver) Box(X, Y, W, H, FLinearColor(1, 0.85f, 0.6f, 0.07f * Shown));
	Spots.Add({ Where, MoveTemp(Do) });
	return bOver;
}

void ALoungeHud::DrawRoster()
{
	Page(TEXT("Roster"), TEXT("Your guild. Click somebody to see more."), false, 780, 540);
	static const float Columns[] = { 48, 230, 420, 590, 716 };
	static const TCHAR* Heads[] = { TEXT("Name"), TEXT("Class"), TEXT("Character"), TEXT("Mood"), TEXT("Gear") };
	for (int32 i = 0; i < 5; i++) Say(Heads[i], PX + Columns[i], PY + 108, 10, Faded(Dim, Shown), i == 4 ? 1 : 0);
	for (int32 i = 0; i < Game->Members.Num(); i++)
	{
		const RfMember& Who = Game->Members[i];
		const float Y = PY + 134 + i * 74;
		const FString Class = FRules::Text(Who.Class);
		const FLinearColor Colour = Faded(ClassColour(Class), Shown);
		Row(PX + 32, Y, PW - 64, 66, false, [this, i] { Player->Open((EPlace)((int32)EPlace::Raider + i)); });
		Box(PX + 32, Y + 6, 4, 54, Colour);
		Say(FRules::Text(Who.Name), PX + Columns[0], Y + 19, 15, Faded(Paper, Shown));
		Say(Pretty(Class), PX + Columns[1], Y + 11, 13, Colour);
		Say(Roles[FMath::Clamp(Who.Role, 0, 3)], PX + Columns[1], Y + 34, 11, Faded(Dim, Shown), 0, false);
		if (Game->People().IsValidIndex(i)) Say(FRules::Text(Game->People()[i].Temper), PX + Columns[2], Y + 21, 13, Faded(Paper, Shown), 0, false);
		Say(Who.Mood < 0.4f ? TEXT("Unhappy") : Who.Mood > 0.7f ? TEXT("Happy") : TEXT("Fine"), PX + Columns[3], Y + 21, 13, Faded(Who.Mood < 0.4f ? FLinearColor(1, 0.35f, 0.2f) : Who.Mood > 0.7f ? FLinearColor(0.45f, 0.9f, 0.35f) : Paper, Shown), 0, false);
		Say(FString::Printf(TEXT("+%d%%"), Who.Power), PX + Columns[4], Y + 18, 15, Faded(Gold, Shown), 1);
	}
}

void ALoungeHud::DrawChest()
{
	const TArray<RfItem>& Chest = Game->Chest;
	Page(TEXT("Loot"), TEXT("Pick a piece, then the raider who gets it. It can be passed on later."), true, 1180, 850);
	// left: what is in it
	constexpr float List = 420;
	for (int32 n = 0; n < ALoungeGame::ChestRows && Game->Above0 + n < Chest.Num(); n++)
	{
		const int32 i = Game->Above0 + n;
		const RfItem& Item = Chest[i];
		const float X = PX + 32, Y = PY + 116 + n * 70;
		const FLinearColor Colour = Faded(QualityColour(Item.Quality), Shown);
		Row(X, Y, List, 62, i == Game->Picked, [this, i] { Game->Pick(i); });
		Box(X, Y, 4, 62, Colour);
		Say(FRules::Text(Item.Name), X + 18, Y + 8, Fit(FRules::Text(Item.Name), 14, List - 30), Colour);
		Say(FString::Printf(TEXT("%ls, %ls"), FGuild::Slot(Item.Slot), *FGuild::Says(Item)), X + 18, Y + 34, 11, Faded(Dim, Shown), 0, false);
	}
	if (Chest.Num() > ALoungeGame::ChestRows) Say(FString::Printf(TEXT("%d to %d of %d, scroll for more"), Game->Above0 + 1, FMath::Min(Chest.Num(), Game->Above0 + ALoungeGame::ChestRows), Chest.Num()), PX + 32, PY + 116 + ALoungeGame::ChestRows * 70, 10, Faded(Dim, Shown), 0, false);
	Box(PX + List + 56, PY + 116, 1, PH - 200, Faded(Edge, Shown * 0.5f));
	// right: the piece, and what it means for everybody
	const RfItem& Item = Chest[Game->Picked];
	const float X = PX + List + 82, W = PW - List - 114;
	const FLinearColor Colour = Faded(QualityColour(Item.Quality), Shown);
	Say(FRules::Text(Item.Name), X, PY + 112, Fit(FRules::Text(Item.Name), 24, W), Colour);
	Say(FGuild::Slot(Item.Slot), X, PY + 152, 13, Faded(Dim, Shown), 0, false);
	Say(FGuild::Says(Item), X, PY + 178, 15, Faded(Paper, Shown));
	if (Item.Text) Tell(FRules::Text(Item.Text), X, PY + 206, W, 13, Faded(FLinearColor(0.45f, 0.9f, 0.4f), Shown));
	int32 Most = 0, Same = 0;
	for (const RfGain& Gain : Game->Gains) if (Gain.CanWear) Most = FMath::Max(Most, Gain.Gain);
	for (const RfGain& Gain : Game->Gains) if (Gain.CanWear && Gain.Gain == Most) Same++;
	for (int32 i = 0; i < Game->Members.Num() && i < Game->Gains.Num(); i++)
	{
		const RfMember& Who = Game->Members[i];
		const RfGain& Gain = Game->Gains[i];
		const float Y = PY + 262 + i * 98, Tall = 90;
		const bool bCan = Gain.CanWear != 0;
		if (bCan) Row(X, Y, W, Tall, false, [this, i] { Game->Give(i); });
		const FBox2D Where(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + Tall) * Unit);
		const bool bOver = bCan && Where.IsInside(Player->Mouse);
		const float Lit = Shown * (bCan ? 1 : 0.35f);
		Outline(X, Y, W, Tall, bOver ? 2 : 1, Faded(bOver ? Gold : Edge, Lit));
		Box(X, Y, 4, Tall, Faded(ClassColour(FRules::Text(Who.Class)), Lit));
		Say(FRules::Text(Who.Name), X + 20, Y + 10, 16, Faded(ClassColour(FRules::Text(Who.Class)), Lit));
		if (bCan && Gain.Gain == Most && Most > 0 && Same < 3) Say(TEXT("gains most"), X + 32 + Wide(FRules::Text(Who.Name), 16), Y + 14, 11, Faded(Gold, Lit));
		const RfItem* Old = Game->Worn[i].FindByPredicate([&](const RfItem& Has) { return Has.Slot == Item.Slot; });
		Say(!bCan ? FString(TEXT("Cannot use it")) : Old ? FString::Printf(TEXT("Wears %ls, %ls"), *FRules::Text(Old->Name), *FGuild::Says(*Old)) : FString(TEXT("Wears nothing there yet")), X + 20, Y + 36, 11, Faded(Dim, Shown * (bCan ? 1 : 0.6f)), 0, false);
		if (!bCan) continue;
		float At = X + 20;
		auto Change = [&](int32 By, const TCHAR* Of)
		{
			if (!By) return;
			const FString Text = FString::Printf(TEXT("%+d%ls"), By, Of);
			Say(Text, At, Y + 60, 13, Faded(By > 0 ? FLinearColor(0.45f, 0.95f, 0.35f) : FLinearColor(1, 0.35f, 0.2f), Shown));
			At += Wide(Text, 13) + 18;
		};
		Change(Gain.Power, TEXT("% damage, healing and health")); Change(Gain.Crit, TEXT("% crit")); Change(Gain.Toughness, TEXT("% toughness")); Change(Gain.Spirit, TEXT(" spirit"));
		if (At == X + 20) Say(TEXT("Changes nothing"), At, Y + 60, 13, Faded(Dim, Shown));
		if (bOver) Say(TEXT("Give"), X + W - 18, Y + 10, 16, Faded(Gold, Shown), 1);
	}
	if (!Game->Thanks.IsEmpty()) Say(Game->Thanks, PX + 32, PY + PH - 44, Fit(Game->Thanks, 13, PW - 64), Faded(Gold, Shown), 0, false);
}

void ALoungeHud::DrawWar()
{
	Page(TEXT("War table"), TEXT("Choose where the raid goes tonight. Harder fights carry better loot."), true, 620, 700);
	for (int32 i = 0; i < 5; i++)
	{
		const float Y = PY + 122 + i * 76;
		Row(PX + 32, Y, PW - 64, 66, Game->Boss == i, [this, i] { Game->Boss = i; });
		Say(FString::FromInt(i + 1), PX + 52, Y + 21, 13, Faded(Gold, Shown));
		Say(Game->Bosses[i].Name, PX + 88, Y + 9, 16, Faded(Paper, Shown));
		Say(Game->Bosses[i].Note, PX + 88, Y + 38, 11, Faded(Game->Bosses[i].Size == 5 ? Gold : Dim, Shown), 0, false);
	}
	if (Game->Bosses[Game->Boss].Size == 5)
		for (int32 i = 0; i < 3; i++)
		{
			const float X = PX + 32 + i * ((PW - 64) / 3), Y = PY + PH - 156, W = (PW - 64) / 3 - 8;
			Row(X, Y, W, 40, Game->Difficulty == i, [this, i] { Game->Difficulty = i; });
			if (Game->Difficulty != i) Outline(X, Y, W, 40, 1, Faded(Edge, Shown));
			Say(Difficulties[i], X + W / 2, Y + 9, 13, Faded(Game->Difficulty == i ? Paper : Dim, Shown), 0.5f);
		}
	const float X = PX + 32, Y = PY + PH - 100, W = PW - 64;
	const bool bOver = Row(X, Y, W, 64, false, [this] { Game->SetOut(); });
	Box(X, Y, W, 64, Faded(bOver ? FLinearColor(0.75f, 0.20f, 0.05f) : FLinearColor(0.52f, 0.10f, 0.03f), Shown));
	Outline(X, Y, W, 64, 2, Faded(Gold, Shown));
	Say(TEXT("Set out"), X + W / 2, Y + 14, 20, Faded(Paper, Shown), 0.5f);
	Say(TEXT("Enter"), X + W - 14, Y + 24, 10, Faded(Gold, Shown), 1);
}

void ALoungeHud::DrawRaider(const RfUnit& Who, const RfPerson& Person)
{
	const FString Class = FRules::Text(Who.Kind), Temper = FRules::Text(Person.Temper);
	Page(FRules::Text(Who.Name), FString::Printf(TEXT("%ls, %ls"), *Pretty(Class), *FString(Roles[FMath::Clamp(Who.Role, 0, 3)]).ToLower()), false, 560, 780);
	Box(PX, PY, 6, PH, Faded(ClassColour(Class), Shown));
	Say(Temper, PX + 32, PY + 112, 15, Faded(ClassColour(Class), Shown));
	// their own words, on as many lines as they need
	FString Now;
	float Y = PY + 146;
	TArray<FString> Words;
	(TEXT("\u201C") + Line(Temper) + TEXT("\u201D")).ParseIntoArray(Words, TEXT(" "));
	for (const FString& Word : Words)
	{
		const FString More = Now.IsEmpty() ? Word : Now + TEXT(" ") + Word;
		if (Wide(More, 13) > PW - 70) { Say(Now, PX + 32, Y, 13, Faded(Paper, Shown), 0, false); Y += 25; Now = Word; }
		else Now = More;
	}
	Say(Now, PX + 32, Y, 13, Faded(Paper, Shown), 0, false);
	const TPair<const TCHAR*, float> Traits[] = { { TEXT("Awareness"), Person.Awareness }, { TEXT("Greed"), Person.Greed }, { TEXT("Composure"), Person.Composure }, { TEXT("Discipline"), Person.Discipline } };
	for (int32 i = 0; i < 4; i++)
	{
		const float At = PY + 250 + i * 44;
		Say(Traits[i].Key, PX + 32, At - 2, 12, Faded(Dim, Shown));
		Bar(PX + 170, At + 2, PW - 260, 13, Traits[i].Value, Faded(i == 1 ? FLinearColor(0.85f, 0.35f, 0.08f) : FLinearColor(0.35f, 0.62f, 0.30f), Shown));
		Say(FString::Printf(TEXT("%.0f"), Traits[i].Value * 100), PX + PW - 34, At - 2, 12, Faded(Paper, Shown), 1);
	}
	if (Who.Special) { Say(TEXT("Special"), PX + 32, PY + 442, 12, Faded(Dim, Shown)); Say(FRules::Text(Who.Special), PX + 170, PY + 441, 13, Faded(Gold, Shown)); }
	// what they wear
	const int32 Index = Game->Members.IndexOfByPredicate([&](const RfMember& M) { return FRules::Text(M.Name) == FRules::Text(Who.Name); });
	if (Index == INDEX_NONE) return;
	const RfMember& Mine = Game->Members[Index];
	Box(PX + 32, PY + 482, PW - 64, 1, Faded(Edge, Shown * 0.7f));
	Say(TEXT("Gear"), PX + 32, PY + 494, 15, Faded(Gold, Shown));
	Say(FString::Printf(TEXT("+%d%% to everything, %d%% crit, %d%% toughness, %d spirit"), Mine.Power, Mine.Crit, Mine.Toughness, Mine.Spirit), PX + PW - 34, PY + 498, 11, Faded(Dim, Shown), 1, false);
	for (int32 Slot = 0; Slot < 5; Slot++)
	{
		const float At = PY + 530 + Slot * 44;
		const RfItem* Has = Game->Worn[Index].FindByPredicate([&](const RfItem& Item) { return Item.Slot == Slot; });
		Say(FGuild::Slot(Slot), PX + 32, At + 6, 11, Faded(Dim, Shown), 0, false);
		Say(Has ? FRules::Text(Has->Name) : FString(TEXT("Nothing")), PX + 170, At, 13, Faded(Has ? QualityColour(Has->Quality) : Dim, Shown), 0, Has != nullptr);
		if (Has) Say(FGuild::Says(*Has), PX + 170, At + 20, 10, Faded(Dim, Shown), 0, false);
	}
}

void ALoungeHud::DrawEmpty(EPlace What)
{
	const bool bLoot = What == EPlace::Loot;
	Page(bLoot ? TEXT("Loot") : TEXT("Notice board"), bLoot ? TEXT("What the raid brought home.") : TEXT("News, and people looking for a guild."), bLoot, 560, 300);
	Say(bLoot ? Game->Thanks.IsEmpty() ? *FString(TEXT("The chest is empty. Bosses carry what goes in here.")) : *Game->Thanks : TEXT("Nothing on the board yet."), PX + PW / 2, PY + 160, 16, Faded(Paper, Shown), 0.5f, false);
}

void ALoungeHud::DrawNames()
{
	// all keys along the bottom, so that nobody has to search the room
	float W = 0;
	const FString Loot = Game->Chest.Num() ? FString::Printf(TEXT("Loot (%d)"), Game->Chest.Num()) : FString(TEXT("Loot"));
	for (const FThing& Thing : Game->Things) W += Wide(&Thing == &Game->Things[0] ? *Loot : Thing.Name, 13) + 74;
	float X = (Across - W) / 2;
	const FBox2D Gear(Snap(Across - 170, 1014), Snap(Across - 30, 1052));
	const bool bGear = Gear.IsInside(Player->Mouse);
	Box(Across - 160, 1018, 30, 30, Ink); Outline(Across - 160, 1018, 30, 30, 1.5f, bGear ? Gold : Edge);
	Say(TEXT("O"), Across - 145, 1022, 13, bGear ? Gold : Paper, 0.5f);
	Say(TEXT("Settings"), Across - 120, 1022, 13, bGear ? Gold : Paper);
	Spots.Add({ Gear, [this] { Player->ShowOptions(true); } });
	for (int32 i = 0; i < Game->Things.Num(); i++)
	{
		const FThing& Thing = Game->Things[i];
		const bool bOn = Player->Hovered == (EPlace)i || Player->Opened == (EPlace)i;
		Box(X, 1018, 30, 30, Ink); Outline(X, 1018, 30, 30, 1.5f, bOn ? Gold : Edge);
		Say(Thing.Key.GetDisplayName().ToString(), X + 15, 1022, 13, bOn ? Gold : Paper, 0.5f);
		const FString Name = i == 0 ? Loot : FString(Thing.Name);
		Say(Name, X + 40, 1022, 13, bOn || (i == 0 && Game->Chest.Num()) ? Gold : Paper);
		X += Wide(Name, 13) + 74;
	}

	if (Player->Hovered == EPlace::Nothing || Player->Hovered == Player->Opened) return;
	const FVector On = Canvas->Project(Game->Above(Player->Hovered), false);
	if (On.Z <= 0) return;
	const RfUnit* Who = Game->Who(Player->Hovered);
	const FString Name = Who ? FRules::Text(Who->Name) : FString(Game->Things[(int32)Player->Hovered].Name), Key = Who ? FString() : Game->Things[(int32)Player->Hovered].Key.GetDisplayName().ToString();
	const float Room = Wide(Name, 15) + (Key.IsEmpty() ? 28 : 64), Left = FMath::Clamp(On.X / Unit - Room / 2, 8.0, Across - Room - 8.0), Top = FMath::Max(12.0, On.Y / Unit - 40);
	Box(Left, Top, Room, 36, Ink); Outline(Left, Top, Room, 36, 1.5f, Edge);
	if (!Key.IsEmpty()) { Box(Left + 8, Top + 7, 22, 22, FLinearColor(0.3f, 0.17f, 0.05f, 0.9f)); Say(Key, Left + 19, Top + 8, 12, Gold, 0.5f); }
	Say(Name, Left + (Key.IsEmpty() ? 14 : 42), Top + 5, 15, Who ? ClassColour(FRules::Text(Who->Kind)) : Paper);
}

void ALoungeHud::DrawHUD()
{
	Super::DrawHUD();
	Game = GetWorld()->GetAuthGameMode<ALoungeGame>();
	Player = Cast<ALoungePlayer>(PlayerOwner);
	if (!Canvas || !Game || !Player || !Game->Raid()) return;
	Measure();
	Spots.Reset();
	Panel = FBox2D(ForceInit);
	DrawNames();
	if (const RfUnit* Who = Game->Who(Player->Opened)) DrawRaider(*Who, Game->People()[(int32)Player->Opened - (int32)EPlace::Raider]);
	else if (Player->Opened == EPlace::Roster) DrawRoster();
	else if (Player->Opened == EPlace::War) DrawWar();
	else if (Player->Opened == EPlace::Loot && Game->Chest.Num()) DrawChest();
	else if (Player->Opened != EPlace::Nothing) DrawEmpty(Player->Opened);
	if (Player->bOptions) DrawOptions(Player->Mouse);
}
