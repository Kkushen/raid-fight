#pragma once

#include "CoreMinimal.h"
#include "Subsystems/GameInstanceSubsystem.h"
#include "Backstage.generated.h"

struct FStreamableHandle;

/**
 * Gets things ready before they are needed, in the background, and keeps them from one level to the next.
 * Without it every hero and every spell would be read again on each way into a fight and back.
 */
UCLASS()
class RAID_API UBackstage : public UGameInstanceSubsystem
{
	GENERATED_BODY()

public:
	static UBackstage* Of(const UObject* Any);
	virtual void Deinitialize() override;

	/** Whether everything of this look is there. If not, it is on its way from now on. */
	bool Has(FName Part);
	/** A boss and whoever helps them. */
	void Expect(const FString& Boss);
	/** All of these at once, and now. */
	void Await(const TArray<FName>& Parts);
	/** What every fight needs: the spells and the place. */
	void ExpectFight();
	/** Nothing is on its way any more. */
	bool IsIdle() const;

private:
	void Fetch(FName What, const TArray<FSoftObjectPath>& Files);
	/** Keeps what a level is built from, not the level. */
	void Keep(const UWorld* Level);

	TMap<FName, TSharedPtr<FStreamableHandle>> Known; // whoever holds the handle holds what it brought
	UPROPERTY(Transient) TSet<TObjectPtr<UObject>> Kept;
	bool bPlace = false, bPlaceComing = false;
};
