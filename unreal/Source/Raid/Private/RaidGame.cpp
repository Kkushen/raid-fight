#include "RaidGame.h"

#include "Camera/CameraComponent.h"
#include "Components/AudioComponent.h"
#include "Engine/World.h"
#include "FightDirector.h"
#include "FightHud.h"
#include "Fighter.h"
#include "GameFramework/PlayerController.h"
#include "Kismet/GameplayStatics.h"
#include "Misc/App.h"
#include "Misc/CommandLine.h"
#include "Misc/Parse.h"
#include "Music.h"
#include "Options.h"
#include "RaidCommander.h"
#include "Rules.h"

DEFINE_LOG_CATEGORY_STATIC(LogRaid, Log, All);

AFightCamera::AFightCamera()
{
	PrimaryActorTick.bCanEverTick = true;
	PrimaryActorTick.TickGroup = TG_PostUpdateWork;
	PrimaryActorTick.bTickEvenWhenPaused = true;
	Camera = CreateDefaultSubobject<UCameraComponent>(TEXT("Camera"));
	RootComponent = Camera;
	Camera->FieldOfView = 62;
	// Keep ground markings and silhouettes legible during quick turns.
	Camera->PostProcessSettings.bOverride_MotionBlurAmount = true;
	Camera->PostProcessSettings.MotionBlurAmount = 0;
	Camera->PostProcessSettings.bOverride_SceneFringeIntensity = true;
	Camera->PostProcessSettings.SceneFringeIntensity = 0;
	// Keep the sky cubemap on the lake without tracing the scene again.
	auto& View = Camera->PostProcessSettings;
	View.bOverride_ReflectionMethod = true;
	View.ReflectionMethod = EReflectionMethod::None;
	View.bOverride_ScreenSpaceReflectionIntensity = true;
	View.ScreenSpaceReflectionIntensity = 0;
	View.bOverride_DynamicGlobalIlluminationMethod = true;
	View.DynamicGlobalIlluminationMethod = EDynamicGlobalIlluminationMethod::None;
	View.bOverride_AmbientOcclusionIntensity = true;
	View.AmbientOcclusionIntensity = 0;
}

void AFightCamera::Turn(const FVector2D& By)
{
	Yaw += By.X;
	Pitch = FMath::Clamp(Pitch - By.Y, -80.f, -8.f);
}

void AFightCamera::Drag(const FVector2D& Pixels, float High)
{
	// how many centimetres of ground a pixel covers in the middle of the picture
	const float Each = 2 * Distance * FMath::Tan(FMath::DegreesToRadians(Camera->FieldOfView / 2)) / FMath::Max(1.f, High * 16 / 9);
	const FVector Ahead = FRotator(0, Yaw, 0).Vector(), Right = FRotator(0, Yaw + 90, 0).Vector();
	Shift += (Ahead * Pixels.Y / FMath::Max(0.35f, FMath::Sin(FMath::DegreesToRadians(-Pitch))) - Right * Pixels.X) * Each;
	Shift = Shift.GetClampedToMaxSize2D(3500);
}

FVector AFightCamera::Lean(const FVector& From, const FVector& Place) const
{
	constexpr float Aside = 0.4f, Below = 0.42f; // of half the screen: further out are the panels and the buttons
	const FRotator Look(Pitch, Yaw, 0);
	const FVector Way = Look.Vector(), Right = FRotator(0, Yaw + 90, 0).Vector(), Ahead = FRotator(0, Yaw, 0).Vector(), Up = FRotationMatrix(Look).GetUnitAxis(EAxis::Z);
	const float Far = Distance / Zoom * LeanZoom, Wide = FMath::Tan(FMath::DegreesToRadians(Camera->FieldOfView / 2)), Tall = Wide * 9 / 16;
	FVector By = FVector::ZeroVector;
	for (int32 i = 0; i < 3; i++) // looking further down changes how far away he is, so once is not enough
	{
		const FVector Is = Place - From - By;
		const float Depth = FMath::Max(200.0, Far + (Is | Way)), X = (Is | Right) / (Depth * Wide), Y = (Is | Up) / (Depth * Tall);
		By += Right * (X - FMath::Clamp(X, -Aside, Aside)) * Depth * Wide;
		By += Ahead * FMath::Min(0.f, Y + Below) * Depth * Tall / FMath::Max(0.35f, FMath::Sin(FMath::DegreesToRadians(-Pitch)));
	}
	return By.GetClampedToMaxSize2D(1500);
}

void AFightCamera::Tick(float Seconds)
{
	Super::Tick(Seconds);
	if (Eye.Num() == 5) { SetActorLocationAndRotation(FVector(Eye[0], Eye[1], Eye[2]), FRotator(Eye[3], Eye[4], 0)); return; }
	if (!Director) return;
	if (ARaidCommander* Leader = Cast<ARaidCommander>(GetController())) Leader->ShowMarks(Seconds);
	const float Real = FMath::Min(0.06f, (float)FApp::GetDeltaTime());
	if (APlayerController* Player = Cast<APlayerController>(GetController()); Player && !Director->Rules()->State.Over)
	{
		const ARaidCommander* Leader = Cast<ARaidCommander>(Player);
		const AFightHud* Hud = Cast<AFightHud>(Player->GetHUD());
		if (!Leader || !Hud || !Hud->Scrolls(Leader->Mouse)) // over a list the wheel is for the list
		{
			if (Player->WasInputKeyJustPressed(EKeys::MouseScrollUp)) { Zoom /= 1.12f; ZoomTime = 0.35f; }
			if (Player->WasInputKeyJustPressed(EKeys::MouseScrollDown)) { Zoom *= 1.12f; ZoomTime = 0.35f; }
		}
		Zoom = FMath::Clamp(Zoom, 0.25f, 2.5f);
		const FVector Ahead = FRotator(0, Yaw, 0).Vector(), Right = FRotator(0, Yaw + 90, 0).Vector();
		FVector Go = FVector::ZeroVector;
		if (Player->IsInputKeyDown(EKeys::Up)) Go += Ahead;
		if (Player->IsInputKeyDown(EKeys::Down)) Go -= Ahead;
		if (Player->IsInputKeyDown(EKeys::Right)) Go += Right;
		if (Player->IsInputKeyDown(EKeys::Left)) Go -= Right;
		Shift = (Shift + Go.GetSafeNormal() * Real * Distance).GetClampedToMaxSize2D(3500);
		if (Player->WasInputKeyJustPressed(EKeys::Home)) { Shift = FVector::ZeroVector; Zoom = 1; ZoomTime = 0.35f; }
	}
	float Reach = 0;
	const FVector Middle = Director->Middle(&Reach);
	// far enough to see everyone, without breathing along with every step
	float WantDistance = Fixed > 0 ? Fixed * Zoom : FMath::Clamp(850 + Reach * 1.2f, 1300.f, 3400.f) * Zoom * (Director->Rules()->Engaged() ? 1 : 1.4f); // wide while they get ready
	FVector Want = Star ? Star->GetActorLocation() + FVector(0, 0, 100) : Middle + FVector(0, 0, 110);
	if (Shift.IsZero()) LeanZoom = Zoom;
	if (const AFighter* Boss = Director->Boss(); Boss && !Star && !Boss->IsDown() && Director->Rules()->Engaged())
	{
		const FVector Closer = (Boss->GetActorLocation() - Middle) * FVector(0.35, 0.35, 0); // he is who the player watches, but nobody may drop out of the picture
		Want += Closer;
		if (Fixed <= 0) WantDistance += Closer.Size2D() * Zoom;
		const FVector Aside = Lean(Want, Boss->GetActorLocation());
		Want += Aside;
		if (Fixed <= 0) WantDistance += Aside.Size2D() * 1.2f * Zoom; // and a step back, for those on the other side
		if (FVector End; Director->ChainEnd(End)) // both have to be in sight, or nobody knows where to send people
		{
			const FVector There = Lean(Want, End);
			Want += There;
			if (Fixed <= 0) WantDistance += There.Size2D() * 1.1f * Zoom;
		}
	}
	if (Star) bSettled = false;
	// The camera follows the player's clock, even during a slow-motion decision.
	Focus = bSettled ? FMath::Lerp(Focus, Want, 1.f - FMath::Exp(-Real * 2.2f)) : Want;
	Distance = bSettled ? FMath::Lerp(Distance, WantDistance, 1.f - FMath::Exp(-Real * (ZoomTime > 0 ? 13.f : 2.5f))) : WantDistance;
	ZoomTime = FMath::Max(0.f, ZoomTime - Real);
	bSettled = true;
	const FRotator Look(Pitch, Yaw, 0);
	const float Shake = FMath::Square(Director->Shaking()) * 16, Beat = GetWorld()->GetRealTimeSeconds();
	const FVector Jolt(FMath::Sin(Beat * 47) * Shake, FMath::Sin(Beat * 39 + 1) * Shake, FMath::Sin(Beat * 53 + 2) * Shake);
	SetActorLocationAndRotation(Focus + Shift - Look.Vector() * Distance + Jolt, Look);
}

ARaidGame::ARaidGame()
{
	PlayerControllerClass = ARaidCommander::StaticClass();
	DefaultPawnClass = AFightCamera::StaticClass();
	HUDClass = AFightHud::StaticClass();
}

void ARaidGame::BeginPlay()
{
	Super::BeginPlay();
	const TCHAR* Line = FCommandLine::Get();
	FString Boss = TEXT("morvane");
	int32 Size = 5, Seed = 7;
	float At = 0, Yaw = -90, Pitch = -17, Far = 0;
	FParse::Value(Line, TEXT("-FightBoss="), Boss);
	FParse::Value(Line, TEXT("-FightSize="), Size);
	// the lounge asks for a fight with ?Boss=ysolde?Size=20
	if (UGameplayStatics::HasOption(OptionsString, TEXT("Boss"))) Boss = UGameplayStatics::ParseOption(OptionsString, TEXT("Boss"));
	Size = UGameplayStatics::GetIntOption(OptionsString, TEXT("Size"), Size);
	FParse::Value(Line, TEXT("-FightSeed="), Seed);
	FParse::Value(Line, TEXT("-FightAt="), At);
	FParse::Value(Line, TEXT("-FightYaw="), Yaw);
	FParse::Value(Line, TEXT("-FightPitch="), Pitch);
	FParse::Value(Line, TEXT("-FightFar="), Far);

	if (FString Spot; FParse::Value(Line, TEXT("-Eye="), Spot, false))
	{
		TArray<FString> Parts;
		Spot.ParseIntoArray(Parts, TEXT(","));
		if (AFightCamera* Eye = Cast<AFightCamera>(GetWorld()->GetFirstPlayerController()->GetPawn())) for (const FString& Part : Parts) Eye->Eye.Add(FCString::Atof(*Part));
	}
	if (Boss == TEXT("none")) return;
	int32 Difficulty = 0;
	FParse::Value(Line, TEXT("-FightDifficulty="), Difficulty);
	Difficulty = UGameplayStatics::GetIntOption(OptionsString, TEXT("Difficulty"), Difficulty);
	const bool bGuild = UGameplayStatics::HasOption(OptionsString, TEXT("Guild")) || FParse::Param(Line, TEXT("FightGuild"));
	if (bGuild && !FParse::Param(Line, TEXT("FightSeed")) && !FCString::Strifind(Line, TEXT("-FightSeed="))) Seed = FMath::RandRange(1, 1000000); // another evening, other loot
	if (float Before = 0; FParse::Value(Line, TEXT("-FightTurn="), Before)) // the same fight once without pictures, to see when that is
		if (const TUniquePtr<FRules> Tried = bGuild ? FRules::StartGuild(Boss, Difficulty, Seed, false) : FRules::Start(Boss, Difficulty, Size, Seed, false))
		{
			while (!Tried->State.Turned && !Tried->State.Over) { Tried->Step(true); if (Tried->Choice.Options.Num()) Tried->Choose(-1); }
			At = FMath::Max(0.05f, Tried->State.Time - Before);
			UE_LOGF(LogRaid, Display, "TURN at %.1f s", Tried->State.Time);
		}
	Director = GetWorld()->SpawnActor<AFightDirector>();
	Director->bLead = IsMeasuring() || FParse::Param(Line, TEXT("FightLead"));
	if (!Director->Begin(Boss, Size, Seed, At, !IsMeasuring() && At <= 0 && !FParse::Param(Line, TEXT("FightNow")), Difficulty, bGuild)) { UE_LOGF(LogRaid, Error, "No fight."); return; }
	if (!IsMeasuring() && !FParse::Param(Line, TEXT("RenderOffscreen"))) Track = UMusic::Load(this, TEXT("combat")); // nobody hears a game without a window
	if (APlayerController* Player = GetWorld()->GetFirstPlayerController())
	{
		if (ARaidCommander* Leader = Cast<ARaidCommander>(Player)) Leader->Director = Director;
		if (AFightHud* Hud = Cast<AFightHud>(Player->GetHUD())) Hud->Watch(Director);
		if (AFightCamera* Eye = Cast<AFightCamera>(Player->GetPawn()))
		{
			Eye->Director = Director;
			Eye->Yaw = Yaw;
			Eye->Pitch = Pitch;
			Eye->Fixed = Far;
			if (FString Of; FParse::Value(Line, TEXT("-FightOf="), Of))
			{
				bRolls = false;
				Director->OnHappening.AddWeakLambda(this, [this, Eye, Of](const RfEvent& Event)
				{
					if (bRolls || !HasWaited() || FRules::Text(Event.Text) != Of || static_cast<EHappening>(Event.Kind) != EHappening::CastStart) return;
					Eye->Star = Director->Find(Event.Source);
					if (Eye->Star) Eye->Yaw += Eye->Star->Heading();
					Roll();
				});
			}
		}
	}
}

void ARaidGame::Tick(float Seconds)
{
	Super::Tick(Seconds);
	PlayMusic();
}

void ARaidGame::PlayMusic()
{
	if (!Track || !Director || !Director->Rules()) return;
	const bool bFights = Director->Rules()->Engaged() && !Director->Rules()->State.Over;
	const float Set = FOptions::Get().Music / 100.f;
	if (!Music)
	{
		if (!bFights || Set <= 0) return;
		Music = UGameplayStatics::CreateSound2D(this, Track, 0.f, 1.f, 0.f, nullptr, false, false);
		if (!Music) { Track = nullptr; return; } // a computer without sound
		Music->Play();
	}
	Loud = FMath::FInterpConstantTo(Loud, bFights ? 1.f : 0.f, FApp::GetDeltaTime(), bFights ? 0.7f : 0.35f);
	Music->SetVolumeMultiplier(Loud * Set);
	if (bFights || Loud > 0) return;
	Music->Stop();
	Track = nullptr; // the next fight is another level
}

FString ARaidGame::Doing() const { return Director ? FString::Printf(TEXT("%d raiders, %.1f s into the fight, just after: %ls"), Director->RaidSize(), Director->Now(), *Director->Recent()) : FString(); }
