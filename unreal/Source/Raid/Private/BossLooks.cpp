#include "BossLooks.h"

// Everything Unreal has to know about a boss, in one place. A new boss needs a row here, and so does everybody who helps them.
// BossLooksTests in tests/ says who is missing.

const TMap<FString, FBossSheet>& BossSheets()
{
	static const TMap<FString, FBossSheet> All = {
		// the bosses for five
		{ TEXT("brannoch"),    { TEXT("Grux/Plain"), 2.3f, TEXT("c4703c"), {}, true } },
		{ TEXT("ashka"),       { TEXT("Shinbi/Wolf"), 2.3f, TEXT("5f7dff"), { TEXT("pup") } } },
		{ TEXT("pup"),         { TEXT("Shinbi/Wolf"), 0.7f, TEXT("5f7dff") } },
		{ TEXT("gorrum"),      { TEXT("Rampage/Stone"), 2.3f, TEXT("a8a098"), {}, true } },
		{ TEXT("nettle"),      { TEXT("Zinx/BattleQueen"), 1.8f, TEXT("9fce4a"), {}, false, FLinearColor(0.16f, 0.55f, 0.05f) } },
		{ TEXT("ordane"),      { TEXT("Muriel/Black"), 1.9f, TEXT("ffd97a") } },
		{ TEXT("lisbeth"),     { TEXT("Phase/Plain"), 1.9f, TEXT("4fc7c0") } },
		{ TEXT("brothers"),    { TEXT("Grux/Chestplate"), 1.6f, TEXT("d0503c"), { TEXT("krag"), TEXT("dorn") } } }, // the fight. In the arena stand the two below
		{ TEXT("dorn"),        { TEXT("Grux/Chestplate"), 1.6f, TEXT("d0503c") } },
		{ TEXT("krag"),        { TEXT("Grux/Warchief"), 1.6f, TEXT("d0503c") } },
		{ TEXT("osric"),       { TEXT("Sevarog/Plain"), 1.3f, TEXT("62e0b8") } },
		{ TEXT("edric"),       { TEXT("Kwang/Frostwalker"), 1.7f, TEXT("5fa3b8"), { TEXT("drowned") } } },
		{ TEXT("drowned"),     { TEXT("Kwang/Albino"), 0.75f, TEXT("5fa3b8") } },
		{ TEXT("halvard"),     { TEXT("Revenant/FrostKing"), 1.7f, TEXT("86bdf0"), { TEXT("coffin") } } },
		{ TEXT("coffin"),      { TEXT("Ice"), 0.7f, TEXT("86bdf0") } },
		// the raid
		{ TEXT("morvane"),     { TEXT("Grux/Molten"), 2.3f, TEXT("ff5a2a"), { TEXT("cinderling") } } },
		{ TEXT("cinderling"),  { TEXT("Grux/Molten"), 0.7f, TEXT("ff5a2a") } },
		{ TEXT("ysolde"),      { TEXT("Grux/Qilin"), 2.3f, TEXT("8fd2ff"), { TEXT("coffin") } } },
		{ TEXT("gravemaw"),    { TEXT("Grux/Warchief"), 2.3f, TEXT("cdbd9a"), { TEXT("boneling"), TEXT("gravecaller") } } },
		{ TEXT("boneling"),    { TEXT("Grux/Plain"), 0.7f, TEXT("cdbd9a") } },
		{ TEXT("gravecaller"), { TEXT("Grux/Plain"), 0.7f, TEXT("62e0b8") } },
		{ TEXT("voltharax"),   { TEXT("Grux/Red"), 2.3f, TEXT("7d8cff") } },
	};
	return All;
}

const FBossSheet* BossSheet(const FString& Kind) { return BossSheets().Find(Kind); }

const FBossTurn* BossTurn(const FString& Kind)
{
	const FLinearColor Thunder(0.42f, 0.56f, 1.0f), Winter(0.62f, 0.82f, 1.0f);
	static const TMap<FString, FBossTurn> All = { // the exceptions, where the story says that the sky changes. Everybody else has a mechanic for that
		{ TEXT("edric"),     { Thunder, 0.38f, FLinearColor(0.11f, 0.16f, 0.32f), 2.2f } },                                  // the sky over the lake goes dark
		{ TEXT("ysolde"),    { Winter,  0.60f, FLinearColor(0.34f, 0.48f, 0.66f), 3.0f } },                                  // winter comes in
		{ TEXT("voltharax"), { Thunder, 0.38f, FLinearColor(0.15f, 0.15f, 0.36f), 2.4f, TEXT("turned_storm"), 1.12f } },     // the last one: she glows and grows as well
	};
	return All.Find(Kind);
}
