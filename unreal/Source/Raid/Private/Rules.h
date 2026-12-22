#pragma once

#include "CoreMinimal.h"
#include "RaidRules.h"

/** One fight, run by the rules library. Everything here is on the game thread. */
class FRules
{
public:
	/** Null if the library is missing or refuses; the reason is in the log. */
	static TUniquePtr<FRules> Start(const FString& Boss, int32 Difficulty, int32 Size, int32 Seed);
	~FRules();

	/** One twentieth of a second. False once the fight is over. With bLead, a script gives the orders. */
	bool Step(bool bLead);
	void Order(const FString& Who, int32 Kind, FVector2f Point = FVector2f::ZeroVector, const FString& Target = FString());

	static constexpr float StepSeconds = 0.05f;

	RfState State{};
	TArray<RfUnit> Units;    // raiders in raid order, then the boss, then adds
	TArray<RfZone> Zones;
	TArray<RfEvent> Events;  // of the latest step

	/** What a number stands for, such as a name or the id of a spell. */
	static const FString& Text(int32 Number);

private:
	explicit FRules(int32 InHandle) : Handle(InHandle) {}
	void Read();
	int32 Handle;
};
