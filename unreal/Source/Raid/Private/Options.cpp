#include "Options.h"

#include "Engine/Engine.h"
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
	GConfig->GetInt(Section, TEXT("Picture"), The.Picture, GGameUserSettingsIni);
	GConfig->GetInt(Section, TEXT("Frames"), The.Frames, GGameUserSettingsIni);
	GConfig->GetInt(Section, TEXT("Pace"), The.Pace, GGameUserSettingsIni);
	GConfig->GetInt(Section, TEXT("Buttons"), The.Buttons, GGameUserSettingsIni);
	if (bool bFew = false; The.Buttons < 0 && GConfig->GetBool(Section, TEXT("Few"), bFew, GGameUserSettingsIni) && bFew) The.Buttons = 1; // from an older version
	GConfig->GetBool(Section, TEXT("Pilot"), The.bPilot, GGameUserSettingsIni);
	GConfig->GetBool(Section, TEXT("Curve"), The.bCurve, GGameUserSettingsIni);
	// for measuring and pictures
	const TCHAR* Line = FCommandLine::Get();
	FParse::Value(Line, TEXT("-FightQuality="), The.Quality);
	FParse::Value(Line, TEXT("-FightPicture="), The.Picture);
	if (FString Bench; FParse::Value(Line, TEXT("-FightBench="), Bench)) The.Frames = 0;
	The.Quality = FMath::Clamp(The.Quality, 0, 3);
	The.Picture = FMath::Clamp(The.Picture, 50, 100);
	The.Pace = FMath::Clamp(The.Pace, 40, 100);
	The.Apply();
	return The;
}

void FOptions::Apply() const
{
	Scalability::FQualityLevels Levels;
	Levels.SetFromSingleQualityLevel(Quality);
	Levels.SetTextureQuality(FMath::Max(Quality, 2)); // costs memory, not speed
	Levels.ResolutionQuality = Picture;
	Scalability::SetQualityLevels(Levels);
	if (GEngine) GEngine->SetMaxFPS(Frames);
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
	GConfig->SetInt(Section, TEXT("Picture"), Picture, GGameUserSettingsIni);
	GConfig->SetInt(Section, TEXT("Frames"), Frames, GGameUserSettingsIni);
	GConfig->SetInt(Section, TEXT("Pace"), Pace, GGameUserSettingsIni);
	if (Buttons >= 0) GConfig->SetInt(Section, TEXT("Buttons"), Buttons, GGameUserSettingsIni);
	GConfig->SetBool(Section, TEXT("Pilot"), bPilot, GGameUserSettingsIni);
	GConfig->SetBool(Section, TEXT("Curve"), bCurve, GGameUserSettingsIni);
	GConfig->Flush(false, GGameUserSettingsIni);
}
