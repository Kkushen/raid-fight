#pragma once

#include "CoreMinimal.h"
#include "GameFramework/GameModeBase.h"
#include "GameFramework/Pawn.h"
#include "RaidGame.generated.h"

class AFightDirector;
class UCameraComponent;

/** Looks at the fight from above. Drag with the right button to turn, wheel to zoom, arrow keys to move, Home to go back. */
UCLASS(Transient)
class RAID_API AFightCamera : public APawn
{
	GENERATED_BODY()

public:
	AFightCamera();
	virtual void Tick(float Seconds) override;
	void Turn(const FVector2D& Degrees);

	UPROPERTY(VisibleAnywhere, Category = "Raid") TObjectPtr<UCameraComponent> Camera;
	UPROPERTY(Transient) TObjectPtr<AFightDirector> Director;
	/** Fixed place to look from, for pictures of a level. */
	TArray<float> Eye;
	float Distance = 1500, Zoom = 1, Fixed = 0, Pitch = -32, Yaw = 25;

private:
	FVector Focus = FVector::ZeroVector, Shift = FVector::ZeroVector;
	bool bSettled = false;
};

/**
 * Starts the fight the command line asks for:
 * -FightBoss=morvane -FightSize=5 -FightSeed=7 -FightAt=20, and to look at the result
 * -FightShot=file.png -FightWait=4 or -FightBench=20 (seconds), which write to the log and close the game.
 */
UCLASS()
class RAID_API ARaidGame : public AGameModeBase
{
	GENERATED_BODY()

public:
	ARaidGame();
	virtual void BeginPlay() override;
	virtual void Tick(float Seconds) override;

private:
	void Report();

	UPROPERTY(Transient) TObjectPtr<AFightDirector> Director;
	TArray<float> Frames, GameTimes, DrawTimes, GpuTimes;
	FString Shot;
	float Lived = 0, Wait = 4, Bench = 0;
	bool bShotTaken = false;
};
