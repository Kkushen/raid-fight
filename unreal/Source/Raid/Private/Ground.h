#pragma once

#include "CoreMinimal.h"

/** What a raider has to do about an area on the ground. */
enum class EAnswer : uint8 { GetOut, GoIn, Share, CarryAway, None };

/** Every kind of area on the ground. Each has a pattern of its own, colour alone says too little. */
enum class EGround : uint8 { GetOut, Stays, Share, Shelter, Carry, Heals, Marked, Pull };

/** What one of them means. The fight paints by it, and the page about it reads it out. */
struct FGroundSign
{
	EGround Kind;
	const TCHAR* Id;     // stays the same, its picture is called like it
	const TCHAR* Name;
	const TCHAR* Line;
	EAnswer Answer;
	const TCHAR* Whose;
	FLinearColor Colour;
	int32 Pattern;       // of M_Zone: 0 stripes, 1 arrows that run in, 2 arrows that run out
};

const TArray<FGroundSign>& GroundSigns();
const FGroundSign& SignOf(EGround Kind);
EGround GroundOf(const struct RfZone& Zone);
