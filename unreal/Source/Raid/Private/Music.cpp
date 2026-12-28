#include "Music.h"

#include "Interfaces/IAudioFormat.h"
#include "Misc/FileHelper.h"
#include "Misc/Paths.h"

DEFINE_LOG_CATEGORY_STATIC(LogMusic, Log, All);

UMusic::UMusic(const FObjectInitializer& Object) : Super(Object)
{
	Duration = INDEFINITELY_LOOPING_DURATION;
	bLooping = false; // the reader starts over on its own, without a gap
	VirtualizationMode = EVirtualizationMode::PlayWhenSilent; // or it would be gone after a moment at volume zero
}

UMusic* UMusic::Load(UObject* Outer, const FString& Name)
{
	const FString Path = FPaths::ProjectDir() / TEXT("Interface/Music") / Name + TEXT(".ogg");
	UMusic* Is = NewObject<UMusic>(Outer);
	if (!FFileHelper::LoadFileToArray(Is->File, *Path, FILEREAD_Silent)) { UE_LOGF(LogMusic, Warning, "No music: %ls", *Path); return nullptr; }
	LoadVorbisLibraries();
	Is->Reader = MakeUnique<FVorbisAudioInfo>();
	FSoundQualityInfo About;
	FMemory::Memzero(About);
	if (!Is->Reader->ReadCompressedInfo(Is->File.GetData(), Is->File.Num(), &About) || About.SampleDataSize == 0 || About.NumChannels < 1 || About.NumChannels > 2)
	{
		UE_LOGF(LogMusic, Warning, "Can't read this music: %ls", *Path);
		return nullptr;
	}
	Is->NumChannels = About.NumChannels;
	Is->SetSampleRate(About.SampleRate);
	return Is;
}

int32 UMusic::OnGeneratePCMAudio(TArray<uint8>& Out, int32 Samples)
{
	if (!Reader) return 0;
	Out.SetNumUninitialized(Samples * sizeof(int16), EAllowShrinking::No);
	Reader->ReadCompressedData(Out.GetData(), true, Out.Num());
	return Samples;
}
