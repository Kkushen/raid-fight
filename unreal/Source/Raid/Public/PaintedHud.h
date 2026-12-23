#pragma once

#include "CoreMinimal.h"
#include "GameFramework/HUD.h"
#include "PaintedHud.generated.h"

namespace Paints
{
	inline const FLinearColor Ink(0.012f, 0.011f, 0.014f, 0.82f), Edge(0.42f, 0.30f, 0.14f, 0.9f), Paper(0.93f, 0.89f, 0.80f), Dim(0.55f, 0.52f, 0.46f), Gold(1, 0.72f, 0.24f), Blood(0.9f, 0.09f, 0.04f);
	inline FLinearColor Faded(FLinearColor Colour, float Part) { Colour.A *= FMath::Clamp(Part, 0.f, 1.f); return Colour; }
	/** "bone_armor" as "Bone armor". */
	FString Pretty(const FString& Id);
}

/** What every screen of the game is drawn with. Places and sizes are for a screen 1080 lines high. */
UCLASS(Abstract, Transient)
class RAID_API APaintedHud : public AHUD
{
	GENERATED_BODY()

public:
	static FLinearColor ClassColour(const FString& Class);

protected:
	/** Call first in DrawHUD. */
	void Measure();
	void Box(float X, float Y, float W, float H, const FLinearColor& Colour);
	void Outline(float X, float Y, float W, float H, float Thick, const FLinearColor& Colour);
	void Bar(float X, float Y, float W, float H, float Part, const FLinearColor& Colour);
	/** Align 0 starts at X, 0.5 is centred on it, 1 ends there. */
	void Say(const FString& Text, float X, float Y, int32 Size, const FLinearColor& Colour, float Align = 0, bool bBold = true);
	float Wide(const FString& Text, int32 Size) const;

	float Unit = 1;    // one pixel on a 1080 line screen
	float Across = 1920;
};
