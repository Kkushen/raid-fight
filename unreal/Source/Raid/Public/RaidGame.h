#pragma once

#include "CoreMinimal.h"
#include "MeasuredGame.h"
#include "GameFramework/Pawn.h"
#include "RaidGame.generated.h"

class AFightDirector;
class AFighter;
class UAudioComponent;
class UCameraComponent;
class UMusic;

/** Looks at the fight from above. Drag with the right button to turn, wheel to zoom, arrow keys to move, Home to go back. */
UCLASS(Transient)
class RAID_API AFightCamera : public APawn
{
	GENERATED_BODY()

public:
	AFightCamera();
	virtual void Tick(float Seconds) override;
	void Turn(const FVector2D& Degrees);
	/** Moves over the ground, as if the mouse held on to it. */
	void Drag(const FVector2D& Pixels, float High);

	UPROPERTY(VisibleAnywhere, Category = "Raid") TObjectPtr<UCameraComponent> Camera;
	UPROPERTY(Transient) TObjectPtr<AFightDirector> Director;
	/** Fixed place to look from, for pictures of a level. */
	TArray<float> Eye;
	/** Looks at this one instead of the whole raid. */
	UPROPERTY(Transient) TObjectPtr<const AFighter> Star;
	float Distance = 1500, Zoom = 1, Fixed = 0, Pitch = -32, Yaw = 25;

private:
	/** How far to look aside so that this place is not behind the panels at the edges of the screen. */
	FVector Lean(const FVector& From, const FVector& Place) const;

	FVector Focus = FVector::ZeroVector, Shift = FVector::ZeroVector;
	float ZoomTime = 0;
	float LeanZoom = 1; // stays as it was while the player has moved the view
	bool bSettled = false;
};

/**
 * Starts the fight the lounge or the command line asks for:
 * -FightBoss=morvane -FightSize=5 -FightSeed=7 -FightAt=20
 * -FightFilm=8 -FightOf=pyroblast films the first pyroblast after -FightWait from close by
 */
UCLASS()
class RAID_API ARaidGame : public AMeasuredGame
{
	GENERATED_BODY()

public:
	ARaidGame();
	virtual void BeginPlay() override;
	virtual void Tick(float Seconds) override;

protected:
	virtual FString Doing() const override;

private:
	/** From the pull until the fight is over, on the clock of the player: it goes on while time is slow or stands still. */
	void PlayMusic();

	UPROPERTY(Transient) TObjectPtr<AFightDirector> Director;
	UPROPERTY(Transient) TObjectPtr<UMusic> Track;
	UPROPERTY(Transient) TObjectPtr<UAudioComponent> Music;
	float Loud = 0; // how far it has come up, 0 to 1
};
