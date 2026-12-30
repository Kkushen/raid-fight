#pragma once

#include "CoreMinimal.h"
#include "ProceduralMeshComponent.h"
#include "BladeTrail.generated.h"

/** The light a swung blade leaves behind: a ribbon on a round path, bright only where the blade is fast. */
UCLASS()
class RAID_API UBladeTrail : public UProceduralMeshComponent
{
	GENERATED_BODY()

public:
	void Follow(USkeletalMeshComponent* InBody, FName InHilt, FName InTip, const FLinearColor& InTint);
	void Move(float Seconds, bool bDraws);

private:
	struct FPlace { FVector Hilt, Tip; float Age, Light; };
	TArray<FVector> Corners;
	TArray<FLinearColor> Colours;
	TArray<FPlace> Places; // the oldest first
	UPROPERTY(Transient) TObjectPtr<USkeletalMeshComponent> Body;
	FName Hilt, Tip;
	FLinearColor Tint;
};
