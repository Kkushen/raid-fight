#include "LoungeGame.h"

#include "Camera/CameraComponent.h"
#include "Camera/PlayerCameraManager.h"
#include "Components/PointLightComponent.h"
#include "Components/SkeletalMeshComponent.h"
#include "Engine/Canvas.h"
#include "Engine/StaticMeshActor.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "FightDirector.h"
#include "Fighter.h"
#include "Kismet/GameplayStatics.h"
#include "LoungeParts.h"
#include "Looks.h"
#include "Misc/ConfigCacheIni.h"
#include "Options.h"
#include "Rules.h"
#include "TimerManager.h"

using namespace Paints;

DEFINE_LOG_CATEGORY_STATIC(LogLounge, Log, All);

using namespace Lounge;

namespace
{
	const TCHAR* Difficulties[] = { TEXT("Normal"), TEXT("Heroic"), TEXT("Mythic") };

	/** What somebody of the guild wears, for LoadLook. */
	FName PartOf(const RfMember& Of) { return CastFor(FRules::Text(Of.Class), Of.Role, Of.Outfit); }

	/** Where people of the party like to be: centimetres, then where they look. Between its two places somebody walks in a straight line, so nothing may stand there. */
	const struct { FVector2D Spots[2], Looks[2]; } Haunts[] = {
		{ { { -170, -330 }, { -170, -330 } }, { { 0.4f, -1 }, { 0.4f, -1 } } },
		{ { { -110, 70 }, { -110, 70 } }, { { 1, -0.1f }, { 1, -0.1f } } },
		{ { { 262, 120 }, { 200, 380 } }, { { 1, -0.35f }, { -0.7f, -0.6f } } },
		{ { { 130, -300 }, { 130, -300 } }, { { -1, -0.1f }, { -1, -0.1f } } },
		{ { { -400, 200 }, { -170, 330 } }, { { -1, -0.8f }, { 1, -0.3f } } } };
}

namespace { int32 LastBoss = 0, LastDifficulty = 0; } // chosen on the war table, for the next evening

const ALoungeGame::FGoal ALoungeGame::Bosses[14] = {
	{ TEXT("brannoch"), 5 }, { TEXT("ashka"), 5 }, { TEXT("gorrum"), 5 }, { TEXT("nettle"), 5 }, { TEXT("ordane"), 5 }, { TEXT("lisbeth"), 5 }, { TEXT("brothers"), 5 }, { TEXT("osric"), 5 }, { TEXT("halvard"), 5 },
	{ TEXT("morvane"), 20 }, { TEXT("ysolde"), 20 }, { TEXT("gravemaw"), 20 }, { TEXT("voltharax"), 20 }, { TEXT("dummy"), 1 } };

FString ALoungeGame::Called(int32 Which)
{
	static TArray<FString> Names; // the rules know what they are called
	if (Names.IsEmpty())
		for (const FGoal& Goal : Bosses)
		{
			FBriefing Of;
			Names.Add(Goal.Size > 1 && FBriefing::Read(Goal.Id, Of) ? FRules::Text(Of.Boss.Name) : FString(TEXT("Training yard")));
		}
	return Names[Which];
}

// ---- the room ----

ALoungeGame::ALoungeGame()
{
	PlayerControllerClass = ALoungePlayer::StaticClass();
	DefaultPawnClass = ALoungeCamera::StaticClass();
	HUDClass = ALoungeHud::StaticClass();
	Things = { { TEXT("Chest"), TEXT("Loot"), EKeys::L }, { TEXT("Book"), TEXT("Roster"), EKeys::R }, { TEXT("Stall"), TEXT("Merchant"), EKeys::M }, { TEXT("Board"), TEXT("Quests"), EKeys::Q }, { TEXT("Table"), TEXT("War table"), EKeys::B }, { TEXT("Banner"), TEXT("Guild"), EKeys::G } };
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
	// the merchant may come without a stall, and the guild without a banner
	for (const FThing& Thing : Things) if (Thing.Parts.IsEmpty() && FCString::Strcmp(Thing.Tag, TEXT("Stall")) && FCString::Strcmp(Thing.Tag, TEXT("Banner"))) UE_LOGF(LogLounge, Error, "The lounge has no %ls. Run make_lounge.py.", Thing.Tag);

	FOptions::Get().Settle(FGuild::Beaten());
	Boss = LastBoss;
	Difficulty = LastDifficulty;
	Reread();
	Gather();
}

void ALoungeGame::Gather()
{
	for (int32 i = Guests.Num() - 1; i >= 0; i--)
		if (!Members.ContainsByPredicate([&](const RfMember& One) { return One.InParty && One.Id == Guests[i].Id; }))
		{
			Bodies[i]->Destroy();
			Bodies.RemoveAt(i);
			Guests.RemoveAt(i);
		}
	for (const RfMember& One : Members)
	{
		if (!One.InParty || Guests.Num() >= (int32)UE_ARRAY_COUNT(Haunts) || Guests.ContainsByPredicate([&](const FGuest& Guest) { return Guest.Id == One.Id; })) continue;
		int32 Spot = 0;
		while (Guests.ContainsByPredicate([Spot](const FGuest& Guest) { return Guest.Spot == Spot; })) Spot++;
		AFighter* Body = GetWorld()->SpawnActor<AFighter>();
		FFighterLook Dress = LoadLook(PartOf(One));
		if (Dress.Rest) Dress.Idle = Dress.Rest;
		Body->Dress(Dress, 1);
		FGuest& Guest = Guests.Add_GetRef({ One.Id, Spot });
		Guest.Now = Haunts[Spot].Spots[0];
		Guest.Until = FMath::FRandRange(6.f, 20.f);
		Body->Place(Guest.Now, Haunts[Spot].Looks[0], false);
		Body->Snap();
		Bodies.Add(Body);
	}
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
				Guest.bWalks = Haunts[Guest.Spot].Spots[0] != Haunts[Guest.Spot].Spots[1];
				Guest.At = 1 - Guest.At;
				Guest.Until = FMath::FRandRange(12.f, 30.f);
			}
			const auto& Haunt = Haunts[Guest.Spot];
			const FVector2D To = Haunt.Spots[Guest.At] - Guest.Now;
			const float Step = Pace * FRules::StepSeconds;
			if (Guest.bWalks && To.Size() > Step) Guest.Now += To.GetSafeNormal() * Step;
			else { Guest.Now = Haunt.Spots[Guest.At]; Guest.bWalks = false; }
			Bodies[i]->Place(Guest.Now, Haunt.Looks[Guest.At].GetSafeNormal(), Guest.bWalks);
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
		Try(FBox(Feet - FVector(38, 38, 0), Feet + FVector(38, 38, Bodies[i]->Height())), PlaceOf(Guests[i].Id));
	}
	return Best;
}

void ALoungeGame::Light(EPlace What, bool bOn)
{
	auto Mark = [bOn](UPrimitiveComponent* Part) { if (Part) { Part->SetCustomDepthStencilValue(1); Part->SetRenderCustomDepth(bOn); } };
	if (Things.IsValidIndex((int32)What)) for (const auto& Part : Things[(int32)What].Parts) Mark(Part.Get());
	for (int32 i = 0; i < Bodies.Num(); i++) if (What == PlaceOf(Guests[i].Id)) Mark(Bodies[i]->Body);
}

FVector ALoungeGame::Above(EPlace What) const
{
	if (Things.IsValidIndex((int32)What)) { const FBox& Room = Things[(int32)What].Room; return FVector(Room.GetCenter().X, Room.GetCenter().Y, Room.Max.Z + 25); }
	for (int32 i = 0; i < Bodies.Num(); i++) if (What == PlaceOf(Guests[i].Id)) return Bodies[i]->GetActorLocation() + FVector(0, 0, Bodies[i]->Height() + 25);
	return FVector::ZeroVector;
}

AFighter* ALoungeGame::Body(int32 Id) const
{
	for (int32 i = 0; i < Bodies.Num(); i++) if (Guests[i].Id == Id) return Bodies[i];
	return nullptr;
}

EPlace ALoungeGame::PlaceOf(int32 Id) const
{
	const int32 Index = Members.IndexOfByPredicate([Id](const RfMember& One) { return One.Id == Id; });
	return Index == INDEX_NONE ? EPlace::Nothing : (EPlace)((int32)EPlace::Raider + Index);
}

namespace { const TCHAR* const LineUpPart = TEXT("Raid.LineUps"); }

TArray<FString> ALoungeGame::LineUp() const
{
	FString Kept;
	TArray<FString> Then;
	if (!GConfig->GetString(LineUpPart, Bosses[Boss].Id, Kept, GGameUserSettingsIni)) return Then;
	Kept.ParseIntoArray(Then, TEXT(" "));
	const bool bAll = Bosses[Boss].Size > 5;
	int32 Now = 0, Known = 0, Same = 0;
	for (const RfMember& One : Members)
	{
		const bool bComes = (bAll ? One.InRaid : One.InParty) != 0, bCame = Then.Contains(FRules::Text(One.Id));
		Now += bComes;
		Known += bCame;
		Same += bComes && bCame;
	}
	// fewer than now would be from a smaller hall
	if (Known < Then.Num() || Known < Now || Same == Known) Then.Reset();
	return Then;
}

void ALoungeGame::TakeLineUp()
{
	const TArray<FString> Then = LineUp();
	if (Then.IsEmpty()) return;
	const bool bAll = Bosses[Boss].Size > 5;
	for (const bool bComes : { false, true }) // first make room
		for (const RfMember& One : Members)
		{
			const FString Who = FRules::Text(One.Id);
			if (Then.Contains(Who) != bComes || ((bAll ? One.InRaid : One.InParty) != 0) == bComes) continue;
			if (bAll) FGuild::PickForRaid(Who, bComes);
			else FGuild::Pick(Who, bComes);
		}
	Changed();
}

TArray<int32> ALoungeGame::LastSupplies() const
{
	TArray<int32> Which;
	FString Kept;
	TArray<FString> Then;
	if (Offers.ContainsByPredicate([](const RfOffer& Offer) { return Offer.Bought != 0; }) || !GConfig->GetString(LineUpPart, TEXT("Supplies"), Kept, GGameUserSettingsIni)) return Which;
	Kept.ParseIntoArray(Then, TEXT(" "));
	for (int32 i = 0; i < Offers.Num(); i++) if (Then.Contains(FRules::Text(Offers[i].Id))) Which.Add(i);
	return Which;
}

void ALoungeGame::GoTo(const UObject* From, int32 Which, int32 In)
{
	LastBoss = Which;
	LastDifficulty = In;
	const RfTown Now = FGuild::Town();
	TArray<FString> Along;
	for (const RfMember& One : FGuild::Members()) if (Bosses[Which].Size > 5 ? One.InRaid : One.InParty) Along.Add(FRules::Text(One.Id));
	GConfig->SetString(LineUpPart, Bosses[Which].Id, *FString::Join(Along, TEXT(" ")), GGameUserSettingsIni);
	TArray<FString> Packed;
	for (const RfOffer& Offer : FGuild::Offers()) if (Offer.Bought) Packed.Add(FRules::Text(Offer.Id));
	if (Packed.Num()) GConfig->SetString(LineUpPart, TEXT("Supplies"), *FString::Join(Packed, TEXT(" ")), GGameUserSettingsIni);
	GConfig->Flush(false, GGameUserSettingsIni);
	UGameplayStatics::OpenLevel(From, TEXT("/Game/Raid/Arena"), true, FString::Printf(TEXT("Boss=%ls?Size=%d?Difficulty=%d?Guild"), Bosses[Which].Id, Bosses[Which].Size > 5 ? Now.RaidSize : Now.PartySize, In));
}

int32 ALoungeGame::PlaceOnTable(const FString& Id)
{
	for (int32 i = 0; i < (int32)UE_ARRAY_COUNT(Bosses); i++) if (Id == Bosses[i].Id) return i;
	return INDEX_NONE;
}

int32 ALoungeGame::NextOf(const FString& Id, int32 In)
{
	constexpr int32 All = UE_ARRAY_COUNT(Bosses);
	int32 Next = PlaceOnTable(Id);
	if (Next == INDEX_NONE || Next + 1 >= All || Bosses[Next + 1].Size != Bosses[Next].Size) return INDEX_NONE; // from the parties to the raid it takes a look at the line-up
	Next++;
	for (const RfRung& One : FGuild::Ladder()) if (One.Difficulty == In && FRules::Text(One.Boss) == Bosses[Next].Id) return One.Locked ? INDEX_NONE : Next;
	return INDEX_NONE;
}

void ALoungeGame::SetOut()
{
	if (bLeaving || !Closed().IsEmpty()) return;
	bLeaving = true;
	if (APlayerController* Player = GetWorld()->GetFirstPlayerController()) Player->PlayerCameraManager->StartCameraFade(0, 1, 0.7f, FLinearColor::Black, false, true);
	FTimerHandle Go;
	GetWorldTimerManager().SetTimer(Go, FTimerDelegate::CreateWeakLambda(this, [this]
	{
		if (Bosses[Boss].Size == 1) { UGameplayStatics::OpenLevel(this, TEXT("/Game/Raid/Arena"), true, TEXT("game=/Script/Raid.PracticeGame")); return; }
		GoTo(this, Boss, Difficulty);
	}), 0.75f, false);
}

// ---- the player ----

void ALoungePlayer::Open(EPlace What)
{
	if (What == EPlace::Roster && (int32)Opened >= (int32)EPlace::Raider) What = Opened; // the same page
	const bool bPeople = (int32)What >= (int32)EPlace::Raider && (int32)Opened >= (int32)EPlace::Raider && Opened != What;
	Opened = Opened == What ? EPlace::Nothing : What;
	if (!bPeople) Since = 0; // from one to the next the page stays
}

void ALoungePlayer::PlayerTick(float Seconds)
{
	Super::PlayerTick(Seconds);
	ALoungeGame* Game = GetWorld()->GetAuthGameMode<ALoungeGame>();
	ALoungeHud* Hud = Cast<ALoungeHud>(GetHUD());
	if (!Game || !Hud) return;
	Since += Seconds;
	if (bTaken) { Hud->LetGo(FVector2D(-1, -1)); return; }

	EPlace Now = EPlace::Nothing;
	FVector From, Way;
	if (!Hud->Covers(Mouse) && DeprojectScreenPositionToWorld(Mouse.X, Mouse.Y, From, Way)) Now = Game->Under(From, Way);
	if (Now != Hovered) { Game->Light(Hovered, false); Game->Light(Now, true); Hovered = Now; }
	CurrentMouseCursor = Hovered == EPlace::Nothing ? EMouseCursor::Default : EMouseCursor::Hand;

	if (WasInputKeyJustPressed(EKeys::LeftMouseButton))
	{
		Hud->Grab(Mouse);
		if (Hud->Click(Mouse) || Hud->Covers(Mouse)) {}
		else if (Hovered != EPlace::Nothing) Open(Hovered);
		else Opened = EPlace::Nothing;
	}
	if (WasInputKeyJustReleased(EKeys::LeftMouseButton)) Hud->LetGo(Mouse);
	if (WasInputKeyJustPressed(EKeys::RightMouseButton)) Hud->Quick(Mouse);
	if (Opened == EPlace::Roster || (int32)Opened >= (int32)EPlace::Raider)
	{
		if (WasInputKeyJustPressed(EKeys::Right)) Hud->Turn(1);
		if (WasInputKeyJustPressed(EKeys::Left)) Hud->Turn(-1);
	}
	for (int32 i = 0; i < Game->Things.Num(); i++) if (WasInputKeyJustPressed(Game->Things[i].Key)) Open((EPlace)i);
	if (WasInputKeyJustPressed(EKeys::Escape)) Opened = EPlace::Nothing;
	if (WasInputKeyJustPressed(EKeys::Tab)) bTraining = !bTraining;
	if (Opened == EPlace::Loot)
	{
		const int32 By = (WasInputKeyJustPressed(EKeys::MouseScrollDown) ? 1 : 0) - (WasInputKeyJustPressed(EKeys::MouseScrollUp) ? 1 : 0);
		Game->Above0 = FMath::Clamp(Game->Above0 + By * ALoungeGame::ChestAcross, 0, Game->LastAbove());
	}
	if (Opened == EPlace::War)
	{
		const int32 Step = (WasInputKeyJustPressed(EKeys::Down) ? 1 : 0) - (WasInputKeyJustPressed(EKeys::Up) ? 1 : 0), All = UE_ARRAY_COUNT(ALoungeGame::Bosses);
		if (Step) { Game->Boss = (Game->Boss + Step + All) % All; Game->Leading = 0; }
		if (WasInputKeyJustPressed(EKeys::D)) Game->Difficulty = (Game->Difficulty + 1) % 3;
		const FKey Numbers[] = { EKeys::One, EKeys::Two, EKeys::Three, EKeys::Four, EKeys::Five, EKeys::Six, EKeys::Seven, EKeys::Eight, EKeys::Nine };
		for (int32 i = 0; i < FMath::Min<int32>(UE_ARRAY_COUNT(Numbers), UE_ARRAY_COUNT(ALoungeGame::Bosses)); i++) if (WasInputKeyJustPressed(Numbers[i])) { Game->Boss = i; Game->Leading = 0; }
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
		if (i == (int32)EPlace::Roster && Game->Members.ContainsByPredicate([](const RfMember& One) { return One.Undecided > 0; })) Diamond(X - 18, 28, 6, Glint); // somebody has points to spend
	}
	X = NavTab(Across - 40, TEXT("O"), TEXT("Settings"), false, [this] { Player->ShowOptions(true); }, true);
	if (bFull) X = NavTab(X, TEXT("Esc"), TEXT("Close"), false, [this] { Player->Opened = EPlace::Nothing; }, true);
	Coins(Game->Town.Gold, X - 16, 16, 18, Glint, 1);
	Shown = Was;
}

void ALoungeHud::DrawChest()
{
	Page();
	const TArray<RfItem>& Chest = Game->Chest;
	const RfItem& Item = Chest[Game->Picked];

	// ---- what is in it ----
	Section(TEXT("Loot"), PX, 118, LW);
	if (Game->Spare.Num()) // all that nobody has a use for, with a second click to be sure
	{
		int32 Worth = 0;
		for (const int32 i : Game->Spare) Worth += Chest[i].Price;
		constexpr float SW1 = 250;
		const float X = PX + LW - SW1 - (Game->LastAbove() ? 120 : 0);
		const bool bOver = Spot(X, 108, SW1, 36, [this]
		{
			if (!bClearing) { bClearing = true; return; }
			bClearing = false;
			TArray<FString> Ids;
			for (const int32 i : Game->Spare) Ids.Add(FRules::Text(Game->Chest[i].Id));
			for (const FString& Id : Ids) FGuild::Sell(Id);
			TakerOf = 0;
			Game->Reread();
		});
		if (!Over(X, 108, SW1, 36)) bClearing = false;
		Priced(X, 108, SW1, 36, bClearing ? FString(TEXT("Really sell")) : FString::Printf(TEXT("Sell %d unused"), Game->Spare.Num()), Worth, bOver);
		if (bClearing) Iron(X, 108, SW1, 36, 6, EIron::Rim, Worse, Shown);
	}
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
		Lift(X, Y, W, Tall, TEXT("loot"), i, [this, Of = Chest[i]](float MX, float MY) { DrawPiece(Of, MX, MY); });
		if (bOver && i != Game->Picked) Iron(X, Y, W, Tall, 12, EIron::Rim, Glint, Shown);
		if (bOver) Tip(FRules::Text(Chest[i].Name), Chest[i].Text ? FGuild::Says(Chest[i]) + TEXT(". ") + FRules::Text(Chest[i].Text) : FGuild::Says(Chest[i]), X + W / 2 - 170, n < ALoungeGame::ChestAcross ? Y + Tall + 6 : Y - 116);
	}

	// ---- who gets it ----
	if (TakerOf != Item.Id || !Game->Members.IsValidIndex(Taker)) { TakerOf = Item.Id; Taker = FMath::Max(0, BestOf(Game->Gains)); }
	Section(TEXT("Give to"), PX, 758, LW);
	DrawTakers(Game->Gains, Taker, PX, 868, LW, [this](int32 i) { Taker = i; }, TEXT("loot"), [this](int32 To, int32 Which) { Game->Pick(Which); Taker = To; Game->Give(To); });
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
	Face(Who.Id, ClassOf(Who), In + 76, 224, 76, Of, false, Shown);
	Head(Named(Taker), In + 180, 196, 38, Faded(FLinearColor::White, Shown), 0, false);
	Say(Pretty(ClassOf(Who)), In + 181, 234, 13, Faded(Of, Shown), 0, false);

	// before and after
	const RfItem* Old = Game->Worn[Taker].FindByPredicate([&](const RfItem& Has) { return Has.Slot == Item.Slot; });
	const float Swap = 334;
	auto Piece = [&](const RfItem* It, float X, float Wide1)
	{
		Iron(X, Swap, 76, 76, 6, EIron::Hollow, It ? QualityColour(It->Quality) : FLinearColor::Transparent, Shown);
		if (It) Treasure(*It, X + 4, Swap + 4, 68, 68, 62);
		else Symbol(FString::Printf(TEXT("slot/%d"), Item.Slot), X + 38, Swap + 38, 44, Faded(White, 0.15f * Shown));
		const FString Name = It ? FRules::Text(It->Name) : FString(TEXT("Empty"));
		Say(Name, X + 90, Swap + 26, Fit(Name, 12, Wide1 - 92), Faded(It ? White : Grey, Shown));
	};
	const float Half = Room / 2 - 26;
	Piece(Old, In, Half);
	Shape({ FVector2D(In + Room / 2 - 8, Swap + 26), FVector2D(In + Room / 2 + 6, Swap + 38), FVector2D(In + Room / 2 - 8, Swap + 50) }, Faded(Brass, Shown));
	Piece(&Item, In + Room / 2 + 26, Half);

	const struct { const TCHAR* Name; int32 Has, More; const TCHAR* Sign; } Lines[] = {
		{ MainNames[FMath::Clamp(Who.Main, 0, 3)], Who.Power, Gain.Power, TEXT("") }, { TEXT("Crit"), Who.Crit, Gain.Crit, TEXT("%") }, { TEXT("Stamina"), Who.Stamina, Gain.Stamina, TEXT("") }, { TEXT("Spirit"), Who.Spirit, Gain.Spirit, TEXT("") }, { TEXT("Haste"), Who.Haste, Gain.Haste, TEXT("%") } };
	int32 High = 10;
	for (const auto& Stat : Lines) High = FMath::Max(High, Stat.Has + FMath::Max(0, Stat.More) + 2);
	for (int32 i = 0; i < 5; i++)
	{
		const auto& Stat = Lines[i];
		const float Y = 466 + i * 60;
		const int32 More = bCan ? Stat.More : 0;
		Symbol(i ? FString(StatSymbols[i]) : FString::Printf(TEXT("stat/main/%d"), Who.Main), In + 14, Y + 12, 26, Faded(White, Shown));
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
	constexpr float Aside = 190;
	const bool bOver = Over(In, Y, Room - Aside - 16, H) && bCan;
	if (bCan) Spot(In, Y, Room - Aside - 16, H, [this] { Game->Give(Taker); TakerOf = 0; });
	Press(In, Y, Room - Aside - 16, H, bCan ? TEXT("Give to ") + Named(Taker) : FString(TEXT("Cannot use it")), bOver, bCan);
	const bool bSells = Spot(In + Room - Aside, Y, Aside, H, [this]
	{
		if (Game->Chest.IsValidIndex(Game->Picked)) FGuild::Sell(FRules::Text(Game->Chest[Game->Picked].Id));
		TakerOf = 0;
		Game->Reread();
	});
	Priced(In + Room - Aside, Y, Aside, H, TEXT("Sell"), Item.Price, bSells);
	Land(In + Room - Aside, Y, Aside, H, TEXT("loot"), [this](int32 Which)
	{
		if (Game->Chest.IsValidIndex(Which)) FGuild::Sell(FRules::Text(Game->Chest[Which].Id));
		TakerOf = 0;
		Game->Reread();
	});
}

void ALoungeHud::DrawWar()
{
	Page();
	constexpr int32 Count = UE_ARRAY_COUNT(ALoungeGame::Bosses);
	Section(TEXT("War table"), PX, 118, LW);
	// the bosses of a stage stay together
	constexpr float Apart = 8;
	float Tops[Count];
	int32 Steps = 0;
	for (int32 i = 0; i < Count; i++)
	{
		const RfRung* Rung = Game->RungOf(i, 0);
		const RfRung* Before = i ? Game->RungOf(i - 1, 0) : nullptr;
		if (i && (!Rung || !Before || Rung->Stage != Before->Stage)) Steps++;
		Tops[i] = Steps;
	}
	const float Tall = FMath::Min(112.f, (690 - Steps * Apart) / Count), R = FMath::Min(42.f, Tall * 0.48f);
	for (int32 i = 0; i < Count; i++) Tops[i] = 166 + i * Tall + Tops[i] * Apart;
	const bool bHard = Game->Ladder.ContainsByPredicate([](const RfRung& One) { return One.Difficulty > 0 && !One.Locked; }); // until then there is nothing to choose
	if (!bHard) Game->Difficulty = 0;
	auto Symbols = [](int32 i) { return FString(TEXT("boss/")) + ALoungeGame::Bosses[i].Id; };
	for (int32 i = 0; i < Count; i++)
	{
		const float Y = Tops[i], Middle = Y + Tall / 2;
		const bool bOn = Game->Boss == i && !Game->Leading, bOver = Spot(PX, Y, LW, Tall - 4, [this, i] { Game->Boss = i; Game->Leading = 0; });
		if (bOn) Iron(PX - 12, Y - 1, LW + 26, Tall - 4, 24, EIron::Chosen, FLinearColor::Transparent, Shown, true);
		else Iron(PX, Y + 2, LW, Tall - 9, 6, EIron::Dull, bOver ? Brass : FLinearColor::Transparent, Shown);
		FString First, Second;
		Halves(ALoungeGame::Called(i), First, Second);
		const bool bThin = Tall < 66; // many bosses: both halves of the name side by side
		const int32 Size = bThin ? 22 : 24;
		Head(First, PX + 48 + 2 * R, Middle - (Second.IsEmpty() || bThin ? 9 : 23), Size, Faded(bOn || bOver ? FLinearColor::White : White, Shown));
		if (!Second.IsEmpty()) Head(Second, bThin ? PX + 250 : PX + 48 + 2 * R, Middle + (bThin ? -6 : 5), 15, Faded(Brass, Shown));
		if (i < 9) KeyBox(PX + LW - 40, Middle - 14, FString::FromInt(i + 1), Faded(Brass, Shown));
		if (ALoungeGame::Bosses[i].Size < 2) continue;
		const bool bRaid = ALoungeGame::Bosses[i].Size > 5;
		const RfRung* Rung = Game->RungOf(i, 0);
		const RfRung* Before = i ? Game->RungOf(i - 1, 0) : nullptr;
		if (Rung && Rung->Stage && (!Before || Before->Stage != Rung->Stage))
		{
			Say(FString::FromInt(Rung->Stage), PX + LW * 0.5f, Middle - 12, 13, Faded(Brass, Shown), 1);
			Say(FRules::Text(Rung->Place), PX + LW * 0.5f + 12, Middle - 11, 12, Faded(Grey, Shown), 0, false);
		}
		if (Rung && Rung->Locked) Symbol(TEXT("key/lock"), PX + LW - 102, Middle - 2, 24, Faded(Grey, Shown));
		else
		{
			Symbol(TEXT("key/roster"), PX + LW - 110, Middle - 2, 24, Faded(Grey, Shown));
			Say(FString::FromInt(bRaid ? Game->Town.RaidSize : Game->Town.PartySize), PX + LW - 92, Middle - 13, 13, Faded(Grey, Shown));
		}
		for (int32 In = 0; In < (bHard ? 3 : 1); In++) // beaten so far
			if (const RfRung* Has = Game->RungOf(i, In)) Diamond(PX + LW - 216 + In * 24, Middle - 2, 8, Faded(Has->OurWins ? Glint : Bronze, Shown * (Has->OurWins ? 1 : 0.7f)), Has->OurWins ? 0 : 1.5f);
	}

	for (int32 n = 0; n < Count; n++) // the heads stand out over the row above
	{
		const int32 i = n + 1 < Count ? n + (n >= Game->Boss) : Game->Boss; // the chosen one in front
		const FString Id = ALoungeGame::Bosses[i].Id;
		if (Game->Bosses[i].Size > 1) { Meet(-1000 - i, CastFor(Id, RoleBoss, 0), nullptr, true); Medal(-1000 - i, Id, PX + 24 + R, Tops[i] + Tall / 2 - 1, R + (i == Game->Boss ? 4 : 1), i == Game->Boss && !Game->Leading); }
		else Symbol(TEXT("order/8"), PX + 24 + R, Tops[i] + Tall / 2 - 2, 2 * R, Faded(Brass, Shown));
	}
	DrawLeaders(PX, 864, LW, 174);
	if (const RfLeader* Lead = Game->Leaders.FindByPredicate([this](const RfLeader& One) { return One.Id == Game->Leading; })) { DrawLeader(*Lead); return; }

	const ALoungeGame::FGoal& Goal = ALoungeGame::Bosses[Game->Boss];
	const float In = SX + 40, Room = SW - 80, Middle = SX + SW / 2;
	const float Low = bHard ? 0 : 50; // without the difficulties there is more room
	FString First, Second;
	Halves(ALoungeGame::Called(Game->Boss), First, Second);
	if (BriefOf != Game->Boss)
	{
		FBriefing Now;
		FBriefing::Read(Goal.Id, Now);
		BriefOf = Game->Boss;
		Brief = Now.Boss;
		BossMoves = Now.Moves;
	}
	Sheet(SX, 118, SW, 920);
	Carve(Symbols(Game->Boss), Middle, 610, 470, Shown);
	if (Brief.Name)
	{
		Figure(-1000 - Game->Boss, Goal.Id, SX + SW - 440, 84, 416);
		const float Size = 62 * FMath::Min(1.f, 400 / HeadWide(First, 62));
		Head(First, In, 172, Size, Faded(FLinearColor::White, Shown));
		Head(Second, In + 2, 172 + Size * 0.95f, 24, Faded(Brass, Shown));
		DrawBriefing(In, 270, Room, 716 + Low);
	}
	else
	{
		Symbol(TEXT("order/8"), Middle, 400, 260, Faded(Brass, Shown));
		Head(First, Middle, 592, 46, Faded(FLinearColor::White, Shown), 0.5f);
	}
	if (Goal.Size > 1 && bHard)
		for (int32 i = 0; i < 3; i++)
		{
			const float W = (Room - 32) / 3, X = In + i * (W + 16), Y = 830;
			const bool bOn = Game->Difficulty == i, bOver = Spot(X, Y, W, 48, [this, i] { Game->Difficulty = i; });
			Iron(X, Y, W, 48, 8, bOn ? EIron::Chosen : EIron::Dull, bOver && !bOn ? Brass : FLinearColor::Transparent, Shown);
			const RfRung* Rung = Game->RungOf(Game->Boss, i);
			const bool bShut = Rung && Rung->Locked;
			Head(Difficulties[i], X + W / 2, Y + 17, 20, Faded(bShut ? Grey : bOn ? FLinearColor::White : White, Shown), 0.5f);
			if (bShut) Symbol(TEXT("key/lock"), X + 26, Y + 23, 20, Faded(Grey, Shown));
			else if (Rung && Rung->OurWins) Diamond(X + 26, Y + 24, 7, Faded(Glint, Shown));
		}
	const float Y = 918, H = 76;
	const FString Closed = Game->Closed();
	const bool bCan = Closed.IsEmpty();
	if (Goal.Size > 1)
	{
		if (const RfRung* Rung = Game->RungOf(Game->Boss, Game->Difficulty)) DrawTerms(*Rung, Goal.Size > 5, In, 722 + Low, Room);
		TArray<const RfOffer*> Packed;
		for (const RfOffer& Offer : Game->Offers) if (Offer.Bought) Packed.Add(&Offer);
		constexpr float LineW = 170;
		const bool bOther = !Game->LineUp().IsEmpty(); // somebody else came along the last time
		const TArray<int32> Again = bOther && Goal.Size > 5 ? TArray<int32>() : Game->LastSupplies(); // a whole raid needs the room
		const float AgainW = Again.Num() * 40 + 84;
		const float Free = Again.Num() ? Room - AgainW - 12 : Packed.IsEmpty() ? Room : Room - Packed.Num() * 46 - 12;
		if (Again.Num()) // the same supplies as last time, all at once
		{
			int32 Costs = 0;
			for (const int32 i : Again) Costs += Game->Offers[i].Price;
			const bool bPays = Costs <= Game->Town.Gold;
			const float X = In + Room - AgainW;
			const bool bBuys = Spot(X, 776 + Low, AgainW, 44, [this, Again, bPays]
			{
				if (!bPays) return;
				for (const int32 i : Again) FGuild::Buy(FRules::Text(Game->Offers[i].Id));
				Game->Reread();
			}) && bPays;
			Press(X, 776 + Low, AgainW, 44, FString(), bBuys, bPays);
			for (int32 n = 0; n < Again.Num(); n++)
				if (!Picture(TEXT("Items/") + Filed(FRules::Text(Game->Offers[Again[n]].Name)), X + 8 + n * 40, 781 + Low, 34, 34, Shown * (bPays ? 1 : 0.4f))) Relic(TEXT("offer/") + FRules::Text(Game->Offers[Again[n]].Id), X + 25 + n * 40, 798 + Low, 34, Shown * (bPays ? 1 : 0.4f));
			Coins(Costs, X + AgainW - 14, 789 + Low, 13, Faded(bPays ? Glint : Worse, Shown), 1);
			if (Over(X, 776 + Low, AgainW, 44)) Tip(TEXT("Same supplies again"), FString(), X + AgainW - 340, 700 + Low);
		}
		DrawParty(Goal.Size > 5, In, 798 + Low, bOther ? Free - LineW - 12 : Free);
		if (bOther)
		{
			const bool bBack = Spot(In + Free - LineW, 780 + Low, LineW, 36, [this] { Game->TakeLineUp(); });
			Press(In + Free - LineW, 780 + Low, LineW, 36, TEXT("Last line-up"), bBack);
		}
		for (int32 i = 0; i < Packed.Num(); i++)
			if (!Picture(TEXT("Items/") + Filed(FRules::Text(Packed[i]->Name)), In + Room - 41 - i * 46, 785 + Low, 38, 38, Shown)) Relic(TEXT("offer/") + FRules::Text(Packed[i]->Id), In + Room - 22 - i * 46, 804 + Low, 38, Shown);
		const int32 Warning = Goal.Size > 5 ? Game->Town.RaidWarning : Game->Town.Warning;
		if (!bCan || Warning) Say(bCan ? FRules::Text(Warning) : Closed, Middle, 888, 14, Faded(Worse, Shown), 0.5f);
	}
	const bool bOver = Spot(In, Y, Room, H, [this] { Game->SetOut(); });
	Press(In, Y, Room, H, TEXT("Set out"), bOver && bCan, bCan);
	KeyBox(In + Room - 74, Y + H / 2 - 12, TEXT("Enter"), Faded(Brass, Shown));
}

void ALoungeHud::DrawParty(bool bAll, float X, float Y, float W)
{
	TArray<int32> Along;
	for (int32 i = 0; i < Game->Members.Num(); i++) if (bAll ? Game->Members[i].InRaid : Game->Members[i].InParty) Along.Add(i);
	const float Step = FMath::Min(52.f, W / FMath::Max(1, Along.Num())), R = FMath::Min(24.f, Step * 0.48f);
	for (int32 n = 0; n < Along.Num(); n++)
	{
		const RfMember& One = Game->Members[Along[n]];
		const float Middle = X + R + n * Step;
		const bool bOver = Spot(Middle - Step / 2, Y - 26, Step, 52, [this, bAll, i = Along[n]] { Player->Page = bAll ? 0 : 1; Player->Open((EPlace)((int32)EPlace::Raider + i)); });
		Face(One.Id, ClassOf(One), Middle, Y, R, bOver ? Glint : ClassColour(ClassOf(One)), false, Shown);
		if (bOver) Tip(FRules::Text(One.Name), FString::Printf(TEXT("%ls, level %d, gear +%d"), *Pretty(ClassOf(One)), One.Level, One.Power), Middle - 170, Y - 130);
	}
}

void ALoungeHud::DrawTerms(const RfRung& Rung, bool bAll, float X, float Y, float W)
{
	int32 Along = 0, Levels = 0, Powers = 0;
	for (const RfMember& One : Game->Members) if (bAll ? One.InRaid : One.InParty) { Along++; Levels += One.Level; Powers += One.Power; }
	const float Level = Along ? (float)Levels / Along : 0, Power = Along ? (float)Powers / Along : 0;
	Fill(X, Y, W, 1, Faded(FLinearColor::White, 0.1f * Shown));
	float At = X;
	auto Asks = [&](const FString& Drawn, const FString& What, bool bShort, const FString& Title, const FString& Means)
	{
		Symbol(Drawn, At + 13, Y + 22, 24, Faded(bShort ? Worse : Grey, Shown));
		Say(What, At + 32, Y + 10, 14, Faded(bShort ? Worse : White, Shown));
		const float Long = 32 + Wide(What, 14);
		if (Over(At, Y, Long, 44)) Tip(Title, Means, At, Y - 100);
		At += Long + 28;
	};
	// what everybody should have, red as long as those who come along have less
	Asks(TEXT("key/xp"), FString::Printf(TEXT("Level %d"), Rung.Stage), Level < Rung.Stage - 0.05f, TEXT("Level"), FString::Printf(TEXT("Yours have %.1f."), Level));
	if (Rung.Power) Asks(TEXT("stat/power"), FString::Printf(TEXT("+%d"), Rung.Power), Power < Rung.Power - 0.5f, TEXT("Gear and level"), FString::Printf(TEXT("Yours have +%.0f."), Power));
	// what a win brings
	float Right = X + W;
	if (Rung.Bounty > 0)
	{
		Right -= Coins(Rung.Bounty, Right, Y + 10, 14, Faded(Glint, Shown), 1) + 8;
		Say(TEXT("First kill"), Right, Y + 10, 14, Faded(Glint, Shown), 1);
		Right -= Wide(TEXT("First kill"), 14) + 28;
	}
	else if (Rung.First)
	{
		const FString Who = Rung.First == 1 ? FString(TEXT("Your first kill")) : FString::Printf(TEXT("%ls was first"), *FRules::Text(Game->Rival.Name));
		Say(Who, Right, Y + 11, 13, Faded(Rung.First == 1 ? Brass : Grey, Shown), 1);
		Right -= Wide(Who, 13) + 28;
	}
	if (Rung.Pays > 0)
	{
		const float Long = Coins(Rung.Gold, Right, Y + 10, 14, Faded(Rung.Pays < 100 ? Grey : Glint, Shown), 1);
		if (Rung.Pays < 100 && Over(Right - Long, Y, Long, 44)) Tip(TEXT("Half the gold"), TEXT("Your guild is past this stage."), Right - 340, Y - 100);
	}
	else Say(TEXT("No gold any more"), Right, Y + 11, 13, Faded(Grey, Shown), 1);
}

void ALoungeHud::DrawBriefing(float X, float Y, float W, float End)
{
	Y = FMath::Max(436.f, Tell(FRules::Text(Brief.Story), X, Y, W - 330, 12, Faded(White, Shown)) + 14); // next to the one it is about
	const float Tall = FMath::Min(92.f, (End - Y) / FMath::Max(1, BossMoves.Num()));
	for (const RfMove& Move : BossMoves)
	{
		const FString Name = FRules::Text(Move.Name);
		const float Middle = Y + Tall / 2, R = FMath::Min(27.f, Tall * 0.4f), In = X + 74, Room = W - 74 - 66;
		const FLinearColor School = Name.IsEmpty() ? Bronze : FMath::Lerp(AFightDirector::ColourOf(Move.School), FLinearColor::White, 0.05f);
		if (&Move != &BossMoves[0]) { Fill(X, Y - 1, W, 2, Faded(FLinearColor::Black, 0.7f * Shown)); Fill(X, Y + 1, W, 1, Faded(FLinearColor::White, 0.1f * Shown)); }
		Iron(X + 32 - R, Middle - R, 2 * R, 2 * R, R * 0.58f, EIron::Dull, FMath::Lerp(School, Bronze, 0.35f), Shown);
		Symbol(Name.IsEmpty() ? FString(TEXT("trait/awareness")) : Name, X + 32, Middle, R * 1.3f, Faded(FMath::Lerp(White, School, 0.25f), Shown), FString::Printf(TEXT("school/%d"), Move.School));
		const FString Text = FRules::Text(Move.Text);
		const int32 Lines = Wide(Text, 11) > Room ? 2 : 1;
		float Down = Middle - (Name.IsEmpty() ? 0 : 12) - Lines * 10.5f;
		if (!Name.IsEmpty())
		{
			Say(Name, In, Down, 13, Faded(FLinearColor::White, Shown));
			if (Move.From < 1) Say(FString::Printf(TEXT("%.0f%%"), Move.From * 100), In + Wide(Name, 13) + 14, Down + 3, 11, Faded(Brass, Shown));
			Down += 24;
		}
		Tell(Text, In, Down, Room, 11, Faded(Grey, Shown));
		if (Move.Call >= 0) Symbol(FString::Printf(TEXT("call/%d"), Move.Call), X + W - 26, Middle, 30, Faded(Glint, Shown));
		Y += Tall;
	}
}

void ALoungeHud::DrawLeaders(float X, float Y, float W, float H)
{
	const int32 Count = Game->Leaders.Num(), Groups = FMath::Max(1, Game->Town.Groups);
	if (!Count) return;
	const bool bSmall = Count > 3; // with several there is only room for the name and what they have an eye for
	const float Gap = bSmall ? 8 : 12, Each = (W - (Count - 1) * Gap) / FMath::Max(3, Count);
	Head(TEXT("Co-leaders"), X, Y, 20, Faded(Brass, Shown));
	Head(FString::Printf(TEXT("%d / %d"), Game->Town.Leaders, Game->Town.MostLeaders), X + W, Y, 18, Faded(Grey, Shown), 1, false);
	for (int32 i = 0; i < Count; i++)
	{
		const RfLeader& Who = Game->Leaders[i];
		const FString Id = FRules::Text(Who.Id), Name = FRules::Text(Who.Name);
		const float Left = X + i * (Each + Gap), Top = Y + 26, Low = Y + H;
		const bool bIn = Who.Hired && Who.Group;
		const bool bOn = Game->Leading == Who.Id, bLooks = Spot(Left, Top, Each, H - 26 - 48, [this, Number = Who.Id] { Game->Leading = Game->Leading == Number ? 0 : Number; Sacking = 0; });
		if (bLooks) Tip(Name + TEXT(", ") + FRules::Text(Who.Temper), FRules::Text(Who.Text), FMath::Min(Left, X + W - 340), Top - 176);
		Iron(Left, Top, Each, H - 26, 8, bOn ? EIron::Chosen : EIron::Dull, bOn ? FLinearColor::Transparent : bLooks ? Glint : bIn ? Brass : FLinearColor::Transparent, Shown);
		const int32 Letters = Fit(Name, 14, Each - 46);
		Say(Name, Left + 14, Top + 8, Letters, Faded(FLinearColor::White, Shown));
		Say(FString::FromInt(Who.Level), Left + 22 + Wide(Name, Letters), Top + 9, 13, Faded(Brass, Shown));
		if (Who.Hired && Who.Undecided) { Shine(Left + Each - 4, Top + 4, 26, Faded(Glint, 0.5f * Shown)); Diamond(Left + Each - 4, Top + 4, 12, Faded(Night, Shown)); Diamond(Left + Each - 4, Top + 4, 9, Faded(Glint, Shown)); }
		if (bSmall)
		{
			DrawEyes(Who, Left + 68, Top + 62, 16);
			Say(FString::Printf(TEXT("%d%%"), Who.Share), Left + Each - 12, Top + 52, 12, Faded(Grey, Shown), 1);
		}
		else
		{
			Say(FRules::Text(Who.Temper), Left + 14, Top + 32, 11, Faded(Brass, Shown), 0, false);
			DrawEyes(Who, Left + Each - 26, Top + 28, 16);
			Say(FString::Printf(TEXT("Sees %.0f of 10"), Who.Attention * 10), Left + 14, Top + 58, 11, Faded(White, Shown));
			Say(FString::Printf(TEXT("%.1f s off"), Who.Off), Left + Each / 2 + 6, Top + 58, 11, Faded(White, Shown));
			Say(FString::Printf(TEXT("%.1f s late"), Who.Late), Left + 14, Top + 78, 11, Faded(White, Shown));
			Say(FString::Printf(TEXT("%d%% of the gold"), Who.Share), Left + Each / 2 + 6, Top + 78, 11, Faded(White, Shown));
		}
		if (Who.Hired) // from one group to the next, and then to none
		{
			const int32 Next = (Who.Group + 1) % (Groups + 1);
			const bool bOver = Spot(Left + 10, Low - 44, Each - 20, 36, [this, Id, Next] { if (FGuild::LeadGroup(Id, Next)) Game->Reread(); });
			Press(Left + 10, Low - 44, Each - 20, 36, !Who.Group ? FString(TEXT("Stays here")) : Groups > 1 ? FString::Printf(TEXT("Group %d"), Who.Group) : FString(TEXT("Comes along")), bOver);
			continue;
		}
		const bool bFull1 = Game->Town.Leaders >= Game->Town.MostLeaders, bCan = !bFull1 && Game->Town.Gold >= Who.Fee;
		const bool bOver = Spot(Left + 10, Low - 44, Each - 20, 36, [this, Id, bCan] { if (bCan && FGuild::HireLeader(Id)) Game->Reread(); });
		Priced(Left + 10, Low - 44, Each - 20, 36, bFull1 ? TEXT("No room") : TEXT("Hire"), bFull1 ? 0 : Who.Fee, bOver && bCan, bCan);
	}
}

void ALoungeHud::DrawEyes(const RfLeader& Who, float X, float Y, float R)
{
	for (int32 n = 0; n < 2; n++)
	{
		if (n && Who.Blind == Who.Best) return; // misses nothing in particular
		const float IX = X - (Who.Blind == Who.Best ? 0 : 1 - n) * R * 2.25f;
		Diamond(IX, Y, R, Faded(n ? Worse : Better, 0.9f * Shown), 1.5f);
		Symbol(FString::Printf(TEXT("call/%d"), n ? Who.Blind : Who.Best), IX, Y, R + 1, Faded(FLinearColor::White, (n ? 0.55f : 1) * Shown));
	}
}

void ALoungeHud::DrawLeader(const RfLeader& Who)
{
	Game->Study(Who);
	const float In = SX + 40, Room = SW - 80, Text = In + 176, Half = Room / 2 - 20;
	const FString Id = FRules::Text(Who.Id);
	Sheet(SX, 118, SW, 920);
	Carve(TEXT("key/leader"), SX + SW / 2, 640, 470, Shown);
	Gem(In + 74, 218, 74, TEXT("key/leader"), Brass, false, Shown);
	if (Over(In, 144, 150, 150)) Tip(FRules::Text(Who.Name), FRules::Text(Who.Text), In + 150, 300);
	Head(FRules::Text(Who.Name), Text, 162, 38, Faded(FLinearColor::White, Shown), 0, false);
	Say(FRules::Text(Who.Temper), Text + 1, 200, 14, Faded(Brass, Shown), 0, false);
	DrawEyes(Who, In + Room - 24, 176, 22);
	Say(FString::Printf(TEXT("Level %d"), Who.Level), Text, 238, 14, Faded(White, Shown));
	if (Who.XpNext) Say(FString::Printf(TEXT("%d / %d"), Who.Xp, Who.XpNext), In + Room, 240, 12, Faded(Grey, Shown), 1, false);
	Thin(Text, 268, Room - 176, Who.XpNext ? (float)Who.Xp / Who.XpNext : 1, Faded(Brass, Shown), 0, 6);
	Say(FString::Printf(TEXT("%d%% of the gold"), Who.Share), Text, 282, 13, Faded(Grey, Shown), 0, false);

	Section(TEXT("Skills"), In, 386, Half);
	for (int32 i = 0; i < Game->Stats.Num(); i++)
	{
		const RfStat& Stat = Game->Stats[i];
		const FString Key = FRules::Text(Stat.Id);
		TFunction<void()> Drill;
		if (Who.Hired) Drill = [this, Id, Key] { if (FGuild::DrillLeader(Id, Key)) Game->Reread(); };
		const float Good[] = { Who.Attention, 1 - Who.Late / 2, 1 - Who.Off / 3, 1 - (Who.Cool - 0.4f) / 1.2f }; // in the order of the lines
		DrawStat(Stat, TEXT("lead/") + Key, In, 452 + i * 110, Half, i < UE_ARRAY_COUNT(Good) ? FMath::Clamp(Good[i], 0.04f, 1.f) : -1, White, Drill);
	}
	Section(TEXT("Talents"), In + Room - Half, 386, Half);
	TFunction<void(const FString&)> Learn;
	if (Who.Hired) Learn = [this, Id](const FString& Talent) { if (FGuild::TeachLeader(Id, Talent)) Game->Reread(); };
	DrawTalents(In + Room - Half, 438, Half, 480, Learn);

	constexpr float Y = 958, H = 60, Aside = 170;
	if (Who.Hired)
	{
		// which group is theirs, and the way out
		const int32 Groups = FMath::Max(1, Game->Town.Groups);
		const float All = Room - Aside - 16, Step = (All + 8) / (Groups + 1);
		for (int32 i = 0; i <= Groups; i++)
		{
			const float X = In + i * Step, W = Step - 8;
			const bool bOn = Who.Group == i, bOver = Spot(X, Y, W, H, [this, Id, i] { if (FGuild::LeadGroup(Id, i)) Game->Reread(); });
			const FString Name = !i ? FString(TEXT("Stays here")) : Groups == 1 ? FString(TEXT("Comes along")) : Groups < 4 ? FString::Printf(TEXT("Group %d"), i) : FString::FromInt(i);
			Iron(X, Y, W, H, 8, bOn ? EIron::Chosen : EIron::Dull, bOver && !bOn ? Brass : FLinearColor::Transparent, Shown);
			Head(Name, X + W / 2, Y + 21, FMath::Min(20.f, 20 * (W - 16) / HeadWide(Name, 20)), Faded(bOn || bOver ? FLinearColor::White : White, Shown), 0.5f);
		}
		const bool bSure = Sacking == Who.Id, bAside = Spot(In + Room - Aside, Y, Aside, H, [this, Id, Number = Who.Id]
		{
			if (Sacking != Number) { Sacking = Number; return; }
			Sacking = 0;
			if (!FGuild::DismissLeader(Id)) return;
			Game->Leading = 0;
			Game->Reread();
		});
		Press(In + Room - Aside, Y, Aside, H, bSure ? TEXT("Sure?") : TEXT("Dismiss"), bAside);
		if (bSure) Iron(In + Room - Aside, Y, Aside, H, 8, EIron::Rim, Worse, Shown);
		return;
	}
	const bool bFull1 = Game->Town.Leaders >= Game->Town.MostLeaders, bCan = !bFull1 && Who.Fee <= Game->Town.Gold;
	const bool bOver = Spot(In, Y, Room, H, [this, Id, bCan] { if (bCan && FGuild::HireLeader(Id)) Game->Reread(); });
	Priced(In, Y, Room, H, bFull1 ? TEXT("No room for another") : TEXT("Hire"), bFull1 ? 0 : Who.Fee, bOver && bCan, bCan);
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
	const RfMember* Who = Game->Who(Player->Hovered);
	const FThing* Thing = Who ? nullptr : &Game->Things[(int32)Player->Hovered];
	const FString Name = Who ? FRules::Text(Who->Name) : FString(Thing->Name), Class = Who ? FRules::Text(Who->Class) : FString();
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
	if (!Canvas || !Game || !Player || Game->Members.IsEmpty()) return;
	Measure();
	Spots.Reset();
	Loads.Reset();
	Landings.Reset();
	bFull = false;
	bIron = true;
	Shown = 1;
	const EPlace On = Player->Opened;
	for (const RfMember& One : Game->Members) Meet(One.Id, PartOf(One));
	if (On == EPlace::Roster || (int32)On >= (int32)EPlace::Raider) for (const RfMember& One : Game->Recruits) Meet(One.Id, PartOf(One));
	if (On == EPlace::Roster || (int32)On >= (int32)EPlace::Raider) DrawRoster();
	else if (On == EPlace::War) DrawWar();
	else if (On == EPlace::Loot && Game->Chest.Num()) DrawChest();
	else if (On == EPlace::Loot) DrawEmpty(TEXT("key/chest"), TEXT("Empty"));
	else if (On == EPlace::Quests) DrawQuests();
	else if (On == EPlace::Merchant) DrawMerchant();
	else if (On == EPlace::Guild) DrawGuild();
	DrawNames();
	DrawNav();
	DrawLoad();
	DrawTip();
	if (Player->bOptions) DrawOptions(Player->Mouse);
}
