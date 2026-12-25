#include "Fighter.h"

#include "Animation/AnimSequenceBase.h"
#include "CascadeFunctionLibrary.h"
#include "Components/SkeletalMeshComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/SkeletalMesh.h"
#include "Engine/StaticMesh.h"
#include "BladeTrail.h"
#include "FighterAnim.h"
#include "Particles/ParticleSystemComponent.h"
#include "Rules.h"
#include "SpellArt.h"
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
	Body->bDisableClothSimulation = Look.bStiff;
	Body->SetSkeletalMeshAsset(Look.Mesh);
	Body->SetWorldScale3D(FVector(Look.Scale * Scale));
	if (Look.Block)
	{
		Thing = NewObject<UStaticMeshComponent>(this);
		Thing->SetStaticMesh(Look.Block);
		if (Look.Stuff) for (int32 i = 0; i < Thing->GetNumMaterials(); i++) Thing->SetMaterial(i, Look.Stuff);
		Thing->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		Thing->SetReceivesDecals(false);
		Thing->SetupAttachment(Body);
		Thing->SetRelativeScale3D(FVector(1.35, 1.35, 1) / (Look.Scale * Scale)); // as large as it is, whoever it stands for
		Thing->RegisterComponent();
		Tall = Look.Block->GetBoundingBox().Max.Z;
		return;
	}
	Tall = Look.Mesh ? Look.Mesh->GetBounds().BoxExtent.Z * 2 * Look.Scale * Scale : 180;
	Thick = Look.Mesh ? FMath::Clamp(Look.Mesh->GetBounds().BoxExtent.Y * 0.6f * Look.Scale * Scale, Tall * 0.08f, Tall * 0.26f) : 20;
	if (Look.Stuff && Look.Mesh) Haunt();
	NextSwing = FMath::RandHelper(FMath::Max(1, Look.Swings.Num()));
	if (UFighterAnim* A = Anim()) A->SetGround(Look.Idle, Look.Run, Look.Spine, FMath::FRandRange(0.0, 3.0));
}

/** Everything they wear turns into Stuff. It keeps the shape of the face and of the hair. */
void AFighter::Haunt()
{
	const TArray<FName> Slots = Body->GetMaterialSlotNames();
	for (int32 i = 0; i < Body->GetNumMaterials(); i++)
	{
		const UMaterialInterface* Old = Body->GetMaterial(i);
		UMaterialInstanceDynamic* New = UMaterialInstanceDynamic::Create(Look.Stuff, this);
		New->SetScalarParameterValue(TEXT("Tall"), Tall);
		if (Old)
		{
			UTexture* Paper = nullptr;
			if (Old->GetTextureParameterValue(TEXT("Skin Texture"), Paper) && Paper) { New->SetTextureParameterValue(TEXT("Skin"), Paper); New->SetScalarParameterValue(TEXT("HasSkin"), 1); }
			if (Old->GetTextureParameterValue(TEXT("Alpha"), Paper) && Paper) { New->SetTextureParameterValue(TEXT("Hair"), Paper); New->SetScalarParameterValue(TEXT("HasHair"), 1); }
			if (Old->GetName().Contains(TEXT("jacket")) || Old->GetName().Contains(TEXT("Skirt")) || Old->GetName().Contains(TEXT("Jewel")))
			{
				New->SetScalarParameterValue(TEXT("Dressed"), 1);
				if (Old->GetTextureParameterValue(TEXT("Mask 01"), Paper) && Paper) New->SetTextureParameterValue(TEXT("Skin"), Paper);
			}
			for (const TCHAR* Without : { TEXT("backpack"), TEXT("lace"), TEXT("Occlusion"), TEXT("Eyelash"), TEXT("TearLine") })
				if (Old->GetName().Contains(Without)) New->SetScalarParameterValue(TEXT("Shown"), 0);
		}
		Body->SetMaterial(i, New);
	}
}

UFighterAnim* AFighter::Anim() const { return Cast<UFighterAnim>(Body->GetAnimInstance()); }
FVector AFighter::Hand() const { if (!Look.Launcher.IsNone() && Body->DoesSocketExist(Look.Launcher)) return Body->GetSocketLocation(Look.Launcher); return Body->DoesSocketExist(Look.HandBone) ? Body->GetSocketLocation(Look.HandBone) : Chest(); }
void AFighter::StopGlow() { if (Glow) Glow->DeactivateSystem(); if (OtherGlow) OtherGlow->DeactivateSystem(); Glow = OtherGlow = nullptr; }
FVector AFighter::Chest() const { return GetActorLocation() + FVector(0, 0, Tall * 0.62f); }

FVector AFighter::Heart() const
{
	for (const TCHAR* Bone : { TEXT("spine_03"), TEXT("spine_02"), TEXT("j_spine_2") }) if (Look.Mesh && Body->DoesSocketExist(Bone)) return Body->GetSocketLocation(Bone);
	return Chest();
}

FVector AFighter::Bow(const FVector& To) const { const FVector At = GetActorLocation(); return At + (To - At).GetSafeNormal2D() * Tall * 0.35 + FVector(0, 0, Tall * 0.76); }

FVector AFighter::Skin(const FVector& From) const
{
	const FVector To = Heart(), Way = To - From;
	return To - Way.GetSafeNormal() * FMath::Min(Thick, Way.Size() * 0.3);
}

void AFighter::Place(const FVector2D& Where, const FVector2D& InFacing, bool bInMoving)
{
	Before = Now;
	Now = Where;
	if (!InFacing.IsNearlyZero()) Facing = InFacing;
	bMoving = bInMoving;
	const float Speed = FVector2D::Distance(Before, Now) / FRules::StepSeconds;
	Pace = Speed > 3000 ? 0 : FMath::Lerp(Pace, Speed, Speed < 20 ? 0.6f : 0.35f); // faster than that is a leap, not a run. Whoever stands must not go on running on the spot
}

void AFighter::Snap()
{
	Before = Shown = Now;
	Pace = 0;
	SetActorLocationAndRotation(FVector(Now, 0), FRotator(0, FMath::RadiansToDegrees(FMath::Atan2(Facing.Y, Facing.X)) + Look.Yaw, 0));
}

void AFighter::Show(float Between, float Seconds)
{
	const FVector2D Exact = FMath::Lerp(Before, Now, (double)Between);
	// The rules start and stop people from one step to the next. Drawn a little behind, they get going and slow down.
	constexpr double Furthest = 45;
	Shown = FMath::Vector2DInterpTo(Shown, Exact, Seconds, 18);
	if (const FVector2D Behind = Shown - Exact; Behind.SizeSquared() > Furthest * Furthest) Shown = Exact + Behind.GetSafeNormal() * Furthest;
	const FVector2D At = Shown;
	// feet follow the way somebody runs, otherwise they look where the rules say
	const bool bHops = HopTook < HopLasts;
	const bool bRuns = bMoving && Pace > 60 && !bHops;
	UFighterAnim* Moves = Anim();
	const AFighter* Enemy = bRaider && (bRuns || bShoots) && !bDown && Moves && Moves->IsActing() ? Aims.Get() : nullptr;
	const FVector2D ToEnemy = Enemy ? FVector2D(Enemy->GetActorLocation() - GetActorLocation()).GetSafeNormal() : FVector2D::ZeroVector;
	const bool bBackwards = bRuns && FVector2D::DotProduct((Now - Before).GetSafeNormal(), ToEnemy) < -0.35;
	const FVector2D Way = GlanceLeft > 0 ? Glancing : bRuns ? (bBackwards ? Before - Now : Now - Before) : Facing;
	FRotator Turn = GetActorRotation();
	if (!bDown && !Way.IsNearlyZero())
	{
		const FRotator Want(0, FMath::RadiansToDegrees(FMath::Atan2(Way.Y, Way.X)) + Look.Yaw, 0);
		Turn = FMath::RInterpTo(Turn, Want, Seconds, GlanceLeft > 0 ? 24 : 11);
	}
	GlanceLeft -= Seconds;
	const float Off = ToEnemy.IsNearlyZero() ? 0 : FMath::FindDeltaAngleDegrees(Turn.Yaw - Look.Yaw, FMath::RadiansToDegrees(FMath::Atan2(ToEnemy.Y, ToEnemy.X)));
	Twist = FMath::FInterpTo(Twist, FMath::Clamp(Off, -80.f, 80.f), Seconds, 12);
	const FVector Reach = Enemy && bShoots ? Enemy->Heart() - (GetActorLocation() + FVector(0, 0, Tall * 0.65f)) : FVector::ZeroVector;
	Lean = FMath::FInterpTo(Lean, FMath::Clamp(FMath::RadiansToDegrees(FMath::Atan2(Reach.Z, FMath::Max(1.0, Reach.Size2D()))), -30.0, 30.0), Seconds, 10);
	if (const float Large = FMath::FInterpConstantTo(Swelled, SwellTo, Seconds, 0.08f); Large != Swelled) { SetActorScale3D(GetActorScale3D() * (Large / Swelled)); Swelled = Large; }
	Hovering = FMath::FInterpTo(Hovering, bDown ? 0.f : Look.Hovers * GetActorScale3D().X, Seconds, 4);
	float Up = Hovering;
	if (bHops)
	{
		HopTook += Seconds;
		Up += FMath::Sin(FMath::Min(1.f, HopTook / HopLasts) * PI) * HopHigh;
	}
	Soared = bSoars && !bDown ? FMath::FInterpTo(Soared, GetActorScale3D().X > 1.5f ? 130.f : 330.f, Seconds, 3.5f) : FMath::FInterpConstantTo(Soared, 0.f, Seconds, bHops && Dive > 0 ? Dive : 1900);
	Up += Soared;
	WingsLeft = bDown ? 0 : WingsLeft - Seconds;
	if (const float Open = FMath::FInterpConstantTo(Wings, WingsLeft > 0 ? 1.f : 0.f, Seconds, 4); Open != Wings)
	{
		Wings = Open;
		Body->SetScalarParameterValueOnMaterials(TEXT("WingAlpha"), Wings);
	}
	if (constexpr float Takes = 1.25f; Look.bClimbs && Climbed < Takes)
	{
		Climbed += Seconds;
		Up -= (1 - FMath::InterpEaseOut(0.f, 1.f, FMath::Clamp(Climbed / Takes, 0.f, 1.f), 2.2f)) * Tall * 1.15f;
	}
	if (bDown && Look.bSinks)
	{
		Sunk += Seconds;
		Up -= FMath::SmoothStep(0.6f, 3.4f, Sunk) * Tall * 0.6f;
	}
	SetActorLocationAndRotation(FVector(At, Up) + Aside, Turn);
	TrailLeft -= Seconds;
	if (TrailLeft > 0 && Trails.IsEmpty() && Look.Trail.A > 0)
		for (int32 i = 0; i + 1 < Look.Blades.Num(); i += 2)
		{
			UBladeTrail* One = NewObject<UBladeTrail>(this);
			One->Follow(Body, Look.Blades[i], Look.Blades[i + 1], Look.Trail);
			Trails.Add(One);
		}
	for (UBladeTrail* One : Trails) One->Move(Seconds, TrailLeft > 0 && !bBare);
	if (UFighterAnim* A = Moves)
	{
		A->SetTwist(Twist, Lean);
		const float Stride = FMath::Max(1.f, Look.RunSpeed * GetActorScale3D().X);
		A->SetPace(!bDown && !bHops && Pace > 40 ? 1 : 0, FMath::Clamp(Pace / Stride, 0.55f, 1.6f) * (bBackwards ? -1 : 1));
	}
}

void AFighter::Glance(const FVector& At, float Seconds) { Glancing = FVector2D(At - GetActorLocation()); GlanceLeft = Seconds; }
void AFighter::Freeze(bool bStiff) { Body->bPauseAnims = bStiff; Body->bNoSkeletonUpdate = bStiff; }

void AFighter::Swing()
{
	bSoars = false;
	UFighterAnim* A = Anim();
	if (A && !bDown && !bCasting && Look.Moves.Contains(TEXT("swing"))) { if (HopTook >= HopLasts) Act(TEXT("swing")); return; }
	if (!A || bDown || bCasting || Look.Swings.IsEmpty()) return;
	// a new blow may cut the end of the last one, never its middle
	if (A->IsActing() && A->Action() != Look.Flinch && !Look.Swings.Contains(A->Action())) return;
	A->PlayAction(Look.Swings[NextSwing++ % Look.Swings.Num()], 1.15f);
	DrawTrail();
}

bool AFighter::Act(FName Spell)
{
	UFighterAnim* A = Anim();
	const FFighterMove* Move = Look.Moves.Find(Mine(Spell));
	if (!A || bDown || !Move || Move->Blows.IsEmpty()) return false;
	const int32 i = NextBlow.FindOrAdd(Spell)++ % Move->Blows.Num();
	A->PlayBlow(Move->Blows[i], Move->Rates[i], Move->Hits[i], Move->Untils[i], WindUp, Move->Fronts[i]);
	DrawTrail();
	return true;
}

void AFighter::StartCast(FName Spell, float Seconds, int32 School)
{
	UFighterAnim* A = Anim();
	if (!A || bDown) return;
	if (Seconds <= 0) { if (!Act(Spell) && Look.Release) A->PlayAction(Look.Release, 1.2f); return; }
	bCasting = true;
	StopGlow();
	if (USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>())
	{
		if (!ArtOf(Spell)) Glow = Fx->Glow(School, Body, Look.HandBone); // a raider has a light of their own spell
		if (Glow && Look.bWeaves) OtherGlow = Fx->Glow(School, Body, TEXT("hand_l"));
	}
	const FFighterMove* Move = Look.Moves.Find(Mine(Spell));
	if (!Look.Idle && Move && !Move->Charge) { A->StopAction(); A->SetLow(true); return; }
	UAnimSequenceBase* Clip = Move && Move->Charge ? Move->Charge : Look.Cast;
	if (!Clip) return;
	A->SetHowl(!Look.Idle); // a spirit only casts to call somebody
	// casters begin the next spell as soon as the last one has left, and that one still wants to be seen
	const float Delay = bRaider ? FMath::Max(0.f, FMath::Min(0.5f, Seconds * 0.35f) - A->BlowAge()) : 0;
	const bool bOnce = Move && Move->Charge && Move->To > 0;
	const float Slowest = bRaider ? 0.7f : 0.12f; // a slower gesture looks like standing still. It is held at the end instead
	A->PlayCharge(Clip, bOnce ? FMath::Clamp((Move->To - Move->From) / (Seconds - Delay), Slowest, 3.f) : 1, bOnce ? Move->From : 0, bOnce ? Move->To : 0, Delay);
}

void AFighter::EndCast(FName Spell, bool bReleased)
{
	if (!bCasting) return; // it had no cast, so the blow is already on its way
	UFighterAnim* A = Anim();
	bCasting = false;
	StopGlow();
	if (!A || bDown) return;
	A->SetHowl(false);
	const FFighterMove* Move = Look.Moves.Find(Mine(Spell));
	if (!Look.Idle && Move && !Move->Charge) { if (!bReleased) A->SetLow(false); return; } // stays low until the jump
	if (const FFighterMove* Waits = bReleased ? Look.Moves.Find(FName(TEXT("wait:") + Spell.ToString())) : nullptr; Waits && Waits->Charge) A->PlayAction(Waits->Charge, Waits->To > 0 ? (Waits->To - Waits->From) / 6 : 1, Waits->To <= 0, true, Waits->From, Waits->To);
	else if (!bReleased || (Move && Move->Blows.IsEmpty())) A->StopAction();
	else if (!Act(Spell)) { if (Look.Release) A->PlayAction(Look.Release, 1.2f); else A->StopAction(); }
}

void AFighter::Hop(float Seconds, float High) { HopTook = 0; HopLasts = Seconds; HopHigh = High; }

void AFighter::Pounce(FName Spell, float Seconds)
{
	Dive = Soared / FMath::Max(0.1f, Seconds); // whoever is up there already only has to come down
	Hop(Seconds, bSoars ? 0 : FMath::Max(130.f, Tall * 0.9f));
	bSoars = false;
	UFighterAnim* A = Anim();
	const FFighterMove* Move = Look.Moves.Find(FName(TEXT("leap:") + Spell.ToString())); // the jump may be another clip than the cast before it
	if (!Move) Move = Look.Moves.Find(Spell);
	if (!A || bDown || !Move || Move->Blows.IsEmpty()) return;
	A->SetLow(false);
	A->PlayAction(Move->Blows[0], (Move->Untils[0] - Move->Hits[0]) / FMath::Max(0.1f, Seconds), false, false, Move->Hits[0], Move->Untils[0]);
}

void AFighter::Appear()
{
	if (Look.bClimbs) { Climbed = 0; Act(TEXT("climb")); }
	if (UFighterAnim* A = Anim(); A && !Look.Vanish.IsNone()) A->Fade(0, 1, 0.8f);
}

FName AFighter::Mine(FName Spell) const
{
	if (!bBare) return Spell;
	const FName Without(*(Spell.ToString() + TEXT("_bare")));
	return Look.Moves.Contains(Without) ? Without : Spell;
}

void AFighter::Disarm(bool bGone)
{
	if (bBare == bGone || Look.Weapon.IsNone() || !Look.Mesh) return;
	bBare = bGone;
	const TArray<FSkeletalMaterial>& Parts = Look.Mesh->GetMaterials();
	for (int32 i = 0; i < Parts.Num(); i++)
		if (Parts[i].MaterialSlotName == Look.Weapon) for (int32 Lod = 0; Lod < Body->GetNumLODs(); Lod++) Body->ShowMaterialSection(i, INDEX_NONE, !bBare, Lod);
	if (UFighterAnim* A = Anim()) A->SetGround(bBare && Look.BareIdle ? Look.BareIdle : Look.Idle, bBare && Look.BareRun ? Look.BareRun : Look.Run, Look.Spine, 0);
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
	EndTrail();
	Freeze(false);
	if (Thing)
	{
		Thing->SetVisibility(false);
		if (USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>()) Fx->Cast(Look.Vanish, this);
		return;
	}
	UFighterAnim* A = Anim();
	if (!A) return;
	A->SetLow(false);
	Sunk = 0;
	if (USpellFx* Fx = Look.bSinks ? GetWorld()->GetSubsystem<USpellFx>() : nullptr) { Fx->Cast(TEXT("mire_takes"), this); Fx->Begin(TEXT("mire_takes"), this, 6); }
	if (Look.Death) { A->PlayAction(Look.Death, 1, false, true); return; }
	if (const FFighterMove* Kneels = Look.Moves.Find(TEXT("fall")); Kneels && Kneels->Blows.Num()) { A->PlayAction(Kneels->Blows[0], Kneels->Rates[0], false, true, Kneels->Hits[0], Kneels->Untils[0]); return; }
	A->Fade(1, 0, 1.4f);
	if (USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>()) Fx->Cast(Look.Vanish, this);
}

void AFighter::Rise()
{
	if (!bDown) return;
	bDown = bCasting = false;
	if (UFighterAnim* A = Anim()) { A->StopAction(); A->Fade(1, 1, 1); }
}
