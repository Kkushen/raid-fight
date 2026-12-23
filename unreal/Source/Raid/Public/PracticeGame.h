#pragma once

#include "CoreMinimal.h"
#include "HandPlayer.h"
#include "MeasuredGame.h"
#include "PaintedHud.h"
#include "PracticeRules.h"
#include "PracticeGame.generated.h"

class AFightDirector;
struct RfEvent;

/**
 * One raider against dummies that never hit back: every spell on its own or the normal rotation, and how much every class does.
 * Classes, spells and talents all come from the rules, so a new class is here as soon as the rules and Looks.cpp know it.
 * Start it with practice.cmd or from the war table. -Hero=ranger -Targets=3 -Does=2 opens on that, -Does=-1 on the rotation, -View=2 looks from afar, -Compare opens the table.
 */
UCLASS()
class RAID_API APracticeGame : public AMeasuredGame
{
	GENERATED_BODY()

public:
	APracticeGame();
	virtual void BeginPlay() override;
	virtual void Tick(float Seconds) override;

	/** Puts somebody else in the yard, or the same one again. */
	void Bring(int32 InHero);
	void SetTargets(int32 Count);
	void Choose(const RfTalent& Talent);
	void Do(int32 Action);
	void Rotate(bool bOn);
	void Repeat(bool bOn);
	void Slower();
	void Look(int32 From);
	/** Works the table out, unless that has been done for this hero and these talents. */
	void Compare();
	bool IsChosen(const RfTalent& Talent) const { return Chosen.Contains(Talent.Id); }

	TArray<RfClass> Classes;
	TArray<RfTalent> Talents;   // of the hero
	TArray<RfAction> Actions;   // of the hero, with the chosen talents
	int32 Hero = 0, Targets = 1, Last = -1;
	bool bRotates = false, bAgain = false;
	int32 View = 0;             // 0 from the front, 1 over the shoulder, 2 everybody
	int32 Pace = 100;           // in percent

	struct FDone { int32 Name; float Amount; int32 Hits; bool bHeal; };
	TArray<FDone> Done;         // since the last change, the most first
	float Began = -1;           // when the first of it happened
	float Now() const;

	struct FWorth { bool bKnown = false; RfMeasured One, Many; };
	TArray<FWorth> Worth;       // of every class, without talents
	FWorth Mine;                // of the hero, with the chosen talents
	TArray<FWorth> With;        // of the hero, with only this talent
	static constexpr int32 Many = 5;

	UPROPERTY(Transient) TObjectPtr<AFightDirector> Director;

private:
	void Start();
	/** From the hero to the dummy, in degrees. */
	float Way() const;
	float Faced = 0;            // the way the camera has turned to
	void Forget();
	void Happened(const RfEvent& Event);
	FString ChosenText() const;

	TSet<int32> Chosen;
	int32 Asked = 0;            // answers for an older question are thrown away
	FString Known;              // whom Mine and With belong to
};

UCLASS()
class RAID_API APracticePlayer : public AHandPlayer
{
	GENERATED_BODY()

public:
	virtual void PlayerTick(float Seconds) override;
	bool bCompares = false;

private:
	FVector2D TurnFrom = FVector2D::ZeroVector;
};

UCLASS(Transient)
class RAID_API APracticeHud : public APaintedHud
{
	GENERATED_BODY()

public:
	virtual void DrawHUD() override;
	void Float(const FVector& Where, const FString& Text, const FLinearColor& Colour);

private:
	void DrawHeroes();
	void DrawSpells();
	void DrawTalents();
	void DrawDone();
	void DrawTable();
	void DrawNav();
	/** A key with what it does. Answers where the next one begins. */
	float Key(float X, float Y, const TCHAR* Letter, const FString& Name, bool bOn, TFunction<void()> Do);

	UPROPERTY(Transient) TObjectPtr<APracticeGame> Game;
	UPROPERTY(Transient) TObjectPtr<APracticePlayer> Player;
	struct FFloater { FVector Where; FString Text; FLinearColor Colour; float Age, Drift; };
	TArray<FFloater> Floaters;
};
