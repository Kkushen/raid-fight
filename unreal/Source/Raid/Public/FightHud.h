#pragma once

#include "CoreMinimal.h"
#include "GameFramework/HUD.h"
#include "FightHud.generated.h"

class AFightDirector;
class AFighter;
class ARaidCommander;
class FRules;
class UMaterialInstanceDynamic;
enum class EButton : int32;
enum class ECall : int32;
enum class EOrder : int32;
struct RfEvent;
struct RfUnit;

/** The boss above, what he does next on the right, the raid on the left, and the raid leader's buttons below. */
UCLASS(Transient)
class RAID_API AFightHud : public AHUD
{
	GENERATED_BODY()

public:
	virtual void DrawHUD() override;
	void Watch(AFightDirector* InDirector);

	/** What can be pressed at this pixel. */
	EButton Under(const FVector2D& Pixel) const;
	/** The button lights up. */
	void Flash(EButton What) { Flashes.Add((int32)What, 1.f); }
	/** The player called something out, so many seconds before it happens. */
	void Called(ECall Kind, float Ahead);
	/** The player gave a command. What the raid makes of it is shown as they carry it out. */
	void Commanded(EOrder Kind);
	/** The player said this out loud. */
	void Decided(const FString& Words);
	/** The setting of the rage meter at this pixel. */
	float RageAt(const FVector2D& Pixel) const;
	/** A short remark to the player. */
	void Hint(const FString& Text);

	static FLinearColor ClassColour(const FString& Class);

private:
	void Box(float X, float Y, float W, float H, const FLinearColor& Colour);
	void Bar(float X, float Y, float W, float H, float Part, const FLinearColor& Colour);
	void Say(const FString& Text, float X, float Y, int32 Size, const FLinearColor& Colour, float Align = 0, bool bBold = true);
	float Wide(const FString& Text, int32 Size) const;
	void Outline(float X, float Y, float W, float H, float Thick, const FLinearColor& Colour);
	void Button(EButton What, int32 Icon, float X, float Y, float Size, const TCHAR* Key, const TCHAR* Name, const FLinearColor& Colour, float Cool, float Lit, float Left = 0);
	void Tab(EButton What, float X, float Y, float W, const FString& Text, bool bOn);

	void DrawBoss(const RfUnit& Boss);
	void DrawRaid();
	void DrawComing();
	void DrawButtons();
	void DrawCommands();
	void DrawRage(float X, float Y, float W);
	void DrawPull();
	void DrawSpecials();
	void DrawChoice();
	void DrawOverHeads();
	void DrawNews();
	void Happened(const RfEvent& Event);
	bool Above(const AFighter* Who, float Up, FVector2D& At) const;

	UPROPERTY(Transient) TObjectPtr<AFightDirector> Director;
	UPROPERTY(Transient) TObjectPtr<ARaidCommander> Leader;
	UPROPERTY(Transient) TMap<int32, TObjectPtr<UMaterialInstanceDynamic>> Icons;
	const FRules* Rules = nullptr;  // while drawing

	struct FPlace { FBox2D Where; EButton What; };
	TArray<FPlace> Places;          // everything pressable, in pixels, as last drawn
	TMap<int32, float> Flashes;

	struct FBubble { int32 Who; FString Text; float Age; };
	struct FFloater { FVector Where; FString Text; FLinearColor Colour; float Age, Drift; int32 Size; };
	struct FNews { FString Text; FLinearColor Colour; float Age; };
	TArray<FBubble> Bubbles;
	TArray<FFloater> Floaters;
	TArray<FNews> News;
	FNews Shout{ FString(), FLinearColor::White, 100 }, Verdict{ FString(), FLinearColor::White, 100 };

	FBox2D RageBar = FBox2D(ForceInit);
	float FollowSum = 0, CountAge = 10;
	int32 Followed = 0, Count = 0;
	TSet<int32> Heard;              // who has answered the latest shout

	float Unit = 1;    // one pixel on a 1080 line screen
	float Across = 1920;
	float Clock = 0;
};
