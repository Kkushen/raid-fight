#include "FightDirector.h"

#include "Backstage.h"
#include "BossLooks.h"
#include "Components/DecalComponent.h"
#include "Components/ExponentialHeightFogComponent.h"
#include "Components/PointLightComponent.h"
#include "Components/SkyLightComponent.h"
#include "Components/DirectionalLightComponent.h"
#include "Components/SkeletalMeshComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Animation/AnimSequenceBase.h"
#include "Animation/SkeletalMeshActor.h"
#include "Engine/SkeletalMesh.h"
#include "Misc/App.h"
#include "Engine/DecalActor.h"
#include "Engine/StaticMesh.h"
#include "Engine/StaticMeshActor.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "Camera/PlayerCameraManager.h"
#include "Kismet/GameplayStatics.h"
#include "Looks.h"
#include "Particles/ParticleSystem.h"
#include "Particles/ParticleSystemComponent.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Misc/CommandLine.h"
#include "Misc/ConfigCacheIni.h"
#include "Misc/Parse.h"
#include "Ground.h"
#include "Rules.h"
#include "SpellFx.h"
#include "SpellArt.h"

namespace
{
	constexpr float Metre = 100;

	/** How large somebody stands next to a raider. */
	float SizeOf(const RfUnit& Unit)
	{
		if (Unit.Role < RoleBoss) return 1;
		const FBossSheet* Sheet = BossSheet(FRules::Text(Unit.Kind));
		return Sheet ? Sheet->Scale : Unit.Role == RoleBoss ? 2.3f : 0.7f;
	}

	/** The floor speaks one language: red and purple are bad, whatever they are made of. Green is where to stand. */
	FLinearColor Danger(int32 School)
	{
		switch (School)
		{
			case 2: case 4: case 5: case 6: case 7: return FLinearColor(0.62f, 0.04f, 0.75f); // cold, poison, shadow, storm, arcane
			default: return FLinearColor(1.0f, 0.07f, 0.02f);
		}
	}
	const FLinearColor Safe = SignOf(EGround::Share).Colour;

	/** How far a decal reaches, in centimetres. A new size makes the renderer build it again, so only when it is one. */
	void Widen(ADecalActor& Mark, double Reach)
	{
		const FVector Size(120, Reach, Reach);
		if (Mark.GetDecal()->DecalSize.Equals(Size, 0.1)) return;
		Mark.GetDecal()->DecalSize = Size;
		Mark.GetDecal()->MarkRenderStateDirty();
	}
}

FLinearColor AFightDirector::ColourOf(int32 School)
{
	switch (School)
	{
		case 1: return FLinearColor(1.0f, 0.22f, 0.03f);  // fire
		case 2: return FLinearColor(0.15f, 0.6f, 1.0f);   // frost
		case 3: return FLinearColor(1.0f, 0.72f, 0.2f);   // holy
		case 4: return FLinearColor(0.25f, 0.9f, 0.15f);  // nature
		case 5: return FLinearColor(0.5f, 0.1f, 0.95f);   // shadow
		case 6: return FLinearColor(0.2f, 0.45f, 1.0f);   // storm
		case 7: return FLinearColor(0.95f, 0.25f, 0.9f);  // arcane
		default: return FLinearColor(0.9f, 0.35f, 0.15f); // physical
	}
}

AFightDirector::AFightDirector()
{
	PrimaryActorTick.bCanEverTick = true;
	RootComponent = CreateDefaultSubobject<USceneComponent>(TEXT("Root"));
}

bool AFightDirector::Begin(const FString& BossName, int32 Size, int32 Seed, float StartAt, bool bWaits, int32 Difficulty, bool bGuild)
{
	bOurs = bGuild;
	Fight = MakeShareable((bGuild ? FRules::StartGuild(BossName, Difficulty, Seed, bWaits) : FRules::Start(BossName, Difficulty, Size, Seed, bWaits)).Release());
	if (!Fight) return false;
	if (bGuild) for (const RfMember& One : FGuild::Members()) Outfits.Add(One.Id, One.Outfit);
	Raiders = Fight->Units.FilterByPredicate([](const RfUnit& U) { return U.Role < RoleBoss; }).Num();
	const bool bBrannoch = BossName == TEXT("brannoch");
	bLesson = bBrannoch && Fight->State.Teaches; // whoever has beaten him gets the whole fight
	BossName_ = BossName;
	Grade = Difficulty;
	const FBossSheet* Sheet = BossSheet(BossName);
	if (Sheet && Sheet->bThrowsRocks) Boulder = LoadObject<UStaticMesh>(nullptr, TEXT("/Game/KiteDemo/Environments/Rocks/Medium_Boulder_001/Medium_Boulder_001.Medium_Boulder_001"));
	Entrance = bWaits ? 0 : 1;
	NextChange = Fight->State.NextPhase;
	ZonePaint = LoadObject<UMaterialInterface>(nullptr, TEXT("/Game/Raid/M_Zone.M_Zone"));
	if (UBackstage* Behind = UBackstage::Of(this))
	{
		TArray<FName> Here;
		for (int32 i = 0; i < Fight->Units.Num(); i++) Here.AddUnique(Wears(i));
		Behind->Await(Here);
		Behind->Expect(BossName); // whoever comes later is loaded during the entrance
	}
	if (USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>()) Fx->Crowd(Raiders);
	for (int32 i = 0; i < Fight->Units.Num(); i++) Bring(i);
	while (Fight->State.Time < StartAt && !Fight->State.Over) Step(true);
	PlaceAll(true);
	FindPortal();
	bPlaces = bGuild && bWaits && !bLead && !bLesson;
	if (bPlaces) RecallPlaces();
	return true;
}

// ---- where everybody stands before the pull ----

namespace { const TCHAR* const SpotsPart = TEXT("Raid.Spots"); }

void AFightDirector::RecallPlaces()
{
	FString Kept;
	TArray<FString> Lines;
	if (!GConfig->GetString(SpotsPart, *PlacesKey(), Kept, GGameUserSettingsIni)) return;
	Kept.ParseIntoArray(Lines, TEXT(" "));
	struct FKept { FString Id; int32 Role; FVector2f At; };
	TArray<FKept> Free;
	TArray<TPair<int32, FVector2f>> There;
	for (const FString& Line : Lines)
	{
		TArray<FString> Words; // who, their role, and where
		if (Line.ParseIntoArray(Words, TEXT("/")) == 4) Free.Add({ Words[0], FCString::Atoi(*Words[1]), FVector2f(FCString::Atof(*Words[2]), FCString::Atof(*Words[3])) });
	}
	for (int32 Round = 0; Round < 2; Round++)
		for (const RfUnit& U : Fight->Units)
		{
			if (U.Role >= RoleBoss || There.ContainsByPredicate([&](const TPair<int32, FVector2f>& One) { return One.Key == U.Id; })) continue;
			const FString Id = FRules::Text(U.Id);
			const int32 At = Free.IndexOfByPredicate([&](const FKept& One) { return Round ? One.Role == U.Role : One.Id == Id; });
			if (At == INDEX_NONE) continue;
			There.Add({ U.Id, Free[At].At });
			Free.RemoveAt(At);
		}
	for (const TPair<int32, FVector2f>& One : There) if (Fight->Place(FRules::Text(One.Key), One.Value)) Placed.Add(One.Key);
	PlaceAll(true);
}

void AFightDirector::WalkToPlaces()
{
	const RfUnit* Him = Fight->Units.FindByPredicate([](const RfUnit& U) { return U.Role == RoleBoss; });
	if (!Him) return;
	const FVector2f Middle1(Him->X, Him->Y);
	const float Close = Fight->State.PullRadius + 1.5f; // nobody may come nearer, or it begins
	for (auto It = Ways.CreateIterator(); It; ++It)
	{
		FWay& Way = It->Value;
		const RfUnit* Who = Fight->Units.FindByPredicate([&](const RfUnit& U) { return U.Id == It->Key; });
		if (!Who) { It.RemoveCurrent(); continue; }
		const FVector2f At(Who->X, Who->Y);
		if (Way.bOn && FVector2f::Distance(At, Way.Next) > 1.5f) continue;
		if (Way.bOn && Way.Next == Way.Goal) { It.RemoveCurrent(); continue; }
		// straight there, or in a bow around him
		const FVector2f Line = Way.Goal - At, From = At - Middle1, To = Way.Goal - Middle1;
		const float Part = FMath::Clamp(-FVector2f::DotProduct(From, Line) / FMath::Max(0.01f, Line.SizeSquared()), 0.f, 1.f);
		Way.Next = Way.Goal;
		if ((From + Line * Part).Size() < Close)
		{
			const float Turn = FMath::Atan2(From.X * To.Y - From.Y * To.X, FVector2f::DotProduct(From, To)), Angle = FMath::Atan2(From.Y, From.X) + FMath::Clamp(Turn, -0.7f, 0.7f);
			Way.Next = Middle1 + FVector2f(FMath::Cos(Angle), FMath::Sin(Angle)) * (Close + 2.5f);
		}
		Way.bOn = true;
		Fight->Order(FRules::Text(Who->Id), (int32)EOrder::Move, Way.Next);
	}
}

void AFightDirector::KeepPlaces()
{
	const RfUnit* Him = Fight->Units.FindByPredicate([](const RfUnit& U) { return U.Role == RoleBoss; });
	TArray<FString> Lines;
	for (const RfUnit& U : Fight->Units)
	{
		if (U.Role >= RoleBoss || !Placed.Contains(U.Id)) continue;
		const FWay* Way = Ways.Find(U.Id); // still on the way
		const FVector2f At = Way ? Way->Goal : FVector2f(U.X, U.Y);
		if (Him && FVector2f::Distance(At, FVector2f(Him->X, Him->Y)) < Fight->State.PullRadius + 1.5f) continue; // that one started it
		Lines.Add(FString::Printf(TEXT("%ls/%d/%.1f/%.1f"), *FRules::Text(U.Id), U.Role, At.X, At.Y));
	}
	if (Lines.Num()) GConfig->SetString(SpotsPart, *PlacesKey(), *FString::Join(Lines, TEXT(" ")), GGameUserSettingsIni);
	else GConfig->RemoveKey(SpotsPart, *PlacesKey(), GGameUserSettingsIni);
	GConfig->Flush(false, GGameUserSettingsIni);
	Ways.Reset();
}

bool AFightDirector::BeginPractice(const FString& Class, const FString& Talents, int32 Targets)
{
	Fight = MakeShareable(FRules::StartPractice(Class, Talents, Targets, 1).Release());
	if (!Fight) return false;
	Raiders = Fight->Units.FilterByPredicate([](const RfUnit& U) { return U.Role < RoleBoss; }).Num();
	bDummies = true;
	for (int32 i = 0; i < Fight->Units.Num(); i++) Bring(i);
	PlaceAll(true);
	return true;
}

static void Open(AFighter* Who, FName Spell, float Seconds)
{
	if (const FSpellArt* Art = ArtOf(Spell); Art && Art->bWings) Who->Unfold(Seconds);
}

void AFightDirector::Perform(int32 Action, bool bAgain) { if (Fight) Fight->Perform(Action, bAgain); }
void AFightDirector::Rotate(bool bOn) { if (Fight) Fight->Rotate(bOn); }

void AFightDirector::Clear()
{
	USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>();
	for (TPair<int32, TObjectPtr<AFighter>>& Pair : Fighters) if (Pair.Value) { if (Fx) Fx->Forget(Pair.Value); Pair.Value->Destroy(); }
	Fighters.Reset();
	Fight.Reset();
}

void AFightDirector::EndPlay(const EEndPlayReason::Type Reason)
{
	if (Looked) UE_LOG(LogTemp, Display, TEXT("MOVES %d looks: %d jerks, %d whirls, fastest %.0f degrees/s, feet slide in %d of %d while running"), Looked, Jerks, Whirls, Worst, Slides, Runs);
	Fight.Reset();
	Super::EndPlay(Reason);
}

const FFighterLook& AFightDirector::LookFor(FName Part)
{
	if (const FFighterLook* Known = Looks.Find(Part)) return *Known;
	return Looks.Add(Part, LoadLook(Part));
}

FName AFightDirector::Wears(int32 Index) const
{
	const RfUnit& Unit = Fight->Units[Index];
	int32 Same = 0; // the first of a class wears its own look, the next one another
	for (int32 i = 0; i < Index; i++) if (Fight->Units[i].Kind == Unit.Kind) Same++;
	if (const int32* Own = Outfits.Find(Unit.Id)) Same = *Own; // people of the guild keep theirs
	return CastFor(FRules::Text(Unit.Kind), Unit.Role, Same);
}

AFighter* AFightDirector::Bring(int32 Index)
{
	const RfUnit& Unit = Fight->Units[Index];
	AFighter* Fighter = GetWorld()->SpawnActor<AFighter>();
	const float Scale = bDummies ? 1 : SizeOf(Unit);
	Fighter->Dress(LookFor(Wears(Index)), Scale);
	Fighter->Body->SetBoundsScale(1.8f); // a swung weapon reaches far out of them, and out there old shadows are never wiped away
	Fighter->Body->bEnableUpdateRateOptimizations = Raiders > 10; // it leaves out poses, and a blow is over in a few of them
	Fighter->bRaider = Unit.Role < RoleBoss;
	Fighter->Place(FVector2D(Unit.X, Unit.Y) * Metre, FVector2D(Unit.FaceX, Unit.FaceY), false);
	Fighter->Snap();
	Fighters.Add(Unit.Id, Fighter);
	if (Unit.Role == RoleBoss) BossId = Unit.Id;
	return Fighter;
}

AFighter* AFightDirector::Find(int32 Id) const
{
	const TObjectPtr<AFighter>* Found = Fighters.Find(Id);
	return Found ? Found->Get() : nullptr;
}

const AFighter* AFightDirector::Boss() const { return Find(BossId); }

float AFightDirector::Now() const { return Fight ? Fight->State.Time : 0; }

bool AFightDirector::ChainEnd(FVector& Where) const
{
	const RfZone* Zone = Fight ? Fight->Zones.FindByPredicate([](const RfZone& Z) { return !Z.Impacted && FRules::Text(Z.Spell) == TEXT("harpoon"); }) : nullptr;
	if (Zone) Where = FVector(Zone->X, Zone->Y, 0) * Metre;
	return Zone != nullptr;
}

FVector AFightDirector::Middle(float* Reach) const
{
	FBox Around(ForceInit);
	for (const TPair<int32, TObjectPtr<AFighter>>& Pair : Fighters) if (Pair.Value && !Pair.Value->IsDown()) Around += Pair.Value->GetActorLocation();
	if (!Around.IsValid) return FVector::ZeroVector;
	if (Reach) *Reach = Around.GetExtent().Size2D();
	return Around.GetCenter();
}

void AFightDirector::Tick(float Seconds)
{
	Super::Tick(Seconds);
	if (!Fight) return;
	if (!bHold) Waiting += FMath::Min(Seconds, 0.1f);
	while (Waiting >= FRules::StepSeconds) { Waiting -= FRules::StepSeconds; Step(false); }
	const float Between = Waiting / FRules::StepSeconds;
	ShowEntrance(Seconds);
	for (TPair<int32, TObjectPtr<AFighter>>& Pair : Fighters) Pair.Value->Show(Between, Seconds);
	Watch(Seconds);
	MarkZones();
	ShowTurn(Seconds);
	ShowThreat(Seconds);
}

void AFightDirector::Watch(float Seconds)
{
	static const bool bOn = FParse::Param(FCommandLine::Get(), TEXT("FightMoves"));
	if (!bOn || Seconds <= 0 || !Fight->Engaged()) return;
	for (const TPair<int32, TObjectPtr<AFighter>>& Pair : Fighters)
	{
		const AFighter* Who = Pair.Value;
		if (!Who->bRaider || Who->IsDown()) continue;
		FWatched& Last = Watched.FindOrAdd(Pair.Key);
		const float Speed = FMath::FindDeltaAngleDegrees(Last.Heading, Who->Heading()) / Seconds;
		if (Last.bKnown)
		{
			Looked++;
			Worst = FMath::Max(Worst, FMath::Abs(Speed));
			if (FMath::Abs(Speed) > 700) Whirls++;                              // too fast for a person
			if (FMath::Abs(Speed - Last.Speed) > 250) Jerks++;                  // from one picture to the next
			if (const FVector2D Way = Who->Going(); Way.Size() > 150)
			{
				Runs++;
				if (FMath::Abs(FMath::FindDeltaAngleDegrees(Who->Feet(), FMath::RadiansToDegrees(FMath::Atan2(Way.Y, Way.X)))) > 35) Slides++;
			}
		}
		Last = { Who->Heading(), Speed, true };
	}
}

void AFightDirector::ShowEntrance(float Seconds)
{
	Quake = FMath::Max(0.f, Quake - FMath::Min(FApp::GetDeltaTime(), 0.1) * 1.6f); // in real seconds: when a card slows the fight down, the shaking must not last with it
	AFighter* Him = Find(BossId);
	if (!Him) return;
	if (Roar > 0 && (Roar -= Seconds) <= 0) Him->EndCast(TEXT("great_roar"), true);
	if (Entrance >= 1) return;
	// The raid stands there, and he leaps out of the ring at once.
	constexpr float Leaves = 0.15f, Flies = 0.95f;
	const FVector Door(0, -4600, 250);
	Entrance = FMath::Clamp((Now() + Waiting - Leaves) / Flies, 0.f, 1.f);
	Him->SetActorHiddenInGame(Entrance <= 0);
	Him->Aside = Door * (1 - Entrance) + FVector(0, 0, FMath::Sin(Entrance * PI) * 900);
	if (Entrance < 1) return;
	Him->Aside = FVector::ZeroVector;
	Quake = 1;
	Roar = 2.4f;
	Him->StartCast(TEXT("great_roar"), Roar, 0);
	if (USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>())
	{
		Fx->Blast(0, Him->GetActorLocation() + FVector(0, 0, 5), 2.4f);
		Fx->Blast(1, Him->GetActorLocation() + FVector(0, 0, 5), 2);
	}
}

void AFightDirector::FindPortal()
{
	for (TActorIterator<AActor> It(GetWorld()); It; ++It)
	{
		if (UDirectionalLightComponent* Day = It->FindComponentByClass<UDirectionalLightComponent>(); Day && !Sun) { Sun = Day; SunColour = Day->GetLightColor(); SunPower = Day->Intensity; }
		if (USkyLightComponent* Above = It->FindComponentByClass<USkyLightComponent>(); Above && !Sky) { Sky = Above; SkyColour = Above->GetLightColor(); SkyPower = Above->Intensity; }
		if (UExponentialHeightFogComponent* Haze = It->FindComponentByClass<UExponentialHeightFogComponent>(); Haze && !Fog) { Fog = Haze; FogColour = Haze->FogInscatteringLuminance; FogGlow = Haze->DirectionalInscatteringLuminance; FogThick = Haze->FogDensity; }
		if (It->ActorHasTag(TEXT("Portal")))
		{
			if (UStaticMeshComponent* Mesh = It->FindComponentByClass<UStaticMeshComponent>()) Portal = Mesh->CreateDynamicMaterialInstance(0);
		}
		else if (It->ActorHasTag(TEXT("PortalLight")) || It->ActorHasTag(TEXT("PortalGlow")))
		{
			if (ULightComponent* Light = It->FindComponentByClass<ULightComponent>()) { PortalLights.Add(Light); PortalPower.Add(Light->Intensity); PortalColour = Light->GetLightColor(); }
		}
	}
}

bool AFightDirector::HasTurned() const { return Fight && Fight->State.Turned != 0; }


void AFightDirector::BurnAround(float Radius)
{
	constexpr int32 Fires = 60;
	if (Wall.IsEmpty())
	{
		UParticleSystem* Burns = LoadObject<UParticleSystem>(nullptr, *FString::Printf(TEXT("%ls.%ls"), WallOfFire, *FPaths::GetBaseFilename(WallOfFire)), nullptr, LOAD_NoWarn | LOAD_Quiet);
		if (!Burns) return; // the ground burns anyway
		for (int32 i = 0; i < Fires; i++) Wall.Add(UGameplayStatics::SpawnEmitterAtLocation(GetWorld(), Burns, FVector::ZeroVector, FRotator(0, i * 77, 0), FVector(3.1f + 0.5f * (i % 3)), false));
	}
	const APlayerCameraManager* Eye = UGameplayStatics::GetPlayerCameraManager(this, 0);
	const FVector2D Near = Eye ? FVector2D(Eye->GetCameraLocation()).GetSafeNormal() : FVector2D(0, 1);
	for (int32 i = 0; i < Wall.Num(); i++) if (Wall[i])
	{
		const float Way = i * 2 * PI / Wall.Num(), Front = (1 + float(Near.X * FMath::Cos(Way) + Near.Y * FMath::Sin(Way))) / 2;
		Wall[i]->SetWorldScale3D(FVector(FMath::Lerp(4.5f, 0.3f, Front) * (0.85f + 0.15f * (i % 3)))); // small before the camera: there they would hide the fight and cost 6 ms
		Wall[i]->SetWorldLocation(FVector(FMath::Cos(Way), FMath::Sin(Way), 0) * (Radius + 1.2f) * Metre);
	}
}

void AFightDirector::ShowTurn(float Seconds)
{
	AFighter* Him = Find(BossId);
	if (!Him) return;
	USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>();
	const FBossTurn* Turn = BossTurn(BossName_);
	const bool bOn = HasTurned() && !Him->IsDown(); // the day comes back when he falls
	if (bOn && !bChanged)
	{
		bChanged = bRoars = true;
		if (Turn && Turn->Grows > 1) Him->Swell(Turn->Grows);
		if (Turn && Turn->Wears && Fx) Fx->Begin(Turn->Wears, Him, 3600);
		if (Turn && Turn->Wears)
		{
			Halo = NewObject<UPointLightComponent>(Him);
			Halo->SetupAttachment(Him->GetRootComponent());
			Halo->SetRelativeLocation(FVector(0, 0, 130));
			Halo->SetCastShadows(false);
			Halo->SetAttenuationRadius(900);
			Halo->SetLightColor(Turn->Sun);
			Halo->SetIntensity(0);
			Halo->RegisterComponent();
		}
	}
	if (bRoars && !Him->IsCasting()) // what he is casting matters more, so it can wait
	{
		bRoars = false;
		if (Him->Act(TEXT("phase")) && Fx) Fx->Cast(FName(TEXT("phase:") + BossName_), Him);
	}
	if (!Turn) return;
	if (!bOn && bChanged && Mood >= 1 && Turn->Wears && Fx) Fx->End(Turn->Wears, Him);
	const float Was = Mood;
	Mood = FMath::FInterpConstantTo(Mood, bOn ? 1.f : 0.f, Seconds, 1 / 3.f);
	if (Mood == Was) return; // a light that does not change costs nothing
	const float Now = FMath::SmoothStep(0.f, 1.f, Mood);
	if (Halo) Halo->SetIntensity(Now * 60000);
	if (Sun)
	{
		Sun->SetLightColor(FMath::Lerp(SunColour, Turn->Sun, Now));
		Sun->SetIntensity(SunPower * FMath::Lerp(1.f, Turn->Day, Now));
	}
	if (Sky)
	{
		Sky->SetLightColor(FMath::Lerp(SkyColour, FMath::Lerp(FLinearColor::White, Turn->Sun, 0.7f), Now));
		Sky->SetIntensity(SkyPower * FMath::Lerp(1.f, FMath::Min(1.f, Turn->Day + 0.15f), Now));
	}
	if (Fog)
	{
		Fog->SetFogInscatteringColor(FMath::Lerp(FogColour, Turn->Air, Now));
		Fog->SetDirectionalInscatteringColor(FMath::Lerp(FogGlow, Turn->Air * 1.5f, Now));
		Fog->SetFogDensity(FogThick * FMath::Lerp(1.f, Turn->Haze, Now));
	}
}

void AFightDirector::ShowThreat(float Seconds)
{
	if (!Portal) return;
	float Want = 0;
	if (!Fight->State.Over)
		for (const FComing& Next : Fight->Coming) Want = FMath::Max(Want, 1 - (Next.At - Now()) / 4); // red over the last four seconds
	if (const RfUnit* Him = Fight->Units.FindByPredicate([](const RfUnit& U) { return U.Role == RoleBoss; }); Him && Him->Alive && Him->Casting) Want = 1;
	if (Entrance < 1) Want = 1; // somebody is coming
	Threat = FMath::FInterpTo(Threat, FMath::Clamp(Want, 0.f, 1.f), Seconds, Want > Threat ? 5 : 1.6f);
	Portal->SetScalarParameterValue(TEXT("Charge"), Threat);
	for (int32 i = 0; i < PortalLights.Num(); i++)
	{
		if (!PortalLights[i]) continue;
		PortalLights[i]->SetLightColor(FMath::Lerp(PortalColour, FLinearColor(1, 0.16f, 0.03f), Threat));
		PortalLights[i]->SetIntensity(PortalPower[i] * (1 + 0.5f * Threat));
	}
}

void AFightDirector::Order(EOrder Kind, const TArray<int32>& Who, const FVector& Point, int32 Target)
{
	if (!Fight || Fight->State.Over) return;
	const int32 Before = Fight->Events.Num();
	const FVector2f Where(Point.X / Metre, Point.Y / Metre);
	const FString On = Target ? FRules::Text(Target) : FString();
	if (Who.IsEmpty()) Fight->Order(TEXT("*"), (int32)Kind, Where, On);
	if (bPlaces && !Fight->Engaged())
	{
		const bool bBack = Kind == EOrder::Home, bGoes = Kind == EOrder::Move || Kind == EOrder::Stack || Kind == EOrder::Spread || Kind == EOrder::Shift || Kind == EOrder::GetIn || Kind == EOrder::GetOut || Kind == EOrder::Behind;
		if (bBack || bGoes)
			for (const RfUnit& U : Fight->Units)
			{
				if (U.Role >= RoleBoss || (Who.Num() && !Who.Contains(U.Id))) continue;
				Ways.Remove(U.Id);
				if (bBack) Placed.Remove(U.Id); else Placed.Add(U.Id);
			}
	}
	const bool bApart = Kind == EOrder::Move || Kind == EOrder::Stack;
	for (int32 i = 0; i < Who.Num(); i++) // one goes exactly there, more stand around it
	{
		const float Angle = i * 2.4f, Out = bApart ? 1.4f * FMath::Sqrt((float)i) : 0;
		Fight->Order(FRules::Text(Who[i]), (int32)Kind, Where + FVector2f(FMath::Cos(Angle), FMath::Sin(Angle)) * Out, On);
	}
	Tell(Before);
}

void AFightDirector::Choose(int32 Option) { if (Fight) Fight->Choose(Option); }
void AFightDirector::Pull() { if (Fight && Arrived()) Fight->Pull(); }

bool AFightDirector::Call(ECall Kind)
{
	const int32 Before = Fight ? Fight->Events.Num() : 0;
	if (!Fight || !Fight->Call(Kind)) return false;
	Tell(Before);
	return true;
}

void AFightDirector::Tell(int32 From)
{
	const TArray<RfEvent> New(Fight->Events.GetData() + From, FMath::Max(0, Fight->Events.Num() - From));
	for (const RfEvent& Event : New) OnHappening.Broadcast(Event);
}

void AFightDirector::Step(bool bQuiet)
{
	if (Fight->State.Over) { PlaceAll(false); return; }
	if (bPlaces && !Fight->Engaged()) WalkToPlaces();
	Fight->Step(bLead || bQuiet);
	if (bPlaces && Fight->Engaged()) { bPlaces = false; KeepPlaces(); }
	if (Fight->State.Over)
	{
		Fallen = Fight->Finish();
		if (Fight->State.Won) // whatever he did ends with him
		{
			for (const RfUnit& U : Fight->Units) if (AFighter* Helper = U.Role > RoleBoss && U.Alive ? Find(U.Id) : nullptr; Helper && !Helper->IsDown()) Helper->Fall();
			for (const int32 Who : Frozen) if (AFighter* Free = Find(Who)) { Free->Freeze(false); if (USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>()) Fx->End(TEXT("frozen"), Free); }
			Frozen.Empty();
		}
	}
	if ((bLead || bQuiet) && Fight->Choice.Options.Num()) Fight->Choose(-1); // scripts do not ponder
	if (bLead && !Fight->Engaged() && Now() > 9 && Fight->State.PullAt < 0) Fight->Pull();
	for (int32 i = 0; i < Fight->Units.Num(); i++) if (!Fighters.Contains(Fight->Units[i].Id))
	{
		AFighter* New = Bring(i);
		New->Appear();
		if (New->Wears().bClimbs) Dig(New->GetActorLocation());
	}
	PlaceAll(false);
	USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>();
	for (const RfEvent& Event : Fight->Events)
	{
		if (const EHappening What = (EHappening)Event.Kind; What != EHappening::Damage && What != EHappening::Heal)
		{
			if (Lately.Num() > 7) Lately.RemoveAt(0);
			Lately.Add(FString::Printf(TEXT("%.1f:%d:%ls"), Fight->State.Time, Event.Kind, *FRules::Text(Event.Text)));
		}
		AFighter* Source = Find(Event.Source);
		AFighter* Target = Find(Event.Target);
		const EHappening Kind = static_cast<EHappening>(Event.Kind);
		if (Kind == EHappening::Phase)
		{
			if (NextChange != Fight->State.NextPhase) // or it is only something he says
			{
				Phase++;
				NextChange = Fight->State.NextPhase; // the turn itself is up to ShowTurn
				if (AFighter* Him = Find(BossId); Him && !bQuiet && (!HasTurned() || bChanged) && Him->Act(TEXT("phase")) && Fx) Fx->Cast(FName(TEXT("phase:") + BossName_), Him);
			}
		}
		if (Kind == EHappening::Death && Source) Source->Fall();
		if (Kind == EHappening::Raised && Target) Target->Rise();
		if (Kind == EHappening::AuraApplied && Target && FRules::Text(Event.Text) == TEXT("fed")) Target->Swell(1 + 0.07f * Event.Amount);
		if (bQuiet) continue;
		OnHappening.Broadcast(Event);
		const FName Spell(*FRules::Text(Event.Text));
		if (Kind == EHappening::Launch) Flown.Add(Spell); // its hit comes with the missile
		switch (Kind)
		{
			case EHappening::Swing:
				if (Source) Source->Swing();
				if (Source && Fx && Source->Wears().Moves.Contains(TEXT("shot"))) Fx->Flash(TEXT("shot"), Source, FRotator(0, Source->Heading(), 0));
				break;
			case EHappening::CastStart: if (Source) { Source->Aim(Target, ArtOf(Spell) && ArtOf(Spell)->Shoots()); Source->StartCast(Spell, Event.Duration, Event.School); if (ArtOf(Spell) && ArtOf(Spell)->bAloft) Source->Soar(true); Open(Source, Spell, Event.Duration); if (Fx) Fx->Gather(Spell, Source, Event.Duration); if (Fx && Target && Spell == TEXT("grasp")) Fx->Rope(Source, Target, Event.Duration, FLinearColor(0.20f, 0.95f, 0.90f)); } break;
			case EHappening::CastDone: if (Source) { Open(Source, Spell, 1.2f); Source->EndCast(Spell, true); if (!Source->Waits(Spell)) Source->Soar(false); if (Fx) { Fx->Scatter(Source); Fx->Cast(Spell, Source); } }
				if (Fx && Source && Spell == TEXT("thunderclap")) // out of the sky, on everybody
				{
					Quake = FMath::Max(Quake, 0.6f);
					for (const RfUnit& U : Fight->Units) if (const AFighter* Struck = U.Role < RoleBoss && U.Alive ? Find(U.Id) : nullptr) Fx->Arrive(Spell, Event.School, Struck->Chest(), Struck->GetActorLocation());
				}
				break;
			case EHappening::CastCancelled: if (Source) { if (Fx) Fx->Unrope(Source); Source->EndCast(Spell, false); Source->Soar(false); if (Fx) Fx->Scatter(Source); } break;
			case EHappening::Interrupted: if (Source) Source->Act(TEXT("kick")); if (Target) { if (Fx) Fx->Unrope(Target); Target->EndCast(Spell, false); Target->Act(TEXT("kicked")); } break;
			case EHappening::Taunt: if (Source) Source->Act(TEXT("taunt")); break;
			case EHappening::Defensive:
				if (!Source) break;
				Source->Act(TEXT("defence"));
				Source->Unfold(Event.Duration);
				if (const RfUnit* Who = Fight->Units.FindByPredicate([&](const RfUnit& U) { return U.Id == Event.Source; }); Who && Fx) Fx->Begin(*(TEXT("defence:") + FRules::Text(Who->Kind)), Source, Event.Duration);
				break;
			case EHappening::HazardSpawn:
			{
				const RfZone* Zone = Fight->Zones.FindByPredicate([&](const RfZone& Z) { return Z.Id == Event.Zone; });
				const FString Place = Zone ? FRules::Text(Zone->Spell) : FString(); // the happening itself only has its name for people
				if (Place == TEXT("soul_harvest")) SoulOf.Add(Event.Zone, Event.Target);
				if (Place == TEXT("sweeping_light"))
					if (AFighter* Her = Find(BossId)) { Her->StartCast(TEXT("shines"), 10, Event.School); Running.Add(BossId, Zone->ExpiresAt); }
				if (Place == TEXT("stampede") && Source) { Running.Remove(Event.Source); Source->StartCast(TEXT("aims"), Event.Duration, Event.School); if (Fx) Fx->Cast(TEXT("aims"), Source); }
				break;
			}
			case EHappening::Leap:
				if (Spell == TEXT("stampede") && Source)
				{
					Source->StartCast(TEXT("charges"), Event.Duration, Event.School);
					Running.Add(Event.Source, Now() + Event.Duration);
					if (Fx) Fx->Cast(TEXT("charges"), Source);
					break;
				}
				if (const RfUnit* Who = Fight->Units.FindByPredicate([&](const RfUnit& U) { return U.Id == Event.Source; }); Who && Who->Role >= RoleBoss && Source) { Source->Pounce(Spell, Event.Duration); break; }
				if (Source && Event.Duration > 0.1f) Source->Hop(Event.Duration, 130); if (Source && Fx) Fx->Cast(Spell, Source); break;
			case EHappening::Knockback:
				if (Target) Target->Hop(Event.Duration, 90);
				if (const FBossSheet* Sheet = BossSheet(BossName_); Sheet && Sheet->Rope.A > 0 && Source && Target && Fx) Fx->Rope(Source, Target, Event.Duration + 0.25f, Sheet->Rope);
				break;
			case EHappening::Damage: if (Fx && Spell == TEXT("Turret")) Fx->Fire(TEXT("turret"), Source, Target); if (Target && Event.Target != BossId && Event.Amount > 12) Target->Hurt(); break;
			case EHappening::Raised: if (Target && Fx) Fx->Blast(3, Target->GetActorLocation() + FVector(0, 0, 5), 0.9f); break;
			case EHappening::AuraApplied:
				if (Target) Open(Target, Spell, Event.Duration);
				if (const FString Which = Spell.ToString(); Which == TEXT("last_shot") || Which.StartsWith(TEXT("shot_")))
				{
					Named.RemoveAll([&](const FNamed& N) { return N.At < Now() - 1; });
					Named.Add({ Event.Target, FCString::Atoi(*Which.RightChop(5)), Which == TEXT("last_shot"), Now() + Event.Duration });
				}
				if (Spell == TEXT("dazed") && Target)
				{
					Running.Remove(Event.Target);
					Target->StartCast(Spell, Event.Duration, Event.School);
					if (Event.Target == BossId) { Quake = 1; if (Fx) Fx->Blast(0, Target->GetActorLocation(), 2); }
				}
				if (Spell == TEXT("frozen")) { Frozen.Add(Event.Target); if (Target) Target->Freeze(true); }
				if (Target && Fx && (Target == Source || Spell != TEXT("hold_the_dawn"))) Fx->Begin(Spell, Target, Event.Duration > 0 ? Event.Duration : 60); break;
			case EHappening::AuraRemoved:
				if (Spell == TEXT("dazed") && Target) Target->EndCast(Spell, false);
				if (Spell == TEXT("frozen")) { Frozen.Remove(Event.Target); if (Target) Target->Freeze(false); }
				if (Target && Fx) Fx->End(Spell, Target);
				if (Target && Fx && Spell == TEXT("ice_armour") && !Target->IsDown()) { Fx->Cast(TEXT("armour_breaks"), Target); Quake = FMath::Max(Quake, 0.4f); }
				if (Target && Fx && Spell == TEXT("blade_ward") && !Target->IsDown()) { Fx->Cast(TEXT("ward_breaks"), Target); Quake = FMath::Max(Quake, 0.4f); }
				break;
			case EHappening::Launch:
				if (Spell == TEXT("four_shots") && Source && Target) // he looks at whoever he shoots
				{
					const FNamed* Mine = Named.FindByPredicate([&](const FNamed& N) { return N.Who == Event.Target && FMath::Abs(N.At - Now()) < 0.3f; });
					const FName Shot = Mine && Mine->bLast ? TEXT("last_shot") : TEXT("shot");
					Source->Glance(Target->GetActorLocation(), 1);
					Source->Act(Shot);
					if (Fx) Fx->Shoot(Shot, Event.School, Source, Target, 0.09f);
					if (Mine && Mine->bLast) Quake = FMath::Max(Quake, 0.5f);
					break;
				}
				if (Source && Source->IsCasting()) Source->Act(Spell); // one arrow of many
				if (Source && Target && Fx) Fx->Shoot(Spell, Event.School, Source, Target, Event.Duration);
				break;
			case EHappening::SpellHit: if (Source && Target && Fx && !Flown.Contains(Spell)) Fx->Land(Spell, Event.School, Source, Target); break;
			case EHappening::Soaked:
				if (Spell != TEXT("soul_harvest") || !Source || !Fx) break;
				if (Event.Amount > 0) { if (Target) Fx->Shoot(TEXT("soul_back"), Event.School, Source, Target, 0.5f); }
				else Fx->Cast(TEXT("soul_eaten"), Source);
				break;
			case EHappening::HazardImpact:
				if (const FName Lands(*(TEXT("land:") + Spell.ToString())); Source && Source->Wears().Moves.Contains(Lands)) { Source->Soar(false); Source->Act(Lands); }
				if (const RfZone* Zone = Fight->Zones.FindByPredicate([&](const RfZone& Z) { return Z.Id == Event.Zone; }); Zone && Fx && !(Zone->Soak && Zone->Shape == 3) && FRules::Text(Zone->Spell) != TEXT("closing_fire")) // the safe place is not what blows up
					if (const FName What(*FRules::Text(Zone->Spell)); ArtOf(What) && ArtOf(What)->Ground) Fx->Arrive(What, Zone->School, FVector(Zone->X * Metre, Zone->Y * Metre, 100), FVector(Zone->X * Metre, Zone->Y * Metre, 0));
					else
					{
						// The length of a line is unrelated to the size of the flash at its origin.
						const float Size = Zone->Shape == 3 ? Zone->HalfWidth : Zone->Radius / 5;
						Fx->Blast(Zone->School, FVector(Zone->X * Metre, Zone->Y * Metre, 5), FMath::Clamp(Size, 0.6f, 1.5f));
					}
				break;
			default: break;
		}
	}
}

/** What somebody has saved up circles them in the colour of their class. */
static FLinearColor LightOf(const FString& Class)
{
	static const TMap<FString, FLinearColor> All = {
		{ TEXT("pyromancer"), FLinearColor(1, 0.26f, 0.03f) }, { TEXT("revenant"), FLinearColor(0.45f, 0.14f, 1) }, { TEXT("frostweaver"), FLinearColor(0.30f, 0.72f, 1) },
		{ TEXT("sunwing"), FLinearColor(1, 0.58f, 0.14f) }, { TEXT("tinker"), FLinearColor(1, 0.45f, 0.08f) }, { TEXT("painbearer"), FLinearColor(1, 0.35f, 0.12f) },
	};
	const FLinearColor* Mine = All.Find(Class);
	return Mine ? *Mine : FLinearColor(1, 0.62f, 0.16f);
}

void AFightDirector::PlaceAll(bool bSnap)
{
	USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>();
	for (const RfUnit& Unit : Fight->Units)
	{
		AFighter* Fighter = Find(Unit.Id);
		if (!Fighter) continue;
		Fighter->Place(FVector2D(Unit.X, Unit.Y) * Metre, FVector2D(Unit.FaceX, Unit.FaceY), Unit.Moving && !Fight->State.Over);
		if (bSnap) Fighter->Snap();
		if (Fx && Unit.MostCharges > 0 && Unit.MostCharges < 7) Fx->Charges(Fighter, Unit.Alive ? Unit.Charges : 0, LightOf(FRules::Text(Unit.Kind)));
	}
}

double AFightDirector::Wide(float Size) const
{
	const FVector Half = Boulder->GetBounds().BoxExtent;
	return Size / FMath::Max(1.0, FMath::Max(Half.X, Half.Y));
}

AStaticMeshActor* AFightDirector::NewRock(const FVector& Where, float Size)
{
	AStaticMeshActor* Rock = GetWorld()->SpawnActor<AStaticMeshActor>(Where, FRotator::ZeroRotator);
	Rock->SetMobility(EComponentMobility::Movable);
	Rock->GetStaticMeshComponent()->SetStaticMesh(Boulder);
	Rock->GetStaticMeshComponent()->SetReceivesDecals(false);
	Rock->SetActorScale3D(FVector(Wide(Size)));
	return Rock;
}

void AFightDirector::HoldRock(float Now)
{
	const RfUnit* Boss = Fight->Units.FindByPredicate([](const RfUnit& U) { return U.Role == RoleBoss; });
	AFighter* Him = Find(BossId);
	const float Part = Boss && Boss->Alive && Boss->Casting && FRules::Text(Boss->Casting) == TEXT("rock_throw") ? (Now - Boss->CastStart) / FMath::Max(0.1f, Boss->CastEnd - Boss->CastStart) : 0;
	const bool bHolds = Boulder && Him && Part > 0.30f;
	if (!bHolds) { if (InHand) { InHand->Destroy(); InHand = nullptr; } return; }
	const FVector At = Him->Body->GetSocketLocation(TEXT("RockAttachPoint"));
	if (!InHand) InHand = NewRock(At, 105);
	InHand->SetActorLocationAndRotation(At, FRotator(20, Him->Heading(), 10));
}

void AFightDirector::HoldBlade(float Now)
{
	AFighter* Him = Find(BossId);
	if (!Him || Him->Wears().Weapon.IsNone()) return;
	USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>();
	constexpr float Strikes = AFighter::WindUp, Flies = 0.32f, Size = 2, Lift = 0.6f;
	const RfZone* Zone = Fight->Zones.FindByPredicate([](const RfZone& Z) { return FRules::Text(Z.Spell) == TEXT("planted_blade"); });
	const bool bStands = Zone && Now > Zone->SpawnedAt + Strikes;
	if (bStands && !Blade)
	{
		USkeletalMesh* Shape = Him->Wears().Mesh;
		UAnimSequenceBase* Clip = LoadObject<UAnimSequenceBase>(nullptr, TEXT("/Game/ParagonKwang/Characters/Heroes/Kwang/Animations/LevelStart.LevelStart"));
		if (!Shape || !Clip) return;
		Blade = GetWorld()->SpawnActor<ASkeletalMeshActor>();
		USkeletalMeshComponent* Body = Blade->GetSkeletalMeshComponent();
		Body->SetMobility(EComponentMobility::Movable);
		Body->bDisableMorphTarget = true;
		Body->SetSkeletalMesh(Shape);
		Body->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		Body->SetReceivesDecals(false);
		for (int32 i = 0; i < Shape->GetMaterials().Num(); i++) // nothing of him but the sword
			if (Shape->GetMaterials()[i].MaterialSlotName != Him->Wears().Weapon) for (int32 Lod = 0; Lod < Body->GetNumLODs(); Lod++) Body->ShowMaterialSection(i, INDEX_NONE, false, Lod);
		Body->PlayAnimation(Clip, false);
		Body->SetPosition(0.6f, false);
		Body->SetPlayRate(0);
		Body->TickAnimation(0, false);
		Body->RefreshBoneTransforms();
		Blade->SetActorScale3D(FVector(Size));
		BladeOff = Body->GetSocketLocation(TEXT("FX_weapon_tip")) - Blade->GetActorLocation();
		BladeOff.Z = 0;
		BladeAt = FVector(Zone->X, Zone->Y, 0) * Metre;
		if (FVector::Dist2D(BladeAt, Him->GetActorLocation()) < 90) BladeAt += FRotator(0, Him->Heading(), 0).Vector() * 110; // in front of him, not through him
		Blade->SetActorLocation(BladeAt - BladeOff + FVector(0, 0, Lift * Size * Metre));
		BladeBack = -1;
		Him->Disarm(true);
		Quake = FMath::Max(Quake, 0.4f);
		if (Fx) Fx->Leave(TEXT("blade_lands"), BladeAt + FVector(0, 0, 10));
	}
	if (!Blade) return;
	const FVector Hilt = Blade->GetSkeletalMeshComponent()->GetSocketLocation(TEXT("FX_weapon_base"));
	if (Fx && !Him->IsDown() && Fight->Auras.ContainsByPredicate([&](const RfAura& A) { return A.Unit == BossId && FRules::Text(A.Id) == TEXT("blade_ward"); }))
		Fx->Soul(-7, Hilt, Him, FLinearColor(0.12f, 0.5f, 1), false);
	if (bStands || Him->IsDown()) return; // who dies without it leaves it there
	if (BladeBack < 0) { BladeBack = 0; Him->Act(TEXT("blade_return")); }
	BladeBack += FMath::Min(0.05f, GetWorld()->GetDeltaSeconds());
	const float Part = FMath::Clamp(BladeBack / Flies, 0.f, 1.f);
	FVector At = FMath::Lerp(BladeAt + FVector(0, 0, Lift * Size * Metre), Him->Hand(), (double)Part);
	At.Z += FMath::Sin(Part * PI) * 160;
	Blade->SetActorLocation(At - BladeOff * (1 - Part));
	if (Part < 1) return;
	Him->Disarm(false);
	Blade->Destroy();
	Blade = nullptr;
}

void AFightDirector::Dig(const FVector& Where)
{
	UMaterialInterface* Water = LoadObject<UMaterialInterface>(nullptr, TEXT("/Game/Raid/M_Hole.M_Hole"));
	if (!Water) return;
	FHole& One = Holes.AddDefaulted_GetRef();
	One.Decal = GetWorld()->SpawnActor<ADecalActor>();
	One.Decal->SetActorLocationAndRotation(FVector(Where.X, Where.Y, 0), FRotator(-90, 0, 0)); // only now: it comes turned already
	One.Paint = UMaterialInstanceDynamic::Create(Water, this);
	One.Paint->SetScalarParameterValue(TEXT("Turn"), FMath::FRandRange(0.f, 6.f));
	One.Paint->SetScalarParameterValue(TEXT("Open"), 0);
	One.Decal->GetDecal()->SetDecalMaterial(One.Paint);
	One.Decal->GetDecal()->DecalSize = FVector(120, 170, 170);
	if (USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>()) Fx->Leave(TEXT("out_of_the_ice"), FVector(Where.X, Where.Y, 20));
}

void AFightDirector::CloseHoles()
{
	const float Seconds = FMath::Min(0.05f, GetWorld()->GetDeltaSeconds());
	for (int32 i = Holes.Num() - 1; i >= 0; i--)
	{
		FHole& One = Holes[i];
		One.Age += Seconds;
		if (One.Age > 9) { if (One.Decal) One.Decal->Destroy(); Holes.RemoveAt(i); continue; } // it freezes over again
		One.Paint->SetScalarParameterValue(TEXT("Open"), FMath::Min(FMath::InterpEaseOut(0.f, 1.f, FMath::Min(1.f, One.Age / 0.25f), 2.f), FMath::Min(1.f, (9 - One.Age) / 3)));
	}
}

void AFightDirector::MarkPull()
{
	const AFighter* Him = Find(BossId);
	const bool bShows = Him && Arrived() && Fight->State.PulledAt < 0 && Fight->State.PullRadius > 0 && !bDummies;
	if (!bShows) { if (PullRing) { PullRing->Destroy(); PullRing = nullptr; } return; }
	if (!PullRing)
	{
		PullRing = GetWorld()->SpawnActor<ADecalActor>();
		UMaterialInstanceDynamic* Red = UMaterialInstanceDynamic::Create(ZonePaint, PullRing);
		Red->SetVectorParameterValue(TEXT("Colour"), Danger(0));
		Red->SetScalarParameterValue(TEXT("Metres"), Fight->State.PullRadius);
		Red->SetScalarParameterValue(TEXT("Fill"), -1); // nothing is coming, it only says how far
		PullRing->GetDecal()->SetDecalMaterial(Red);
		PullRing->GetDecal()->DecalSize = FVector(120, Fight->State.PullRadius * Metre, Fight->State.PullRadius * Metre);
	}
	const FVector At = Him->GetActorLocation();
	PullRing->SetActorLocationAndRotation(FVector(At.X, At.Y, 0), FRotator(-90, 0, 0));
}

void AFightDirector::Break(const AStaticMeshActor& Rock)
{
	const FVector Middle = Rock.GetComponentsBoundingBox().GetCenter();
	if (USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>()) Fx->Arrive(TEXT("rock_throw"), 0, Middle, FVector(Middle.X, Middle.Y, 5));
	for (int32 i = 0; i < 9; i++)
	{
		const FVector Way = FRotator(FMath::FRandRange(15.f, 60.f), i * 40 + FMath::FRandRange(-15.f, 15.f), 0).Vector();
		FCrumb& One = Crumbs.AddDefaulted_GetRef();
		One.Size = FMath::FRandRange(28.f, 62.f);
		One.Rock = NewRock(Middle + Way * 70, One.Size);
		One.Speed = Way * FMath::FRandRange(260.f, 520.f);
		One.Spin = FRotator(FMath::FRandRange(-260.f, 260.f), FMath::FRandRange(-260.f, 260.f), 0);
	}
}

void AFightDirector::Crumble()
{
	const float Seconds = FMath::Min(0.05f, GetWorld()->GetDeltaSeconds());
	for (int32 i = Crumbs.Num() - 1; i >= 0; i--)
	{
		FCrumb& One = Crumbs[i];
		One.Age += Seconds;
		if (One.Age > 2.2f || !One.Rock) { if (One.Rock) One.Rock->Destroy(); Crumbs.RemoveAtSwap(i); continue; }
		One.Speed.Z -= 1300 * Seconds;
		FVector At = One.Rock->GetActorLocation() + One.Speed * Seconds;
		if (At.Z < One.Size * 0.4f && One.Speed.Z < 0) // it hops once or twice and lies still
		{
			At.Z = One.Size * 0.4f;
			One.Speed *= FVector(0.45, 0.45, -0.3);
			One.Spin *= 0.4f;
		}
		One.Rock->SetActorLocationAndRotation(At, One.Rock->GetActorRotation() + One.Spin * Seconds);
		One.Rock->SetActorScale3D(FVector(Wide(One.Size * FMath::Clamp((2.2f - One.Age) / 0.7f, 0.01f, 1.f))));
	}
}

void AFightDirector::Join(const RfZone& Zone, UMaterialInstanceDynamic& Paint) const
{
	static const FName Names[] = { TEXT("Near0"), TEXT("Near1"), TEXT("Near2"), TEXT("Near3"), TEXT("Near4"), TEXT("Near5"), TEXT("Near6"), TEXT("Near7") };
	int32 Count = 0;
	for (const RfZone& Other : Fight->Zones) // the one that was there first paints what they share
	{
		if (Count >= UE_ARRAY_COUNT(Names) || GroundOf(Zone) == EGround::Carry) break; // each of those has to be seen, they must get apart
		if (Other.Id == Zone.Id || Other.Shape != 0 || Other.Spell != Zone.Spell || Other.Impacted != Zone.Impacted || Other.Soak || Zone.Soak) continue;
		if (FVector2f(Other.X - Zone.X, Other.Y - Zone.Y).Size() >= Other.Radius + Zone.Radius) continue;
		Paint.SetVectorParameterValue(Names[Count++], FLinearColor(Other.X - Zone.X, Other.Y - Zone.Y, Other.Radius, Other.Id < Zone.Id ? 1 : 0));
	}
	for (; Count < UE_ARRAY_COUNT(Names); Count++) Paint.SetVectorParameterValue(Names[Count], FLinearColor(0, 0, 0, 0));
}

void AFightDirector::MarkZones()
{
	if (!ZonePaint) return;
	for (TPair<int32, FZoneMark>& Pair : Zones) Pair.Value.bSeen = false;
	const float Now = Fight->State.Time + Waiting;
	HoldRock(Now);
	HoldBlade(Now);
	CloseHoles();
	for (auto It = Running.CreateIterator(); It; ++It) if (Now >= It->Value) { if (AFighter* Who = Find(It->Key)) Who->EndCast(TEXT("charges"), false); It.RemoveCurrent(); }
	MarkPull();
	Crumble();
	for (const RfZone& Zone : Fight->Zones)
	{
		FZoneMark* Mark = Zones.Find(Zone.Id);
		if (!Mark)
		{
			Mark = &Zones.Add(Zone.Id);
			Mark->Decal = GetWorld()->SpawnActor<ADecalActor>();
			Mark->Paint = UMaterialInstanceDynamic::Create(ZonePaint, this);
			Mark->Decal->GetDecal()->SetDecalMaterial(Mark->Paint);
			Mark->Paint->SetVectorParameterValue(TEXT("Colour"), Zone.Soak ? Safe : Danger(Zone.School));
			Mark->Paint->SetScalarParameterValue(TEXT("Shape"), Zone.Shape);
			const AFighter* Him = Find(BossId);
			if (Boulder && Him && FRules::Text(Zone.Spell) == TEXT("rock_throw"))
			{
				Mark->Leaves = 0.12f;
				Mark->From = Him->Body->GetSocketLocation(TEXT("RockAttachPoint"));
				Mark->Rock = NewRock(Mark->From, 105);
			}
			if (Zone.Soak && Zone.Shape == 3)
			{
				Mark->Floor = GetWorld()->SpawnActor<ADecalActor>();
				Mark->Floor->SetActorLocationAndRotation(FVector::ZeroVector, FRotator(-90, 0, 0)); // it comes turned already
				UMaterialInstanceDynamic* Red = UMaterialInstanceDynamic::Create(ZonePaint, Mark->Floor);
				Red->SetVectorParameterValue(TEXT("Colour"), Danger(0));
				const float All = Fight->State.ArenaRadius;
				Red->SetScalarParameterValue(TEXT("Metres"), All);
				Mark->Floor->GetDecal()->SetDecalMaterial(Red);
				Mark->Floor->GetDecal()->DecalSize = FVector(120, All * Metre, All * Metre);
				Mark->Floor->GetDecal()->SetSortOrder(-1);
			}
			if (Boulder && Him && FRules::Text(Zone.Spell) == TEXT("boulder"))
			{
				Mark->From = Him->Chest() + FVector(0, 0, 160);
				Mark->Rock = GetWorld()->SpawnActor<AStaticMeshActor>(Mark->From, FRotator::ZeroRotator);
				Mark->Rock->SetMobility(EComponentMobility::Movable);
				Mark->Rock->GetStaticMeshComponent()->SetStaticMesh(Boulder);
				Mark->Rock->SetActorScale3D(FVector(100 / FMath::Max(1.0, Boulder->GetBounds().SphereRadius)));
			}
		}
		Mark->bSeen = true;
		if (FRules::Text(Zone.Spell) == TEXT("stampede")) Mark->Paint->SetVectorParameterValue(TEXT("Colour"), Zone.Radius < Fight->State.ArenaRadius * 1.9f ? Safe : Danger(Zone.School)); // green: he will run into Dorn
		USpellFx* Props = GetWorld()->GetSubsystem<USpellFx>();
		if (Props && Zone.Impacted && FRules::Text(Zone.Spell) == TEXT("thorns")) // they shoot up, and wither at the end
		{
			const float Up = FMath::InterpEaseOut(0.f, 1.f, FMath::Clamp((Now - Zone.ImpactAt) / 0.4f, 0.f, 1.f), 3.f) * FMath::Clamp((Zone.ExpiresAt - Now) / 0.6f, 0.f, 1.f);
			Props->Stand(Zone.Id * 64, ThicketShape(), FTransform(FRotator(0, Zone.Id * 77, 0), FVector(Zone.X, Zone.Y, 0) * Metre, FVector(Zone.Radius, Zone.Radius, Zone.Radius * 0.8f * FMath::Max(0.01f, Up))), FLinearColor(0.34f, 0.62f, 0.10f));
		}
		if (const AFighter* Her = Props && !Zone.Impacted && FRules::Text(Zone.Spell) == TEXT("harpoon") ? Find(BossId) : nullptr) // from her chest to where they have to pull
		{
			constexpr float Long = 2.4f;
			const FLinearColor Storm(0.28f, 0.60f, 1);
			const FVector Spot(Zone.X * Metre, Zone.Y * Metre, 12), Wound = Her->Heart(), Way = (Spot - Wound).GetSafeNormal();
			Props->Stand(Zone.Id * 64 + 40, HarpoonShape(), FTransform((-Way).Rotation(), Wound + Way * 65 * Long, FVector(Long)), Storm);
			Props->Chain(Zone.Id * 64, Wound + Way * 122 * Long, Spot, Storm);
		}
		if (Zone.Impacted && FRules::Text(Zone.Spell) == TEXT("closing_fire")) BurnAround(Zone.InnerRadius);
		const bool bShines = FRules::Text(Zone.Spell) == TEXT("sweeping_light");
		if (bShines)
			if (const AFighter* Her = Find(BossId)) if (USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>())
			{
				const FVector Way(Zone.DirX, Zone.DirY, 0), From = Her->Chest() + Way * 40;
				Fx->Ray(Zone.Id + 1, From, FVector(Zone.X * Metre, Zone.Y * Metre, 70) + Way * FMath::Min(Zone.Radius, Fight->State.ArenaRadius * 1.6f) * Metre, FLinearColor(0.45f, 1, 0.85f), Zone.Impacted ? 0.75f : 0.08f);
			}
		if (FRules::Text(Zone.Spell) == TEXT("soul_harvest") && !Zone.Impacted)
		{
			if (!Mark->Owner) Mark->Owner = SoulOf.FindRef(Zone.Id);
			if (USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>()) if (const AFighter* Whose = Find(Mark->Owner)) Fx->Soul(Zone.Id + 1, FVector(Zone.X * Metre, Zone.Y * Metre, 135), Whose, FLinearColor(0.12f, 1, 0.42f));
		}
		const bool bLine = Zone.Shape == 3; // it runs from its place on, the paint from the middle to both sides
		// A rotating beam only needs to cover the playable disc. Keep its width in metres.
		const float Limit = Fight->State.ArenaRadius + FVector2f(Zone.X, Zone.Y).Size() + 0.5f;
		const float Length = bLine && Zone.Turns != 0 ? FMath::Min(Zone.Radius, Limit) : Zone.Radius;
		const float Reach = FMath::Max(bLine ? Length / 2 : Length, 0.5f);
		const float Angle = Zone.Shape == 0 ? 0 : FMath::RadiansToDegrees(FMath::Atan2(Zone.DirY, Zone.DirX)); // circles lie as the world does, so that their patterns fit together
		// a decal looks down its own X, and its Y and Z lie on the ground
		Mark->Decal->SetActorLocationAndRotation(FVector(Zone.X + (bLine ? Zone.DirX * Reach : 0), Zone.Y + (bLine ? Zone.DirY * Reach : 0), 0) * Metre, FQuat(FRotator(0, Angle, 0)) * FQuat(FRotator(-90, 0, 0)));
		Widen(*Mark->Decal, Reach * Metre);
		if (Mark->UpdatedAt != Fight->State.Time)
		{
			Mark->UpdatedAt = Fight->State.Time;
			Mark->Paint->SetScalarParameterValue(TEXT("Inner"), Zone.InnerRadius / Reach);
			Mark->Paint->SetScalarParameterValue(TEXT("HalfAngle"), Zone.HalfAngle);
			Mark->Paint->SetScalarParameterValue(TEXT("HalfWidth"), Zone.HalfWidth / Reach);
			Mark->Paint->SetScalarParameterValue(TEXT("Metres"), Reach);
			Mark->Paint->SetScalarParameterValue(TEXT("Kind"), SignOf(GroundOf(Zone)).Pattern);
			Mark->Paint->SetScalarParameterValue(TEXT("Turns"), Zone.Turns > 0 ? 1 : Zone.Turns < 0 ? -1 : 0); // arrows inside, the way the beam will go
			Mark->Paint->SetVectorParameterValue(TEXT("Place"), FLinearColor(Zone.X, Zone.Y, 0));
			if (Zone.Shape == 0) Join(Zone, *Mark->Paint);
		}
		Mark->Paint->SetScalarParameterValue(TEXT("Fill"), FMath::Clamp((Now - Zone.SpawnedAt) / FMath::Max(0.05f, Zone.ImpactAt - Zone.SpawnedAt), 0.f, 1.f));
		if (bLine && Zone.Radius <= 0) Mark->Decal->SetActorHiddenInGame(true); // no rock, no safe place
		if (Mark->Floor) if (UMaterialInstanceDynamic* Red = Cast<UMaterialInstanceDynamic>(Mark->Floor->GetDecal()->GetDecalMaterial()))
			Red->SetScalarParameterValue(TEXT("Fill"), FMath::Clamp((Now - Zone.SpawnedAt) / FMath::Max(0.05f, Zone.ImpactAt - Zone.SpawnedAt), 0.f, 1.f));
		if (Mark->Rock && FRules::Text(Zone.Spell) == TEXT("rock_throw"))
		{
			const AFighter* Him = Find(BossId);
			const float Since = Now - Zone.SpawnedAt, Part = FMath::Clamp((Since - Mark->Leaves) / FMath::Max(0.05f, Zone.ImpactAt - Zone.SpawnedAt - Mark->Leaves), 0.f, 1.f);
			const float Size = FMath::Lerp(105.f, 170.f, Part);
			if (Since < Mark->Leaves && Him) Mark->From = Him->Body->GetSocketLocation(TEXT("RockAttachPoint"));
			const FBoxSphereBounds Bounds = Boulder->GetBounds();
			// it lies a little deep, as something that fell from high up does
			FVector At = FMath::Lerp(Mark->From, FVector(Zone.X * Metre, Zone.Y * Metre, 0) + (FVector(0, 0, Bounds.BoxExtent.Z * 0.75) - Bounds.Origin) * Wide(Size), (double)Part);
			At.Z += FMath::Sin(Part * PI) * 900;
			Mark->Rock->SetActorScale3D(FVector(Wide(Size)));
			Mark->Rock->SetActorLocationAndRotation(At, FRotator((1 - Part) * 540, Zone.Id * 77, 0));
			Mark->Decal->SetActorHiddenInGame(Zone.Impacted != 0);
			Mark->bLay = Zone.Impacted != 0;
		}
		else if (Mark->Rock)
		{
			const float Part = (Now - Zone.SpawnedAt) / FMath::Max(0.05f, Zone.ImpactAt - Zone.SpawnedAt);
			FVector At = FMath::Lerp(Mark->From, FVector(Zone.X * Metre, Zone.Y * Metre, 40), (double)FMath::Min(1.f, Part));
			At.Z += FMath::Sin(FMath::Min(1.f, Part) * PI) * 380;
			Mark->Rock->SetActorLocationAndRotation(At, FRotator(Now * 130, Now * 70, 0));
			if (Part >= 1) { Mark->Rock->Destroy(); Mark->Rock = nullptr; }
		}
		Mark->Paint->SetScalarParameterValue(TEXT("Burning"), Zone.Impacted ? 1 : 0);
	}
	for (auto It = Zones.CreateIterator(); It; ++It)
		if (!It->Value.bSeen) { if (It->Value.Decal) It->Value.Decal->Destroy(); if (It->Value.Rock) { if (It->Value.bLay) Break(*It->Value.Rock); It->Value.Rock->Destroy(); } if (It->Value.Floor) It->Value.Floor->Destroy(); It.RemoveCurrent(); }
}
