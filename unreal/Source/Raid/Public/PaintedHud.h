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
	/** Green, blue, purple: how good an item is. */
	static FLinearColor QualityColour(int32 Quality);
	/** Changes the setting at this pixel, or closes the settings. False when they are to stay open. */
	bool ClickOptions(const FVector2D& Pixel);
	/** Does what was clicked on a screen, if anything. */
	bool Click(const FVector2D& Pixel);

protected:
	/** Call first in DrawHUD. */
	void Measure();
	void Box(float X, float Y, float W, float H, const FLinearColor& Colour);
	void Outline(float X, float Y, float W, float H, float Thick, const FLinearColor& Colour);
	void Bar(float X, float Y, float W, float H, float Part, const FLinearColor& Colour);
	/** Align 0 starts at X, 0.5 is centred on it, 1 ends there. */
	void Say(const FString& Text, float X, float Y, int32 Size, const FLinearColor& Colour, float Align = 0, bool bBold = true);
	float Wide(const FString& Text, int32 Size) const;
	/** The size, or a smaller one if the text would not fit into the room. */
	int32 Fit(const FString& Text, int32 Size, float Room) const;
	/** Text on as many lines as it needs. Answers where the next one would be. */
	float Tell(const FString& Text, float X, float Y, float Room, int32 Size, const FLinearColor& Colour);
	/** Something to click on, lit when chosen or under the mouse. True while the mouse is on it. Empty Spots first in every frame. */
	bool Row(float X, float Y, float W, float H, bool bChosen, TFunction<void()> Do);
	/** The settings, on top of everything. Call last. */
	void DrawOptions(const FVector2D& Mouse);
	/** To whole pixels, or edges and letters blur. */
	FVector2D Snap(float X, float Y) const { return FVector2D(FMath::RoundToDouble(X * Unit), FMath::RoundToDouble(Y * Unit)); }

	float Unit = 1;    // one pixel on a 1080 line screen
	float Across = 1920;
	float Shown = 1;   // of a page that is still coming in
	struct FSpot { FBox2D Where; TFunction<void()> Do; };
	TArray<FSpot> Spots; // everything pressable, in pixels, as last drawn

private:
	struct FSetting { FBox2D Where; int32* What; int32 To; };
	TArray<FSetting> Settings;  // as last drawn, in pixels
	FBox2D OptionsPage = FBox2D(ForceInit);
	int32 Few = 0;              // FOptions::bFew as a number
	float Smooth = 16;          // milliseconds a frame
};
