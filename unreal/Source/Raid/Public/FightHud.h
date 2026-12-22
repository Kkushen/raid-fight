#pragma once

#include "CoreMinimal.h"
#include "GameFramework/HUD.h"
#include "FightHud.generated.h"

class AFightDirector;

/** The boss above, the raid on the left. */
UCLASS(Transient)
class RAID_API AFightHud : public AHUD
{
	GENERATED_BODY()

public:
	virtual void DrawHUD() override;
	UPROPERTY(Transient) TObjectPtr<AFightDirector> Director;

private:
	void Box(float X, float Y, float W, float H, const FLinearColor& Colour);
	void Bar(float X, float Y, float W, float H, float Part, const FLinearColor& Colour);
	void Say(const FString& Text, float X, float Y, int32 Size, const FLinearColor& Colour, float Align = 0, bool bBold = true);
	float Unit = 1; // one pixel on a 1080 line screen
};
