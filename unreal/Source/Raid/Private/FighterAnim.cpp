#include "FighterAnim.h"

#include "Animation/AnimInstanceProxy.h"
#include "Animation/AnimSequenceBase.h"
#include "AnimationRuntime.h"

namespace
{
	constexpr float BlendIn = 0.14f, BlendOut = 0.28f, RunBlend = 0.2f, Follows = 0.5f; // Follows: seconds of a blow that are always seen
	constexpr int32 MostActions = 4;
}

struct FFighterProxy : FAnimInstanceProxy
{
	explicit FFighterProxy(UAnimInstance* Instance) : FAnimInstanceProxy(Instance) {}

	const UAnimSequenceBase* Idle = nullptr;
	const UAnimSequenceBase* Run = nullptr;
	const UAnimSequenceBase* Sides[3] = {};
	double IdleTime = 0, RunTime = 0;
	float Goes = 0, Running = 0, Low = 0, Howl = 0, Ghost = 1, Twist = 0, Lean = 0, Seat = 0;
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
		for (int32 i = 0; i < 3; i++) Sides[i] = From->Sides.IsValidIndex(i) ? From->Sides[i] : nullptr;
		Goes = From->Goes; Running = From->Running; Spine = From->Spine; Actions = From->Actions; Low = From->Low; Howl = From->Howl; Ghost = From->Ghost; Twist = From->Twist; Lean = From->Lean; Seat = From->Seat;
	}

	virtual bool Evaluate(FPoseContext& Output) override
	{
		const float Run01 = Run ? FMath::SmoothStep(0.f, 1.f, Running) : 0;
		if (Run01 >= 1) SampleRun(Output);
		else
		{
			if (Idle) Sample(Idle, IdleTime, true, Output); else Stand(Output);
			if (Run01 > 0)
			{
				FPoseContext Other(Output);
				SampleRun(Other);
				FAnimationPoseData Into(Output);
				FAnimationRuntime::BlendTwoPosesTogetherInPlace(Into, FAnimationPoseData(Other), 1 - Run01);
			}
		}
		for (const FFighterClip& Action : Actions)
		{
			if (!Action.Clip || Action.Weight <= 0) continue;
			const float Weight = FMath::SmoothStep(0.f, 1.f, Action.Weight); // no pose starts or stops with a jerk
			if (Action.Clip->IsValidAdditive()) // a flinch only holds the difference to how somebody stands. Played as a whole pose it folds the body into a point
			{
				FPoseContext Flinch(Output, true);
				FAnimationPoseData Extra(Flinch);
				Action.Clip->GetAnimationPose(Extra, FAnimExtractContext(Action.Time, false, {}, Action.bLoop));
				Flinch.Pose[FCompactPoseBoneIndex(0)] = FTransform(FQuat::Identity, FVector::ZeroVector, FVector::ZeroVector);
				FAnimationPoseData Under(Output);
				FAnimationRuntime::AccumulateAdditivePose(Under, Extra, Weight, Action.Clip->GetAdditiveAnimType());
				continue;
			}
			FPoseContext Other(Output);
			Sample(Action.Clip, Action.Time, Action.bLoop, Other);
			if (Action.bFront) KeepFront(Other);
			const float Legs = Action.bLegsFree ? 1 - Run01 : 1;
			FPoseContext Base(Output);
			Base = Output;
			FAnimationPoseData Into(Output);
			if (Legs >= 1 || Spine.IsNone()) FAnimationRuntime::BlendTwoPosesTogether(FAnimationPoseData(Base), FAnimationPoseData(Other), 1 - Weight, Into);
			else
			{
				FindUpperBody(Output.Pose.GetBoneContainer());
				TArray<float> Weights;
				Weights.SetNumUninitialized(UpperBody.Num());
				for (int32 i = 0; i < Weights.Num(); i++) Weights[i] = Weight * FMath::Max(Legs, UpperBody[i]);
				FAnimationRuntime::BlendTwoPosesTogetherPerBone(FAnimationPoseData(Base), FAnimationPoseData(Other), Weights, Into);
			}
		}
		if (FMath::Abs(Twist) + FMath::Abs(Lean) > 0.5f && !Spine.IsNone()) Turn(Output, Spine, Lean, Twist);
		if (Seat > 0) Sit(Output);
		if (!Idle) // a spirit. Its clips fade it out at both ends, which nobody wants in the middle of a fight
		{
			if (Howl > 0)
			{
				Turn(Output, TEXT("j_neck_base"), 22 * Howl);
				Turn(Output, TEXT("j_neck_1"), 18 * Howl);
				Turn(Output, TEXT("j_head"), 22 * Howl);
				Turn(Output, TEXT("j_jaw"), -20 * Howl);
			}
			Output.Curve.Empty();
			static const FName Opacity(TEXT("Opacity"));
			Output.Curve.Set(Opacity, Ghost * 2); // at 1 one looks right through them from the front
		}
		Output.Pose.NormalizeRotations();
		return true;
	}

private:
	/** Turns a bone and all that hangs on it: up and down, and to the sides, as seen from the whole body. In degrees. */
	static void Turn(FPoseContext& Into, FName Name, double Up, double Side = 0)
	{
		const FBoneContainer& Bones = Into.Pose.GetBoneContainer();
		const int32 Found = Bones.GetPoseBoneIndexForBoneName(Name);
		const FCompactPoseBoneIndex Bone = Found == INDEX_NONE ? FCompactPoseBoneIndex(INDEX_NONE) : Bones.MakeCompactPoseIndex(FMeshPoseBoneIndex(Found));
		if (!Bone.IsValid()) return;
		FQuat Above = FQuat::Identity;
		for (FCompactPoseBoneIndex On = Bones.GetParentBoneIndex(Bone); On.IsValid(); On = Bones.GetParentBoneIndex(On)) Above = Into.Pose[On].GetRotation() * Above;
		const FQuat By = FQuat(FVector::UpVector, FMath::DegreesToRadians(Side)) * FQuat(FVector::ForwardVector, FMath::DegreesToRadians(Up));
		Into.Pose[Bone].SetRotation((Above.Inverse() * By * Above * Into.Pose[Bone].GetRotation()).GetNormalized());
	}

	static FCompactPoseBoneIndex Find(const FPoseContext& In, FName Name)
	{
		const FBoneContainer& Bones = In.Pose.GetBoneContainer();
		const int32 Found = Bones.GetPoseBoneIndexForBoneName(Name);
		return Found == INDEX_NONE ? FCompactPoseBoneIndex(INDEX_NONE) : Bones.MakeCompactPoseIndex(FMeshPoseBoneIndex(Found));
	}

	/** Where a bone is, seen from the whole body. */
	static FTransform Whole(const FPoseContext& In, FCompactPoseBoneIndex Bone, bool bRest = false)
	{
		const FBoneContainer& Bones = In.Pose.GetBoneContainer();
		FTransform At = FTransform::Identity;
		for (; Bone.IsValid(); Bone = Bones.GetParentBoneIndex(Bone)) At = At * (bRest ? Bones.GetRefPoseTransform(Bone) : In.Pose[Bone]);
		return At;
	}

	/** Gives a bone this turn, seen from the whole body. */
	static void Set(FPoseContext& Into, FCompactPoseBoneIndex Bone, const FQuat& To)
	{
		const FCompactPoseBoneIndex Above = Into.Pose.GetBoneContainer().GetParentBoneIndex(Bone);
		Into.Pose[Bone].SetRotation((Whole(Into, Above).GetRotation().Inverse() * To).GetNormalized());
	}

	/** Turns a limb from how it hangs at rest until it points this way, so that knees and elbows never twist. */
	static void Point(FPoseContext& Into, FCompactPoseBoneIndex Bone, FCompactPoseBoneIndex End, const FVector& Way)
	{
		const FTransform From = Whole(Into, Bone, true);
		Set(Into, Bone, FQuat::FindBetweenVectors(Whole(Into, End, true).GetLocation() - From.GetLocation(), Way) * From.GetRotation());
	}

	/** On a seat: the hips come down to it, the thighs lie on it, the feet stand flat and the hands rest on the knees. Bodies look along Y. */
	void Sit(FPoseContext& Into) const
	{
		const FCompactPoseBoneIndex Hips = Find(Into, TEXT("pelvis"));
		if (!Hips.IsValid()) return;
		Set(Into, Hips, FQuat(FVector::ForwardVector, FMath::DegreesToRadians(12)) * Whole(Into, Hips, true).GetRotation()); // leans back
		constexpr double Flesh = 9;
		bool bDown = false;
		for (const TCHAR* Side : { TEXT("_l"), TEXT("_r") })
		{
			auto Of = [&](const TCHAR* Name) { return Find(Into, FName(FString(Name) + Side)); };
			const FCompactPoseBoneIndex Thigh = Of(TEXT("thigh")), Calf = Of(TEXT("calf")), Foot = Of(TEXT("foot"));
			if (!Thigh.IsValid() || !Calf.IsValid() || !Foot.IsValid()) return;
			if (!bDown)
			{
				bDown = true;
				const FCompactPoseBoneIndex Above = Into.Pose.GetBoneContainer().GetParentBoneIndex(Hips);
				const FVector Is = Whole(Into, Hips).GetLocation();
				const FVector To(0, 0, Is.Z + Seat + Flesh - Whole(Into, Thigh).GetLocation().Z);
				Into.Pose[Hips].SetTranslation(Whole(Into, Above).InverseTransformPosition(To));
			}
			const FVector Hip = Whole(Into, Thigh).GetLocation(), Ankle = Whole(Into, Foot, true).GetLocation();
			const double Out = FMath::Sign(Whole(Into, Thigh, true).GetLocation().X);
			const double Upper = FVector::Distance(Whole(Into, Thigh, true).GetLocation(), Whole(Into, Calf, true).GetLocation());
			const double Lower = FVector::Distance(Whole(Into, Calf, true).GetLocation(), Ankle);
			// the knee is where the lower leg ends when the foot stands on the ground, a little ahead of it
			const double Rise = FMath::Clamp((Ankle.Z + Lower * 0.97 - Hip.Z) / Upper, -0.6, 0.5);
			Point(Into, Thigh, Calf, FVector(Out * 0.16, FMath::Sqrt(1 - Rise * Rise), Rise));
			Point(Into, Calf, Foot, FVector(Out * 0.02, 0.22, -1));
			Set(Into, Foot, Whole(Into, Foot, true).GetRotation());
			const FCompactPoseBoneIndex Arm = Of(TEXT("upperarm")), Elbow = Of(TEXT("lowerarm")), Hand = Of(TEXT("hand"));
			if (!Arm.IsValid() || !Elbow.IsValid() || !Hand.IsValid()) continue;
			Point(Into, Arm, Elbow, FVector(Out * 0.28, 0.30, -1));
			Point(Into, Elbow, Hand, FVector(-Out * 0.12, 1, -0.30));
			Set(Into, Hand, Whole(Into, Elbow).GetRotation() * Into.Pose.GetBoneContainer().GetRefPoseTransform(Hand).GetRotation());
		}
	}

	/** Turns the hips back as far as they look more than a little to the side of where they look at rest. */
	static void KeepFront(FPoseContext& Into)
	{
		constexpr double Most = 40;
		const FName Hips(TEXT("pelvis"));
		const FBoneContainer& Bones = Into.Pose.GetBoneContainer();
		const int32 Found = Bones.GetPoseBoneIndexForBoneName(Hips);
		const FCompactPoseBoneIndex Bone = Found == INDEX_NONE ? FCompactPoseBoneIndex(INDEX_NONE) : Bones.MakeCompactPoseIndex(FMeshPoseBoneIndex(Found));
		if (!Bone.IsValid()) return;
		FQuat Is = FQuat::Identity, Rest = FQuat::Identity;
		for (FCompactPoseBoneIndex On = Bone; On.IsValid(); On = Bones.GetParentBoneIndex(On))
		{
			Is = Into.Pose[On].GetRotation() * Is;
			Rest = Bones.GetRefPoseTransform(On).GetRotation() * Rest;
		}
		const FQuat Off = Is * Rest.Inverse();
		const double Side = FMath::UnwindDegrees(FMath::RadiansToDegrees(2 * FMath::Atan2(Off.Z, Off.W)));
		Turn(Into, Hips, 0, FMath::Clamp(Side, -Most, Most) - Side);
	}

	/** The pose the wolf was built in, brought to life. */
	void Stand(FPoseContext& Into) const
	{
		Into.ResetToRefPose();
		const double T = IdleTime, Breath = FMath::Sin(T * (2.1 + 1.6 * Low)), Look = FMath::Sin(T * 0.53) + 0.6 * FMath::Sin(T * 1.27 + 1);
		Turn(Into, TEXT("j_spine_2"), Breath * 1.3, 0);
		Turn(Into, TEXT("j_neck_base"), -Breath * 0.8 - 34 * Low, Look * 5 * (1 - Low));
		Turn(Into, TEXT("j_neck_1"), -14 * Low, Look * 4 * (1 - Low));
		Turn(Into, TEXT("j_head"), Breath * 1.2 + 34 * Low, Look * 5 * (1 - Low));
		Turn(Into, TEXT("j_jaw"), -(4 + 3 * Breath) - 9 * Low, 0);
		Turn(Into, TEXT("j_tail"), 12 * Low, FMath::Sin(T * 1.4) * 9);
		Turn(Into, TEXT("j_tail_2"), 0, FMath::Sin(T * 1.4 - 0.8) * 13);
	}

	/** Two of the four runs, mixed by the way they go. All four set the same foot down at the same part of the clip. */
	void SampleRun(FPoseContext& Into) const
	{
		const float Off = FMath::Abs(Goes);
		if (!Sides[0] || Off < 3) { Sample(Run, RunTime, true, Into); return; }
		const UAnimSequenceBase* Side = Sides[Goes < 0 ? 1 : 2];
		const UAnimSequenceBase* First = Off < 90 ? Run : Side;
		const UAnimSequenceBase* Second = Off < 90 ? Side : Sides[0];
		const float Part = (Off < 90 ? Off : Off - 90) / 90;
		const double Beat = RunTime / FMath::Max(0.01f, Run->GetPlayLength());
		if (Part > 0.97f) { Sample(Second, Beat * Second->GetPlayLength(), true, Into); return; }
		Sample(First, Beat * First->GetPlayLength(), true, Into);
		if (Part < 0.03f) return;
		FPoseContext Other(Into);
		Sample(Second, Beat * Second->GetPlayLength(), true, Other);
		FAnimationPoseData Mixed(Into);
		FAnimationRuntime::BlendTwoPosesTogetherInPlace(Mixed, FAnimationPoseData(Other), 1 - Part);
	}

	static void Sample(const UAnimSequenceBase* Clip, double Time, bool bLoop, FPoseContext& Into)
	{
		FAnimationPoseData Data(Into);
		Clip->GetAnimationPose(Data, FAnimExtractContext(Time, false, {}, bLoop));
		// the fight decides where somebody stands, never the animation
		const FCompactPoseBoneIndex Root(0);
		const FBoneContainer& Bones = Into.Pose.GetBoneContainer();
		Into.Pose[Root] = Bones.GetRefPoseTransform(Root);
		// Some blows carry the hips metres ahead. A lunge is fine, leaving is not. The wolf's whole run sits on a second root.
		HoldBack(Into, TEXT("pelvis"), 35);
		HoldBack(Into, TEXT("j_root"), 0);
	}

	/** Keeps a bone within this many cm of where it is at rest, seen from above. */
	static void HoldBack(FPoseContext& Into, FName Name, double Most)
	{
		const FCompactPoseBoneIndex Root(0);
		const FBoneContainer& Bones = Into.Pose.GetBoneContainer();
		const int32 Hips = Bones.GetPoseBoneIndexForBoneName(Name);
		const FCompactPoseBoneIndex Bone = Hips == INDEX_NONE ? FCompactPoseBoneIndex(INDEX_NONE) : Bones.MakeCompactPoseIndex(FMeshPoseBoneIndex(Hips));
		if (!Bone.IsValid()) return;
		const FQuat Turn = Into.Pose[Root].GetRotation();
		const FVector Rest = Bones.GetRefPoseTransform(Bone).GetTranslation();
		FVector Off = Turn.RotateVector(Into.Pose[Bone].GetTranslation() - Rest);
		const FVector2D Flat = FVector2D(Off).GetClampedToMaxSize(Most);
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

void UFighterAnim::SetGround(UAnimSequenceBase* InIdle, UAnimSequenceBase* InRun, const TArray<TObjectPtr<UAnimSequenceBase>>& InSides, FName InSpine, double Offset)
{
	Idle = InIdle;
	Run = InRun;
	Sides = InSides;
	Spine = InSpine;
	IdleTime = Offset;   // so a raid does not breathe in step
	RunTime = Offset * 0.37;
}

void UFighterAnim::PlayAction(UAnimSequenceBase* Clip, float Rate, bool bLoop, bool bHold, double From, double Until)
{
	if (!Clip) return;
	FFighterClip New;
	New.Clip = Clip; New.Time = From; New.Rate = Rate; New.bLoop = bLoop; New.bHold = bHold; New.bLegsFree = !bHold; New.Until = Until;
	Begin(New);
	Held.AddUnique(Clip);
}

void UFighterAnim::PlayBlow(UAnimSequenceBase* Clip, float Rate, double Hit, double Until, float WindUp, bool bFront)
{
	if (!Clip) return;
	constexpr float Fastest = 1.7f; // faster than that no eye can follow
	FFighterClip New;
	New.Clip = Clip; New.Rate = Rate; New.Until = Until; New.bLegsFree = true;
	New.Hit = Hit; New.bFront = bFront;
	New.HitRate = FMath::Clamp((float)Hit / WindUp, Rate, FMath::Max(Rate, Fastest));
	New.Time = FMath::Max(0.0, Hit - New.HitRate * WindUp);
	Begin(New);
	Held.AddUnique(Clip);
}

void UFighterAnim::PlayCharge(UAnimSequenceBase* Clip, float Rate, double From, double To, float Delay)
{
	if (!Clip) return;
	FFighterClip New;
	New.Clip = Clip; New.Time = From; New.Rate = Rate; New.Until = To; New.bLegsFree = true;
	New.bLoop = To <= 0; New.bHold = !New.bLoop;
	New.Sway = New.bHold ? FMath::Min(0.12, (To - From) * 0.25) : 0;
	if (Delay <= 0) { Begin(New); Held.AddUnique(Clip); return; }
	Next = New;
	NextClip = Clip;
	NextIn = Delay;
}

/** Whatever was playing leaves, and what was about to begin does not. */
void UFighterAnim::Begin(const FFighterClip& New)
{
	Next.Clip = nullptr;
	NextClip = nullptr;
	for (FFighterClip& Old : Actions) Old.bLeaving = true;
	if (Actions.Num() >= MostActions) Actions.RemoveAt(0);
	Actions.Add(New);
}

void UFighterAnim::StopAction()
{
	Next.Clip = nullptr;
	NextClip = nullptr;
	for (FFighterClip& Action : Actions) Action.bLeaving = true;
}

void UFighterAnim::NativeUpdateAnimation(float Seconds)
{
	auto Forward = [](double& Time, const UAnimSequenceBase* Clip, double Step)
	{
		const double Length = Clip ? Clip->GetPlayLength() : 0;
		Time = Length > 0 ? FMath::Fmod(Time + Step, Length) : 0;
		if (Time < 0) Time += Length; // running backwards
	};
	Running = FMath::FInterpConstantTo(Running, Pace, Seconds, 1 / RunBlend);
	Goes = Running <= 0 ? Way : FMath::UnwindDegrees(Goes + FMath::Clamp(FMath::FindDeltaAngleDegrees(Goes, Way), -800 * Seconds, 800 * Seconds));
	if (Idle) Forward(IdleTime, Idle, Seconds); else IdleTime += Seconds;
	Low = FMath::FInterpTo(Low, bLow ? 1.f : 0.f, Seconds, bLow ? 4.f : 12.f);
	Howl = FMath::FInterpTo(Howl, bHowl ? 1.f : 0.f, Seconds, 4.f);
	Ghost = FMath::FInterpConstantTo(Ghost, GhostTo, Seconds, GhostSpeed);
	if (Running > 0) Forward(RunTime, Run, Seconds * RunRate);

	if (Next.Clip && (NextIn -= Seconds) <= 0)
	{
		UAnimSequenceBase* Clip = NextClip;
		const FFighterClip New = Next; // Begin empties Next
		Begin(New);
		Held.AddUnique(Clip);
	}

	for (FFighterClip& Action : Actions)
	{
		Action.Age += Seconds;
		const double Length = Action.Clip->GetPlayLength();
		if (Action.bLoop) Forward(Action.Time, Action.Clip, Seconds * Action.Rate);
		else
		{
			double Left = Seconds;
			if (Action.Time < Action.Hit && Action.HitRate > 0) // the swing back has its own speed, and a frame can end after it
			{
				const double Takes = FMath::Min(Left, (Action.Hit - Action.Time) / Action.HitRate);
				Action.Time += Takes * Action.HitRate;
				Left -= Takes;
			}
			if (Action.Held <= 0) Action.Time = FMath::Min(Action.Time + Left * Action.Rate, Length);
			const double End = Action.Until > 0 ? FMath::Min(Action.Until, Length) : Length;
			if (Action.bHold)
			{
				if (Action.Time >= End || Action.Held > 0) Action.Held += Seconds;
				Action.Time = Action.Held > 0 ? End - Action.Sway * (0.5 - 0.5 * FMath::Cos(Action.Held * 3.0)) : Action.Time;
			}
			else if (Action.Time >= End - BlendOut * Action.Rate || (bHurry && Action.bLegsFree && Action.Age > Follows)) Action.bLeaving = true;
		}
		Action.Weight = FMath::Clamp(Action.Weight + (Action.bLeaving ? -Seconds / BlendOut : Seconds / BlendIn), 0.f, 1.f);
	}
	Actions.RemoveAll([](const FFighterClip& A) { return A.bLeaving && A.Weight <= 0; });
	if (Actions.IsEmpty()) Held.Reset();
}
