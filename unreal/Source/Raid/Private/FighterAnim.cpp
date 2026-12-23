#include "FighterAnim.h"

#include "Animation/AnimInstanceProxy.h"
#include "Animation/AnimSequenceBase.h"
#include "AnimationRuntime.h"

namespace
{
	constexpr float BlendIn = 0.12f, BlendOut = 0.22f, RunBlend = 0.16f;
	constexpr int32 MostActions = 3;
}

struct FFighterProxy : FAnimInstanceProxy
{
	explicit FFighterProxy(UAnimInstance* Instance) : FAnimInstanceProxy(Instance) {}

	const UAnimSequenceBase* Idle = nullptr;
	const UAnimSequenceBase* Run = nullptr;
	double IdleTime = 0, RunTime = 0;
	float Running = 0;
	FName Spine;
	TArray<FFighterClip, TInlineAllocator<4>> Actions;
	TArray<float> UpperBody;      // 1 for bones above the hips, by compact index
	uint16 BonesSerial = MAX_uint16;

	virtual void PreUpdate(UAnimInstance* Instance, float Seconds) override
	{
		FAnimInstanceProxy::PreUpdate(Instance, Seconds);
		const UFighterAnim* From = CastChecked<UFighterAnim>(Instance);
		if (Spine != From->Spine) BonesSerial = MAX_uint16;
		Idle = From->Idle; Run = From->Run; IdleTime = From->IdleTime; RunTime = From->RunTime;
		Running = From->Running; Spine = From->Spine; Actions = From->Actions;
	}

	virtual bool Evaluate(FPoseContext& Output) override
	{
		if (!Idle) { Output.ResetToRefPose(); return true; }
		const float Run01 = Run ? Running : 0;
		if (Run01 >= 1) Sample(Run, RunTime, true, Output);
		else
		{
			Sample(Idle, IdleTime, true, Output);
			if (Run01 > 0)
			{
				FPoseContext Other(Output);
				Sample(Run, RunTime, true, Other);
				FAnimationPoseData Into(Output);
				FAnimationRuntime::BlendTwoPosesTogetherInPlace(Into, FAnimationPoseData(Other), 1 - Run01);
			}
		}
		for (const FFighterClip& Action : Actions)
		{
			if (!Action.Clip || Action.Weight <= 0) continue;
			FPoseContext Other(Output);
			Sample(Action.Clip, Action.Time, Action.bLoop, Other);
			const float Legs = Action.bLegsFree ? 1 - Run01 : 1;
			FPoseContext Base(Output);
			Base = Output;
			FAnimationPoseData Into(Output);
			if (Legs >= 1 || Spine.IsNone()) FAnimationRuntime::BlendTwoPosesTogether(FAnimationPoseData(Base), FAnimationPoseData(Other), 1 - Action.Weight, Into);
			else
			{
				FindUpperBody(Output.Pose.GetBoneContainer());
				TArray<float> Weights;
				Weights.SetNumUninitialized(UpperBody.Num());
				for (int32 i = 0; i < Weights.Num(); i++) Weights[i] = Action.Weight * FMath::Max(Legs, UpperBody[i]);
				FAnimationRuntime::BlendTwoPosesTogetherPerBone(FAnimationPoseData(Base), FAnimationPoseData(Other), Weights, Into);
			}
		}
		Output.Pose.NormalizeRotations();
		return true;
	}

private:
	static void Sample(const UAnimSequenceBase* Clip, double Time, bool bLoop, FPoseContext& Into)
	{
		FAnimationPoseData Data(Into);
		Clip->GetAnimationPose(Data, FAnimExtractContext(Time, false, {}, bLoop));
		// the fight decides where somebody stands, never the animation
		const FCompactPoseBoneIndex Root(0);
		const FBoneContainer& Bones = Into.Pose.GetBoneContainer();
		Into.Pose[Root] = Bones.GetRefPoseTransform(Root);
		// Some blows carry the hips metres ahead. A lunge is fine, leaving is not.
		constexpr double Lunge = 35;
		const int32 Hips = Bones.GetPoseBoneIndexForBoneName(TEXT("pelvis"));
		const FCompactPoseBoneIndex Bone = Hips == INDEX_NONE ? FCompactPoseBoneIndex(INDEX_NONE) : Bones.MakeCompactPoseIndex(FMeshPoseBoneIndex(Hips));
		if (!Bone.IsValid()) return;
		const FQuat Turn = Into.Pose[Root].GetRotation();
		const FVector Rest = Bones.GetRefPoseTransform(Bone).GetTranslation();
		FVector Off = Turn.RotateVector(Into.Pose[Bone].GetTranslation() - Rest);
		const FVector2D Flat = FVector2D(Off).GetClampedToMaxSize(Lunge);
		Off.X = Flat.X; Off.Y = Flat.Y;
		Into.Pose[Bone].SetTranslation(Rest + Turn.UnrotateVector(Off));
	}

	void FindUpperBody(const FBoneContainer& Bones)
	{
		if (BonesSerial == Bones.GetSerialNumber()) return;
		BonesSerial = Bones.GetSerialNumber();
		const int32 Count = Bones.GetCompactPoseNumBones();
		UpperBody.Init(0, Count);
		const int32 InSkeleton = Bones.GetPoseBoneIndexForBoneName(Spine);
		if (InSkeleton == INDEX_NONE) return;
		const FCompactPoseBoneIndex First = Bones.MakeCompactPoseIndex(FMeshPoseBoneIndex(InSkeleton));
		if (!First.IsValid()) return;
		for (int32 i = First.GetInt(); i < Count; i++)
		{
			const FCompactPoseBoneIndex Bone(i);
			if (Bone == First) { UpperBody[i] = 1; continue; }
			const FCompactPoseBoneIndex Parent = Bones.GetParentBoneIndex(Bone);
			if (Parent.IsValid()) UpperBody[i] = UpperBody[Parent.GetInt()]; // parents come first
		}
	}
};

FAnimInstanceProxy* UFighterAnim::CreateAnimInstanceProxy() { return new FFighterProxy(this); }
void UFighterAnim::DestroyAnimInstanceProxy(FAnimInstanceProxy* InProxy) { delete InProxy; }

void UFighterAnim::SetGround(UAnimSequenceBase* InIdle, UAnimSequenceBase* InRun, FName InSpine, double Offset)
{
	Idle = InIdle;
	Run = InRun;
	Spine = InSpine;
	IdleTime = Offset;   // so a raid does not breathe in step
	RunTime = Offset * 0.37;
}

void UFighterAnim::PlayAction(UAnimSequenceBase* Clip, float Rate, bool bLoop, bool bHold, double From, double Until)
{
	if (!Clip) return;
	for (FFighterClip& Old : Actions) Old.bLeaving = true;
	if (Actions.Num() >= MostActions) Actions.RemoveAt(0);
	FFighterClip New;
	New.Clip = Clip; New.Time = From; New.Rate = Rate; New.bLoop = bLoop; New.bHold = bHold; New.bLegsFree = !bHold; New.Until = Until;
	Actions.Add(New);
	Held.AddUnique(Clip);
}

void UFighterAnim::StopAction()
{
	for (FFighterClip& Action : Actions) Action.bLeaving = true;
}

void UFighterAnim::NativeUpdateAnimation(float Seconds)
{
	auto Forward = [](double& Time, const UAnimSequenceBase* Clip, double Step)
	{
		const double Length = Clip ? Clip->GetPlayLength() : 0;
		Time = Length > 0 ? FMath::Fmod(Time + Step, Length) : 0;
	};
	Running = FMath::FInterpConstantTo(Running, Pace, Seconds, 1 / RunBlend);
	Forward(IdleTime, Idle, Seconds);
	if (Running > 0) Forward(RunTime, Run, Seconds * RunRate);

	for (FFighterClip& Action : Actions)
	{
		const double Length = Action.Clip->GetPlayLength();
		if (Action.bLoop) Forward(Action.Time, Action.Clip, Seconds * Action.Rate);
		else
		{
			Action.Time = FMath::Min(Action.Time + Seconds * Action.Rate, Length);
			const double End = Action.Until > 0 ? FMath::Min(Action.Until, Length) : Length;
			if (Action.bHold) Action.Time = FMath::Min(Action.Time, End);
			else if (Action.Time >= End - BlendOut * Action.Rate) Action.bLeaving = true;
		}
		Action.Weight = FMath::Clamp(Action.Weight + (Action.bLeaving ? -Seconds / BlendOut : Seconds / BlendIn), 0.f, 1.f);
	}
	Actions.RemoveAll([](const FFighterClip& A) { return A.bLeaving && A.Weight <= 0; });
	if (Actions.IsEmpty()) Held.Reset();
}
