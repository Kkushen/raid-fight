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
	GConfig->GetBool(Section, TEXT("Few"), The.bFew, GGameUserSettingsIni);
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

void FOptions::Save() const
{
	GConfig->SetInt(Section, TEXT("Quality"), Quality, GGameUserSettingsIni);
	GConfig->SetInt(Section, TEXT("Picture"), Picture, GGameUserSettingsIni);
	GConfig->SetInt(Section, TEXT("Frames"), Frames, GGameUserSettingsIni);
	GConfig->SetInt(Section, TEXT("Pace"), Pace, GGameUserSettingsIni);
	GConfig->SetBool(Section, TEXT("Few"), bFew, GGameUserSettingsIni);
	GConfig->SetBool(Section, TEXT("Curve"), bCurve, GGameUserSettingsIni);
	GConfig->Flush(false, GGameUserSettingsIni);
}
