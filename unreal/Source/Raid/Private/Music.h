#pragma once

#include "CoreMinimal.h"
#include "Decoders/VorbisAudioInfo.h"
#include "Sound/SoundWaveProcedural.h"
#include "Music.generated.h"

/**
 * A piece of music from unreal/Interface/Music that starts over for as long as it plays.
 * Read from the file while the game runs, like the pictures, so that another track needs no new pack.
 */
UCLASS(Transient)
class UMusic : public USoundWaveProcedural
{
	GENERATED_BODY()

public:
	UMusic(const FObjectInitializer& Object);
	/** The file without its ending. Null if there is none, or it can't be read. */
	static UMusic* Load(UObject* Outer, const FString& Name);
	/** Called by the sound thread whenever it needs more. */
	virtual int32 OnGeneratePCMAudio(TArray<uint8>& Out, int32 Samples) override;

private:
	float Gain = 1.f;
	TArray<uint8> File; // the reader looks into it for as long as it lives
	TUniquePtr<FVorbisAudioInfo> Reader;
};
