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

	virtual void ShowOptions(bool bShow) { bOptions = bShow; }
	bool bOptions = false;                   // the settings are open
	/** Letters are for a text now, and no shortcuts. */
	virtual bool Types() const { return false; }

protected:
	/** The settings had this frame's keys and clicks. */
	bool bTaken = false;

private:
	void RunTry(float Seconds);
	void Plan(const FString& Script);

	// -FightTry="3:F1;4:To@960/500;4.1:LeftMouseButton" presses real keys at those seconds, for tests without a player
	// -FightAsk=file does the same with whatever is written into that file while the game runs, "Shot@file.png" and "Quit" included
	struct FTry { float At; FString What; };
	TArray<FTry> Tries;
	TArray<FKey> Held;
	FString Asks;
	float Lived = 0;
	bool bTestMouse = false;
};
