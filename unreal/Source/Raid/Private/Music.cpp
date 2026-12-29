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
	// Follow the loudness of the loop slowly. Keep stereo balance and leave silence alone.
	int16* PCM = reinterpret_cast<int16*>(Out.GetData());
	double Sum = 0;
	for (int32 i = 0; i < Samples; i++) Sum += (double)PCM[i] * PCM[i];
	const float Rms = FMath::Sqrt(Sum / FMath::Max(1, Samples));
	const float Goal = Rms < 120 ? 1.f : FMath::Clamp(3600.f / Rms, 0.45f, 1.25f);
	const float BufferSeconds = Samples / (float)(NumChannels * FMath::Max(1, (int32)GetSampleRateForCurrentPlatform()));
	const float Next = FMath::Lerp(Gain, Goal, 1.f - FMath::Exp(-BufferSeconds * (Goal < Gain ? 6.f : 0.6f)));
	for (int32 i = 0; i < Samples; i++)
	{
		const float V = PCM[i] * FMath::Lerp(Gain, Next, (float)i / Samples);
		const float Peak = FMath::Max(0.f, FMath::Abs(V) - 26000.f);
		PCM[i] = (int16)(Peak > 0 ? FMath::Sign(V) * (26000.f + 6700.f * Peak / (6700.f + Peak)) : V);
	}
	Gain = Next;
	return Samples;
}
