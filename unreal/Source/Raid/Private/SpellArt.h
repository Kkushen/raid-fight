#pragma once

#include "CoreMinimal.h"

/** The body of a missile. */
enum class EMissile : uint8 { None, Orb, Arrow, Disc };

/** Something modelled that flies: Tools/spells/missiles.py makes it. It points along X and is about a metre long. */
struct FSpellShape
{
	const TCHAR* Mesh;
	float Roll = 0;        // turns a second around its way. A disc spins flat instead
	float Wave = 0;        // how much its loose ends flutter
	bool bRises = false;   // in a hand its tail points up, like a flame
	bool bSolid = false;   // steel, wood, leaves or ice, and not fire or water
};

/** Particles on a part of the body. */
struct FWorn { const TCHAR* What; const TCHAR* Where; float Size = 1; bool bAhead = false; }; // ahead: it points where they look, whatever the part of the body does

/** What one spell looks like, apart from the animation. Everything is optional. Lengths in metres. */
struct FSpellArt
{
	const TCHAR* Spell;
	FLinearColor Colour;
	EMissile Missile = EMissile::None;
	float Size = 1;                  // of the missile
	const FSpellShape* Shape = nullptr; // what flies. Without it, light
	const TCHAR* Flies = nullptr;    // particles that go along with the missile, or are the missile
	float FliesSize = 1;
	const TCHAR* Shaft = nullptr;    // a real thing that flies, and points up in its own file
	float ShaftSize = 1;
	const TCHAR* Hit = nullptr;      // where it lands, at the chest
	float HitSize = 1;
	const TCHAR* Ground = nullptr;   // where it lands, on the floor
	float GroundSize = 1;
	const TCHAR* Self = nullptr;     // around whoever casts it
	float SelfSize = 1;
	float Rune = 0;                  // a circle on the ground for as long as it lasts. Only for what the player has to see: a mark of the boss, or a place to stand in
	float Shell = 0;                 // a dome of light for as long as it lasts
	float Strength = 1;              // how bright those two are
	const FSpellShape* Around = nullptr; // grows out of the ground around them for as long as it lasts
	float AroundSize = 1;            // how far from the middle it stands
	TArray<FWorn> Wears;             // on whoever casts it or has it, for as long as it lasts
	const TCHAR* Stands = nullptr;   // a body that stays where it was cast
	const TCHAR* Moves = nullptr;    // its clip
	const TCHAR* Shows = nullptr;    // only this part of it, by the name of its material
	float Moment = -1;               // it stands still at this second of the clip
	float Lift = 0;                  // out of the ground
	float StandsSize = 1, Barrel = 1.5f; // how high it shoots from
	bool bWings = false;             // their wings open for as long
	bool bAloft = false;             // they rise into the air while they cast it
	/** Something leaves their hands and flies. */
	bool Shoots() const { return Missile != EMissile::None || Flies || Shaft; }
	bool bWhip = false;              // a whip of light reaches whoever it is for
	bool bMuzzle = false;            // Self comes out of the weapon with the missile
	bool bWall = false;              // only the front of it
	bool bStays = false;             // where it was cast, instead of going along
	bool bLasts = false;             // Rune and Shell stay until the effect is gone
	bool bPlain = false;             // the circle is a thin broken line. The one with the star is a mark of the boss
	bool bHeals = false;             // whoever stands in the circle is healed, so flowers grow in it
	bool bFoe = false;               // from a boss. What raiders do gets quieter the more of them there are, this does not
};

/** One of the things the tables use, for lights that belong to no spell. */
inline const TCHAR* const WallOfFire = TEXT("/Game/ParagonIggyScorch/FX/Particles/IggyScorch/Effects/P_IggyScorch_GroundFire"); // it closes in on Torrick's raid
const FSpellShape& GemShape();
const FSpellShape& SkullShape();
const FSpellShape& ThicketShape();
const FSpellShape& ChainShape();
const FSpellShape& HarpoonShape();
const FSpellShape& BloomShape();

/** Null if a spell has nothing of its own; then its school decides. */
const FSpellArt* ArtOf(FName Spell);
const TArray<FSpellArt>& AllArt();
