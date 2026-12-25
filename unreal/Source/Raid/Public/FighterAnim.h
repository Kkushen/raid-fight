#pragma once

#include "CoreMinimal.h"
#include "Animation/AnimInstance.h"
#include "FighterAnim.generated.h"

class UAnimSequenceBase;

/** One animation that is playing, with how strongly it shows. */
struct FFighterClip
{
	const UAnimSequenceBase* Clip = nullptr;
	double Time = 0, Until = 0;
	float Rate = 1, Weight = 0;
	double Hit = 0;              // up to here in the clip it runs at HitRate
	float HitRate = 0, Age = 0;  // Age is in seconds since it began
	double Sway = 0;             // a held pose moves this far back and forth in its clip, so that nobody freezes
	float Held = 0;              // seconds since it came to its last pose
	bool bLoop = false, bHold = false, bLegsFree = false, bLeaving = false, bFront = false;
};

/**
 * Moves any character without an animation blueprint: it stands, runs, and lays one action at a time on top.
 * While somebody runs, an action only takes the upper body. The poses are worked out on worker threads.
 */
UCLASS(Transient)
class RAID_API UFighterAnim : public UAnimInstance
{
	GENERATED_BODY()

public:
	/** Sides: running backwards, to the left and to the right, or nothing. */
	void SetGround(UAnimSequenceBase* InIdle, UAnimSequenceBase* InRun, const TArray<TObjectPtr<UAnimSequenceBase>>& InSides, FName InSpine, double Offset);
	/** For somebody without a clip for standing. They breathe and look around, and Low has them crouch with the head down, ready to jump. */
	void SetLow(bool bInLow) { bLow = bInLow; }
	/** Head up, mouth open. */
	void SetHowl(bool bInHowl) { bHowl = bInHowl; }
	/** Fades a spirit in or out. Only shows on materials that know "Opacity". */
	void Fade(float From, float To, float Seconds) { Ghost = From; GhostTo = To; GhostSpeed = FMath::Abs(To - From) / FMath::Max(0.05f, Seconds); }
	/** Sits on something this high above the ground, in cm. No hero has a clip for it, so hips, knees and arms are bent here. At 0 they stand. */
	void SetSeat(float InSeat) { Seat = InSeat; }
	void SetPace(float InPace, float InRunRate) { Pace = InPace; RunRate = InRunRate; }
	/** Which way they run, seen from where they look: 0 is ahead, 90 to the right. */
	void SetWay(float InWay) { Way = InWay; }
	/** They have somewhere to go: a blow that has landed does not play to its end. */
	void SetHurry(bool bInHurry) { bHurry = bInHurry; }
	/** Turns everything above the hips to the side, in degrees. */
	void SetTwist(float Side, float Up) { Twist = Side; Lean = Up; }

	/** With bLoop it goes on until StopAction, with bHold it stays in its last pose. Until, if given, is where in the clip it ends. */
	void PlayAction(UAnimSequenceBase* Clip, float Rate = 1, bool bLoop = false, bool bHold = false, double From = 0, double Until = 0);
	/** The same for a blow: its swing back takes this many seconds at most, and what does not fit in even at a run is left out. With bFront the hips never turn away. */
	void PlayBlow(UAnimSequenceBase* Clip, float Rate, double Hit, double Until, float WindUp, bool bFront = false);
	/** The gesture of a cast. It begins after Delay, so that the blow before it can be seen. From To on it is held, or without To it goes round and round. */
	void PlayCharge(UAnimSequenceBase* Clip, float Rate, double From, double To, float Delay);
	/** Seconds since the blow that is playing began. Large if there is none. */
	float BlowAge() const { return IsActing() && !Actions.Last().bLoop && !Actions.Last().bHold ? Actions.Last().Age : 100; }
	void StopAction();
	bool IsActing() const { return Actions.Num() > 0 && !Actions.Last().bLeaving; }
	const UAnimSequenceBase* Action() const { return IsActing() ? Actions.Last().Clip : nullptr; }

protected:
	virtual void NativeUpdateAnimation(float Seconds) override;
	virtual FAnimInstanceProxy* CreateAnimInstanceProxy() override;
	virtual void DestroyAnimInstanceProxy(FAnimInstanceProxy* InProxy) override;

private:
	friend struct FFighterProxy;

	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Idle;
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> Run;
	UPROPERTY(Transient) TArray<TObjectPtr<UAnimSequenceBase>> Sides;
	/** Keeps what Actions point at from being collected. */
	UPROPERTY(Transient) TArray<TObjectPtr<UAnimSequenceBase>> Held;
	UPROPERTY(Transient) TObjectPtr<UAnimSequenceBase> NextClip;

	void Begin(const FFighterClip& New);
	FFighterClip Next; // begins in NextIn seconds, if it has a clip
	float NextIn = 0;
	TArray<FFighterClip, TInlineAllocator<4>> Actions;
	FName Spine;
	double IdleTime = 0, RunTime = 0;
	float Pace = 0, RunRate = 1, Running = 0, Twist = 0, Lean = 0, Seat = 0;
	float Low = 0, Howl = 0, Ghost = 1, GhostTo = 1, GhostSpeed = 0;
	float Way = 0, Goes = 0; // Goes follows Way, so that the legs never jump from one step into another
	bool bLow = false, bHowl = false, bHurry = false;
};
