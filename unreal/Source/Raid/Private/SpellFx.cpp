#include "SpellFx.h"

#include "CascadeFunctionLibrary.h"
#include "Engine/World.h"
#include "Fighter.h"
#include "Particles/ParticleSystem.h"
#include "Particles/ParticleSystemComponent.h"

namespace
{
	constexpr int32 MostBursts = 6; // a frame. More at once is noise to the eye and work for the graphics card

	UParticleSystem* Load(const TCHAR* Path)
	{
		return Path ? LoadObject<UParticleSystem>(nullptr, *FString::Printf(TEXT("%ls.%ls"), Path, *FPaths::GetBaseFilename(Path)), nullptr, LOAD_NoWarn | LOAD_Quiet) : nullptr;
	}

#define GREYSTONE "/Game/ParagonGreystone/FX/Particles/Greystone/Abilities/"
#define GIDEON "/Game/ParagonGideon/FX/Particles/Gideon/Abilities/"
	const TCHAR* Paths[][4] = {
		/* physical */ { nullptr, TEXT(GIDEON "Primary/FX/P_Gideon_Primary_Projectile"), TEXT(GREYSTONE "Primary/FX/P_Greystone_Primary_Impact"), TEXT(GREYSTONE "LeapAOE/FX/P_Greystone_LeapAOE_GroundSmash") },
		/* fire     */ { TEXT(GIDEON "Meteor/FX/P_Meteor_Cast"), TEXT(GIDEON "ProjectileMeteor/FX/P_Gideon_RMB_Proj"), TEXT(GIDEON "ProjectileMeteor/FX/P_Gideon_RMB_NoHitExplosion"), TEXT(GIDEON "ProjectileMeteor/FX/P_Gideon_RMB_HitWorld") },
		/* frost    */ { TEXT(GIDEON "Portal/FX/P_Portal_Cast"), TEXT(GIDEON "Portal/FX/P_Portal_Projectile"), TEXT(GIDEON "Portal/FX/P_Portal_Teleport_Exit"), TEXT(GIDEON "Portal/FX/P_Portal_Teleport_Enter") },
		/* holy     */ { TEXT(GIDEON "Primary/FX/P_Primary_Cast"), TEXT(GIDEON "Primary/FX/P_Gideon_Primary_Projectile"), TEXT(GIDEON "Portal/FX/P_Portal_Teleport_Exit"), nullptr },
		/* nature   */ { TEXT(GIDEON "Primary/FX/P_Primary_Cast"), TEXT(GIDEON "Primary/FX/P_Gideon_Primary_Projectile"), TEXT(GIDEON "Primary/FX/P_Gideon_Primary_HitCharacter"), nullptr },
		/* shadow   */ { TEXT(GIDEON "Burden/FX/P_Burden_Cast"), TEXT(GIDEON "Burden/FX/P_Gideon_Burden_Projectile"), TEXT(GIDEON "Burden/FX/P_Gideon_Burden_HitCharacter"), TEXT(GIDEON "Burden/FX/P_Gideon_Burden_HitWorld") },
		/* storm    */ { TEXT(GIDEON "Primary/FX/P_Primary_Cast"), TEXT(GIDEON "Primary/FX/P_Gideon_Primary_Projectile"), TEXT(GIDEON "Primary/FX/P_Gideon_Primary_HitCharacter"), nullptr },
		/* arcane   */ { TEXT(GIDEON "Primary/FX/P_Primary_Cast"), TEXT(GIDEON "Primary/FX/P_Gideon_Primary_Projectile"), TEXT(GIDEON "Primary/FX/P_Gideon_Primary_HitCharacter"), nullptr },
	};
#undef GIDEON
#undef GREYSTONE
}

void USpellFx::OnWorldBeginPlay(UWorld& World)
{
	Super::OnWorldBeginPlay(World);
	for (const auto& Path : Paths)
	{
		FSpellLook& Look = Schools.AddDefaulted_GetRef();
		Look.Hands = Load(Path[0]); Look.Missile = Load(Path[1]); Look.Hit = Load(Path[2]); Look.Blast = Load(Path[3]);
	}
}

UParticleSystemComponent* USpellFx::Glow(int32 School, USceneComponent* On, FName Bone)
{
	if (!Schools.IsValidIndex(School) || !Schools[School].Hands) return nullptr;
	return UCascadeFunctionLibrary::SpawnEmitterAttached(Schools[School].Hands, On, Bone, FVector::ZeroVector, FRotator::ZeroRotator, FVector(1), EAttachLocation::KeepRelativeOffset, true, EPSCPoolMethod::None);
}

void USpellFx::Shoot(int32 School, const FVector& From, const AActor* Target, float Takes)
{
	if (!Schools.IsValidIndex(School) || !Schools[School].Missile || !Target) return;
	FSpellFlight& Flight = Flights.AddDefaulted_GetRef();
	Flight.From = From;
	Flight.To = Target->GetActorLocation();
	Flight.Target = Target;
	Flight.Takes = FMath::Max(0.05f, Takes);
	Flight.School = School;
	Flight.Missile = UCascadeFunctionLibrary::SpawnEmitterAtLocation(GetWorld(), Schools[School].Missile, FTransform(From), false, EPSCPoolMethod::ManualRelease);
}

void USpellFx::Burst(UParticleSystem* What, const FVector& Where, float Size)
{
	if (!What || Bursts++ >= MostBursts) return;
	UCascadeFunctionLibrary::SpawnEmitterAtLocation(GetWorld(), What, FTransform(FRotator::ZeroRotator, Where, FVector(Size)), true, EPSCPoolMethod::AutoRelease);
}

void USpellFx::Hit(int32 School, const FVector& Where, float Size) { if (Schools.IsValidIndex(School)) Burst(Schools[School].Hit, Where, Size); }
void USpellFx::Blast(int32 School, const FVector& Where, float Size) { if (Schools.IsValidIndex(School)) Burst(Schools[School].Blast, Where, Size); }

void USpellFx::Tick(float Seconds)
{
	Super::Tick(Seconds);
	Bursts = 0;
	for (int32 i = Flights.Num() - 1; i >= 0; i--)
	{
		FSpellFlight& Flight = Flights[i];
		Flight.Gone += Seconds;
		if (const AFighter* Fighter = Cast<AFighter>(Flight.Target.Get())) Flight.To = Fighter->Chest();
		const float Part = FMath::Min(1.f, Flight.Gone / Flight.Takes);
		FVector At = FMath::Lerp(Flight.From, Flight.To, (double)Part);
		At.Z += FMath::Sin(Part * PI) * FVector::Dist(Flight.From, Flight.To) * 0.05f;
		if (Flight.Missile) Flight.Missile->SetWorldLocationAndRotation(At, (Flight.To - Flight.From).Rotation());
		if (Part < 1) continue;
		if (Flight.Missile) { Flight.Missile->DeactivateSystem(); Flight.Missile->ReleaseToPool(); }
		Hit(Flight.School, Flight.To);
		Flights.RemoveAtSwap(i);
	}
}
