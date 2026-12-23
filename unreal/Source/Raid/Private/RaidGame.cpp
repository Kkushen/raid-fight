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
#include "RenderTimer.h"
#include "UnrealClient.h"

DEFINE_LOG_CATEGORY_STATIC(LogRaid, Log, All);

AFightCamera::AFightCamera()
{
	PrimaryActorTick.bCanEverTick = true;
	PrimaryActorTick.TickGroup = TG_PostUpdateWork;
	Camera = CreateDefaultSubobject<UCameraComponent>(TEXT("Camera"));
	RootComponent = Camera;
	Camera->FieldOfView = 50;
}

void AFightCamera::Tick(float Seconds)
{
	Super::Tick(Seconds);
	if (Eye.Num() == 5) { SetActorLocationAndRotation(FVector(Eye[0], Eye[1], Eye[2]), FRotator(Eye[3], Eye[4], 0)); return; }
	if (!Director) return;
	if (APlayerController* Player = Cast<APlayerController>(GetController()))
	{
		float X = 0, Y = 0;
		if (Player->IsInputKeyDown(EKeys::RightMouseButton))
		{
			Player->GetInputMouseDelta(X, Y);
			Yaw += X * 2.5f;
			Pitch = FMath::Clamp(Pitch + Y * 2.5f, -80.f, -8.f);
		}
		if (Player->WasInputKeyJustPressed(EKeys::MouseScrollUp)) Zoom *= 0.88f;
		if (Player->WasInputKeyJustPressed(EKeys::MouseScrollDown)) Zoom *= 1.14f;
		Zoom = FMath::Clamp(Zoom, 0.25f, 2.5f);
		const FVector Ahead = FRotator(0, Yaw, 0).Vector(), Right = FRotator(0, Yaw + 90, 0).Vector();
		FVector Go = FVector::ZeroVector;
		if (Player->IsInputKeyDown(EKeys::W)) Go += Ahead;
		if (Player->IsInputKeyDown(EKeys::S)) Go -= Ahead;
		if (Player->IsInputKeyDown(EKeys::D)) Go += Right;
		if (Player->IsInputKeyDown(EKeys::A)) Go -= Right;
		Shift += Go.GetSafeNormal() * Seconds * Distance;
		if (Player->WasInputKeyJustPressed(EKeys::SpaceBar)) Shift = FVector::ZeroVector;
	}
	float Reach = 0;
	const FVector Middle = Director->Middle(&Reach);
	// far enough to see everyone, without breathing along with every step
	const float WantDistance = Fixed > 0 ? Fixed : FMath::Clamp(1000 + Reach * 1.55f, 1500.f, 4200.f) * Zoom;
	const FVector Want = Middle + FVector(0, 0, 110);
	Focus = bSettled ? FMath::VInterpTo(Focus, Want, Seconds, 2.2f) : Want;
	Distance = bSettled ? FMath::FInterpTo(Distance, WantDistance, Seconds, 2.5f) : WantDistance;
	bSettled = true;
	const FRotator Look(Pitch, Yaw, 0);
	SetActorLocationAndRotation(Focus + Shift - Look.Vector() * Distance, Look);
}

ARaidGame::ARaidGame()
{
	PrimaryActorTick.bCanEverTick = true;
	DefaultPawnClass = AFightCamera::StaticClass();
	HUDClass = AFightHud::StaticClass();
}

void ARaidGame::BeginPlay()
{
	Super::BeginPlay();
	const TCHAR* Line = FCommandLine::Get();
	FString Boss = TEXT("morvane");
	int32 Size = 5, Seed = 7;
	float At = 0, Yaw = 25, Pitch = -27, Far = 0;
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
	if (!Director->Begin(Boss, Size, Seed, At)) { UE_LOGF(LogRaid, Error, "No fight."); return; }
	if (APlayerController* Player = GetWorld()->GetFirstPlayerController())
	{
		Player->bShowMouseCursor = true;
		if (AFightHud* Hud = Cast<AFightHud>(Player->GetHUD())) Hud->Director = Director;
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
	Lived += Seconds;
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
