#include "Fighter.h"

#include "Animation/AnimSequenceBase.h"
#include "Components/SkeletalMeshComponent.h"
#include "Engine/SkeletalMesh.h"
#include "FighterAnim.h"
#include "Particles/ParticleSystemComponent.h"
#include "Rules.h"
#include "SpellFx.h"

AFighter::AFighter()
{
	PrimaryActorTick.bCanEverTick = false; // the fight moves everybody in one go
	Body = CreateDefaultSubobject<USkeletalMeshComponent>(TEXT("Body"));
	Body->bDisableMorphTarget = true; // faces are too small to see, and Unreal 5.9 can stop on them
	Body->SetReceivesDecals(false); // danger zones belong on the ground
	RootComponent = Body;
	Body->SetCollisionEnabled(ECollisionEnabled::NoCollision);
	Body->SetGenerateOverlapEvents(false);
	Body->SetCanEverAffectNavigation(false);
	Body->VisibilityBasedAnimTickOption = EVisibilityBasedAnimTickOption::OnlyTickPoseWhenRendered;
	Body->bEnableUpdateRateOptimizations = true; // small on screen means fewer new poses a second
	Body->bDisableClothSimulation = false;
	Body->SetAnimInstanceClass(UFighterAnim::StaticClass());
}

void AFighter::Dress(const FFighterLook& InLook, float Scale)
{
	Look = InLook;
	Body->SetSkeletalMeshAsset(Look.Mesh);
	Body->SetWorldScale3D(FVector(Look.Scale * Scale));
	Tall = Look.Mesh ? Look.Mesh->GetBounds().BoxExtent.Z * 2 * Look.Scale * Scale : 180;
	NextSwing = FMath::RandHelper(FMath::Max(1, Look.Swings.Num()));
	if (UFighterAnim* A = Anim()) A->SetGround(Look.Idle, Look.Run, Look.Spine, FMath::FRandRange(0.0, 3.0));
}

UFighterAnim* AFighter::Anim() const { return Cast<UFighterAnim>(Body->GetAnimInstance()); }
FVector AFighter::Hand() const { return Body->DoesSocketExist(Look.HandBone) ? Body->GetSocketLocation(Look.HandBone) : Chest(); }
void AFighter::StopGlow() { if (Glow) Glow->DeactivateSystem(); if (OtherGlow) OtherGlow->DeactivateSystem(); Glow = OtherGlow = nullptr; }
FVector AFighter::Chest() const { return GetActorLocation() + FVector(0, 0, Tall * 0.62f); }

void AFighter::Place(const FVector2D& Where, const FVector2D& InFacing, bool bInMoving)
{
	Before = Now;
	Now = Where;
	if (!InFacing.IsNearlyZero()) Facing = InFacing;
	bMoving = bInMoving;
	const float Speed = FVector2D::Distance(Before, Now) / FRules::StepSeconds;
	Pace = Speed > 3000 ? 0 : FMath::Lerp(Pace, Speed, 0.35f); // faster than that is a leap, not a run
}

void AFighter::Snap()
{
	Before = Now;
	Pace = 0;
	SetActorLocationAndRotation(FVector(Now, 0), FRotator(0, FMath::RadiansToDegrees(FMath::Atan2(Facing.Y, Facing.X)) + Look.Yaw, 0));
}

void AFighter::Show(float Between, float Seconds)
{
	const FVector2D At = FMath::Lerp(Before, Now, (double)Between);
	// feet follow the way somebody runs, otherwise they look where the rules say
	const FVector2D Way = bMoving && Pace > 60 ? (Now - Before) : Facing;
	FRotator Turn = GetActorRotation();
	if (!bDown && !Way.IsNearlyZero())
	{
		const FRotator Want(0, FMath::RadiansToDegrees(FMath::Atan2(Way.Y, Way.X)) + Look.Yaw, 0);
		Turn = FMath::RInterpTo(Turn, Want, Seconds, 11);
	}
	SetActorLocationAndRotation(FVector(At, 0) + Aside, Turn);
	if (UFighterAnim* A = Anim())
	{
		const float Stride = FMath::Max(1.f, Look.RunSpeed * GetActorScale3D().X);
		A->SetPace(!bDown && Pace > 40 ? 1 : 0, FMath::Clamp(Pace / Stride, 0.55f, 1.6f));
	}
}

void AFighter::Swing()
{
	UFighterAnim* A = Anim();
	if (!A || bDown || bCasting || Look.Swings.IsEmpty()) return;
	// a new blow may cut the end of the last one, never its middle
	if (A->IsActing() && !Look.Swings.Contains(A->Action())) return;
	A->PlayAction(Look.Swings[NextSwing++ % Look.Swings.Num()], 1.15f);
}

void AFighter::StartCast(float Seconds, bool bBig, int32 School)
{
	UFighterAnim* A = Anim();
	if (!A || bDown) return;
	bCasting = true;
	StopGlow();
	if (USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>()) 
	{
		Glow = Fx->Glow(School, Body, Look.HandBone);
		if (Look.bWeaves) OtherGlow = Fx->Glow(School, Body, TEXT("hand_l"));
	}
	UAnimSequenceBase* Clip = bBig && Look.Slam ? Look.Slam : Look.Cast;
	if (!Clip) return;
	if (bHeals && Look.Prayer && Seconds > 0)
	{
		constexpr float From = 0.8f, To = 4; // the arms go up, the ring lies down. After that they only stand
		A->PlayAction(Look.Prayer, (To - From) / FMath::Max(Seconds, 0.6f), false, true, From);
	}
	else if (Clip == Look.Slam && Seconds > 0) A->PlayAction(Clip, FMath::Clamp(Clip->GetPlayLength() * 0.55f / Seconds, 0.3f, 2.f)); // lands with the spell
	else if (Look.bWeaves && Seconds > 0) A->PlayAction(Clip, FMath::Clamp(Clip->GetPlayLength() / Seconds, 0.4f, 3.f), false, true);
	else A->PlayAction(Clip, 1, true);
}

void AFighter::EndCast(bool bReleased)
{
	UFighterAnim* A = Anim();
	const bool bSlamming = A && Look.Slam && A->Action() == Look.Slam;
	bCasting = false;
	StopGlow();
	if (!A || bDown) return;
	if (!bReleased) A->StopAction();
	else if (!bSlamming) { if (Look.Release) A->PlayAction(Look.Release, 1.2f); else A->StopAction(); }
}

void AFighter::Throw()
{
	UFighterAnim* A = Anim();
	if (!A || bDown || bCasting || !Look.bWeaves || Look.Swings.IsEmpty() || A->IsActing()) return; // the end of a cast has its own
	A->PlayAction(Look.Swings[NextSwing++ % Look.Swings.Num()], 1.25f);
}

void AFighter::Hurt()
{
	UFighterAnim* A = Anim();
	if (A && !bDown && !bCasting && !A->IsActing()) A->PlayAction(Look.Flinch, 1.2f);
}

void AFighter::Fall()
{
	if (bDown) return;
	bDown = true;
	StopGlow();
	if (UFighterAnim* A = Anim()) A->PlayAction(Look.Death, 1, false, true);
}

void AFighter::Rise()
{
	if (!bDown) return;
	bDown = bCasting = false;
	if (UFighterAnim* A = Anim()) A->StopAction();
}
