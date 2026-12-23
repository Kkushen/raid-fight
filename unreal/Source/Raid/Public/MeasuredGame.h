#pragma once

#include "CoreMinimal.h"
#include "GameFramework/GameModeBase.h"
#include "MeasuredGame.generated.h"

/**
 * A game that can be looked at from the command line: -FightShot=file.png -FightWait=4 takes a picture after four
 * seconds, -FightBench=20 measures for twenty. Both write to the log and close the game.
 */
UCLASS(Abstract)
class RAID_API AMeasuredGame : public AGameModeBase
{
	GENERATED_BODY()

public:
	AMeasuredGame();
	virtual void Tick(float Seconds) override;

protected:
	/** What is going on, for the log. */
	virtual FString Doing() const { return FString(); }
	bool IsMeasuring() const { return Bench > 0; }

private:
	void Report();

	TArray<float> Frames, GameTimes, DrawTimes, GpuTimes;
	FString Shot;
	float Lived = 0, Wait = 4, Bench = 0;
	bool bShotTaken = false;
};
