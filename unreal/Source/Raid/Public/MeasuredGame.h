#pragma once

#include "CoreMinimal.h"
#include "GameFramework/GameModeBase.h"
#include "MeasuredGame.generated.h"

/**
 * A game that can be looked at from the command line: -FightShot=file.png -FightWait=4 takes a picture after four
 * seconds, with -FightFilm=8 -FightEvery=0.2 eight of them. -FightBench=20 measures for twenty seconds. Both write to the log and close the game.
 * -RaidClock writes down every wait a player can feel, from the start on and through every loading screen, next to the keys a script presses.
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
	bool HasWaited() const { return Lived >= Wait; }
	/** The film starts now, or with -FightWait if nobody calls this. */
	void Roll() { Wait = Lived; bRolls = true; }
	bool bRolls = true;

private:
	void Report();
	void Clock();

	TArray<float> Frames, GameTimes, DrawTimes, GpuTimes;
	FString Shot;
	int32 WindowStart = 0;
	float WindowTime = 0;
	float Lived = 0, Wait = 4, Bench = 0;
	bool bShotTaken = false;
	int32 Film = 0, Filmed = 0;
	float Every = 0.2f;
};
