#include "MeasuredGame.h"

#include "DynamicRHI.h"
#include "HAL/PlatformMisc.h"
#include "Misc/App.h"
#include "Misc/CommandLine.h"
#include "Misc/Parse.h"
#include "RenderTimer.h"
#include "UnrealClient.h"

DEFINE_LOG_CATEGORY_STATIC(LogRaid, Log, All);

AMeasuredGame::AMeasuredGame()
{
	PrimaryActorTick.bCanEverTick = true;
	PrimaryActorTick.bTickEvenWhenPaused = true; // pictures of a paused fight
	const TCHAR* Line = FCommandLine::Get();
	FParse::Value(Line, TEXT("-FightShot="), Shot);
	FParse::Value(Line, TEXT("-FightWait="), Wait);
	FParse::Value(Line, TEXT("-FightBench="), Bench);
	FParse::Value(Line, TEXT("-FightFilm="), Film);
	FParse::Value(Line, TEXT("-FightEvery="), Every);
}

void AMeasuredGame::Clock()
{
	static const bool bOn = FParse::Param(FCommandLine::Get(), TEXT("RaidClock"));
	if (!bOn) return;
	static double Last = 0;       // of the last picture, also in the level before this one
	static FString Where;
	static int32 Smooth = 0;
	const double Now = FPlatformTime::Seconds(), Took = (Now - (Last > 0 ? Last : GStartTime)) * 1000;
	const FString Here = GetWorld()->GetMapName();
	if (Here != Where) { UE_LOGF(LogRaid, Display, "CLOCK %.0f ms until the first picture of %ls", Took, *Here); }
	else if (Took > 25) { UE_LOGF(LogRaid, Display, "CLOCK %.0f ms after %d smooth frames (game %.0f, render %.0f, gpu %.0f): %ls", Took, Smooth, FPlatformTime::ToMilliseconds(GGameThreadTime), FPlatformTime::ToMilliseconds(GRenderThreadTime), FPlatformTime::ToMilliseconds(RHIGetGPUFrameCycles()), *Doing()); }
	Smooth = Took > 25 ? 0 : Smooth + 1;
	Where = Here;
	Last = Now;
}

void AMeasuredGame::Tick(float Seconds)
{
	Super::Tick(Seconds);
	Clock();
	Lived += FMath::Min(0.4, FApp::GetDeltaTime()); // on the clock of the player, who does not slow down
	if (Film > 0 && bRolls && Lived >= Wait + Filmed * Every)
	{
		if (Filmed == Film) { FPlatformMisc::RequestExit(false); return; }
		FScreenshotRequest::RequestScreenshot(FString::Printf(TEXT("%ls_%02d.png"), *FPaths::GetBaseFilename(Shot, false), Filmed++), true, false);
		return;
	}
	if (Film > 0) return;
	if (!Shot.IsEmpty() && Bench <= 0 && !bShotTaken && Lived >= Wait) { FScreenshotRequest::RequestScreenshot(Shot, true, false); bShotTaken = true; }
	if (Bench > 0 && Lived >= Wait)
	{
		if (FApp::GetDeltaTime() > 0.02) UE_LOGF(LogRaid, Display, "SLOW %.1f ms: %ls", FApp::GetDeltaTime() * 1000, *Doing());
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

void AMeasuredGame::Report()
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
	UE_LOGF(LogRaid, Display, "BENCH %d frames, %ls", Frames.Num(), *Doing());
	Line(TEXT("frame"), Frames); Line(TEXT("game thread"), GameTimes); Line(TEXT("render thread"), DrawTimes); Line(TEXT("gpu"), GpuTimes);
}
