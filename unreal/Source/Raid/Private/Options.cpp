#include "Options.h"

#include "Engine/Engine.h"
#include "HAL/IConsoleManager.h"
#include "RHIGlobals.h"
#include "GameFramework/GameUserSettings.h"
#include "Misc/CommandLine.h"
#include "Misc/ConfigCacheIni.h"
#include "Misc/Parse.h"
#include "Scalability.h"

namespace { const TCHAR* Section = TEXT("RaidFight.Options"); }

FOptions& FOptions::Get()
{
	static FOptions The;
	static bool bLoaded = false;
	if (bLoaded) return The;
	bLoaded = true;
	GConfig->GetInt(Section, TEXT("Quality"), The.Quality, GGameUserSettingsIni);
	GConfig->GetInt(Section, TEXT("Shadows"), The.Shadows, GGameUserSettingsIni);
	GConfig->GetInt(Section, TEXT("Picture"), The.Picture, GGameUserSettingsIni);
	GConfig->GetInt(Section, TEXT("Window"), The.Window, GGameUserSettingsIni);
	GConfig->GetInt(Section, TEXT("Frames"), The.Frames, GGameUserSettingsIni);
	GConfig->GetInt(Section, TEXT("Pace"), The.Pace, GGameUserSettingsIni);
	GConfig->GetInt(Section, TEXT("Music"), The.Music, GGameUserSettingsIni);
	GConfig->GetInt(Section, TEXT("TutorialTips"), The.Tips, GGameUserSettingsIni);
	GConfig->GetInt(Section, TEXT("Buttons"), The.Buttons, GGameUserSettingsIni);
	if (bool bFew = false; The.Buttons < 0 && GConfig->GetBool(Section, TEXT("Few"), bFew, GGameUserSettingsIni) && bFew) The.Buttons = 1; // from an older version
	GConfig->GetBool(Section, TEXT("Pilot"), The.bPilot, GGameUserSettingsIni);
	GConfig->GetBool(Section, TEXT("Curve"), The.bCurve, GGameUserSettingsIni);
	// for measuring and pictures
	const TCHAR* Line = FCommandLine::Get();
	FParse::Value(Line, TEXT("-FightQuality="), The.Quality);
	FParse::Value(Line, TEXT("-FightShadows="), The.Shadows);
	The.Shadows = FMath::Clamp(The.Shadows, -1, 1);
	FParse::Value(Line, TEXT("-FightPicture="), The.Picture);
	if (FString Bench; FParse::Value(Line, TEXT("-FightBench="), Bench)) The.Frames = 0;
	The.Quality = FMath::Clamp(The.Quality, 0, 3);
	The.Picture = FMath::Clamp(The.Picture, 50, 100);
	The.Window = FMath::Clamp(The.Window, 0, 2);
	The.Pace = FMath::Clamp(The.Pace, 40, 100);
	The.Music = FMath::Clamp(The.Music, 0, 100);
	The.Apply();
	return The;
}

void FOptions::Apply() const
{
	Scalability::FQualityLevels Levels;
	Levels.SetFromSingleQualityLevel(Quality);
	if (Shadows >= 0) Levels.SetShadowQuality(FMath::Min(Quality, Shadows));
	Levels.SetTextureQuality(FMath::Max(Quality, 2)); // costs memory, not speed
	Levels.ResolutionQuality = Picture;
	Scalability::SetQualityLevels(Levels);
	// The stock 800 MB pool thrashes when portraits and the room are both resident.
	const uint64 DedicatedMB = GRHIGlobals.GpuInfo.DedicatedVideoMemory / (1024 * 1024);
	if (DedicatedMB >= 4096)
		if (IConsoleVariable* Pool = IConsoleManager::Get().FindConsoleVariable(TEXT("r.Streaming.PoolSize")))
		{
			const int32 Budget = FMath::Min(3072, (int32)(DedicatedMB / 4));
			if (Pool->GetInt() > 0 && Pool->GetInt() < Budget) Pool->Set(Budget, ECVF_SetByScalability);
		}
	if (GEngine) GEngine->SetMaxFPS(Frames);
	Place();
}

void FOptions::Place() const
{
	static int32 Placed = INDEX_NONE;
	UGameUserSettings* Screen = GEngine && !GIsEditor ? GEngine->GetGameUserSettings() : nullptr;
	const TCHAR* Line = FCommandLine::Get();
	if (!Screen || Placed == Window || FParse::Param(Line, TEXT("windowed")) || FParse::Param(Line, TEXT("RenderOffscreen"))) return;
	const EWindowMode::Type Mode = EWindowMode::ConvertIntToWindowMode(Window);
	const bool bStart = Placed == INDEX_NONE;
	Placed = Window;
	if (bStart && Mode == EWindowMode::Windowed && Screen->GetFullscreenMode() == Mode) return; // it keeps the size it was dragged to
	const FIntPoint All = Screen->GetDesktopResolution();
	if (All.X <= 0) return;
	Screen->SetFullscreenMode(Mode);
	Screen->SetScreenResolution(Mode == EWindowMode::Windowed ? All * 4 / 5 : All);
	Screen->ApplyResolutionSettings(false);
	Screen->ConfirmVideoMode();
	Screen->SaveSettings();
}

void FOptions::Settle(int32 Reached)
{
	if (Buttons >= 0) return;
	Buttons = Reached > 0 ? 2 : 0;
	Save();
}

void FOptions::Save() const
{
	GConfig->SetInt(Section, TEXT("Quality"), Quality, GGameUserSettingsIni);
	GConfig->SetInt(Section, TEXT("Shadows"), Shadows, GGameUserSettingsIni);
	GConfig->SetInt(Section, TEXT("Picture"), Picture, GGameUserSettingsIni);
	GConfig->SetInt(Section, TEXT("Window"), Window, GGameUserSettingsIni);
	GConfig->SetInt(Section, TEXT("Frames"), Frames, GGameUserSettingsIni);
	GConfig->SetInt(Section, TEXT("Pace"), Pace, GGameUserSettingsIni);
	GConfig->SetInt(Section, TEXT("Music"), Music, GGameUserSettingsIni);
	GConfig->SetInt(Section, TEXT("TutorialTips"), Tips, GGameUserSettingsIni);
	if (Buttons >= 0) GConfig->SetInt(Section, TEXT("Buttons"), Buttons, GGameUserSettingsIni);
	GConfig->SetBool(Section, TEXT("Pilot"), bPilot, GGameUserSettingsIni);
	GConfig->SetBool(Section, TEXT("Curve"), bCurve, GGameUserSettingsIni);
	GConfig->Flush(false, GGameUserSettingsIni);
}
