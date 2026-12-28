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
	const FLinearColor Embers(1.0f, 0.36f, 0.12f), Blood(1.0f, 0.22f, 0.16f), Dusk(0.95f, 0.62f, 0.36f), Marsh(0.62f, 0.90f, 0.34f), Halo(1.0f, 0.80f, 0.42f),
		Deep(0.35f, 0.85f, 0.88f), Grave(0.45f, 0.90f, 0.70f), Thunder(0.42f, 0.56f, 1.0f), Winter(0.62f, 0.82f, 1.0f);
	static const TMap<FString, FBossTurn> All = {
		{ TEXT("brannoch"),  { Dusk,    0.70f, FLinearColor(0.40f, 0.26f, 0.15f), 1.6f, nullptr } }, // he teaches, so it stays easy to see
		{ TEXT("ashka"),     { Blood,   0.55f, FLinearColor(0.34f, 0.10f, 0.12f), 2.0f, nullptr } }, // she wears her fury already
		{ TEXT("gorrum"),    { Dusk,    0.60f, FLinearColor(0.42f, 0.30f, 0.17f), 3.0f, nullptr } },
		{ TEXT("nettle"),    { Marsh,   0.60f, FLinearColor(0.16f, 0.32f, 0.08f), 2.6f, TEXT("turned_marsh") } },
		{ TEXT("ordane"),    { Halo,    1.15f, FLinearColor(0.60f, 0.45f, 0.20f), 1.6f, TEXT("turned_halo") } },
		{ TEXT("lisbeth"),   { Deep,    0.40f, FLinearColor(0.07f, 0.26f, 0.29f), 2.6f, TEXT("turned_deep") } }, // dark, so that her light is all there is
		{ TEXT("brothers"),  { Blood,   0.60f, FLinearColor(0.38f, 0.14f, 0.09f), 2.0f, nullptr } },
		{ TEXT("osric"),     { Grave,   0.45f, FLinearColor(0.10f, 0.28f, 0.20f), 2.6f, TEXT("turned_grave") } },
		{ TEXT("edric"),     { Thunder, 0.38f, FLinearColor(0.11f, 0.16f, 0.32f), 2.2f, TEXT("turned_storm") } },
		{ TEXT("halvard"),   { Winter,  0.55f, FLinearColor(0.30f, 0.44f, 0.62f), 2.8f, TEXT("turned_winter") } },
		{ TEXT("morvane"),   { Embers,  0.50f, FLinearColor(0.42f, 0.13f, 0.04f), 2.4f, TEXT("turned_embers") } },
		{ TEXT("ysolde"),    { Winter,  0.60f, FLinearColor(0.34f, 0.48f, 0.66f), 3.0f, TEXT("turned_winter") } },
		{ TEXT("gravemaw"),  { Grave,   0.45f, FLinearColor(0.16f, 0.26f, 0.15f), 2.6f, TEXT("turned_grave") } },
		{ TEXT("voltharax"), { Thunder, 0.38f, FLinearColor(0.15f, 0.15f, 0.36f), 2.4f, TEXT("turned_storm") } },
	};
	return All.Find(Kind);
}
