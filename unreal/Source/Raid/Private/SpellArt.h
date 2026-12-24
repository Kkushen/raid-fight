#pragma once

#include "CoreMinimal.h"

/** The body of a missile. */
enum class EMissile : uint8 { None, Orb, Arrow, Disc };

/** What one spell looks like, apart from the animation. Everything is optional. Lengths in metres. */
struct FSpellArt
{
	const TCHAR* Spell;
	FLinearColor Colour;
	EMissile Missile = EMissile::None;
	float Size = 1;                  // of the missile
	const TCHAR* Hit = nullptr;      // where it lands, at the chest
	float HitSize = 1;
	const TCHAR* Ground = nullptr;   // where it lands, on the floor
	float GroundSize = 1;
	const TCHAR* Self = nullptr;     // around whoever casts it
	float SelfSize = 1;
	float Rune = 0;                  // a circle on the ground for as long as it lasts
	float Shell = 0;                 // a dome of light for as long as it lasts
	float Strength = 1;              // how bright those two are
	bool bWhip = false;              // a whip of light reaches whoever it is for
	bool bMuzzle = false;            // Self comes out of the weapon with the missile
	bool bWall = false;              // only the front of it
	bool bStays = false;             // where it was cast, instead of going along
	bool bLasts = false;             // Rune and Shell stay until the effect is gone
};

/** Null if a spell has nothing of its own; then its school decides. */
const FSpellArt* ArtOf(FName Spell);
const TArray<FSpellArt>& AllArt();
