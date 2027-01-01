#include "LoungeGame.h"

#include "Backstage.h"
#include "Camera/CameraComponent.h"
#include "Components/LightComponent.h"
#include "Components/SkeletalMeshComponent.h"
#include "Engine/Canvas.h"
#include "Engine/Engine.h"
#include "Engine/GameViewportClient.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "Components/SceneCaptureComponent2D.h"
#include "Engine/TextureRenderTarget2D.h"
#include "FightDirector.h"
#include "Fighter.h"
#include "Kismet/GameplayStatics.h"
#include "Ground.h"
#include "LoungeParts.h"
#include "Looks.h"
#include "Misc/ConfigCacheIni.h"
#include "Options.h"
#include "RaidLoading.h"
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

	/** The sofas by the fire: centimetres, and where one looks from there. */
	const struct { FVector2D Spot, Looks; } Seats[] = { { { 249, -384 }, { -1, 0 } }, { { -249, -384 }, { 1, 0 } } };
	constexpr float SofaHeight = 40;

	/** Who may sit there, the best first. Nobody stands around in the lounge: they all rest with their weapons drawn. Armour, wings and claws do not go with a sofa. */
	const TCHAR* const Sitters[] = { TEXT("Gideon/"), TEXT("Aurora/"), TEXT("Countess/"), TEXT("Yin/"), TEXT("Kallari/"), TEXT("Sparrow/") };
	int32 SitsWell(FName Part)
	{
		for (int32 i = 0; i < (int32)UE_ARRAY_COUNT(Sitters); i++) if (Part.ToString().StartsWith(Sitters[i])) return i;
		return MAX_int32;
	}
}

namespace
{
	int32 LastBoss = 0, LastDifficulty = 0; // chosen on the war table, for the next evening
}

const TArray<ALoungeGame::FGoal>& ALoungeGame::Bosses()
{
	static TArray<FGoal> All;
	if (All.Num() < 2) // until the rules have answered
	{
		All.Reset();
		for (const RfRung& One : FGuild::Ladder()) if (One.Difficulty == 0) All.Add({ FRules::Text(One.Boss), One.IsRaid ? 20 : 5 });
		All.Add({ TEXT("dummy"), 1 });
	}
	return All;
}

FString ALoungeGame::Called(int32 Which)
{
	static TArray<FString> Names; // the rules know what they are called
	if (Names.IsEmpty())
		for (const FGoal& Goal : Bosses())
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
	Things = { { TEXT("Chest"), TEXT("Loot"), EKeys::L }, { TEXT("Book"), TEXT("Roster"), EKeys::R }, { TEXT("Stall"), TEXT("Quartermaster"), EKeys::M }, { TEXT("Board"), TEXT("Quests"), EKeys::J }, { TEXT("Table"), TEXT("War table"), EKeys::B }, { TEXT("Banner"), TEXT("Guild"), EKeys::G } };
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
		// Previously packed levels still contain the fireplace light and flame planes.
		if (It->ActorHasTag(TEXT("Fire")) || It->ActorHasTag(TEXT("Flame")))
		{
			It->SetActorHiddenInGame(true);
			if (USceneComponent* Root = It->GetRootComponent()) Root->SetVisibility(false, true);
		}
		if (ULightComponent* Lamp = It->FindComponentByClass<ULightComponent>()) Lamp->SetCastShadows(false);
	}
	Furnish();
	ProjectArena();
	// the merchant may come without a stall, and the guild without a banner
	for (const FThing& Thing : Things) if (Thing.Parts.IsEmpty() && FCString::Strcmp(Thing.Tag, TEXT("Stall")) && FCString::Strcmp(Thing.Tag, TEXT("Banner"))) UE_LOGF(LogLounge, Error, "The lounge has no %ls. Run make_lounge.py.", Thing.Tag);

	FOptions::Get().Settle(FGuild::Beaten());
	Boss = LastBoss;
	Difficulty = LastDifficulty;
	Loot.Changed = [this] { Reread(); };
	Reread();
	Gather();
}

void ALoungeGame::Prepare()
{
	UBackstage* Behind = UBackstage::Of(this);
	if (!Behind) return;
	if (bMissing) Gather();
	const ALoungePlayer* Player = Cast<ALoungePlayer>(GetWorld()->GetFirstPlayerController());
	if (!Player || Player->Opened != EPlace::War || bMissing || !Behind->IsIdle()) return;
	if (Prepared != Boss) { Prepared = Boss; if (Bosses()[Boss].Size > 1) Behind->Expect(Bosses()[Boss].Id); return; }
	Behind->ExpectFight();
	if (Bosses()[Boss].Size > 5) for (const RfMember& One : Members) if (One.InRaid && !Behind->Has(PartOf(One))) return;
}

void ALoungeGame::Gather()
{
	UBackstage* Behind = UBackstage::Of(this);
	bMissing = false;
	for (int32 i = Guests.Num() - 1; i >= 0; i--)
		if (!Members.ContainsByPredicate([&](const RfMember& One) { return One.Id == Guests[i].Id && PartOf(One) == Guests[i].Part; }))
		{
			Bodies[i]->Destroy();
			Bodies.RemoveAt(i);
			Guests.RemoveAt(i);
		}
	// whoever suits a sofa best, the party before the others
	TArray<TPair<int32, const RfMember*>> Order;
	for (const RfMember& One : Members)
		if (const int32 How = SitsWell(PartOf(One)); How != MAX_int32 && !Guests.ContainsByPredicate([&](const FGuest& Guest) { return Guest.Id == One.Id; })) Order.Emplace(How + (One.InParty ? 0 : 100), &One);
	Order.StableSort([](const auto& A, const auto& B) { return A.Key < B.Key; });
	for (const auto& [How, One] : Order)
	{
		if (Guests.Num() >= UE_ARRAY_COUNT(Seats)) break;
		const FName Part = PartOf(*One);
		if (Guests.ContainsByPredicate([&](const FGuest& Guest) { return Guest.Part == Part; })) continue; // no twins
		if (Behind && !Behind->Has(Part)) { bMissing = true; break; }
		const int32 Seat = Guests.ContainsByPredicate([](const FGuest& Guest) { return Guest.Seat == 0; }) ? 1 : 0;
		AFighter* Body = GetWorld()->SpawnActor<AFighter>();
		FFighterLook Dress = LoadLook(Part);
		if (Dress.Rest) Dress.Idle = Dress.Rest;
		Body->Dress(Dress, 1);
		Body->Place(Seats[Seat].Spot, Seats[Seat].Looks, false);
		Body->Snap();
		Body->Sit(SofaHeight);
		Guests.Add({ One->Id, Seat, Part });
		bScreensDirty = true;
		Bodies.Add(Body);
	}
}

void ALoungeGame::Tick(float Seconds)
{
	Super::Tick(Seconds);
	Prepare();
	if (const UGameViewportClient* View = GetWorld()->GetGameViewport(); View && View->bDisableWorldRendering) return;
	for (Left += Seconds; Left >= FRules::StepSeconds; Left -= FRules::StepSeconds)
		for (int32 i = 0; i < Bodies.Num(); i++) Bodies[i]->Place(Seats[Guests[i].Seat].Spot, Seats[Guests[i].Seat].Looks, false);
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
	if (!GConfig->GetString(LineUpPart, *Bosses()[Boss].Id, Kept, GGameUserSettingsIni)) return Then;
	Kept.ParseIntoArray(Then, TEXT(" "));
	const bool bAll = Bosses()[Boss].Size > 5;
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
	const bool bAll = Bosses()[Boss].Size > 5;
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

/** Tells the loading screen where it goes. Name can be "Somebody, the Something". */
static void Announce(const FString& Name, const TCHAR* Symbol)
{
	constexpr int32 Size = 190;
	FString First = Name, Second;
	Name.Split(TEXT(", "), &First, &Second);
	if (Second.Len()) Second[0] = FChar::ToUpper(Second[0]);
	const auto* Rounds = Drawing(Symbol);
	RaidLoading::Announce(First, Second, Rounds ? Covered(*Rounds, Size) : TArray<float>(), Size);
}

void ALoungeGame::GoHome(const UObject* From)
{
	Announce(FRules::Text(FGuild::Town().Name), TEXT("key/banner"));
	UGameplayStatics::OpenLevel(From, TEXT("/Game/Raid/Lounge"));
}

void ALoungeHud::Switched()
{
	LastBoss = LastDifficulty = 0;
	ALoungeGame::GoHome(this);
}

void ALoungeGame::GoTo(const UObject* From, int32 Which, int32 In)
{
	LastBoss = Which;
	LastDifficulty = In;
	const RfTown Now = FGuild::Town();
	TArray<FString> Along;
	for (const RfMember& One : FGuild::Members()) if (Bosses()[Which].Size > 5 ? One.InRaid : One.InParty) Along.Add(FRules::Text(One.Id));
	GConfig->SetString(LineUpPart, *Bosses()[Which].Id, *FString::Join(Along, TEXT(" ")), GGameUserSettingsIni);
	TArray<FString> Packed;
	for (const RfOffer& Offer : FGuild::Offers()) if (Offer.Bought) Packed.Add(FRules::Text(Offer.Id));
	if (Packed.Num()) GConfig->SetString(LineUpPart, TEXT("Supplies"), *FString::Join(Packed, TEXT(" ")), GGameUserSettingsIni);
	GConfig->Flush(false, GGameUserSettingsIni);
	Announce(Called(Which), *(FString(TEXT("boss/")) + Bosses()[Which].Id));
	UGameplayStatics::OpenLevel(From, TEXT("/Game/Raid/Arena"), true, FString::Printf(TEXT("Boss=%ls?Size=%d?Difficulty=%d?Guild"), *Bosses()[Which].Id, Bosses()[Which].Size > 5 ? Now.RaidSize : Now.PartySize, In));
}

int32 ALoungeGame::PlaceOnTable(const FString& Id)
{
	for (int32 i = 0; i < Bosses().Num(); i++) if (Id == Bosses()[i].Id) return i;
	return INDEX_NONE;
}

int32 ALoungeGame::NextOf(const FString& Id, int32 In)
{
	const int32 All = Bosses().Num();
	int32 Next = PlaceOnTable(Id);
	if (Next == INDEX_NONE || Next + 1 >= All || Bosses()[Next + 1].Size != Bosses()[Next].Size) return INDEX_NONE; // from the parties to the raid it takes a look at the line-up
	Next++;
	for (const RfRung& One : FGuild::Ladder()) if (One.Difficulty == In && FRules::Text(One.Boss) == Bosses()[Next].Id) return One.Locked ? INDEX_NONE : Next;
	return INDEX_NONE;
}

void ALoungeGame::SetOut()
{
	if (bLeaving || !Closed().IsEmpty()) return;
	bLeaving = true;
	const APlayerController* Player = GetWorld()->GetFirstPlayerController();
	if (APaintedHud* Hud = Player ? Cast<APaintedHud>(Player->GetHUD()) : nullptr) Hud->Leave(0.16f);
	FTimerHandle Go;
	GetWorldTimerManager().SetTimer(Go, FTimerDelegate::CreateWeakLambda(this, [this]
	{
		if (Bosses()[Boss].Size == 1) { Announce(Called(Boss), TEXT("order/8")); UGameplayStatics::OpenLevel(this, TEXT("/Game/Raid/Arena"), true, TEXT("game=/Script/Raid.PracticeGame")); return; }
		GoTo(this, Boss, Difficulty);
	}), 0.2f, false);
}

// ---- the player ----

void ALoungePlayer::FinishName(bool bSave)
{
	Typed.Reset();
	if (bSave)
	{
		if (!FGuild::Rename(GuildDraft.TrimStartAndEnd())) return;
		GetWorld()->GetAuthGameMode<ALoungeGame>()->Reread();
	}
	bNaming = false;
}

void ALoungePlayer::Open(EPlace What)
{
	bHistory = false;
	bContracts = false;
	ALoungeGame* Game = GetWorld()->GetAuthGameMode<ALoungeGame>();
	const int32 Station = (int32)What >= (int32)EPlace::Raider ? (int32)EPlace::Roster : (int32)What;
	if (Station >= 0 && Station < (int32)EPlace::Things && (Game->Town.HallTour & (1 << Station)) && FGuild::Visit(Station))
		Game->Town.HallTour &= ~(1 << Station);
	if (What == EPlace::War) Game->Leading = 0;
	if (What == EPlace::Roster && (int32)Opened >= (int32)EPlace::Raider) What = Opened; // the same page
	if (Opened == EPlace::Nothing) Since = 0; // only out of the hall does a page fade in. From one to the next nothing may show in between
	Opened = Opened == What ? EPlace::Nothing : What;
}

void ALoungePlayer::CloseEnding()
{
	FGuild::EndRead();
	GetWorld()->GetAuthGameMode<ALoungeGame>()->Ending.Reset();
	Opened = EPlace::Nothing;
}

EPlace ALoungePlayer::Tab() const { return (int32)Opened >= (int32)EPlace::Own ? EPlace::Roster : Opened; }

void ALoungePlayer::Step(int32 By)
{
	const ALoungeGame* Game = GetWorld()->GetAuthGameMode<ALoungeGame>();
	const int32 All = (int32)EPlace::Things;
	int32 At = Opened == EPlace::Nothing ? By > 0 ? All - 1 : 0 : (int32)Tab(); // out of the hall to the first or the last
	do At = (At + By + All) % All; while (At == (int32)EPlace::Loot && Game->Loot.Chest.IsEmpty()); // that tab is not there
	if ((EPlace)At != Tab()) Open((EPlace)At);
}

void ALoungePlayer::EndPlay(const EEndPlayReason::Type Reason)
{
	if (UGameViewportClient* View = GetWorld()->GetGameViewport()) View->bDisableWorldRendering = false;
	if (GEngine) GEngine->SetMaxFPS(FOptions::Get().Frames);
	Super::EndPlay(Reason);
}

void ALoungePlayer::PlayerTick(float Seconds)
{
	Super::PlayerTick(Seconds);
	ALoungeGame* Game = GetWorld()->GetAuthGameMode<ALoungeGame>();
	ALoungeHud* Hud = Cast<ALoungeHud>(GetHUD());
	if (!Game || !Hud) return;
	Since += Seconds;
	const bool bQuiet = PreviousPointer == Mouse && !IsInputKeyDown(EKeys::AnyKey);
	IdleTime = bQuiet ? IdleTime + Seconds : 0;
	PreviousPointer = Mouse;
	if (UGameViewportClient* View = GetWorld()->GetGameViewport())
	{
		ALoungeCamera* Room = Cast<ALoungeCamera>(GetPawn());
		if (Room && Opened == EPlace::Nothing && !bOptions)
		{
			FIntPoint Size;
			GetViewportSize(Size.X, Size.Y);
			Room->UpdateRoom(Game->bScreensDirty, Size);
		}
		View->bDisableWorldRendering = (Room && Room->RoomView) || (Opened != EPlace::Nothing && Since >= 0.22f) || bOptions;
	}
	const int32 Limit = FOptions::Get().Frames;
	const bool bRoom = Opened == EPlace::Nothing && !bOptions;
	const int32 Cap = IdleTime > 2 ? 15 : bRoom ? 30 : 60;
	const int32 Wanted = Limit > 0 ? FMath::Min(Cap, Limit) : Cap;
	if (GEngine && GEngine->GetMaxFPS() != Wanted) GEngine->SetMaxFPS(Wanted);
	if (bTaken) { Hud->LetGo(FVector2D(-1, -1)); return; }
	if (Opened != EPlace::Guild) bContracts = bHistory = false;
	if (bNaming)
	{
		Type(GuildDraft);
		if (WasInputKeyJustPressed(EKeys::Escape)) FinishName(false);
		else if (WasInputKeyJustPressed(EKeys::Enter)) FinishName(true);
		else if (WasInputKeyJustPressed(EKeys::LeftMouseButton)) Hud->Click(Mouse);
		return;
	}
	const bool bMustMakeOwn = Game->Town.CanMakeOwn && Game->Rounds.IsEmpty();
	if (Game->Town.Drafting) Opened = EPlace::Opening;
	else if (bMustMakeOwn) Opened = EPlace::Own;
	if (Opened == EPlace::Nothing && (Game->Town.HallTour & 64))
	{
		Hovered = EPlace::Nothing;
		if (WasInputKeyJustPressed(EKeys::Enter) || WasInputKeyJustPressed(EKeys::Escape) || WasInputKeyJustPressed(EKeys::SpaceBar))
		{
			if (FGuild::Visit(6)) Game->Town.HallTour &= ~64;
		}
		else if (WasInputKeyJustPressed(EKeys::LeftMouseButton)) Hud->Click(Mouse);
		return;
	}

	EPlace Now = EPlace::Nothing;
	FVector From, Way;
	if (Opened == EPlace::Nothing && !Hud->Covers(Mouse) && DeprojectScreenPositionToWorld(Mouse.X, Mouse.Y, From, Way)) Now = Game->Under(From, Way);
	Hovered = Now;
	CurrentMouseCursor = Hovered == EPlace::Nothing ? EMouseCursor::Default : EMouseCursor::Hand;

	if (WasInputKeyJustPressed(EKeys::LeftMouseButton))
	{
		Hud->Grab(Mouse);
		if (Hud->Click(Mouse) || Hud->Covers(Mouse)) {}
		else if (!bMustMakeOwn && Opened != EPlace::Opening && Hovered != EPlace::Nothing) Open(Hovered);
		else if (!bMustMakeOwn && Opened != EPlace::Opening) Opened = EPlace::Nothing;
	}
	if (WasInputKeyJustReleased(EKeys::LeftMouseButton)) Hud->LetGo(Mouse);
	if (WasInputKeyJustPressed(EKeys::RightMouseButton) && !bMustMakeOwn && Opened != EPlace::Opening) Hud->Quick(Mouse);
	if (Opened == EPlace::Roster || (int32)Opened >= (int32)EPlace::Raider)
	{
		if (WasInputKeyJustPressed(EKeys::Down)) Hud->Turn(1);
		if (WasInputKeyJustPressed(EKeys::Up)) Hud->Turn(-1);
		if (WasInputKeyJustPressed(EKeys::T)) Hud->Turn(1, true);
	}
	if (Opened == EPlace::Opening) // nothing else until it is read
	{
		if (WasInputKeyJustPressed(EKeys::Escape)) SkipIntro();
		else if (WasInputKeyJustPressed(EKeys::Enter) || WasInputKeyJustPressed(EKeys::SpaceBar) || WasInputKeyJustPressed(EKeys::Right)) TurnIntro(1);
		else if (WasInputKeyJustPressed(EKeys::Left) || WasInputKeyJustPressed(EKeys::BackSpace)) TurnIntro(-1);
		return;
	}
	if (!Game->Ending.IsEmpty() && Opened == EPlace::Nothing) Open(EPlace::Ending);
	if (Opened == EPlace::Ending)
	{
		if (Since > 1 && (WasInputKeyJustPressed(EKeys::Enter) || WasInputKeyJustPressed(EKeys::SpaceBar) || WasInputKeyJustPressed(EKeys::Escape))) CloseEnding(); // not with the key that ended the fight
		return;
	}
	if (Types())
	{
		if (ChildTab) Typed.Reset();
		else Type(Game->Newcomer.Name);
	}
	else
	{
		if (!bMustMakeOwn)
		{
			for (int32 i = 0; i < Game->Things.Num(); i++) if (WasInputKeyJustPressed(Game->Things[i].Key)) Open((EPlace)i);
			if (WasInputKeyJustPressed(EKeys::E) || WasInputKeyJustPressed(EKeys::Right)) Step(1);
			else if (WasInputKeyJustPressed(EKeys::Q) || WasInputKeyJustPressed(EKeys::Left)) Step(-1);
		}
	}
	if (WasInputKeyJustPressed(EKeys::Escape) && !bMustMakeOwn)
	{
		if (bHistory) bHistory = false;
		else Opened = EPlace::Nothing;
	}
	if (WasInputKeyJustPressed(EKeys::Tab)) { if (Opened == EPlace::War) { bGround = !bGround; Game->Leading = 0; } else if (Opened == EPlace::Guild) { bHistory = bContracts = false; bManager = !bManager; Picked.Empty(); } else if (Tab() == EPlace::Roster && !Types()) bTraining = !bTraining; }
	if (Opened == EPlace::Guild && bManager)
	{
		if (WasInputKeyJustPressed(EKeys::Down)) Pick(1);
		if (WasInputKeyJustPressed(EKeys::Up)) Pick(-1);
		if (WasInputKeyJustPressed(EKeys::Enter)) Learn();
	}
	if (Opened == EPlace::Loot)
	{
		Game->Loot.Turn((WasInputKeyJustPressed(EKeys::MouseScrollDown) ? 1 : 0) - (WasInputKeyJustPressed(EKeys::MouseScrollUp) ? 1 : 0));
	}
	else if (Game->Loot.bUndo) Game->Loot.Settle(); // whoever leaves the page is done
	if (Opened == EPlace::War)
	{
		const int32 Step = (WasInputKeyJustPressed(EKeys::Down) ? 1 : 0) - (WasInputKeyJustPressed(EKeys::Up) ? 1 : 0), All = ALoungeGame::Bosses().Num();
		if (Step) { Game->Boss = (Game->Boss + Step + All) % All; Game->Leading = 0; bGround = false; }
		if (WasInputKeyJustPressed(EKeys::N))
		{
			const int32 Next = Game->NextUnbeaten();
			if (Next != INDEX_NONE) { Game->Boss = Next; Game->Leading = 0; bGround = false; }
		}
		if (WasInputKeyJustPressed(EKeys::D)) Game->Difficulty = (Game->Difficulty + 1) % 3;
		const FKey Numbers[] = { EKeys::One, EKeys::Two, EKeys::Three, EKeys::Four, EKeys::Five, EKeys::Six, EKeys::Seven, EKeys::Eight, EKeys::Nine, EKeys::Zero };
		for (int32 i = 0; i < FMath::Min<int32>(UE_ARRAY_COUNT(Numbers), ALoungeGame::Bosses().Num()); i++) if (WasInputKeyJustPressed(Numbers[i])) { Game->Boss = i; Game->Leading = 0; bGround = false; }
		if (WasInputKeyJustPressed(EKeys::Enter)) { if (bGround) bGround = false; else Game->SetOut(); }
	}
}

ALoungeCamera::ALoungeCamera()
{
	Camera = CreateDefaultSubobject<UCameraComponent>(TEXT("Camera"));
	RootComponent = Camera;
	Camera->FieldOfView = 60;
	Capture = CreateDefaultSubobject<USceneCaptureComponent2D>(TEXT("HallView"));
	Capture->SetupAttachment(Camera);
	Capture->bCaptureEveryFrame = false;
	Capture->bCaptureOnMovement = false;
	Capture->CaptureSource = SCS_FinalColorLDR;
	Capture->FOVAngle = Camera->FieldOfView;
	// The fixed room already has a reflection cubemap and a full set of lamps.
	FPostProcessSettings& Settings = Camera->PostProcessSettings;
	Settings.bOverride_DynamicGlobalIlluminationMethod = true;
	Settings.DynamicGlobalIlluminationMethod = EDynamicGlobalIlluminationMethod::None;
	Settings.bOverride_ReflectionMethod = true;
	Settings.ReflectionMethod = EReflectionMethod::None;
	Settings.bOverride_BloomIntensity = true;
	Settings.BloomIntensity = 0;
	Capture->PostProcessSettings = Settings;
}

void ALoungeCamera::BeginPlay()
{
	Super::BeginPlay();
	const FVector From(0, 1260, 770), At(0, -100, 105);
	SetActorLocationAndRotation(From, (At - From).Rotation());
	// Let textures stream in and the seated raiders settle before taking the still.
	RefreshAt = GetWorld()->GetTimeSeconds() + 1.0;
}

void ALoungeCamera::UpdateRoom(bool bChanged, FIntPoint Size)
{
	if (Size.X <= 0 || Size.Y <= 0) return;
	const double Now = GetWorld()->GetTimeSeconds();
	if (bChanged)
	{
		bPending = true;
		RefreshAt = FMath::Max(RefreshAt, Now + .12);
	}
	const double Scale = FMath::Min(1., 3200. / Size.GetMax());
	const int32 W = FMath::Max(1, FMath::RoundToInt(Size.X * Scale));
	const int32 H = FMath::Max(1, FMath::RoundToInt(Size.Y * Scale));
	const bool bResize = !RoomView || RoomView->SizeX != W || RoomView->SizeY != H;
	if ((!bPending && !bResize) || Now < RefreshAt) return;
	if (bResize)
	{
		RoomView = NewObject<UTextureRenderTarget2D>(this);
		RoomView->InitCustomFormat(W, H, PF_B8G8R8A8, false);
		Capture->TextureTarget = RoomView;
	}
	Capture->CaptureScene();
	bPending = false;
	RefreshAt = Now + .25;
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
	Wall(Player->Tab() == EPlace::Loot);
}

void ALoungeHud::DrawNav()
{
	const float Was = Shown;
	Shown = 1;
	Strip();
	// Keep every destination in place as loot is awarded and training is spent.
	float X = 32;
	auto Turns = [&](const TCHAR* Key, int32 By)
	{
		if (!Player->Types())
		{
			const bool bOver = Spot(X, 0, 48, 78, [this, By] { Player->Step(By); });
			KeyBox(X + 12, 27, Key, bOver ? Glint : White);
			const float TipX = By < 0 ? X + 4 : X + 44;
			const FVector2D Arrow[] = { { TipX - By * 5, 39.f - By * 6 }, { TipX, 39 }, { TipX - By * 5, 39.f + By * 6 } };
			Shape(Arrow, bOver ? Glint : Bronze);
		}
		X += 48;
	};
	Turns(TEXT("Q"), -1);
	for (int32 i = 0; i < Game->Things.Num(); i++)
	{
		const FThing& Thing = Game->Things[i];
		const EPlace Place = (EPlace)i;
		const bool bOn = Player->Tab() == Place;
		FString Detail;
		bool bReady = false;
		float W = 194;
		switch (Place)
		{
		case EPlace::Loot:
			W = 160;
			bReady = !Game->Loot.Chest.IsEmpty();
			Detail = bReady ? FString::Printf(TEXT("%d to award"), Game->Loot.Chest.Num()) : Game->Loot.bUndo ? TEXT("Undo available") : TEXT("Empty");
			break;
		case EPlace::Roster:
		{
			int32 Ready = 0;
			for (const RfMember& One : Game->Members) if (One.Undecided > 0) Ready++;
			bReady = Ready > 0;
			Detail = bReady ? FString::Printf(TEXT("%d to train"), Ready) : FString::Printf(TEXT("%d raiders"), Game->Town.Raiders);
			break;
		}
		case EPlace::Merchant:
			W = 260;
			Detail = FString::Printf(TEXT("%d in stock"), Game->Shelf.Num() + Game->Offers.Num());
			break;
		case EPlace::Quests:
			Detail = FString::Printf(TEXT("%d active"), Game->Quests.Num());
			break;
		case EPlace::War:
		{
			W = 220;
			FString Name, Title;
			Halves(ALoungeGame::Called(Game->Boss), Name, Title);
			Detail = Cut(Name, 12, W - 60);
			break;
		}
		case EPlace::Guild:
			bReady = Game->Manager.CanSpend != 0;
			Detail = bReady ? FString(TEXT("Spend points")) : FString::Printf(TEXT("Manager Lv %d"), Game->Manager.Level);
			break;
		default: break;
		}
		const bool bOver = Spot(X, 0, W, 78, [this, Place, bOn] { if (!bOn || Player->Types()) Player->Open(Place); });
		if (bOn)
		{
			Swash(X, 4, W, 70, Hex(TEXT("b83f25")));
			Fill(X + 10, 76, W - 20, 2, Glint);
			Diamond(X + W / 2, 77, 6, Glint);
		}
		else if (bOver) Swash(X, 6, W, 66, Faded(Brass, 0.35f));
		if (!Player->Types()) KeyBox(X + 14, 27, Thing.Key.GetDisplayName().ToString(), bOn || bOver ? Glint : Grey);
		Head(Thing.Name, X + 50, 20, 19, bOn || bOver ? FLinearColor::White : White);
		Say(Detail, X + 50, 42, 12, bReady ? Glint : bOn ? White : Grey);
		if (bReady) Diamond(X + W - 16, 51, 5, Glint);
		X += W;
	}
	Turns(TEXT("E"), 1);
	X = Across - 40;
	if (bFull) X = NavTab(X, TEXT("Esc"), TEXT("Close"), false, [this] { Player->Opened = EPlace::Nothing; }, true);
	X = NavTab(X, Player->Types() ? TEXT("") : TEXT("O"), TEXT("Settings"), false, [this] { Player->ShowOptions(true); }, true);
	Coins(Game->Town.Gold, X - 16, 24, 18, Glint, 1);
	Shown = Was;
}

void ALoungeHud::DrawChest()
{
	Page();
	DrawHandout(Game->Loot, PX, LW, SX, SW, true);
}

int32 ALoungeGame::NextUnbeaten() const
{
	for (int32 i = 0; i < Bosses().Num(); i++)
		if (const RfRung* Rung = RungOf(i, Difficulty))
			if (!Rung->Locked && !Rung->OurWins) return i;
	return INDEX_NONE;
}

void ALoungeHud::DrawWar()
{
	Page();
	const int32 Count = ALoungeGame::Bosses().Num();
	Section(TEXT("War table"), PX, 118, LW);
	{
		constexpr float W = 236;
		const float X = PX + LW - W;
		const bool bOver = Spot(X, 108, W, 36, [this] { Player->bGround = !Player->bGround; Game->Leading = 0; });
		Slab(X, 108, W, 36, 8, Player->bGround ? ESlab::Chosen : ESlab::Button, bOver ? Glint : FLinearColor::Transparent, Shown);
		KeyBox(X + 12, 114, TEXT("Tab"), Faded(White, Shown));
		Say(TEXT("Areas on the ground"), X + 62, 116, 12, Faded(bOver || Player->bGround ? FLinearColor::White : White, Shown));
	}
	// the bosses of a stage stay together
	constexpr float Apart = 8;
	TArray<float> Tops;
	Tops.SetNum(Count);
	int32 Steps = 0;
	for (int32 i = 0; i < Count; i++)
	{
		const RfRung* Rung = Game->RungOf(i, 0);
		const RfRung* Before = i ? Game->RungOf(i - 1, 0) : nullptr;
		if (i && (!Rung || !Before || Rung->Stage != Before->Stage)) Steps++;
		Tops[i] = Steps;
	}
	const float Tall = FMath::Min(112.f, (676 - Steps * Apart) / Count), R = FMath::Min(42.f, Tall * 0.48f);
	for (int32 i = 0; i < Count; i++) Tops[i] = 166 + i * Tall + Tops[i] * Apart;
	const bool bHard = Game->Ladder.ContainsByPredicate([](const RfRung& One) { return One.Difficulty > 0 && !One.Locked; }); // until then there is nothing to choose
	if (!bHard) Game->Difficulty = 0;
	const int32 Next = Game->NextUnbeaten();
	if (Next != INDEX_NONE)
	{
		const float X = PX + LW - 460;
		const bool bOver = Spot(X, 108, 208, 36, [this, Next] { Game->Boss = Next; Game->Leading = 0; Player->bGround = false; });
		Slab(X, 108, 208, 36, 8, ESlab::Button, bOver ? Glint : Brass, Shown);
		KeyBox(X + 10, 114, TEXT("N"), Faded(White, Shown));
		Say(TEXT("Next unbeaten"), X + 50, 116, 13, Faded(Glint, Shown));
	}
	auto Symbols = [](int32 i) { return FString(TEXT("boss/")) + ALoungeGame::Bosses()[i].Id; };
	for (int32 i = 0; i < Count; i++)
	{
		const float Y = Tops[i], Middle = Y + Tall / 2;
		const bool bOn = Game->Boss == i && !Game->Leading, bOver = Spot(PX, Y, LW, Tall - 4, [this, i] { Game->Boss = i; Game->Leading = 0; Player->bGround = false; });
		if (bOn) Slab(PX - 12, Y - 1, LW + 26, Tall - 4, 24, ESlab::Chosen, FLinearColor::Transparent, Shown);
		else Slab(PX, Y + 2, LW, Tall - 9, 6, ESlab::Dull, bOver ? Brass : FLinearColor::Transparent, Shown);
		FString First, Second;
		Halves(ALoungeGame::Called(i), First, Second);
		const bool bThin = Tall < 66; // many bosses: both halves of the name side by side
		const int32 Size = bThin ? 22 : 24;
		Head(First, PX + 48 + 2 * R, Middle - (Second.IsEmpty() || bThin ? 9 : 23), Size, Faded(bOn || bOver ? FLinearColor::White : White, Shown));
		if (!Second.IsEmpty()) Head(Second, bThin ? PX + 250 : PX + 48 + 2 * R, Middle + (bThin ? -6 : 5), 15, Faded(Brass, Shown));
		if (i < 10) KeyBox(PX + LW - 40, Middle - 14, FString::FromInt((i + 1) % 10), Faded(White, Shown));
		if (ALoungeGame::Bosses()[i].Size < 2) continue;
		const bool bRaid = ALoungeGame::Bosses()[i].Size > 5;
		const RfRung* Rung = Game->RungOf(i, 0);
		const RfRung* Before = i ? Game->RungOf(i - 1, 0) : nullptr;
		if (Rung && Rung->Stage && (!Before || Before->Stage != Rung->Stage))
		{
			Say(FString::FromInt(Rung->Stage), PX + LW * 0.5f, Middle - 12, 13, Faded(Brass, Shown), 1);
			Say(FRules::Text(Rung->Place), PX + LW * 0.5f + 12, Middle - 11, 12, Faded(Grey, Shown), 0, false);
		}
		if (i == Next) Say(TEXT("Next"), PX + LW - 244, Middle - 13, 13, Faded(Glint, Shown), 1);
		else if (const RfRung* Result = Game->RungOf(i, Game->Difficulty))
		{
			if (Result->OurWins) Say(FString::Printf(TEXT("%d won"), Result->OurWins), PX + LW - 244, Middle - 13, 12, Faded(White, Shown), 1);
			else if (Result->OurBest < 1.f && !Result->Locked) Say(FString::Printf(TEXT("%.0f%% left"), 100 * Result->OurBest), PX + LW - 244, Middle - 13, 12, Faded(Grey, Shown), 1);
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
		const FString Id = ALoungeGame::Bosses()[i].Id;
		if (Game->Bosses()[i].Size > 1) { Meet(-1000 - i, CastFor(Id, RoleBoss, 0), nullptr, true); Medal(-1000 - i, Id, PX + 24 + R, Tops[i] + Tall / 2 - 1, R + (i == Game->Boss ? 4 : 1), i == Game->Boss && !Game->Leading); }
		else Symbol(TEXT("order/8"), PX + 24 + R, Tops[i] + Tall / 2 - 2, 2 * R, Faded(Brass, Shown));
	}
	DrawLeaders(PX, 864, LW, 174);
	if (const RfLeader* Lead = Game->Leaders.FindByPredicate([this](const RfLeader& One) { return One.Id == Game->Leading; })) { DrawLeader(*Lead); return; }
	if (Player->bGround) { DrawGround(); return; }

	const ALoungeGame::FGoal& Goal = ALoungeGame::Bosses()[Game->Boss];
	const float In = SX + 40, Room = SW - 80, Middle = SX + SW / 2;
	const float Low = bHard ? 0 : 50; // without the difficulties there is more room
	FString First, Second;
	Halves(ALoungeGame::Called(Game->Boss), First, Second);
	if (BriefOf != Game->Boss || BriefHard != Game->Difficulty)
	{
		FBriefing Now;
		FBriefing::Read(Goal.Id, Now, Game->Difficulty);
		if (BriefOf != Game->Boss) Reading = 0;
		BriefOf = Game->Boss;
		BriefHard = Game->Difficulty;
		Brief = Now.Boss;
		BossMoves = Now.Moves;
	}
	Sheet(SX, 118, SW, 920);
	if (Brief.Name)
	{
		const float Big = BossMoves.Num() > 4 ? 300 : 416; // with many moves they need the room
		Figure(-1000 - Game->Boss, Goal.Id, SX + SW - 24 - Big, 84, Big);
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
			Slab(X, Y, W, 48, 8, bOn ? ESlab::Chosen : ESlab::Dull, bOver && !bOn ? Brass : FLinearColor::Transparent, Shown);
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
	Press(In, Y, Room, H, TEXT("Set out"), bOver && bCan, bCan, true);
	KeyBox(In + Room - 80, Y + H / 2 - 12, TEXT("Enter"), Faded(bCan ? OnGold : White, Shown));
}

void ALoungeHud::DrawGround()
{
	Sheet(SX, 118, SW, 920);
	const TArray<FGroundSign>& Signs = GroundSigns();
	const float In = SX + 40, Room = SW - 80, Top = 206, Tall = FMath::Min(110.f, (1010 - Top) / FMath::Max(1, Signs.Num())), Size = Tall - 14;
	Section(TEXT("Areas on the ground"), In, 152, Room);
	for (int32 i = 0; i < Signs.Num(); i++)
	{
		const FGroundSign& Sign = Signs[i];
		const float Y = Top + i * Tall, Middle = Y + Tall / 2, X = In + Size + 22;
		const struct { const TCHAR* Text; FLinearColor Colour; } Answers[] = { { TEXT("Get out"), Hurt }, { TEXT("Go in"), Better }, { TEXT("Share it"), Better }, { TEXT("Carry it away"), Glint }, { TEXT("Just know it"), Grey } }; // in the order of EAnswer
		const auto& Answer = Answers[(int32)Sign.Answer];
		if (i) Fill(In, Y, Room, 1, Faded(Hair, 0.5f * Shown));
		Slab(In, Y + 7, Size, Size, 8, ESlab::Hollow, FLinearColor::Transparent, Shown);
		if (!Picture(FString(TEXT("Ground/")) + Sign.Id, In + 3, Y + 10, Size - 6, Size - 6, Shown)) Diamond(In + Size / 2, Middle, Size * 0.3f, Faded(Sign.Colour, Shown), 3);
		Say(Sign.Name, X, Middle - 27, 15, Faded(FLinearColor::White, Shown));
		Say(Sign.Whose, X + Wide(Sign.Name, 15) + 14, Middle - 24, 11, Faded(Brass, Shown));
		Say(Sign.Line, X, Middle + 3, Fit(Sign.Line, 12, Room - Size - 180), Faded(White, Shown));
		Head(Answer.Text, In + Room, Middle - 10, 20, Faded(Answer.Colour, Shown), 1);
	}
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
		const bool bOver = Spot(Middle - Step / 2, Y - 26, Step, 52, [this, bAll, i = Along[n]] { if (TalentsOf(Game->Members[i])) Player->bTraining = true; Player->Page = bAll ? 0 : 1; Player->Open((EPlace)((int32)EPlace::Raider + i)); });
		Face(One.Id, ClassOf(One), Middle, Y, R, bOver ? Glint : ClassColour(ClassOf(One)), false, Shown);
		if (TalentsOf(One)) Note(Middle + 0.55f * R, Y - 0.6f * R, 0.5f * R);
		if (bOver) Tip(FRules::Text(One.Name), FString::Printf(TEXT("%ls, level %d, gear +%d"), *Pretty(ClassOf(One)), One.Level, One.Power), Middle - 170, Y - 130);
	}
	int32 Open = 0, First = INDEX_NONE;
	for (const int32 i : Along) if (const int32 Has = TalentsOf(Game->Members[i])) { Open += Has; if (First == INDEX_NONE) First = i; }
	if (!Open) return;
	const FString Text = FString::Printf(TEXT("%d %ls to choose"), Open, Open == 1 ? TEXT("talent") : TEXT("talents"));
	const float Left = X + Along.Num() * Step + 14, Long = Wide(Text, 13);
	if (Left + Long > X + W) return; // the marks say it as well
	const bool bOver = Spot(Left - 6, Y - 20, Long + 12, 40, [this, bAll, First] { Player->bTraining = true; Player->Page = bAll ? 0 : 1; Player->Open((EPlace)((int32)EPlace::Raider + First)); });
	Say(Text, Left, Y - 11, 13, Faded(bOver ? FLinearColor::White : Glint, Shown));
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
	const bool bMany = BossMoves.Num() > 4;
	Y = FMath::Max(bMany ? 388.f : 436.f, Tell(FRules::Text(Brief.Story), X, Y, W - (bMany ? 250 : 360), 12, Faded(White, Shown)) + 14); // next to the one it is about
	if (BossMoves.IsEmpty()) return;
	const float Room = W - 74;
	auto Needs = [&](const RfMove& Move) { return 26 + 21.5f * Broken(FRules::Text(Move.Text), 11, Room).Num(); };
	auto Sign = [&](const RfMove& Move, float Middle, float Size)
	{
		const FLinearColor School = FMath::Lerp(FMath::Lerp(AFightDirector::ColourOf(Move.School), FLinearColor::White, 0.05f), Bronze, 0.35f);
		Tile(FRules::Text(Move.Name), X + 32, Middle, Size, School, Shown, FString::Printf(TEXT("school/%d"), Move.School));
	};
	auto Starts = [&](const RfMove& Move, float From, float Down) { if (Move.From < 1) Say(FString::Printf(TEXT("%.0f%%"), Move.From * 100), From, Down, 11, Faded(Brass, Shown)); };
	float All = 0;
	for (const RfMove& Move : BossMoves) All += Needs(Move);
	if (All + 10 * BossMoves.Num() > End - Y) // a raid boss does too much for one page: all the names, and the text of the one under the mouse
	{
		const float Tall = FMath::Min(46.f, (End - Y) / BossMoves.Num()), List = 312, In = X + List + 28;
		Reading = FMath::Clamp(Reading, 0, BossMoves.Num() - 1);
		for (int32 i = 0; i < BossMoves.Num(); i++) if (Over(X, Y + i * Tall, List, Tall)) Reading = i;
		for (int32 i = 0; i < BossMoves.Num(); i++)
		{
			const RfMove& Move = BossMoves[i];
			const float Top = Y + i * Tall, Middle = Top + Tall / 2;
			if (i == Reading) Slab(X, Top + 1, List, Tall - 2, 6, ESlab::Chosen, FLinearColor::Transparent, Shown);
			Sign(Move, Middle, Tall - 8);
			Say(FRules::Text(Move.Name), X + 62, Middle - 11, 13, Faded(i == Reading ? FLinearColor::White : White, Shown));
			Starts(Move, X + List - 48, Middle - 9);
			const FString Kind = FRules::Text(Move.Tags); // the casts are what one looks for
			if (Kind.StartsWith(TEXT("Cast")) || Kind.StartsWith(TEXT("Channel"))) DrawTag(Kind.Left(Kind.Find(TEXT("|")) >= 0 ? Kind.Find(TEXT("|")) : Kind.Len()), X + 74 + Wide(FRules::Text(Move.Name), 13), Middle - 11);
		}
		const RfMove& Move = BossMoves[Reading];
		Fill(X + List + 13, Y, 1, Tall * BossMoves.Num(), Faded(Hair, Shown));
		Head(FRules::Text(Move.Name), In, Y + 4, 26, Faded(FLinearColor::White, Shown));
		DrawTags(Move, In, Y + 44, X + W - In);
		Tell(FRules::Text(Move.Text), In, Y + 84, X + W - In, 12, Faded(White, Shown));
		return;
	}
	const float Spare = FMath::Min(26.f, (End - Y - All) / BossMoves.Num()); // each is as high as its text, and shares what is left
	for (const RfMove& Move : BossMoves)
	{
		const FString Name = FRules::Text(Move.Name);
		const float Tall = Needs(Move) + Spare, Middle = Y + Tall / 2, In = X + 74;
		if (&Move != &BossMoves[0]) Fill(X, Y, W, 1, Faded(Hair, 0.5f * Shown));
		Sign(Move, Middle, FMath::Min(54.f, Tall * 0.8f));
		const float Down = Middle - Needs(Move) / 2;
		float Along = In + Wide(Name, 13) + 14;
		Say(Name, In, Down, 13, Faded(FLinearColor::White, Shown));
		Starts(Move, Along, Down + 3);
		if (Move.From < 1) Along += 44;
		DrawTags(Move, Along, Down, X + W - Along);
		Tell(FRules::Text(Move.Text), In, Down + 26, Room, 11, Faded(White, Shown));
		Y += Tall;
	}
}

/** What can be interrupted stands out. */
void ALoungeHud::DrawTag(const FString& Tag, float X, float Y)
{
	const float Long = Wide(Tag, 11) + 16;
	const bool bStops = Tag == TEXT("Cast") || Tag == TEXT("Channel");
	Fill(X, Y, Long, 22, Faded(Hex(TEXT("2b2c30")), Shown));
	Fill(X, Y + 20, Long, 2, Faded(bStops ? Glint : Bronze, Shown));
	Say(Tag, X + 8, Y + 1, 11, Faded(bStops ? Glint : White, Shown));
}

/** What kind of thing it is, in a word or two each. */
void ALoungeHud::DrawTags(const RfMove& Move, float X, float Y, float W)
{
	TArray<FString> Kinds; // Tags is what Unreal calls something of its own
	FRules::Text(Move.Tags).ParseIntoArray(Kinds, TEXT("|"));
	float Along = X;
	for (const FString& Tag : Kinds)
	{
		const float Long = Wide(Tag, 11) + 16;
		if (Along > X && Along + Long > X + W) { Along = X; Y += 26; }
		DrawTag(Tag, Along, Y);
		Along += Long + 6;
	}
}

void ALoungeHud::DrawLeaders(float X, float Y, float W, float H)
{
	const int32 Count = Game->Leaders.Num(), Groups = FMath::Max(1, Game->Town.Groups);
	if (!Count) return;
	const bool bSmall = Count > 3; // with several there is only room for the name and what they have an eye for
	const float Gap = bSmall ? 8 : 12, Each = (W - (Count - 1) * Gap) / FMath::Max(3, Count);
	Head(TEXT("Co-leaders"), X, Y, 20, Faded(Brass, Shown));
	Say(TEXT("One fight here   /   Ten fights in Guild (G)"), X + 170, Y, 13, Grey);
	const bool bCovered = Game->Leaders.ContainsByPredicate([](const RfLeader& One) { return One.Comes != 0; });
	Head(FString::Printf(TEXT("%d / %d"), Game->Town.Leaders, Game->Town.MostLeaders), X + W, Y, 18, Faded(Grey, Shown), 1, false);
	for (int32 i = 0; i < Count; i++)
	{
		const RfLeader& Who = Game->Leaders[i];
		const FString Id = FRules::Text(Who.Id), Name = FRules::Text(Who.Name);
		const float Left = X + i * (Each + Gap), Top = Y + 26, Low = Y + H;
		const bool bIn = Who.Hired && Who.Group;
		const bool bOn = Game->Leading == Who.Id, bLooks = Spot(Left, Top, Each, H - 26 - 48, [this, Number = Who.Id] { Game->Leading = Game->Leading == Number ? 0 : Number; Sacking = 0; });
		if (bLooks) Tip(Name + TEXT(", ") + FRules::Text(Who.Temper), FRules::Text(Who.Text), FMath::Min(Left, X + W - 340), Top - 176);
		Slab(Left, Top, Each, H - 26, 8, bOn ? ESlab::Chosen : ESlab::Dull, bOn ? FLinearColor::Transparent : bLooks ? Glint : bIn ? Brass : FLinearColor::Transparent, Shown);
		const int32 Letters = Fit(Name, 14, Each - 46);
		Say(Name, Left + 14, Top + 8, Letters, Faded(FLinearColor::White, Shown));
		Say(FString::FromInt(Who.Level), Left + 22 + Wide(Name, Letters), Top + 9, 13, Faded(Brass, Shown));
		if (Who.Hired && bSmall)
		{
			const FString LeftText = Who.Guest ? FString(TEXT("Booked")) : FString::Printf(TEXT("%d left"), Who.FightsLeft);
			Say(LeftText, Left + Each - 12, Top + 77, 11, Glint, 1);
		}
		if (Who.Hired && Who.Undecided) Note(Left + Each - 6, Top + 6, 14);
		if (bSmall)
		{
			DrawEyes(Who, Left + 68, Top + 62, 16);
			Say(FString::Printf(TEXT("%d%%"), Who.Share), Left + Each - 12, Top + 52, 12, Faded(Grey, Shown), 1);
		}
		else
		{
			const FString Status = !Who.Hired ? FRules::Text(Who.Temper) : Who.Guest ? FString(TEXT("Next fight booked")) : FString::Printf(TEXT("%d / 10 fights left"), Who.FightsLeft);
			Say(Status, Left + 14, Top + 32, 11, Faded(Who.Hired ? Glint : Brass, Shown), 0, false);
			DrawEyes(Who, Left + Each - 26, Top + 28, 16);
			Say(FString::Printf(TEXT("Sees %.0f of 10"), Who.Attention * 10), Left + 14, Top + 58, 11, Faded(White, Shown));
			Say(FString::Printf(TEXT("%.1f s off"), Who.Off), Left + Each / 2 + 6, Top + 58, 11, Faded(White, Shown));
			Say(FString::Printf(TEXT("%.1f s late"), Who.Late), Left + 14, Top + 78, 11, Faded(White, Shown));
			Say(FString::Printf(TEXT("%d%% of the gold"), Who.Share), Left + Each / 2 + 6, Top + 78, 11, Faded(White, Shown));
		}
		if (Who.Guest || (Who.Hired && !Who.FightsLeft))
		{
			const bool bOver = Spot(Left + 10, Low - 44, Each - 20, 36, [this, Id, Number = Who.Id, Guest = Who.Guest]
			{
				if (Guest) { if (FGuild::DismissLeader(Id)) { Game->Leading = 0; Game->Reread(); } }
				else { Player->Open(EPlace::Guild); Player->bContracts = true; Player->bManager = false; Game->Leading = Number; }
			});
			Press(Left + 10, Low - 44, Each - 20, 36, Who.Guest ? TEXT("Cancel") : TEXT("Renew (G)"), bOver);
			if (bOver && Who.Guest) Tip(Name, TEXT("Cancel this booking for a full refund."), Left, Top - 110);
			continue;
		}
		if (Who.Hired)
		{
			const int32 Next = (Who.Group + 1) % (Groups + 1);
			const bool bOver = Spot(Left + 10, Low - 44, Each - 20, 36, [this, Id, Next] { if (FGuild::LeadGroup(Id, Next)) Game->Reread(); });
			Press(Left + 10, Low - 44, Each - 20, 36, !Who.Group ? FString(TEXT("Stays here")) : Groups > 1 ? FString::Printf(TEXT("Group %d"), Who.Group) : FString(TEXT("Comes along")), bOver);
			continue;
		}
		const bool bFull1 = Game->Town.Leaders >= Game->Town.MostLeaders, bCan = !bCovered && !bFull1 && Game->Town.Gold >= Who.Booking;
		const bool bOver = Spot(Left + 10, Low - 44, Each - 20, 36, [this, Id, bCan] { if (bCan && FGuild::BookLeader(Id)) Game->Reread(); });
		Priced(Left + 10, Low - 44, Each - 20, 36, bFull1 ? TEXT("Full") : TEXT("1 fight"), bFull1 ? 0 : Who.Booking, bOver && bCan, bCan);
		if (bOver && bCovered) Tip(Name, TEXT("Your raid already has a co-leader. Stand them down or cancel the booking first."), Left, Top - 130);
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
	Gem(In + 74, 218, 74, TEXT("key/leader"), Brass, false, Shown);
	if (Over(In, 144, 150, 150)) Tip(FRules::Text(Who.Name), FRules::Text(Who.Text), In + 150, 300);
	Head(FRules::Text(Who.Name), Text, 162, 38, Faded(FLinearColor::White, Shown), 0, false);
	Say(FRules::Text(Who.Temper), Text + 1, 200, 14, Faded(Brass, Shown), 0, false);
	DrawEyes(Who, In + Room - 24, 176, 22);
	Say(FString::Printf(TEXT("Level %d"), Who.Level), Text, 238, 14, Faded(White, Shown));
	if (Who.XpNext) Say(FString::Printf(TEXT("%d / %d"), Who.Xp, Who.XpNext), In + Room, 240, 12, Faded(Grey, Shown), 1, false);
	Thin(Text, 268, Room - 176, Who.XpNext ? (float)Who.Xp / Who.XpNext : 1, Faded(Brass, Shown), 0, 6);
	Say(FString::Printf(TEXT("%d%% of the gold"), Who.Share), Text, 282, 13, Faded(Grey, Shown), 0, false);

	const bool bContract = Player->bContracts || (Who.Hired && !Who.FightsLeft);
	const FString Term = Who.Guest ? FString(TEXT("Booked for your next fight. Cancel before the pull for a full refund.")) :
		Who.Hired ? (Who.FightsLeft ? FString::Printf(TEXT("%d of 10 fights left. Wipes count. Sitting out keeps the count unchanged."), Who.FightsLeft) : FString(TEXT("Contract ended. Renew for ten fights to keep their training."))) :
		bContract ? FString(TEXT("Ten fights, including wipes. Counts only when they lead.")) : FString(TEXT("Your next fight only, win or wipe. Longer contracts are in Guild (G)."));
	Tell(Term, In, 321, Room, 14, Glint);
	Section(TEXT("Skills"), In, 386, Half);
	for (int32 i = 0; i < Game->Stats.Num(); i++)
	{
		const RfStat& Stat = Game->Stats[i];
		const FString Key = FRules::Text(Stat.Id);
		TFunction<void()> Drill;
		if (Who.Hired && !Who.Guest && Who.FightsLeft) Drill = [this, Id, Key] { if (FGuild::DrillLeader(Id, Key)) Game->Reread(); };
		const float Good[] = { Who.Attention, 1 - Who.Late / 2, 1 - Who.Off / 3, 1 - (Who.Cool - 0.4f) / 1.2f }; // in the order of the lines
		DrawStat(Stat, TEXT("lead/") + Key, In, 452 + i * 110, Half, i < UE_ARRAY_COUNT(Good) ? FMath::Clamp(Good[i], 0.04f, 1.f) : -1, White, Drill);
	}
	Section(TEXT("Talents"), In + Room - Half, 386, Half);
	TFunction<void(const FString&)> Learn;
	if (Who.Hired && !Who.Guest && Who.FightsLeft) Learn = [this, Id](const FString& Talent) { if (FGuild::TeachLeader(Id, Talent)) Game->Reread(); };
	DrawTalents(In + Room - Half, 438, Half, 480, Learn);

	constexpr float Y = 958, H = 60, Aside = 170;
	if (Who.Guest)
	{
		Press(In, Y, Room, H, TEXT("Cancel and refund"), Spot(In, Y, Room, H, [this, Id] { if (FGuild::DismissLeader(Id)) { Game->Leading = 0; Game->Reread(); } }));
		return;
	}
	if (Who.Hired)
	{
		if (!Who.FightsLeft)
		{
			const bool bPays = Game->Town.Gold >= Who.Fee;
			const bool bRenew = Spot(In, Y, Room - Aside - 16, H, [this, Id, bPays] { if (bPays && FGuild::HireLeader(Id)) Game->Reread(); });
			Priced(In, Y, Room - Aside - 16, H, TEXT("Renew 10 fights"), Who.Fee, bRenew && bPays, bPays);
		}
		// which group is theirs, and the way out
		const int32 Groups = FMath::Max(1, Game->Town.Groups);
		const float All = Room - Aside - 16, Step = (All + 8) / (Groups + 1);
		for (int32 i = 0; Who.FightsLeft && i <= Groups; i++)
		{
			const float X = In + i * Step, W = Step - 8;
			const bool bOn = Who.Group == i, bOver = Spot(X, Y, W, H, [this, Id, i] { if (FGuild::LeadGroup(Id, i)) Game->Reread(); });
			const FString Name = !i ? FString(Groups < 4 ? TEXT("Stays here") : TEXT("None")) : Groups == 1 ? FString(TEXT("Comes along")) : Groups < 4 ? FString::Printf(TEXT("Group %d"), i) : FString::FromInt(i);
			Slab(X, Y, W, H, 8, bOn ? ESlab::Chosen : ESlab::Dull, bOver && !bOn ? Brass : FLinearColor::Transparent, Shown);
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
		if (bSure) Slab(In + Room - Aside, Y, Aside, H, 8, ESlab::Rim, Worse, Shown);
		return;
	}
	const bool bFull1 = Game->Town.Leaders >= Game->Town.MostLeaders;
	const bool bCovered = !bContract && Game->Leaders.ContainsByPredicate([](const RfLeader& One) { return One.Comes != 0; });
	const int32 Cost = bContract ? Who.Fee : Who.Booking;
	const bool bCan = !bFull1 && !bCovered && Cost <= Game->Town.Gold;
	const bool bOver = Spot(In, Y, Room, H, [this, Id, bCan, bContract]
	{
		if (bCan && (bContract ? FGuild::HireLeader(Id) : FGuild::BookLeader(Id))) Game->Reread();
	});
	Priced(In, Y, Room, H, bFull1 ? TEXT("No room for another") : bCovered ? TEXT("Already covered") : bContract ? TEXT("Hire for 10 fights") : TEXT("Book 1 fight"), bFull1 ? 0 : Cost, bOver && bCan, bCan);
}

void ALoungeHud::DrawEmpty(const FString& What, const FString& Text)
{
	Page();
	const float Middle = Across / 2;
	Shine(Middle, 470, 260, Faded(Brass, 0.18f * Shown));
	Gem(Middle, 470, 110, What, Bronze, false, Shown);
	Head(Text, Middle, 616, 28, Faded(White, Shown), 0.5f);
}

void ALoungeHud::DrawNames()
{
	if (bFull || Player->Hovered == EPlace::Nothing || Player->Hovered == Player->Opened) return;
	const FVector On = Canvas->Project(Game->Above(Player->Hovered), false);
	if (On.Z <= 0) return;
	const RfMember* Who = Game->Who(Player->Hovered);
	const FThing* Thing = Who ? nullptr : &Game->Things[(int32)Player->Hovered];
	const FString Name = Who ? FRules::Text(Who->Name) : FString(Thing->Name), Class = Who ? FRules::Text(Who->Class) : FString();
	const float Room = HeadWide(Name, 22) + 84;
	float Left = FMath::Clamp(On.X / Unit - Room / 2, 8.0, Across - Room - 8.0), Top = FMath::Max(96.0, On.Y / Unit - 50);
	if (Player->Hovered == EPlace::Loot)
	{
		const FVector Centre = Canvas->Project(Thing->Room.GetCenter(), false);
		Left = Centre.X / Unit - Room - 154;
		Top = Centre.Y / Unit - 22;
	}
	Left = FMath::RoundToFloat(Left);
	Top = FMath::RoundToFloat(Top);
	Slant(Left + 26, Top, Room - 26, 44, Faded(Night, 0.96f));
	Fill(Left + 48, Top + 43, Room - 54, 2, Brass);
	Gem(Left + 28, Top + 22, 28, Who ? TEXT("class/") + Class : FString(TEXT("key/")) + FString(Thing->Tag), Who ? ClassColour(Class) : Brass);
	Head(Name, Left + 66, Top + 14, 22, FLinearColor::White);
}

void ALoungeHud::DrawHUD()
{
	Super::DrawHUD();
	Game = GetWorld()->GetAuthGameMode<ALoungeGame>();
	Player = Cast<ALoungePlayer>(PlayerOwner);
	if (!Canvas || !Game || !Player || Game->Members.IsEmpty()) return;
	Measure(1920); // the row of pages needs all of it
	Spots.Reset();
	Loads.Reset();
	Landings.Reset();
	bFull = false;
	Shown = 1;
	const EPlace On = Player->Opened;
	if (On == EPlace::Nothing || Player->Since < .22f)
		if (ALoungeCamera* Room = Cast<ALoungeCamera>(Player->GetPawn()); Room && Room->RoomView)
			DrawTexture(Room->RoomView, 0, 0, Canvas->SizeX, Canvas->SizeY, 0, 0, 1, 1, FLinearColor::White, BLEND_Opaque);
	if (On != EPlace::Own && On != EPlace::Nothing && On != EPlace::Quests) for (const RfMember& One : Game->Members) Meet(One.Id, PartOf(One));
	if (On == EPlace::Roster || (int32)On >= (int32)EPlace::Raider) for (const RfMember& One : Game->Recruits) Meet(One.Id, PartOf(One));
	if (On == EPlace::Roster || (int32)On >= (int32)EPlace::Raider) DrawRoster();
	else if (On == EPlace::War) DrawWar();
	else if (On == EPlace::Loot && (Game->Loot.Chest.Num() || Game->Loot.bUndo)) DrawChest();
	else if (On == EPlace::Loot) DrawEmpty(TEXT("key/chest"), TEXT("Empty"));
	else if (On == EPlace::Quests) DrawQuests();
	else if (On == EPlace::Merchant) DrawMerchant();
	else if (On == EPlace::Guild && Player->bContracts) DrawContracts();
	else if (On == EPlace::Guild && Player->bHistory) DrawHistory();
	else if (On == EPlace::Guild && Player->bManager) DrawManager();
	else if (On == EPlace::Guild) DrawGuild();
	else if (On == EPlace::Own) DrawOwn();
	else if (On == EPlace::Opening) DrawOpening();
	else if (On == EPlace::Ending) DrawEnding();
	if (On == EPlace::Nothing)
	{
		HallScreens();
		// A little motion on the glass without rendering the room again.
		if (!Game->ChartGate.IsZero())
		{
			const FVector Gate = Canvas->Project(Game->ChartGate, false);
			const float Wave = .5f + .5f * FMath::Sin(GetWorld()->GetTimeSeconds() * 1.24);
			const float X = Gate.X / Unit, Y = Gate.Y / Unit;
			Shine(X, Y, 43 + 12 * Wave, FLinearColor(.03f, .8f, 1.f, .14f + .26f * Wave));
			Shine(X, Y, 16, FLinearColor(.48f, .97f, 1.f, .12f + .33f * Wave));
		}
		if (Game->Town.HallTour & 63)
			for (int32 i = 0; i < Game->Things.Num(); i++)
			{
				const FBox& Bounds = Game->Things[i].Room;
				if (!(Game->Town.HallTour & (1 << i)) || !Bounds.IsValid) continue;
				const FVector At = Canvas->Project(Bounds.GetCenter(), false);
				if (At.Z <= 0) continue;
				const float X = At.X / Unit, Y = At.Y / Unit;
				VisitDot(X, Y);
				Spot(X - 16, Y - 16, 32, 32, [this, i] { Player->Open((EPlace)i); });
			}
		DrawNames();
		if (Game->Quests.Num())
		{
			constexpr float W = 306, Top = 94, Row = 52;
			const float X = Across - W - 32;
			const int32 Count = FMath::Min(3, Game->Quests.Num());
			const float H = 64 + Count * Row;
			Slab(X, Top, W, H, 12, ESlab::Dull, Bronze);
			Head(TEXT("Quests"), X + 16, Top + 17, 20, White);
			KeyBox(X + W - 42, Top + 12, TEXT("J"), Glint);
			Spot(X, Top, W, H, [this] { Player->Open(EPlace::Quests); });
			for (int32 i = 0; i < Count; i++)
			{
				const RfQuest& Q = Game->Quests[i];
				const float Y = Top + 52 + i * Row;
				const FString Name = FRules::Text(Q.Name);
				QuestArt(Name, X + 16, Y, 38, 38);
				Say(Cut(Name, 12, W - 80), X + 64, Y - 3, 12, White);
				Coins(Q.Gold, X + 64, Y + 18, 11, Glint);
				if (Q.Counts && Q.Goal > 0)
				{
					Thin(X + 132, Y + 26, 96, FMath::Clamp((float)Q.Done / Q.Goal, 0.f, 1.f), Brass, 0, 4);
					Say(FString::Printf(TEXT("%d/%d"), Q.Done, Q.Goal), X + W - 16, Y + 18, 11, Glint, 1);
				}
				if (Over(X, Y, W, Row)) Tip(Name, FRules::Text(Q.Text), X - 354, Y);
			}
		}
	}
	if (On != EPlace::Opening && On != EPlace::Ending && !(On == EPlace::Own && Game->Rounds.IsEmpty())) DrawNav();
	if (On == EPlace::Nothing && !Player->bOptions && (Game->Town.HallTour & 64))
	{
		Spots.Reset();
		const float X = Across / 2 - 340;
		Fill(0, 0, Across, Lowest, Faded(Night, 0.53f));
		Sheet(X, 350, 680, 350);
		Head(TEXT("Your headquarters"), Across / 2, 396, 32, Glint, 0.5f);
		Tell(TEXT("Manage your raid from this hall. Recruit at the roster, hand out loot at the chest and choose a fight at the War Table."), Across / 2, 462, 584, 17, White, 0.5f);
		VisitDot(X + 64, 570);
		Say(TEXT("Each red dot disappears the first time you visit."), X + 90, 557, 15, White);
		Press(X + 180, 608, 320, 56, TEXT("Explore the hall"), Spot(X + 180, 608, 320, 56, [this] { if (FGuild::Visit(6)) Game->Town.HallTour &= ~64; }), true, true);
		return;
	}
	if (Player->bNaming)
	{
		Spots.Reset();
		const float X = Across / 2 - 290;
		Fill(0, 0, Across, Lowest, Faded(Night, .78f));
		Sheet(X, 396, 580, 288);
		Head(TEXT("Name your guild"), X + 36, 432, 26, Glint);
		Slab(X + 36, 478, 508, 54, 6, ESlab::Dull, Brass);
		const FString& Draft = Player->GuildDraft;
		Say(Draft + TEXT("|"), X + 50, 490, Fit(Draft + TEXT("|"), 19, 476), FLinearColor::White);
		Say(TEXT("Up to 24 characters. Include at least one letter."), X + 36, 544, 13, Grey);
		const bool bValid = Draft.GetCharArray().ContainsByPredicate([](TCHAR C) { return FChar::IsAlpha(C); });
		Press(X + 36, 592, 244, 56, TEXT("Cancel"), Spot(X + 36, 592, 244, 56, [this] { Player->FinishName(false); }));
		Press(X + 300, 592, 244, 56, TEXT("Save name"), bValid && Spot(X + 300, 592, 244, 56, [this] { Player->FinishName(true); }), bValid, true);
		return;
	}
	DrawLoad();
	DrawTip();
	if (Player->bOptions) DrawOptions(Player->Mouse);
}
