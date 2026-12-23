#pragma once

#include "CoreMinimal.h"
#include "GameFramework/PlayerController.h"
#include "HandPlayer.generated.h"

/** A player with a free mouse. Tests can play its part from the command line. */
UCLASS(Abstract)
class RAID_API AHandPlayer : public APlayerController
{
	GENERATED_BODY()

public:
	AHandPlayer();
	virtual void BeginPlay() override;
	virtual void PlayerTick(float Seconds) override;

	FVector2D Mouse = FVector2D::ZeroVector; // in pixels

private:
	void RunTry(float Seconds);

	// -FightTry="3:F1;4:To@960/500;4.1:LeftMouseButton" presses real keys at those seconds, for tests without a player
	struct FTry { float At; FString What; };
	TArray<FTry> Tries;
	TArray<FKey> Held;
	float Lived = 0;
	bool bTestMouse = false;
};
