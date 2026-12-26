#pragma once

#include "CoreMinimal.h"
#include "Fighter.h"
#include "GameFramework/GameModeBase.h"
#include "GameFramework/HUD.h"
#include "GameFramework/Pawn.h"
#include "HandPlayer.h"
#include "LookGame.generated.h"

class ASkeletalMeshActor;
class UCameraComponent;

/** Only there so that scripts can press keys here too. */
UCLASS()
class RAID_API ALookPlayer : public AHandPlayer
{
	GENERATED_BODY()
};

/** Shows every character with every outfit and every animation. Opens from the training yard. */
UCLASS(Transient)
class RAID_API ALookGame : public AGameModeBase
{
	GENERATED_BODY()

public:
	ALookGame();
	virtual void BeginPlay() override;
	static void Open(const UObject* From);
	/** Every row an animation, every column a moment of it. */
	void LayOut(const FString& Sheet);
	void LineUp(const FString& Line);
	void SetOff(const FString& Line);
	void Show(const FString& Line);
	/** One kind of area on the ground, for its picture on the page about them. */
	void Mark(const FString& Id);
	/** Every row a raider, every column a way to run while the body looks the same way. */
	void RunAround(const FString& Line);
	float SheetPitch = 0;
	bool bSheet = false;
	FVector SheetFrom = FVector(-3900, 0, 3000);
	void Wear(int32 Outfit);
	void Play(int32 Clip);

	TArray<FName> Outfits;    // "Hero/Skin"
	TArray<FString> Clips;    // paths, of the hero on show
	int32 Outfit = -1, Clip = -1;
	UPROPERTY(Transient) TObjectPtr<ASkeletalMeshActor> Model;
};

UCLASS(Transient)
class RAID_API ALookHud : public AHUD
{
	GENERATED_BODY()

public:
	virtual void DrawHUD() override;

private:
	bool Row(const FString& Text, float X, float Y, float W, bool bChosen, bool bHead = false);
	FVector2D Mouse = FVector2D::ZeroVector;
	bool bClick = false;
	float Unit = 1, Scroll = 0;
};

UCLASS(Transient)
class RAID_API ALookCamera : public APawn
{
	GENERATED_BODY()

public:
	ALookCamera();
	virtual void Tick(float Seconds) override;

private:
	UPROPERTY() TObjectPtr<UCameraComponent> Camera;
	float Yaw = 20, Pitch = -6, Distance = 620;
};
