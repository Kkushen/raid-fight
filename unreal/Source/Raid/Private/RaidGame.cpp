#include "RaidGame.h"

#include "Camera/CameraComponent.h"
#include "DynamicRHI.h"
#include "Engine/World.h"
#include "FightDirector.h"
#include "GameFramework/PlayerController.h"
#include "HAL/PlatformMisc.h"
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
		if (Player->WasInputKeyJustPressed(EKeys::MouseScrollUp)) WantDistance *= 0.88f;
		if (Player->WasInputKeyJustPressed(EKeys::MouseScrollDown)) WantDistance *= 1.14f;
		WantDistance = FMath::Clamp(WantDistance, 350.f, 5000.f);
		const FVector Ahead = FRotator(0, Yaw, 0).Vector(), Right = FRotator(0, Yaw + 90, 0).Vector();
		FVector Go = FVector::ZeroVector;
		if (Player->IsInputKeyDown(EKeys::W)) Go += Ahead;
		if (Player->IsInputKeyDown(EKeys::S)) Go -= Ahead;
		if (Player->IsInputKeyDown(EKeys::D)) Go += Right;
		if (Player->IsInputKeyDown(EKeys::A)) Go -= Right;
		Shift += Go.GetSafeNormal() * Seconds * Distance;
		if (Player->WasInputKeyJustPressed(EKeys::SpaceBar)) Shift = FVector::ZeroVector;
	}
	const FVector Want = Director->Middle() + FVector(0, 0, 110);
	Focus = bSettled ? FMath::VInterpTo(Focus, Want, Seconds, 2.2f) : Want;
	Distance = bSettled ? FMath::FInterpTo(Distance, WantDistance, Seconds, 8) : WantDistance;
	bSettled = true;
	const FRotator Look(Pitch, Yaw, 0);
	SetActorLocationAndRotation(Focus + Shift - Look.Vector() * Distance, Look);
}

ARaidGame::ARaidGame()
{
	PrimaryActorTick.bCanEverTick = true;
	DefaultPawnClass = AFightCamera::StaticClass();
}

void ARaidGame::BeginPlay()
{
	Super::BeginPlay();
	const TCHAR* Line = FCommandLine::Get();
	FString Boss = TEXT("morvane");
	int32 Size = 5, Seed = 7;
	float At = 0, Yaw = 25, Pitch = -32, Far = 0;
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

	Director = GetWorld()->SpawnActor<AFightDirector>();
	if (!Director->Begin(Boss, Size, Seed, At)) { UE_LOGF(LogRaid, Error, "No fight."); return; }
	if (APlayerController* Player = GetWorld()->GetFirstPlayerController())
	{
		Player->bShowMouseCursor = true;
		if (AFightCamera* Eye = Cast<AFightCamera>(Player->GetPawn()))
		{
			Eye->Director = Director;
			Eye->Yaw = Yaw;
			Eye->Pitch = Pitch;
			Eye->WantDistance = Far > 0 ? Far : 900 + 260 * FMath::Sqrt((float)Size);
		}
	}
}

void ARaidGame::Tick(float Seconds)
{
	Super::Tick(Seconds);
	Lived += Seconds;
	if (!Shot.IsEmpty() && !bShotTaken && Lived >= Wait) { FScreenshotRequest::RequestScreenshot(Shot, false, false); bShotTaken = true; }
	if (Bench > 0 && Lived >= Wait)
	{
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
