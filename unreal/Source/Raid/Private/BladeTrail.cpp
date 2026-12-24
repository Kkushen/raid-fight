#include "BladeTrail.h"

#include "Components/SkeletalMeshComponent.h"
#include "Materials/MaterialInterface.h"

namespace
{
	constexpr float Stays = 0.11f; // seconds
	constexpr int32 Steps = 48;    // pieces of the ribbon, always as many

	/** Through B and C, on a round path. */
	FVector Round(const FVector& A, const FVector& B, const FVector& C, const FVector& D, double T)
	{
		return 0.5 * (2 * B + (C - A) * T + (2 * A - 5 * B + 4 * C - D) * T * T + (3 * B - A - 3 * C + D) * T * T * T);
	}
}

void UBladeTrail::Follow(USkeletalMeshComponent* InBody, FName InHilt, FName InTip, const FLinearColor& InTint)
{
	Body = InBody; Hilt = InHilt; Tip = InTip; Tint = InTint;
	SetUsingAbsoluteLocation(true); SetUsingAbsoluteRotation(true); SetUsingAbsoluteScale(true);
	SetCollisionEnabled(ECollisionEnabled::NoCollision);
	SetCastShadow(false);
	SetReceivesDecals(false);
	SetupAttachment(InBody);
	RegisterComponent();
	SetWorldTransform(FTransform::Identity);
	TArray<FVector> Corners; Corners.SetNumZeroed((Steps + 1) * 2);
	TArray<FLinearColor> Colours; Colours.SetNumZeroed(Corners.Num());
	TArray<int32> Sides;
	for (int32 i = 0; i < Steps; i++) Sides.Append({ i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 1, i * 2 + 3, i * 2 + 2 });
	CreateMeshSection_LinearColor(0, Corners, Sides, {}, {}, Colours, {}, false);
	SetMaterial(0, LoadObject<UMaterialInterface>(nullptr, TEXT("/Game/Raid/M_Blade.M_Blade")));
	SetVisibility(false);
}

void UBladeTrail::Move(float Seconds, bool bDraws)
{
	if (!bDraws && Places.IsEmpty()) return;
	for (FPlace& One : Places) One.Age += Seconds;
	while (Places.Num() && Places[0].Age > Stays) Places.RemoveAt(0);
	if (bDraws && Body && Seconds > 0)
	{
		const FVector From = Body->GetSocketLocation(Hilt), To = Body->GetSocketLocation(Tip);
		const double Far = Places.Num() ? FVector::Distance(To, Places.Last().Tip) : 0;
		if (Far > 500) Places.Empty(); // somebody leapt, nobody swung
		if (Places.IsEmpty() || Far > 1) Places.Add({ FMath::Lerp(From, To, 0.4), To, 0, (float)(FMath::SmoothStep(350.0, 1400.0, Far / Seconds) * (1 - FMath::SmoothStep(4000.0, 9000.0, Far / Seconds))) });
	}
	const int32 Last = Places.Num() - 1;
	SetVisibility(Last >= 2);
	if (Last < 2) return;
	TArray<FVector> Corners; Corners.Reserve((Steps + 1) * 2);
	TArray<FLinearColor> Colours; Colours.Reserve((Steps + 1) * 2);
	for (int32 i = 0; i <= Steps; i++)
	{
		const double At = (double)i / Steps * Last;
		const int32 B = FMath::Min((int32)At, Last - 1), A = FMath::Max(0, B - 1), C = B + 1, D = FMath::Min(Last, B + 2);
		const double T = At - B;
		Corners.Add(Round(Places[A].Hilt, Places[B].Hilt, Places[C].Hilt, Places[D].Hilt, T));
		Corners.Add(Round(Places[A].Tip, Places[B].Tip, Places[C].Tip, Places[D].Tip, T));
		FLinearColor Lit = Tint;
		Lit.A = FMath::Lerp(Places[B].Light, Places[C].Light, T) * FMath::Max(0.f, 1 - (float)FMath::Lerp(Places[B].Age, Places[C].Age, T) / Stays) * 0.55f;
		Colours.Add(FLinearColor(Lit.R, Lit.G, Lit.B, 0));
		Colours.Add(Lit);
	}
	UpdateMeshSection_LinearColor(0, Corners, {}, {}, Colours, {}, false);
}
