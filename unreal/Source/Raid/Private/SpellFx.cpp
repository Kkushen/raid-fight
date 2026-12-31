#include "SpellFx.h"
#include "Options.h"

#include "CascadeFunctionLibrary.h"
#include "Animation/AnimSequenceBase.h"
#include "Components/DecalComponent.h"
#include "Components/InstancedStaticMeshComponent.h"
#include "Components/SkeletalMeshComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/SkeletalMesh.h"
#include "Engine/StaticMesh.h"
#include "Engine/World.h"
#include "Fighter.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "NiagaraComponent.h"
#include "NiagaraFunctionLibrary.h"
#include "NiagaraSystem.h"
#include "Particles/ParticleSystem.h"
#include "Particles/ParticleSystemComponent.h"
#include "Ground.h"
#include "SpellArt.h"

namespace
{
	const TCHAR* const Souls = TEXT("/Game/ParagonSevarog/FX/Particles/Abilities/SoulSiphon/FX/P_SoulSwirls");
	constexpr int32 MostBursts = 6; // maximum credit. More at once is noise to the eye and work for the graphics card

	template <class T = UParticleSystem> T* Load(const TCHAR* Path)
	{
		return Path ? LoadObject<T>(nullptr, *FString::Printf(TEXT("%ls.%ls"), Path, *FPaths::GetBaseFilename(Path)), nullptr, LOAD_NoWarn | LOAD_Quiet) : nullptr;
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

TArray<FSoftObjectPath> USpellFx::Files()
{
	TArray<FSoftObjectPath> All;
	auto Add = [&All](const TCHAR* Path) { if (Path) All.AddUnique(FSoftObjectPath(FString::Printf(TEXT("%ls.%ls"), Path, *FPaths::GetBaseFilename(Path)))); };
	for (const auto& Path : Paths) for (const TCHAR* One : Path) Add(One);
	for (const FSpellArt& Art : AllArt())
	{
		for (const TCHAR* What : { Art.Hit, Art.Ground, Art.Self, Art.Flies, Art.Shaft, Art.Stands, Art.Moves, Art.Shape ? Art.Shape->Mesh : nullptr, Art.Around ? Art.Around->Mesh : nullptr }) Add(What);
		for (const FWorn& Worn : Art.Wears) Add(Worn.What);
	}
	for (const TCHAR* What : { Souls, GemShape().Mesh, SkullShape().Mesh, ThicketShape().Mesh, ChainShape().Mesh, HarpoonShape().Mesh, BloomShape().Mesh, TEXT("/Game/Raid/M_Hole"), TEXT("/Game/ParagonKwang/Characters/Heroes/Kwang/Animations/LevelStart"), TEXT("/Game/KiteDemo/Environments/Rocks/Medium_Boulder_001/Medium_Boulder_001") }) Add(What);
	return All;
}

void USpellFx::OnWorldBeginPlay(UWorld& World)
{
	Super::OnWorldBeginPlay(World);
	if (World.GetMapName().Contains(TEXT("Lounge"))) return; // nobody casts there
	for (const auto& Path : Paths)
	{
		FSpellLook& Look = Schools.AddDefaulted_GetRef();
		Look.Hands = Load(Path[0]); Look.Missile = Load(Path[1]); Look.Hit = Load(Path[2]); Look.Blast = Load(Path[3]);
	}
	auto Paint = [](const TCHAR* Name) { return LoadObject<UMaterialInterface>(nullptr, *FString::Printf(TEXT("/Game/Raid/%ls.%ls"), Name, Name)); };
	ShellPaint = Paint(TEXT("M_Shell")); RunePaint = Paint(TEXT("M_Rune")); OrbPaint = Paint(TEXT("M_Orb")); TailPaint = Paint(TEXT("M_Tail")); BodyPaint = Paint(TEXT("M_Missile"));
	Ball = LoadObject<UStaticMesh>(nullptr, TEXT("/Engine/BasicShapes/Sphere.Sphere"));
	Tube = LoadObject<UStaticMesh>(nullptr, TEXT("/Engine/BasicShapes/Cylinder.Cylinder"));
	Cone = LoadObject<UStaticMesh>(nullptr, TEXT("/Engine/BasicShapes/Cone.Cone"));
	for (const FSoftObjectPath& One : Files()) // now, not in the middle of a fight
		if (UObject* Found = One.TryLoad()) Held.Add(One.GetLongPackageFName(), Found);
		else UE_LOG(LogTemp, Warning, TEXT("LogRaid no effect %s"), *One.ToString());
	Stage = World.SpawnActor<AActor>();
	USceneComponent* Root = NewObject<USceneComponent>(Stage);
	Stage->SetRootComponent(Root);
	Root->RegisterComponent();
}

// ---- lights that are used again ----

FSpellGlow USpellFx::Take(UStaticMesh* Mesh, UMaterialInterface* Paint, const FLinearColor& Colour)
{
	FSpellGlow Glow;
	if (!Mesh || !Paint || !Stage) return Glow;
	const int32 Free = Spare.IndexOfByPredicate([&](const FSpellGlow& G) { return G.Mesh && G.Mesh->GetStaticMesh() == Mesh && G.Paint && G.Paint->Parent == Paint; });
	if (Free != INDEX_NONE) { Glow = Spare[Free]; Spare.RemoveAtSwap(Free); }
	else
	{
		Glow.Mesh = NewObject<UStaticMeshComponent>(Stage);
		Glow.Mesh->SetStaticMesh(Mesh);
		Glow.Mesh->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		Glow.Mesh->SetCastShadow(false);
		Glow.Mesh->SetReceivesDecals(false);
		Glow.Paint = UMaterialInstanceDynamic::Create(Paint, this);
		Glow.Mesh->SetMaterial(0, Glow.Paint);
		Glow.Mesh->RegisterComponent();
	}
	Glow.Paint->SetVectorParameterValue(TEXT("Colour"), Colour);
	Glow.Mesh->SetVisibility(true);
	return Glow;
}

void USpellFx::Give(FSpellGlow& Glow)
{
	if (!Glow.Mesh) return;
	Glow.Mesh->SetVisibility(false);
	Spare.Add(Glow);
	Glow = FSpellGlow();
}

void USpellFx::Crowd(int32 Raiders)
{
	bLightFx = FOptions::Get().Quality <= 1;
	bBriefBuffs = bLightFx && Raiders > 10;
	Quiet = FMath::GetMappedRangeValueClamped(FVector2f(5, 20), FVector2f(0.85f, 0.4f), (float)Raiders);
}

float USpellFx::Loud(const FSpellArt& Art) const { return Art.bFoe ? 1 : Quiet; }

// ---- bursts ----

UParticleSystemComponent* USpellFx::Glow(int32 School, USceneComponent* On, FName Bone)
{
	if (!Schools.IsValidIndex(School) || !Schools[School].Hands) return nullptr;
	return UCascadeFunctionLibrary::SpawnEmitterAttached(Schools[School].Hands, On, Bone, FVector::ZeroVector, FRotator::ZeroRotator, FVector(1), EAttachLocation::KeepRelativeOffset, true, EPSCPoolMethod::None);
}

UFXSystemComponent* USpellFx::Spawn(UFXSystemAsset* What, const FTransform& Where, const FLinearColor& Colour, bool bKeep)
{
	if (!bKeep)
	{
		// Shared by muzzle flashes and impacts, even when several sim steps land together.
		if (BurstBudget < 1) return nullptr;
		BurstBudget -= 1;
	}
	if (UNiagaraSystem* New = ::Cast<UNiagaraSystem>(What))
	{
		UNiagaraComponent* Made = UNiagaraFunctionLibrary::SpawnSystemAtLocation(GetWorld(), New, Where.GetLocation(), Where.Rotator(), Where.GetScale3D(), !bKeep, false, bKeep ? ENCPoolMethod::ManualRelease : ENCPoolMethod::AutoRelease);
		if (!Made) return nullptr;
		Dye(Made, Colour);
		Made->SetCustomTimeDilation(bKeep ? 1 : 1.7f); // made for the eye alone. In a fight the ground has to be free again soon
		Made->Activate(true);
		Endings.RemoveAllSwap([Made](const FSpellEnding& E) { return E.What == Made; });
		if (!bKeep)
		{
			FSpellEnding& End = Endings.AddDefaulted_GetRef();
			End.What = Made;
			End.Left = bLightFx ? 0.45f : 0.7f;
		}
		return Made;
	}
	return Pooled(::Cast<UParticleSystem>(What), Where, bKeep);
}

UParticleSystemComponent* USpellFx::Pooled(UParticleSystem* What, const FTransform& Where, bool bKeep)
{
	UParticleSystemComponent* Made = UCascadeFunctionLibrary::SpawnEmitterAtLocation(GetWorld(), What, Where, !bKeep, bKeep ? EPSCPoolMethod::ManualRelease : EPSCPoolMethod::AutoRelease);
	// The engine forgets that one from the pool has its shaders already, complains about it, and the game stands still while it writes that down
	if (Made && !Made->GetPSOPrecacheComponentData().IsPSOPrecacheCalled()) Made->PrecachePSOs();
	if (Made)
	{
		// A pooled impact may come back as a missile before its old deadline.
		Endings.RemoveAllSwap([Made](const FSpellEnding& E) { return E.What == Made; });
		if (!bKeep)
		{
			FSpellEnding& End = Endings.AddDefaulted_GetRef();
			End.What = Made;
			End.Left = bLightFx ? 0.6f : 1.2f;
		}
	}
	return Made;
}

void USpellFx::Dye(UFXSystemComponent* What, const FLinearColor& Colour)
{
	UNiagaraComponent* On = ::Cast<UNiagaraComponent>(What);
	const UNiagaraSystem* System = On ? On->GetAsset() : nullptr;
	if (!System) return;
	FSpellDyes* Mine = Dyes.Find(System);
	if (!Mine)
	{
		Mine = &Dyes.Add(System);
		TArray<FNiagaraVariable> Knobs;
		System->GetExposedParameters().GetParameters(Knobs);
		for (const FNiagaraVariable& Knob : Knobs)
			if (Knob.GetType() == FNiagaraTypeDefinition::GetColorDef()) Mine->All.Emplace(Knob.GetName(), System->GetExposedParameters().GetParameterValue<FLinearColor>(Knob));
	}
	const FVector3f Own = FVector3f(Colour.R, Colour.G, Colour.B).GetSafeNormal();
	for (const auto& [Name, Was] : Mine->All)
	{
		const float Bright = FMath::Max3(Was.R, Was.G, Was.B), Pale = Bright > 0 ? FMath::Min3(Was.R, Was.G, Was.B) / Bright : 0;
		const bool bFits = (FVector3f(Was.R, Was.G, Was.B).GetSafeNormal() | Own) > 0.9f; // fire that is fire already keeps its yellows and reds
		FLinearColor Now = bFits ? Was : FMath::Lerp(Colour, FLinearColor::White, Pale * 0.7f) * Bright;
		Now.A = Was.A;
		On->SetVariableLinearColor(Name, Now); // always, it may have been another colour the last time
	}
}

void USpellFx::Burst(UFXSystemAsset* What, const FVector& Where, float Size, const FLinearColor& Colour)
{
	if (!What) return;
	Spawn(What, FTransform(FRotator::ZeroRotator, Where, FVector(Size)), Colour, false);
}

FSpellGlow USpellFx::Body(const FSpellShape& Shape, const FLinearColor& Colour)
{
	FSpellGlow Made = Take(::Cast<UStaticMesh>(Held.FindRef(Shape.Mesh).Get()), BodyPaint, Colour);
	if (Made.Paint) { Made.Paint->SetScalarParameterValue(TEXT("Wave"), Shape.Wave); Made.Paint->SetScalarParameterValue(TEXT("Solid"), Shape.bSolid ? 1 : 0); Made.Paint->SetScalarParameterValue(TEXT("Power"), 1); }
	return Made;
}

UFXSystemAsset* USpellFx::Find(const TCHAR* What)
{
	return What ? ::Cast<UFXSystemAsset>(Held.FindRef(What).Get()) : nullptr;
}

void USpellFx::Burst(const TCHAR* What, const FVector& Where, float Size, const FLinearColor& Colour) { Burst(Find(What), Where, Size, Colour); }

void USpellFx::PutOn(const FSpellArt& Art, const AFighter* On, TArray<TObjectPtr<UFXSystemComponent>>& Into)
{
	for (const FWorn& One : Art.Wears)
		if (UFXSystemAsset* What = Find(One.What))
		{
			const FName Where = On->Body->DoesSocketExist(One.Where) ? FName(One.Where) : NAME_None;
			UFXSystemComponent* Made = nullptr;
			if (UNiagaraSystem* New = ::Cast<UNiagaraSystem>(What))
			{
				UNiagaraComponent* Worn = UNiagaraFunctionLibrary::SpawnSystemAttached(New, On->Body, Where, FVector::ZeroVector, FRotator::ZeroRotator, FVector(One.Size * Loud(Art)), EAttachLocation::KeepRelativeOffset, true, ENCPoolMethod::None, false);
				Dye(Worn, Art.Colour);
				if (Worn) Worn->Activate(true);
				Made = Worn;
			}
			else Made = UCascadeFunctionLibrary::SpawnEmitterAttached(::Cast<UParticleSystem>(What), On->Body, Where, FVector::ZeroVector, FRotator::ZeroRotator, FVector(One.Size * Loud(Art)), EAttachLocation::KeepRelativeOffset, true, EPSCPoolMethod::None);
			if (!Made) continue;
			if (One.bAhead) { Made->SetUsingAbsoluteRotation(true); Made->SetWorldRotation(FRotator(0, On->Heading(), 0)); }
			Into.Add(Made);
		}
}

void USpellFx::TakeOff(TArray<TObjectPtr<UFXSystemComponent>>& Worn)
{
	for (UFXSystemComponent* One : Worn) if (One) One->Deactivate(); // it ends by itself and is gone then
	Worn.Empty();
}

void USpellFx::Hit(int32 School, const FVector& Where, float Size) { if (Schools.IsValidIndex(School)) Burst(Schools[School].Hit, Where, Size); }
void USpellFx::Blast(int32 School, const FVector& Where, float Size) { if (Schools.IsValidIndex(School)) Burst(Schools[School].Blast, Where, Size); }

void USpellFx::Arrive(FName Spell, int32 School, const FVector& Chest, const FVector& Feet)
{
	const FSpellArt* Art = ArtOf(Spell);
	if ((!Art || (!Art->bFoe && Art->HitSize <= 1)) && (Quiet < 0.8f || bLightFx)) // twenty of them hit something all the time, and nobody looks at each of these
	{
		if (Clock - LastHit < (bLightFx ? 0.22 : 0.15)) return;
		LastHit = Clock;
	}
	if (!Art) { Hit(School, Chest, Quiet < 0.8f ? 0.38f : 0.6f); return; }
	const float Size = Loud(*Art);
	Burst(Art->Hit, Chest, Art->HitSize * Size, Art->Colour);
	Burst(Art->Ground, Feet + FVector(0, 0, 5), Art->GroundSize * Size, Art->Colour);
}

void USpellFx::Leave(FName Spell, const FVector& Where) { if (const FSpellArt* Art = ArtOf(Spell)) Burst(Art->Self, Where, Art->SelfSize, Art->Colour); }

void USpellFx::Gather(FName Spell, const AFighter* By, float Seconds)
{
	const FSpellArt* Art = ArtOf(Spell);
	if (!Art || !By || (Art->Missile == EMissile::None && Art->Wears.IsEmpty()) || Seconds < 0.3f) return;
	Scatter(By);
	FSpellGather& One = Gathers.AddDefaulted_GetRef();
	PutOn(*Art, By, One.Worn);
	One.By = By; One.Takes = Seconds;
	if (Art->Missile == EMissile::None || Art->Shaft) return; // an arrow is on the string already
	One.Shape = Art->Shape;
	One.Light = One.Shape ? Body(*One.Shape, Art->Colour) : Take(Ball, OrbPaint, Art->Colour);
	if (One.Light.Paint && !One.Shape) One.Light.Paint->SetScalarParameterValue(TEXT("Power"), 1.5f);
	One.Size = Art->Size * Loud(*Art) * (One.Shape ? 0.7f : Art->Missile == EMissile::Orb ? 0.34f : 0.16f);
}

void USpellFx::Scatter(const AFighter* By)
{
	for (int32 i = Gathers.Num() - 1; i >= 0; i--) if (Gathers[i].By == By) { TakeOff(Gathers[i].Worn); Give(Gathers[i].Light); Gathers.RemoveAtSwap(i); }
}

void USpellFx::Cast(FName Spell, const AFighter* By)
{
	const FSpellArt* Art = ArtOf(Spell);
	if (!Art || !By) return;
	if (!Art->bMuzzle) Burst(Art->Self, By->GetActorLocation() + FVector(0, 0, 10), Art->SelfSize * Loud(*Art), Art->Colour);
	if (!Art->bLasts && (Art->Rune > 0 || Art->Shell > 0)) Begin(Spell, By, 0.9f);
}

void USpellFx::Land(FName Spell, int32 School, const AFighter* By, const AFighter* Target)
{
	if (!Target) return;
	const FSpellArt* Art = ArtOf(Spell);
	if (Art && Art->Stands) return; // it only has to be put down
	if (Art && Art->Missile != EMissile::None && By && By != Target) { Shoot(Spell, School, By, Target, 0.22f); return; } // the rules let it land at once, the eye wants to follow it
	if (Art && Art->bWhip && By && By != Target) Rope(By, Target, 0.42f, Art->Colour * Loud(*Art));
	const FVector Chest = By && By != Target ? FMath::Lerp(By->Chest(), Target->Chest(), 0.72) : Target->Chest();
	Arrive(Spell, School, Chest, Target->GetActorLocation());
}

// ---- missiles ----

void USpellFx::Flash(FName Spell, const AFighter* By, const FRotator& Way)
{
	const FSpellArt* Art = ArtOf(Spell);
	if (!Art || !Art->Self || !By) return;
	if (UFXSystemAsset* Found = Find(Art->Self)) Spawn(Found, FTransform(Way, By->Hand(), FVector(Art->SelfSize * Loud(*Art))), Art->Colour, false);
}

void USpellFx::Shoot(FName Spell, int32 School, const AFighter* By, const AFighter* Target, float Takes)
{
	if (!By || !Target) return;
	const FSpellArt* Art = ArtOf(Spell);
	if (Art && Art->bMuzzle) Flash(Spell, By, (Target->Heart() - By->Hand()).Rotation());
	FVector From = By->Hand();
	if (Art && Art->Shaft) From = By->Bow(Target->Heart());
	else From.Z = FMath::Max(From.Z, By->GetActorLocation().Z + By->Height() * 0.6); // the hand may still hang down when the rules let it go
	FSpellFlight* Flight = Launch(Spell, School, From, Target, Takes);
	if (!Flight || !Art || !Art->Shape) return;
	Flight->By = By;
	Flight->Waits = FMath::Min(By->LetsGoIn(), Takes * 0.6f);
	if (Flight->Missile && Flight->Waits > 0) { Flight->Missile->SetHiddenInGame(true); Flight->Missile->Deactivate(); } // the trail begins with the throw
}

void USpellFx::Fire(FName Spell, const AFighter* By, const AFighter* Target)
{
	FSpellStay* Stay = Stays.FindByPredicate([&](const FSpellStay& S) { return S.Spell == Spell && S.On == By && S.Stands; });
	const FSpellArt* Art = ArtOf(Spell);
	if (!Stay || !Art || !Target) return;
	Stay->Heading = (Target->GetActorLocation() - Stay->Where).Rotation().Yaw;
	Burst(Art->Hit, Target->Skin(Stay->Where), Art->HitSize * Loud(*Art), Art->Colour);
	Launch(Spell, 0, Stay->Where + FVector(0, 0, Art->Barrel * 100) + FRotator(0, Stay->Heading, 0).Vector() * 60, Target, 0.18f);
}

FSpellFlight* USpellFx::Launch(FName Spell, int32 School, const FVector& From, const AFighter* Target, float Takes)
{
	const FSpellArt* Art = ArtOf(Spell);
	const bool bOwn = Art && (Art->Missile != EMissile::None || Art->Flies || Art->Shaft);
	if (!bOwn && (!Schools.IsValidIndex(School) || !Schools[School].Missile)) return nullptr;
	FSpellFlight& Flight = Flights.AddDefaulted_GetRef();
	Flight.From = From;
	Flight.To = Target->Skin(From);
	Flight.Target = Target;
	Flight.Takes = FMath::Max(0.05f, Takes);
	Flight.School = School;
	Flight.Spell = Spell;
	if (!bOwn) { Flight.Missile = Pooled(Schools[School].Missile, FTransform(Flight.From), true); return &Flight; }
	const FRotator Way = (Flight.To - From).Rotation();
	if (!bLightFx || Art->bFoe || (!Art->Shaft && Art->Missile == EMissile::None))
		if (UFXSystemAsset* Goes = Find(Art->Flies)) Flight.Missile = Spawn(Goes, FTransform(Way, From, FVector(Art->FliesSize * Loud(*Art))), Art->Colour, true);
	if (Art->Shaft)
	{
		const bool bNew = SpareShafts.IsEmpty();
		Flight.Shaft = bNew ? NewObject<UStaticMeshComponent>(Stage) : SpareShafts.Pop(EAllowShrinking::No).Get();
		Flight.Shaft->SetStaticMesh(::Cast<UStaticMesh>(Held.FindRef(Art->Shaft).Get()));
		if (bNew)
		{
			Flight.Shaft->SetCollisionEnabled(ECollisionEnabled::NoCollision);
			Flight.Shaft->SetCastShadow(false);
		}
		Flight.Shaft->SetWorldScale3D(FVector(Art->ShaftSize));
		Flight.Shaft->SetWorldLocationAndRotation(From, FRotationMatrix::MakeFromZ(Way.Vector()).ToQuat());
		if (bNew) Flight.Shaft->RegisterComponent();
		else Flight.Shaft->SetVisibility(true);
	}
	if (Art->Missile == EMissile::None) return &Flight;
	Flight.Body = Art->Shape ? Body(*Art->Shape, Art->Colour) : Take(Ball, OrbPaint, Art->Colour);
	if (!bLightFx || Art->bFoe) Flight.Tail = Take(Cone, TailPaint, Art->Colour * Loud(*Art));
	if (Flight.Body.Paint && !Art->Shape) Flight.Body.Paint->SetScalarParameterValue(TEXT("Power"), Art->Missile == EMissile::Orb ? 1.5f : 3);
	const float Size = Art->Size * Loud(*Art);
	if (Flight.Body.Mesh) Flight.Body.Mesh->SetWorldScale3D(Art->Shape ? FVector(Size) : Art->Missile == EMissile::Arrow ? FVector(1.1, 0.07, 0.07) * Size : Art->Missile == EMissile::Disc ? FVector(0.75, 0.75, 0.14) * Size : FVector(0.34) * Size);
	if (Flight.Tail.Mesh) Flight.Tail.Mesh->SetWorldScale3D(Art->Missile == EMissile::Arrow ? FVector(0.10, 0.10, 1.9) * Size : Art->Missile == EMissile::Disc ? FVector(0.6, 0.12, 1.4) * Size : FVector(Art->Shape ? 0.22 : 0.32) * FVector(1, 1, Art->Shape ? 9 : 5) * Size);
	return &Flight;
}

// ---- what stays for a while ----

void USpellFx::Begin(FName Spell, const AFighter* On, float Seconds)
{
	const FSpellArt* Art = ArtOf(Spell);
	if (!Art || !On || !Stage || (Art->Rune <= 0 && Art->Shell <= 0 && Art->Wears.IsEmpty() && !Art->Stands && !Art->Around)) return;
	if (FSpellStay* Old = Stays.FindByPredicate([&](const FSpellStay& S) { return S.Spell == Spell && S.On == On && !S.bStays; })) { Old->Ends = Old->Age + Seconds; return; } // it only goes on
	FSpellStay& Stay = Stays.AddDefaulted_GetRef();
	Stay.Spell = Spell; Stay.On = On; Stay.Ends = Seconds; Stay.bStays = Art->bStays;
	Stay.Where = On->GetActorLocation() * FVector(1, 1, 0);
	PutOn(*Art, On, Stay.Worn);
	// In large raids a personal buff needs an opening flash, not a looping emitter.
	Stay.bBrief = bBriefBuffs && On->bRaider && Art->bLasts && !Art->bFoe && Art->Self && !Stay.Worn.IsEmpty();
	if (USkeletalMesh* Shape = Art->Stands ? ::Cast<USkeletalMesh>(Held.FindRef(Art->Stands).Get()) : nullptr)
	{
		Stay.Heading = On->Heading();
		Stay.Where += FRotator(0, Stay.Heading + 90, 0).Vector() * 130; // beside them, not inside
		Stay.Stands = NewObject<USkeletalMeshComponent>(Stage);
		Stay.Stands->bDisableClothSimulation = true;
		Stay.Stands->SetSkeletalMesh(Shape);
		if (bLightFx) Stay.Stands->SetCastShadow(false);
		Stay.Stands->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		Stay.Stands->SetBoundsScale(2); // or its shadow stays behind when it goes
		Stay.Stands->SetReceivesDecals(false);
		Stay.Stands->RegisterComponent();
		if (UAnimSequenceBase* Clip = Art->Moves ? ::Cast<UAnimSequenceBase>(Held.FindRef(Art->Moves).Get()) : nullptr)
		{
			Stay.Stands->PlayAnimation(Clip, Art->Moment < 0);
			if (Art->Moment >= 0) { Stay.Stands->SetPosition(Art->Moment); Stay.Stands->SetPlayRate(0); }
		}
		if (Art->Shows) for (int32 i = 0; i < Shape->GetMaterials().Num(); i++) if (Shape->GetMaterials()[i].MaterialSlotName != Art->Shows) Stay.Stands->ShowMaterialSection(i, INDEX_NONE, false, 0);
	}
	if (Art->Around) Stay.Around = Body(*Art->Around, Art->Colour);
	if (Art->Shell > 0)
	{
		Stay.Shell = Take(Ball, ShellPaint, Art->Colour);
		if (Stay.Shell.Paint)
		{
			Stay.Shell.Paint->SetScalarParameterValue(TEXT("Front"), Art->bWall ? 1 : 0);
			Stay.Shell.Paint->SetScalarParameterValue(TEXT("Cut"), Art->Shell > 3 ? 1 : 0);
		}
	}
	if (Art->Rune > 0 && RunePaint)
	{
		Stay.RunePaint = UMaterialInstanceDynamic::Create(RunePaint, this);
		Stay.RunePaint->SetVectorParameterValue(TEXT("Colour"), Art->bHeals ? SignOf(EGround::Heals).Colour : Art->Colour);
		Stay.RunePaint->SetScalarParameterValue(TEXT("Metres"), Art->Rune);
		Stay.RunePaint->SetScalarParameterValue(TEXT("Plain"), Art->bPlain ? 1 : 0);
		Stay.Rune = NewObject<UDecalComponent>(Stage);
		Stay.Rune->DecalSize = FVector(120, Art->Rune * 100, Art->Rune * 100);
		Stay.Rune->SetDecalMaterial(Stay.RunePaint);
		Stay.Rune->RegisterComponent();
		Stay.Rune->SetWorldLocationAndRotation(Stay.Where, FRotator(-90, 0, 0));
	}
	if (UStaticMesh* Flower = Art->bHeals ? ::Cast<UStaticMesh>(Held.FindRef(BloomShape().Mesh).Get()) : nullptr) // all of them in one go, so a whole meadow costs as much as one flower
	{
		Stay.Flowers = NewObject<UInstancedStaticMeshComponent>(Stage);
		Stay.Flowers->SetStaticMesh(Flower);
		Stay.Flowers->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		Stay.Flowers->SetCastShadow(false);
		Stay.Flowers->SetReceivesDecals(false);
		UMaterialInstanceDynamic* Paint = UMaterialInstanceDynamic::Create(BodyPaint, Stay.Flowers);
		Paint->SetVectorParameterValue(TEXT("Colour"), FMath::Lerp(Art->Colour, FLinearColor::White, 0.35f));
		Paint->SetScalarParameterValue(TEXT("Solid"), 1);
		Paint->SetScalarParameterValue(TEXT("Leaf"), 1);
		Stay.Flowers->SetMaterial(0, Paint);
		Stay.Flowers->RegisterComponent();
		FRandomStream Chance(7);
		const int32 Count = FMath::RoundToInt(Art->Rune * Art->Rune * 0.27f);
		TArray<FTransform> Where;
		for (int32 i = 0; i < Count; i++) // like the seeds of a sunflower: even, and never in rows
		{
			const float Far = Art->Rune * 92 * FMath::Sqrt((i + 0.5f) / Count), Angle = i * 2.39996f + Chance.FRandRange(-0.12f, 0.12f);
			Where.Emplace(FRotator(0, Chance.FRandRange(0.f, 360.f), 0), FVector(FMath::Cos(Angle) * Far, FMath::Sin(Angle) * Far, 0), FVector(Chance.FRandRange(1.0f, 1.6f)));
		}
		Stay.Flowers->AddInstances(Where, false);
		Stay.Flowers->SetWorldLocationAndRotation(Stay.Where * FVector(1, 1, 0), FRotator::ZeroRotator);
		Stay.Flowers->SetWorldScale3D(FVector(1, 1, 0.01));
	}
}

void USpellFx::End(FName Spell, const AFighter* On)
{
	for (FSpellStay& Stay : Stays) if (Stay.Spell == Spell && Stay.On == On) Stay.Ends = FMath::Min(Stay.Ends, Stay.Age);
}

void USpellFx::Drop(FSpellStay& Stay)
{
	Give(Stay.Shell);
	Give(Stay.Around);
	TakeOff(Stay.Worn);
	if (Stay.Stands) Stay.Stands->DestroyComponent();
	if (Stay.Rune) Stay.Rune->DestroyComponent();
	if (Stay.Flowers) Stay.Flowers->DestroyComponent();
}

void USpellFx::Charges(const AFighter* On, int32 Count, const FLinearColor& Colour)
{
	if (Quiet < 0.8f) Count = 0; // in a raid the frames on the left count them
	if (!On || (Count <= 0 && !Saved.Contains(On))) return;
	FSpellCharges& Mine = Saved.FindOrAdd(On);
	while (Mine.Lights.Num() > Count) { Give(Mine.Lights.Last()); Mine.Lights.Pop(); }
	while (Mine.Lights.Num() < Count)
	{
		Mine.Lights.Add(Body(GemShape(), Colour));
		if (UStaticMeshComponent* Mesh = Mine.Lights.Last().Mesh) Mesh->SetWorldScale3D(FVector(0.24));
	}
}

void USpellFx::Forget(const AFighter* Who)
{
	Charges(Who, 0, FLinearColor::White);
	Saved.Remove(Who);
	Scatter(Who);
	for (int32 i = Stays.Num() - 1; i >= 0; i--) if (Stays[i].On == Who) { Drop(Stays[i]); Stays.RemoveAt(i); }
}

void USpellFx::Rope(const AFighter* By, const AFighter* To, float Seconds, const FLinearColor& Colour)
{
	FSpellRope& One = Ropes.AddDefaulted_GetRef();
	One.By = By; One.To = To; One.Takes = Seconds;
	for (int32 i = 0; i < 24; i++) // two strands of twelve
	{
		One.Links.Add(Take(Tube, OrbPaint, Colour));
		if (One.Links.Last().Paint) One.Links.Last().Paint->SetScalarParameterValue(TEXT("Power"), 0.8f);
	}
}

void USpellFx::Stand(int32 Id, const FSpellShape& Shape, const FTransform& Where, const FLinearColor& Colour)
{
	FSpellProp* One = Props.FindByPredicate([&](const FSpellProp& P) { return P.Id == Id; });
	if (!One)
	{
		FSpellProp New;
		New.Id = Id;
		New.Body = Body(Shape, Colour);
		One = &Props.Add_GetRef(New);
	}
	One->Left = 0.12f;
	if (!One->Body.Mesh) return;
	One->Body.Mesh->SetWorldTransform(Where);
}

void USpellFx::Chain(int32 Id, const FVector& From, const FVector& To, const FLinearColor& Colour)
{
	constexpr float Link = 100, Low = 9; // it lies on the ground, not in it
	const int32 Count = FMath::Clamp(FMath::CeilToInt(FVector::Dist(From, To) / Link), 1, 40);
	const float Sag = FVector::Dist(From, To) * 0.35f;
	auto At = [&](int32 n)
	{
		const float Part = (float)n / Count;
		FVector Spot = FMath::Lerp(From, To, (double)Part);
		Spot.Z = FMath::Max<double>(Spot.Z - FMath::Sin(Part * PI) * Sag, Low);
		return Spot;
	};
	for (int32 n = 0; n < Count; n++)
	{
		const FVector A = At(n), B = At(n + 1);
		Stand(Id + n, ChainShape(), FTransform((B - A).Rotation(), (A + B) / 2, FVector(FVector::Dist(A, B) / Link, 1.5, 1.5)), Colour);
	}
}

void USpellFx::Unrope(const AFighter* By) { for (FSpellRope& One : Ropes) if (By && One.By == By) One.Takes = FMath::Min(One.Takes, One.Age + 0.12f); }

void USpellFx::Ray(int32 Id, const FVector& From, const FVector& To, const FLinearColor& Colour, float Thick)
{
	FSpellRay* One = Rays.FindByPredicate([&](const FSpellRay& R) { return R.Id == Id; });
	if (!One)
	{
		One = &Rays.AddDefaulted_GetRef();
		One->Id = Id;
		One->Core = Take(Tube, OrbPaint, FLinearColor::White);
		One->Halo = Take(Tube, OrbPaint, Colour);
		if (One->Core.Paint) One->Core.Paint->SetScalarParameterValue(TEXT("Power"), 2.5f);
		if (One->Halo.Paint) One->Halo.Paint->SetScalarParameterValue(TEXT("Power"), 0.7f);
	}
	One->Left = 0.12f;
	for (FSpellGlow* Glow : { &One->Core, &One->Halo })
	{
		if (!Glow->Mesh) continue;
		const float Wide = Thick * (Glow == &One->Core ? 0.35f : 1) * (1 + 0.12f * FMath::Sin(Clock * 21));
		Glow->Mesh->SetWorldLocationAndRotation((From + To) / 2, FRotationMatrix::MakeFromZ(To - From).ToQuat());
		Glow->Mesh->SetWorldScale3D(FVector(Wide, Wide, FVector::Dist(From, To) / 100));
	}
}

void USpellFx::Soul(int32 Id, const FVector& Where, const AFighter* Owner, const FLinearColor& Colour, bool bMist)
{
	FSpellRope* One = Ropes.FindByPredicate([&](const FSpellRope& R) { return R.Soul == Id; });
	if (!One)
	{
		Rope(nullptr, Owner, 1, Colour);
		One = &Ropes.Last();
		One->Soul = Id;
		One->Light = bMist ? Body(SkullShape(), Colour) : Take(Ball, OrbPaint, Colour); // without the mist it is only the end of a thread
		if (One->Light.Paint && !bMist) One->Light.Paint->SetScalarParameterValue(TEXT("Power"), 2.2f);
		if (UParticleSystem* Mist = !bMist ? nullptr : ::Cast<UParticleSystem>(Find(Souls)))
			One->Mist = Pooled(Mist, FTransform(Where), true);
	}
	One->Spot = Where + FVector(0, 0, 14 * FMath::Sin(Clock * 2.6));
	One->Takes = One->Age + 0.3f; // it fades once nobody asks for it any more
	if (One->Light.Mesh)
	{
		One->Light.Mesh->SetWorldLocation(One->Spot);
		if (bMist) One->Light.Mesh->SetWorldRotation(FRotator(50, Owner ? (Owner->GetActorLocation() - Where).Rotation().Yaw : 0, 0)); // it looks for its body, what is left of it streams down behind
		One->Light.Mesh->SetWorldScale3D(FVector(bMist ? 1.25 : 0.26 + 0.05 * FMath::Sin(Clock * 7)));
	}
	if (One->Mist) One->Mist->SetWorldLocation(One->Spot);
}

void USpellFx::Tick(float Seconds)
{
	Super::Tick(Seconds);
	BurstBudget = FMath::Min(bLightFx ? 3.f : float(MostBursts), BurstBudget + Seconds * (bLightFx ? 10.f : 32.f));
	Clock += Seconds;
	for (int32 i = Endings.Num() - 1; i >= 0; i--)
	{
		if ((Endings[i].Left -= Seconds) > 0) continue;
		if (UFXSystemComponent* What = Endings[i].What.Get(); What && What->IsActive())
		{
			if (UNiagaraComponent* New = ::Cast<UNiagaraComponent>(What)) New->SetCustomTimeDilation(5);
			What->Deactivate();
		}
		Endings.RemoveAtSwap(i);
	}
	for (int32 i = Flights.Num() - 1; i >= 0; i--)
	{
		FSpellFlight& Flight = Flights[i];
		Flight.Gone += Seconds;
		FVector Feet = Flight.To * FVector(1, 1, 0);
		if (const AFighter* Fighter = ::Cast<AFighter>(Flight.Target.Get())) { Flight.To = Fighter->Skin(Flight.From); Feet = Fighter->GetActorLocation(); }
		const float Formed = Flight.Waits > 0 ? FMath::Min(1.f, Flight.Gone / Flight.Waits) : 1;
		if (const AFighter* By = Flight.By.Get(); By && Formed < 1) Flight.From = By->Hand();
		if (Flight.Missile && Formed >= 1 && Flight.Missile->bHiddenInGame) { Flight.Missile->SetWorldLocation(Flight.From); Flight.Missile->SetHiddenInGame(false); Flight.Missile->Activate(true); }
		const float Part = FMath::Clamp((Flight.Gone - Flight.Waits) / (Flight.Takes - Flight.Waits), 0.f, 1.f);
		FVector At = FMath::Lerp(Flight.From, Flight.To, (double)Part);
		const FSpellArt* Art = ArtOf(Flight.Spell);
		const float High = Art && Art->Missile == EMissile::Arrow ? 0 : 0.02f * FVector::Dist(Flight.From, Flight.To); // an arrow flies straight
		At.Z += FMath::Sin(Part * PI) * High;
		const FRotator Way = (Flight.To - Flight.From + FVector(0, 0, FMath::Cos(Part * PI) * PI * High)).Rotation();
		if (Flight.Missile) Flight.Missile->SetWorldLocationAndRotation(At, Way);
		if (Flight.Body.Mesh)
		{
			const FQuat Turn = Art && Art->Missile == EMissile::Disc ? FRotator(0, Clock * 1400, 18).Quaternion() : Way.Quaternion() * FQuat(FVector::ForwardVector, Art && Art->Shape ? Flight.Gone * Art->Shape->Roll * UE_TWO_PI : 0);
			Flight.Body.Mesh->SetWorldLocationAndRotation(At, Turn);
			if (Art && Art->Shape) Flight.Body.Mesh->SetWorldScale3D(FVector(Art->Size * (Formed < 1 ? 0.15f + 0.45f * Formed : FMath::Min(1.f, 0.6f + Part * 2)))); // it grows as it leaves
		}
		if (Flight.Shaft) Flight.Shaft->SetWorldLocationAndRotation(At, FRotationMatrix::MakeFromZ(Way.Vector()).ToQuat());
		if (Flight.Tail.Mesh) // a cone points up, and here it has to point back
		{
			const FQuat Back = FRotationMatrix::MakeFromZX(-Way.Vector(), Way.Quaternion().GetRightVector()).ToQuat();
			const float Long = Flight.Tail.Mesh->GetComponentScale().Z * 50 * FMath::Min(1.f, Part * 4);
			Flight.Tail.Mesh->SetWorldLocationAndRotation(At - Way.Vector() * Long, Back);
			Flight.Tail.Paint->SetScalarParameterValue(TEXT("Power"), 2 * FMath::Min(1.f, Part * 5));
		}
		if (Part < 1) continue;
		if (Flight.Missile) { Flight.Missile->SetHiddenInGame(false); Flight.Missile->Deactivate(); Flight.Missile->ReleaseToPool(); }
		if (Flight.Shaft) { Flight.Shaft->SetVisibility(false); SpareShafts.Add(Flight.Shaft); }
		Give(Flight.Body); Give(Flight.Tail);
		Arrive(Flight.Spell, Flight.School, Flight.To, Feet);
		Flights.RemoveAtSwap(i);
	}
	TSet<const AFighter*, DefaultKeyFuncs<const AFighter*>, TInlineSetAllocator<32>> Covered;
	for (int32 i = Stays.Num() - 1; i >= 0; i--)
	{
		FSpellStay& Stay = Stays[i];
		Stay.Age += Seconds;
		if (Stay.bBrief && Stay.Age >= 1.2f)
		{
			TakeOff(Stay.Worn);
			Stay.bBrief = false;
		}
		constexpr float Fading = 0.35f;
		const AFighter* On = Stay.On.Get();
		if (On && On->IsDown() && !Stay.bStays) Stay.Ends = FMath::Min(Stay.Ends, Stay.Age);
		if (Stay.Age >= Stay.Ends + Fading || !On) { Drop(Stay); Stays.RemoveAt(i); continue; }
		if (Stay.bStays && !Stay.Stands && !Stay.Shell.Mesh && Stay.Age - Seconds >= 0.6f && Stay.Age < Stay.Ends) continue;
		if (!Stay.bStays) Stay.Where = On->GetActorLocation();
		const FSpellArt* Art = ArtOf(Stay.Spell);
		const float Grown = FMath::InterpEaseOut(0.f, 1.f, FMath::Min(1.f, Stay.Age / 0.3f), 2.f), Fade = FMath::Clamp((Stay.Ends + Fading - Stay.Age) / Fading, 0.f, 1.f);
		if (Stay.Stands && Art)
		{
			const FRotator Was = Stay.Stands->GetComponentRotation();
			Stay.Stands->SetWorldLocationAndRotation(Stay.Where + FVector(0, 0, Art->Lift * 100), Stay.Age < 0.1f ? FRotator(0, Stay.Heading, 0) : FMath::RInterpTo(Was, FRotator(0, Stay.Heading, 0), Seconds, 9));
			Stay.Stands->SetWorldScale3D(FVector(FMath::Max(0.01f, Art->StandsSize * Grown * Fade)));
		}
		if (Stay.Shell.Mesh && Art)
		{
			const bool bDome = Art->Shell > 3;
			const bool bCovered = !bDome && Covered.Contains(On);
			Stay.Shell.Mesh->SetVisibility(!bCovered);
			if (!bCovered)
			{
				Stay.Shell.Mesh->SetWorldLocationAndRotation(bDome ? Stay.Where : On->GetActorLocation() + FVector(0, 0, On->Height() * 0.5f), FRotator(0, bDome ? 0 : On->Heading(), 0));
				Stay.Shell.Mesh->SetWorldScale3D(FVector(Art->Shell * 2 * (bDome ? Grown : 0.8f + 0.2f * Grown)));
				Stay.Shell.Paint->SetScalarParameterValue(TEXT("Fade"), Fade * Grown * Art->Strength * Loud(*Art) * (bDome ? 1 : 1 + 2 * FMath::Exp(-Stay.Age * 3)));
				if (!bDome) Covered.Add(On); // several around one raider hide them, the newest is enough
			}
		}
		if (Stay.Around.Mesh && Art) // out of the ground, and back into it
		{
			Stay.Around.Mesh->SetWorldLocationAndRotation(Stay.Where * FVector(1, 1, 0), FRotator::ZeroRotator);
			Stay.Around.Mesh->SetWorldScale3D(FVector(1, 1, FMath::Max(0.01f, Grown * Fade)) * Art->AroundSize);
		}
		if (Stay.Flowers) Stay.Flowers->SetWorldScale3D(FVector(1, 1, FMath::Max(0.01f, FMath::InterpEaseOut(0.f, 1.f, FMath::Min(1.f, Stay.Age / 0.6f), 2.f) * Fade))); // out of the ground and back
		if (Stay.Rune)
		{
			if (!Stay.bStays) Stay.Rune->SetWorldLocation(Stay.Where * FVector(1, 1, 0));
			Stay.RunePaint->SetScalarParameterValue(TEXT("Grow"), Grown);
			Stay.RunePaint->SetScalarParameterValue(TEXT("Fade"), Fade * (Art ? Art->Strength : 1));
		}
	}
	for (int32 i = Props.Num() - 1; i >= 0; i--) if ((Props[i].Left -= Seconds) < 0) { Give(Props[i].Body); Props.RemoveAtSwap(i); }
	for (int32 i = Rays.Num() - 1; i >= 0; i--)
		if ((Rays[i].Left -= Seconds) < 0) { Give(Rays[i].Core); Give(Rays[i].Halo); Rays.RemoveAtSwap(i); }
	for (int32 i = Ropes.Num() - 1; i >= 0; i--)
	{
		FSpellRope& One = Ropes[i];
		One.Age += Seconds;
		const AFighter* By = One.By.Get();
		const AFighter* To = One.To.Get();
		if ((!By && !One.Soul) || !To || One.Age > One.Takes)
		{
			for (FSpellGlow& Link : One.Links) Give(Link);
			Give(One.Light);
			if (One.Mist) { One.Mist->DeactivateSystem(); One.Mist->ReleaseToPool(); }
			Ropes.RemoveAtSwap(i);
			continue;
		}
		const FVector From = One.Soul ? One.Spot : By->Hand(), Way = To->Chest() - FVector(0, 0, 25) - From;
		const FVector Side = FVector::CrossProduct(Way.GetSafeNormal(), FVector::UpVector);
		const float Reach = FMath::Min(1.f, One.Age / 0.12f), Thin = FMath::Clamp((One.Takes - One.Age) / 0.25f, 0.f, 1.f);
		const int32 Half = One.Links.Num() / 2;
		auto At = [&](int32 Strand, int32 n)
		{
			const float Part = (float)n / Half * Reach, Loose = FMath::Sin(Part * PI), Turn = Part * 11 + Strand * PI - Clock * 9;
			return From + Way * Part + (Side * FMath::Cos(Turn) + FVector::UpVector * FMath::Sin(Turn)) * 16 * Loose - FVector(0, 0, 30 * Loose);
		};
		for (int32 n = 0; n < One.Links.Num(); n++)
		{
			if (!One.Links[n].Mesh) continue;
			const FVector A = At(n / Half, n % Half), B = At(n / Half, n % Half + 1);
			const float Thick = (0.11f - 0.05f * (n % Half) / Half) * Thin;
			One.Links[n].Mesh->SetWorldLocationAndRotation((A + B) / 2, FRotationMatrix::MakeFromZ(B - A).ToQuat());
			One.Links[n].Mesh->SetWorldScale3D(FVector(Thick, Thick, FVector::Dist(A, B) / 100 * 1.08));
		}
	}
	for (int32 i = Gathers.Num() - 1; i >= 0; i--)
	{
		FSpellGather& One = Gathers[i];
		One.Age += Seconds;
		const AFighter* By = One.By.Get();
		if (!By || By->IsDown() || One.Age > One.Takes + 0.5f) { TakeOff(One.Worn); Give(One.Light); Gathers.RemoveAtSwap(i); continue; }
		if (!One.Light.Mesh) continue;
		One.Light.Mesh->SetWorldLocation(By->Hand());
		if (One.Shape) One.Light.Mesh->SetWorldRotation(FRotator(One.Shape->bRises ? -90 : 0, By->Heading(), 0).Quaternion() * FQuat(FVector::ForwardVector, One.Age * FMath::Max(0.4f, One.Shape->Roll) * UE_TWO_PI * 0.5));
		One.Light.Mesh->SetWorldScale3D(FVector(One.Size * FMath::Min(1.f, 0.2f + 0.8f * One.Age / One.Takes)));
	}
	for (auto& Pair : Saved)
		for (int32 i = 0; i < Pair.Value.Lights.Num(); i++)
			if (UStaticMeshComponent* Mesh = Pair.Value.Lights[i].Mesh; Mesh && Pair.Key)
			{
				const double Angle = Clock * 1.9 + i * UE_DOUBLE_TWO_PI / Pair.Value.Lights.Num();
				Mesh->SetWorldLocation(Pair.Key->GetActorLocation() + FVector(FMath::Cos(Angle) * 62, FMath::Sin(Angle) * 62, Pair.Key->Height() * 0.62f + FMath::Sin(Clock * 2.6 + i) * 9));
				Mesh->SetWorldRotation(FRotator(0, Clock * 80 + i * 70, 0));
			}
}
