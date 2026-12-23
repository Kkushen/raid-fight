#include "RaidGame.h"

#include "Camera/CameraComponent.h"
#include "DynamicRHI.h"
#include "Engine/World.h"
#include "FightDirector.h"
#include "FightHud.h"
#include "GameFramework/PlayerController.h"
#include "HAL/PlatformMisc.h"
#include "Misc/App.h"
#include "Misc/CommandLine.h"
#include "Misc/Parse.h"
#include "RaidCommander.h"
#include "RenderTimer.h"
#include "Rules.h"
#include "UnrealClient.h"

DEFINE_LOG_CATEGORY_STATIC(LogRaid, Log, All);

AFightCamera::AFightCamera()
{
	PrimaryActorTick.bCanEverTick = true;
	PrimaryActorTick.TickGroup = TG_PostUpdateWork;
	PrimaryActorTick.bTickEvenWhenPaused = true;
	Camera = CreateDefaultSubobject<UCameraComponent>(TEXT("Camera"));
	RootComponent = Camera;
	Camera->FieldOfView = 62;
}

void AFightCamera::Turn(const FVector2D& By)
{
	Yaw += By.X;
	Pitch = FMath::Clamp(Pitch - By.Y, -80.f, -8.f);
}

void AFightCamera::Tick(float Seconds)
{
	Super::Tick(Seconds);
	if (Eye.Num() == 5) { SetActorLocationAndRotation(FVector(Eye[0], Eye[1], Eye[2]), FRotator(Eye[3], Eye[4], 0)); return; }
	if (!Director) return;
	if (ARaidCommander* Leader = Cast<ARaidCommander>(GetController())) Leader->ShowMarks(Seconds);
	if (APlayerController* Player = Cast<APlayerController>(GetController()))
	{
		if (Player->WasInputKeyJustPressed(EKeys::MouseScrollUp)) Zoom *= 0.88f;
		if (Player->WasInputKeyJustPressed(EKeys::MouseScrollDown)) Zoom *= 1.14f;
		Zoom = FMath::Clamp(Zoom, 0.25f, 2.5f);
		const FVector Ahead = FRotator(0, Yaw, 0).Vector(), Right = FRotator(0, Yaw + 90, 0).Vector();
		FVector Go = FVector::ZeroVector;
		if (Player->IsInputKeyDown(EKeys::Up)) Go += Ahead;
		if (Player->IsInputKeyDown(EKeys::Down)) Go -= Ahead;
		if (Player->IsInputKeyDown(EKeys::Right)) Go += Right;
		if (Player->IsInputKeyDown(EKeys::Left)) Go -= Right;
		Shift += Go.GetSafeNormal() * Seconds * Distance;
		if (Player->WasInputKeyJustPressed(EKeys::Home)) Shift = FVector::ZeroVector;
	}
	float Reach = 0;
	const FVector Middle = Director->Middle(&Reach);
	// far enough to see everyone, without breathing along with every step
	const float WantDistance = Fixed > 0 ? Fixed : FMath::Clamp(850 + Reach * 1.2f, 1300.f, 3400.f) * Zoom * (Director->Rules()->Engaged() ? 1 : Director->Arrived() ? 1.4f : 2.1f); // wide while they walk in
	const FVector Want = Middle + FVector(0, 0, 110);
	Focus = bSettled ? FMath::VInterpTo(Focus, Want, Seconds, 2.2f) : Want;
	Distance = bSettled ? FMath::FInterpTo(Distance, WantDistance, Seconds, 2.5f) : WantDistance;
	bSettled = true;
	const FRotator Look(Pitch, Yaw, 0);
	const float Shake = FMath::Square(Director->Shaking()) * 45, Beat = GetWorld()->GetRealTimeSeconds();
	const FVector Jolt(FMath::Sin(Beat * 47) * Shake, FMath::Sin(Beat * 39 + 1) * Shake, FMath::Sin(Beat * 53 + 2) * Shake);
	SetActorLocationAndRotation(Focus + Shift - Look.Vector() * Distance + Jolt, Look);
}

ARaidGame::ARaidGame()
{
	PrimaryActorTick.bCanEverTick = true;
	PrimaryActorTick.bTickEvenWhenPaused = true; // pictures of a paused fight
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
	FParse::Value(Line, TEXT("-FightSeed="), Seed);
	FParse::Value(Line, TEXT("-FightAt="), At);
	FParse::Value(Line, TEXT("-FightShot="), Shot);
	FParse::Value(Line, TEXT("-FightWait="), Wait);
	FParse::Value(Line, TEXT("-FightBench="), Bench);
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
	Director = GetWorld()->SpawnActor<AFightDirector>();
	Director->bLead = Bench > 0 || FParse::Param(Line, TEXT("FightLead"));
	if (!Director->Begin(Boss, Size, Seed, At, Bench <= 0 && At <= 0 && !FParse::Param(Line, TEXT("FightNow")))) { UE_LOGF(LogRaid, Error, "No fight."); return; }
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
		}
	}
}

void ARaidGame::Tick(float Seconds)
{
	Super::Tick(Seconds);
	Lived += FMath::Min(0.4, FApp::GetDeltaTime()); // on the clock of the player, who does not slow down
	if (!Shot.IsEmpty() && !bShotTaken && Lived >= Wait) { FScreenshotRequest::RequestScreenshot(Shot, true, false); bShotTaken = true; }
	if (Bench > 0 && Lived >= Wait)
	{
		if (FApp::GetDeltaTime() > 0.02) UE_LOGF(LogRaid, Display, "SLOW %.1f ms at %.1f s of the fight, just after: %ls", FApp::GetDeltaTime() * 1000, Director->Now(), *Director->Recent());
		Frames.Add(Seconds * 1000);
		GameTimes.Add(FPlatformTime::ToMilliseconds(GGameThreadTime));
		DrawTimes.Add(FPlatformTime::ToMilliseconds(GRenderThreadTime));
		GpuTimes.Add(FPlatformTime::ToMilliseconds(RHIGetGPUFrameCycles()));
	}
	if (Bench > 0 ? Lived >= Wait + Bench : bShotTaken && Lived >= Wait + 1.5f)
	{
		if (Bench > 0) Report();
		FPlatformMisc::RequestExit(false);
	}
}

void ARaidGame::Report()
{
	auto Line = [](const TCHAR* Name, TArray<float>& Of)
	{
		if (Of.IsEmpty()) return;
		Of.Sort();
		float Sum = 0;
		for (float V : Of) Sum += V;
		auto At = [&](float Part) { return Of[FMath::Clamp(int32(Of.Num() * Part), 0, Of.Num() - 1)]; };
		UE_LOGF(LogRaid, Display, "BENCH %ls: mean %.2f, half under %.2f, 95%% under %.2f, 99%% under %.2f, worst %.2f ms", Name, Sum / Of.Num(), At(0.5f), At(0.95f), At(0.99f), Of.Last());
	};
	UE_LOGF(LogRaid, Display, "BENCH %d raiders, %d frames", Director->RaidSize(), Frames.Num());
	Line(TEXT("frame"), Frames); Line(TEXT("game thread"), GameTimes); Line(TEXT("render thread"), DrawTimes); Line(TEXT("gpu"), GpuTimes);
}
