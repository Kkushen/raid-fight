#pragma once

#include "CoreMinimal.h"
#include "InputCoreTypes.h"

enum class EButton : int32;

/** What the fight screen is made of. Each can be put somewhere else. */
enum class EPart : int32 { Boss, Shout, Pull, Raid, Target, Coming, Lust, Specials, Meter, Calls, Orders, Mood, Moves, Decision, News, Menu, Count };

/** How far everything on the fight screen was moved from where it belongs, in units of a screen 1080 lines high. Kept between evenings. */
class RAID_API FFightPlaces
{
public:
	/** Loaded the first time. */
	static FFightPlaces& Get();
	static const TCHAR* Name(EPart Part);
	FVector2D Of(EPart Part) const { return By[(int32)Part]; }
	void Move(EPart Part, const FVector2D& To) { By[(int32)Part] = To; }
	void Reset();
	void Save() const;

private:
	FVector2D By[(int32)EPart::Count];
};

/** Which key does what in a fight, and which button stands where. Kept between evenings. */
class RAID_API FFightKeys
{
public:
	struct FBind { EButton What; const TCHAR* Id; const TCHAR* Name; FKey Usual, Now; };

	/** Loaded the first time. */
	static FFightKeys& Get();
	const TArray<FBind>& All() const { return Binds; }
	FKey Of(EButton What) const;
	/** Short enough for a button: "Q", "F1", "-". */
	FString Label(EButton What) const;
	/** Whoever had this key gets the old one in return. Escape, O and the mouse are taken. */
	bool Set(EButton What, const FKey& Key);
	/** The button at the place that belongs to this one from the start. */
	EButton At(EButton Place) const;
	/** Calls, orders and commands. The others have a place of their own. */
	static bool CanMove(EButton What);
	/** Two buttons change places. The keys stay where they are, so they change hands. */
	void Swap(EButton One, EButton Other);
	void Reset();

private:
	FBind* Find(EButton What);
	void Save() const;

	TArray<FBind> Binds;
	TMap<int32, int32> Moved; // place, and who stands there now
};
