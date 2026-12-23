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
	bool bLoop = false, bHold = false, bLegsFree = false, bLeaving = false;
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
	void SetGround(UAnimSequenceBase* InIdle, UAnimSequenceBase* InRun, FName InSpine, double Offset);
	void SetPace(float InPace, float InRunRate) { Pace = InPace; RunRate = InRunRate; }

	/** With bLoop it goes on until StopAction, with bHold it stays in its last pose. Until, if given, is where in the clip it ends. */
	void PlayAction(UAnimSequenceBase* Clip, float Rate = 1, bool bLoop = false, bool bHold = false, double From = 0, double Until = 0);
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
	/** Keeps what Actions point at from being collected. */
	UPROPERTY(Transient) TArray<TObjectPtr<UAnimSequenceBase>> Held;

	TArray<FFighterClip, TInlineAllocator<4>> Actions;
	FName Spine;
	double IdleTime = 0, RunTime = 0;
	float Pace = 0, RunRate = 1, Running = 0;
};
