#include "LoungeGame.h"

#include "LoungeParts.h"

using namespace Paints;
using namespace Lounge;

namespace
{
	/** What somebody says when they get something. */
	FString Thank(const FString& Temper, bool bBetter)
	{
		if (!bBetter) return TEXT("If you say so. I liked my old one.");
		static const TMap<FString, const TCHAR*> All = {
			{ TEXT("Rock"), TEXT("Good.") }, { TEXT("Perfectionist"), TEXT("I had already worked out that it should be mine.") }, { TEXT("Brawler"), TEXT("Ha! Now where is that boss?") },
			{ TEXT("Diva"), TEXT("Finally. Did everybody see that?") }, { TEXT("Nervous wreck"), TEXT("For me? Are you sure? I'll be careful with it.") }, { TEXT("Hothead"), TEXT("Let me try it. Now.") },
			{ TEXT("Joker"), TEXT("I'll name it after you. No refunds.") }, { TEXT("Newcomer"), TEXT("My first real one! Thank you!") }, { TEXT("Meter-watcher"), TEXT("This is going to look good in the numbers.") } };
		const TCHAR* const* Found = All.Find(Temper);
		return Found ? *Found : TEXT("Thank you. I'll make it count.");
	}

}

// ---- what the screens know ----

void ALoungeGame::Reread()
{
	Town = FGuild::Town();
	Members = FGuild::Members();
	Recruits = FGuild::Recruits();
	Chest = FGuild::Chest();
	Shelf = FGuild::Shelf();
	Offers = FGuild::Offers();
	Leaders = FGuild::Leaders();
	Quests = FGuild::Quests();
	Studied = 0;
	Worn.Reset();
	for (const RfMember& One : Members) Worn.Add(FGuild::Worn(FRules::Text(One.Id)));
	Picked = FMath::Clamp(Picked, 0, FMath::Max(0, Chest.Num() - 1));
	Above0 = FMath::Clamp(Above0, 0, LastAbove());
	Gains = Chest.IsEmpty() ? TArray<RfGain>() : FGuild::Gains(FRules::Text(Chest[Picked].Id));
	Wanted = FMath::Clamp(Wanted, 0, FMath::Max(0, Shelf.Num() + Offers.Num() - 1));
	Wanting = Shelf.IsValidIndex(Wanted) ? FGuild::Gains(FRules::Text(Shelf[Wanted].Id)) : TArray<RfGain>();
}

void ALoungeGame::Study(const RfMember& Of)
{
	if (Studied == Of.Id) return;
	Studied = Of.Id;
	const FString Id = FRules::Text(Of.Id);
	Stats = FGuild::Stats(Id);
	Skills = FGuild::Skills(Id);
	Talents = FGuild::Talents(Id);
}

void ALoungeGame::Study(const RfLeader& Of)
{
	if (Studied == Of.Id) return;
	Studied = Of.Id;
	const FString Id = FRules::Text(Of.Id);
	Stats = FGuild::LeaderStats(Id);
	Skills.Reset();
	Talents = FGuild::LeaderTalents(Id);
}

const RfMember* ALoungeGame::Who(EPlace What) const
{
	const int32 Index = (int32)What - (int32)EPlace::Raider, New = (int32)What - (int32)EPlace::Recruit;
	return Recruits.IsValidIndex(New) ? &Recruits[New] : Members.IsValidIndex(Index) ? &Members[Index] : nullptr;
}

void ALoungeGame::Give(int32 To)
{
	if (!Chest.IsValidIndex(Picked) || !Members.IsValidIndex(To)) return;
	const bool bBetter = Gains.IsValidIndex(To) && Gains[To].Gain > 0;
	const FString Taker = FRules::Text(Members[To].Name), What = FRules::Text(Chest[Picked].Name);
	if (!FGuild::Give(FRules::Text(Chest[Picked].Id), FRules::Text(Members[To].Id))) return;
	Thanks = FString::Printf(TEXT("%ls takes %ls. \u201C%ls\u201D"), *Taker, *What, *Thank(FRules::Text(Members[To].Temper), bBetter));
	Reread();
}

// ---- the raiders ----

FString ALoungeHud::Named(int32 Member) const { return Game->Members.IsValidIndex(Member) ? FRules::Text(Game->Members[Member].Name) : FString(); }

int32 ALoungeHud::DrawTakers(const TArray<RfGain>& Gains, int32 Chosen, float X, float Y, float W, TFunction<void(int32)> Do, FName Kind, TFunction<void(int32, int32)> Get)
{
	const int32 Count = FMath::Min(Game->Members.Num(), Gains.Num()), Best = BestOf(Gains), Most = Best == INDEX_NONE ? 0 : Gains[Best].Gain;
	int32 Same = 0;
	for (const RfGain& Gain : Gains) if (Gain.CanWear && Gain.Gain == Most) Same++;
	const float Step = W / FMath::Max(1, Count), R = FMath::Min(58.f, Step * 0.4f);
	for (int32 i = 0; i < Count; i++)
	{
		const RfGain& Gain = Gains[i];
		const RfMember& Who = Game->Members[i];
		const float Middle = X + (i + 0.5f) * Step, Lit = Shown * (Gain.CanWear ? 1 : 0.35f), Under = Y + R + 38;
		const bool bOver = Do ? Spot(Middle - Step / 2, Y - R, Step, 2 * R + 60, [Do, i] { Do(i); }) : false;
		Face(Who.Id, ClassOf(Who), Middle, Y, R, bOver ? Brass : ClassColour(ClassOf(Who)), i == Chosen, Lit);
		if (Get && Gain.CanWear) Land(Middle - Step / 2 + 4, Y - R - 6, Step - 8, 2 * R + 66, Kind, [Get, i](int32 Which) { Get(i, Which); });
		Say(Named(i), Middle, Y + R + 5, Fit(Named(i), 12, Step - 8), Faded(i == Chosen ? FLinearColor::White : White, Lit), 0.5f);
		if (!Gain.CanWear) continue;
		if (Gain.Gain == Most && Most > 0 && Same < 3) Say(TEXT("Best"), Middle, Under - 11, 12, Faded(Better, Shown), 0.5f);
		else if (Gain.Gain > 0) Shape({ FVector2D(Middle, Under - 5), FVector2D(Middle + 7, Under + 5), FVector2D(Middle - 7, Under + 5) }, Faded(Better, Shown));
		else if (Gain.Gain < 0) Shape({ FVector2D(Middle - 7, Under - 5), FVector2D(Middle + 7, Under - 5), FVector2D(Middle, Under + 5) }, Faded(Worse, Shown));
		else Fill(Middle - 7, Under - 1, 14, 2, Faded(Grey, Shown));
	}
	return Best;
}

void ALoungeHud::DrawPiece(const RfItem& Item, float X, float Y)
{
	Iron(X - 60, Y - 60, 120, 120, 8, EIron::Hollow, QualityColour(Item.Quality));
	Treasure(Item, X - 56, Y - 56, 112, 112, 100);
}

void ALoungeHud::Reseat(int32 Which, bool bParty, int32 Instead)
{
	// raiders by their number, recruits from 100 on
	if (Which >= 100)
	{
		if (!Game->Recruits.IsValidIndex(Which - 100)) return;
		const FString New = FRules::Text(Game->Recruits[Which - 100].Id);
		if (!FGuild::Hire(New)) return;
		if (bParty) FGuild::Pick(New, true); // if there is room
	}
	else
	{
		if (!Game->Members.IsValidIndex(Which) || (Game->Members[Which].InParty != 0) == bParty) return;
		const FString Who = FRules::Text(Game->Members[Which].Id), Other = Game->Members.IsValidIndex(Instead) ? FRules::Text(Game->Members[Instead].Id) : FString();
		if (!bParty) FGuild::Pick(Who, false);
		if (!Other.IsEmpty()) FGuild::Pick(Other, !bParty); // they change places
		if (bParty) FGuild::Pick(Who, true);
	}
	Player->Opened = EPlace::Roster; // the numbers may have changed
	Game->Changed();
}

void ALoungeHud::DrawRaider(const RfMember* Who, EPlace What, float X, float Y, float Size)
{
	if (!Who) // a free place
	{
		Iron(X, Y, Size, Size, 8, EIron::Hollow, FLinearColor::Transparent, 0.7f * Shown);
		return;
	}
	const bool bOn = Player->Opened == What || (Player->Opened == EPlace::Roster && What == EPlace::Raider);
	const bool bOver = Spot(X, Y, Size, Size + 34, [this, What] { if (Player->Opened != What) Player->Open(What); Sacking = 0; });
	const bool bNew = (int32)What >= (int32)EPlace::Recruit;
	const FString Name = FRules::Text(Who->Name);
	Lift(X, Y, Size, Size, TEXT("raider"), bNew ? 100 + (int32)What - (int32)EPlace::Recruit : (int32)What - (int32)EPlace::Raider, [this, Id = Who->Id, Class = ClassOf(*Who)](float MX, float MY) { Iron(MX - 58, MY - 58, 116, 116, 8, EIron::Hollow, Glint); Painting(Id, Class, MX - 54, MY - 54, 108); });
	Iron(X, Y, Size, Size, 8, EIron::Dull, bOn ? Glint : bOver ? Brass : FLinearColor::Transparent, Shown);
	Painting(Who->Id, ClassOf(*Who), X + 5, Y + 5, Size - 10, Shown * (bOn || bOver ? 1 : 0.8f));
	Fade(X + 5, Y + Size - 71, Size - 10, 66, Faded(Night, 0.95f * Shown));
	Crest(TEXT("class/") + ClassOf(*Who), X + 24, Y + Size - 24, 18, false, Shown);
	Say(Name, X + 46, Y + Size - 36, Fit(Name, 13, Size - 52), Faded(White, Shown));
	Fill(X, Y + Size + 6, Size * FMath::Clamp(Who->Mood, 0.f, 1.f), 3, Faded(MoodColour(Who->Mood), Shown));
	Say(FString::Printf(TEXT("Level %d"), Who->Level), X, Y + Size + 14, 11, Faded(White, Shown), 0, false);
	if (bNew) Coins(Who->Fee, X + Size, Y + Size + 14, 11, Faded(Who->Fee > Game->Town.Gold ? Worse : Glint, Shown), 1);
	else if (Who->Power) Say(FString::Printf(TEXT("+%d"), Who->Power), X + Size, Y + Size + 14, 11, Faded(Brass, Shown), 1);
	if (Who->Undecided && !bNew) { Shine(X + Size - 16, Y + 16, 26, Faded(Glint, 0.5f * Shown)); Diamond(X + Size - 16, Y + 16, 12, Faded(Night, Shown)); Diamond(X + Size - 16, Y + 16, 9, Faded(Glint, Shown)); }
}

void ALoungeHud::DrawRoster()
{
	Page();
	constexpr float Gap = 16;
	constexpr int32 Columns = 5;
	const float Size = FMath::Min(178.f, (LW - (Columns - 1) * Gap) / Columns), Step = Size + Gap;
	const RfTown& Town = Game->Town;
	Section(TEXT("Party"), PX, 118, LW);
	Head(FString::Printf(TEXT("%d / %d"), Town.InParty, Town.PartySize), PX + LW, 118, 22, Faded(Town.InParty < Town.PartySize ? Worse : Grey, Shown), 1, false);
	Section(TEXT("Bench"), PX, 420, LW);
	int32 Party = 0, Bench = 0;
	for (int32 i = 0; i < Game->Members.Num(); i++)
	{
		const RfMember& One = Game->Members[i];
		int32& At = One.InParty ? Party : Bench;
		const float X = PX + At % Columns * Step, Y = One.InParty ? 170 : 472;
		DrawRaider(&One, (EPlace)((int32)EPlace::Raider + i), X, Y, Size);
		if (Load.Which < 100 && Game->Members.IsValidIndex(Load.Which) && Game->Members[Load.Which].InParty != One.InParty) Land(X, Y, Size, Size, TEXT("raider"), [this, i, bParty = One.InParty != 0](int32 Which) { Reseat(Which, bParty, i); });
		At++;
	}
	for (; Party < Town.PartySize; Party++) { DrawRaider(nullptr, EPlace::Nothing, PX + Party * Step, 170, Size); Land(PX + Party * Step, 170, Size, Size, TEXT("raider"), [this](int32 Which) { Reseat(Which, true); }); }
	for (; Bench < Town.MostRaiders - Town.PartySize; Bench++) { DrawRaider(nullptr, EPlace::Nothing, PX + Bench * Step, 472, Size); Land(PX + Bench * Step, 472, Size, Size, TEXT("raider"), [this](int32 Which) { Reseat(Which, false); }); }
	Section(TEXT("Recruits"), PX, 722, LW);
	for (int32 i = 0; i < Game->Recruits.Num(); i++) DrawRaider(&Game->Recruits[i], (EPlace)((int32)EPlace::Recruit + i), PX + i * Step, 774, Size);
	const RfMember* Who = Player->Opened == EPlace::Roster ? &Game->Members[0] : Game->Who(Player->Opened);
	if (Who) DrawSheet(*Who, (int32)Player->Opened >= (int32)EPlace::Recruit);
}

void ALoungeHud::DrawSheet(const RfMember& Who, bool bRecruit)
{
	Game->Study(Who);
	const FString Id = FRules::Text(Who.Id), Name = FRules::Text(Who.Name), Class = Pretty(ClassOf(Who));
	const FLinearColor Of = ClassColour(ClassOf(Who));
	const float In = SX + 40, Room = SW - 80, Text = In + 176;
	Sheet(SX, 118, SW, 920);
	Shine(In + 74, 218, 170, Faded(Of, 0.3f * Shown));
	Face(Who.Id, ClassOf(Who), In + 74, 218, 74, Of, false, Shown);
	Head(Name, Text, 162, 38, Faded(FLinearColor::White, Shown), 0, false);
	Say(Class, Text + 1, 200, 14, Faded(Of, Shown), 0, false);
	Say(FRules::Text(Who.Temper), Text + 16 + Wide(Class, 14), 200, 14, Faded(Grey, Shown), 0, false);
	if (!bRecruit)
	{
		Say(FString::FromInt(Who.Deaths), In + Room, 156, 13, Faded(White, Shown), 1); Symbol(TEXT("key/dead"), In + Room - 40, 168, 20, Faded(Grey, Shown));
		Say(FString::FromInt(Who.Kills), In + Room - 66, 156, 13, Faded(White, Shown), 1); Symbol(TEXT("role/2"), In + Room - 106, 168, 20, Faded(Grey, Shown));
	}
	Say(FString::Printf(TEXT("Level %d"), Who.Level), Text, 238, 14, Faded(White, Shown));
	if (Who.XpNeeded) Say(FString::Printf(TEXT("%d / %d"), Who.Xp, Who.XpNeeded), In + Room, 240, 12, Faded(Grey, Shown), 1, false);
	Thin(Text, 268, Room - 176, Who.XpNeeded ? (float)Who.Xp / Who.XpNeeded : 1, Faded(Brass, Shown), 0, 6);

	if (Who.Trait)
	{
		const FString Trait = FRules::Text(Who.Trait);
		Symbol(Trait, Text + 12, 292, 24, Faded(Glint, Shown));
		Say(Trait, Text + 32, 281, 13, Faded(Glint, Shown));
		const float Long = Wide(Trait, 13) + 46;
		const FString Means = FRules::Text(Who.TraitText);
		Say(Means, Text + Long, 282, Fit(Means, 12, Room - 176 - Long), Faded(Grey, Shown), 0, false);
	}

	// two pages, or it would be too much at once
	const FString Pages[] = { TEXT("Character"), Who.Undecided && !bRecruit ? FString::Printf(TEXT("Training %d"), Who.Undecided) : FString(TEXT("Training")) };
	Fill(In, 356, Room, 1, Faded(Hair, Shown));
	for (int32 i = 0; i < 2; i++)
	{
		const float W = Room / 2, X = In + i * W;
		const bool bOn = Player->bTraining == (i == 1), bOver = Spot(X, 308, W, 48, [this, i] { Player->bTraining = i == 1; });
		if (bOn) { Fade(X, 308, W, 48, Faded(FLinearColor::White, 0.1f * Shown)); Fill(X, 354, W, 3, Faded(FLinearColor::White, Shown)); }
		Head(Pages[i], X + W / 2, 323, 21, Faded(bOn || bOver ? FLinearColor::White : Grey, Shown), 0.5f);
	}
	KeyBox(In + Room - 40, 320, TEXT("Tab"), Faded(Brass, 0.8f * Shown));
	if (Player->bTraining) DrawTraining(Who, bRecruit, In, Room);
	else DrawCharacter(Who, bRecruit, In, Room);

	constexpr float Y = 958, H = 60, Aside = 190;
	const RfTown& Town = Game->Town;
	if (bRecruit)
	{
		const bool bCan = Who.Fee <= Town.Gold && Town.Raiders < Town.MostRaiders;
		const bool bOver = Spot(In, Y, Room, H, [this, Id]
		{
			if (!FGuild::Hire(Id)) return;
			Game->Changed();
			for (int32 i = 0; i < Game->Members.Num(); i++) if (FRules::Text(Game->Members[i].Id) == Id) Player->Opened = (EPlace)((int32)EPlace::Raider + i);
		});
		Priced(In, Y, Room, H, Town.Raiders < Town.MostRaiders ? TEXT("Hire") : TEXT("No room left"), Town.Raiders < Town.MostRaiders ? Who.Fee : 0, bOver, bCan);
		return;
	}
	const bool bCome = !Who.InParty, bCan = !bCome || Town.InParty < Town.PartySize, bFire = Town.Raiders > Town.PartySize;
	const float W = bFire ? Room - Aside - 16 : Room;
	const bool bOver = Spot(In, Y, W, H, [this, Id, bCome] { if (FGuild::Pick(Id, bCome)) Game->Changed(); });
	Press(In, Y, W, H, !bCome ? TEXT("To the bench") : bCan ? TEXT("Into the party") : TEXT("The party is full"), bOver && bCan, bCan);
	if (!bFire) return;
	const bool bSure = Sacking == Who.Id, bAside = Spot(In + Room - Aside, Y, Aside, H, [this, Id, Number = Who.Id]
	{
		if (Sacking != Number) { Sacking = Number; return; }
		Sacking = 0;
		if (!FGuild::Dismiss(Id)) return;
		Player->Opened = EPlace::Roster;
		Game->Changed();
	});
	Press(In + Room - Aside, Y, Aside, H, bSure ? TEXT("Sure?") : TEXT("Dismiss"), bAside);
	if (bSure) Iron(In + Room - Aside, Y, Aside, H, 8, EIron::Rim, Worse, Shown);
}

void ALoungeHud::DrawCharacter(const RfMember& Who, bool bRecruit, float In, float Room)
{
	// ---- what they wear ----
	const FString Id = FRules::Text(Who.Id);
	const int32 Index = Game->Members.IndexOfByPredicate([&](const RfMember& One) { return One.Id == Who.Id; });
	const float Size = FMath::Min(104.f, Room / 5 - 16);
	for (int32 Slot = 0; Slot < 5; Slot++)
	{
		const RfItem* Has = Game->Worn.IsValidIndex(Index) ? Game->Worn[Index].FindByPredicate([Slot](const RfItem& One) { return One.Slot == Slot; }) : nullptr;
		const float X = In + Slot * (Room - Size) / 4, Y = 382;
		Iron(X, Y, Size, Size, 7, EIron::Hollow, Has ? QualityColour(Has->Quality) : FLinearColor::Transparent, Shown);
		if (Has) Treasure(*Has, X + 4, Y + 4, Size - 8, Size - 8, Size * 0.82f);
		else Symbol(FString::Printf(TEXT("slot/%d"), Slot), X + Size / 2, Y + Size / 2, Size * 0.5f, Faded(White, 0.12f * Shown));
		if (Has) ItemStats(*Has, X + Size / 2, Y + Size + 10);
		if (Has && Over(X, Y, Size, Size)) Tip(FRules::Text(Has->Name), Has->Text ? FGuild::Says(*Has) + TEXT(". ") + FRules::Text(Has->Text) : FGuild::Says(*Has), X + Size / 2 - 170, Y + Size + 40);
	}

	// ---- what they are, and how they play. What it means shows under the mouse ----
	const float Half = Room / 2 - 20;
	Section(TEXT("Stats"), In, 548, Half);
	Section(TEXT("Habits"), In + Room - Half, 548, Half);
	int32 Rows[2] = {};
	for (const RfStat& Stat : Game->Stats)
	{
		const FString Key = FRules::Text(Stat.Id);
		const int32 Side = Stat.Habit ? 1 : 0;
		const float X = Side ? In + Room - Half : In, Y = 604 + Rows[Side]++ * 67;
		const FString Drawn = Side ? (Key == TEXT("mood") ? FString(TEXT("habit/mood")) : TEXT("trait/") + Key) : Key == TEXT("crit") || Key == TEXT("toughness") || Key == TEXT("spirit") ? TEXT("stat/") + Key : FString::Printf(TEXT("stat/main/%d"), Who.Main);
		const FLinearColor Bar = Key == TEXT("greed") ? Hurt : Key == TEXT("mood") ? MoodColour(Who.Mood) : White;
		TFunction<void()> Drill;
		if (!bRecruit) Drill = [this, Id, Key] { if (FGuild::Drill(Id, Key)) Game->Reread(); };
		DrawStat(Stat, Drawn, X, Y, Half, Side ? FCString::Atof(*FRules::Text(Stat.Value)) / 100 : -1, Bar, Drill);
	}
}

void ALoungeHud::DrawStat(const RfStat& Stat, const FString& Drawn, float X, float Y, float W, float Part, const FLinearColor& Bar, TFunction<void()> Do)
{
	const FString Name = FRules::Text(Stat.Name), Value = FRules::Text(Stat.Value);
	const bool bDrill = Stat.DrillPrice > 0 && Do, bCan = Stat.DrillPrice <= Game->Town.Gold;
	constexpr float Buy = 78;
	const float End = Stat.Habit ? X + W - Buy - 14 : X + W;
	Symbol(Drawn, X + 14, Y + 14, 27, Faded(White, Shown));
	Say(Name, X + 38, Y + 2, 14, Faded(White, Shown), 0, false);
	Say(Value, End, Y + 2, 14, Faded(FLinearColor::White, Shown), 1);
	if (Part >= 0) Thin(X, Y + 36, W, Part, Faded(Bar, Shown));
	else Fill(X, Y + 37, W, 1, Faded(Hair, 0.5f * Shown));
	const bool bBuys = bDrill && Over(X + W - Buy, Y - 3, Buy, 32);
	if (bDrill)
	{
		if (bCan) Spot(X + W - Buy, Y - 3, Buy, 32, Do);
		Iron(X + W - Buy, Y - 3, Buy, 32, 5, bCan ? EIron::Button : EIron::Dull, bBuys && bCan ? Glint : FLinearColor::Transparent, Shown);
		Coins(Stat.DrillPrice, X + W - Buy / 2, Y + 3, 11, Faded(Glint, Shown * (bCan ? 1 : 0.4f)), 0.5f);
	}
	if (bBuys) Tip(Name, FRules::Text(Stat.AfterDrill), X + W - 340, Y + 44);
	else if (Over(X, Y - 6, W, 50)) Tip(Name, FRules::Text(Stat.Means) + TEXT(" ") + FRules::Text(Stat.Now), X + W / 2 - 170, Y + 44);
}

void ALoungeHud::DrawTraining(const RfMember& Who, bool bRecruit, float In, float Room)
{
	const FString Id = FRules::Text(Who.Id);
	const FLinearColor Of = ClassColour(ClassOf(Who));
	const float Half = Room / 2 - 20, Right = In + Room - Half;

	// ---- spells, and points for them ----
	Section(TEXT("Skills"), In, 386, Half);
	const bool bTrained = Game->Skills.ContainsByPredicate([](const RfSkill& Skill) { return Skill.Rank > 0; });
	float Edge1 = In + Half;
	if (bTrained && !bRecruit)
	{
		const bool bOver = Spot(Edge1 - 30, 380, 30, 30, [this, Id] { if (FGuild::Unlearn(Id)) Game->Reread(); });
		Symbol(TEXT("key/swap"), Edge1 - 14, 394, 24, Faded(bOver ? Glint : Brass, Shown));
		if (bOver) Tip(TEXT("Take all points back"), FString(), Edge1 - 340, 424);
		Edge1 -= 42;
	}
	for (int32 i = 0; i < Who.Points && !bRecruit; i++) Diamond(Edge1 - 10 - i * 20, 394, 8, Faded(Glint, Shown));
	const float Tall = FMath::Min(80.f, 510.f / FMath::Max(1, Game->Skills.Num()));
	for (int32 i = 0; i < Game->Skills.Num(); i++)
	{
		const RfSkill& Skill = Game->Skills[i];
		const FString Name = FRules::Text(Skill.Name), Key = FRules::Text(Skill.Id);
		const float Y = 438 + i * Tall, Middle = Y + Tall / 2, R = FMath::Min(30.f, Tall * 0.42f);
		const bool bOver = Over(In, Y, Half, Tall), bCan = Skill.CanTrain && !bRecruit;
		if (bOver) Fill(In, Y, Half, Tall, Faded(FLinearColor::White, 0.05f * Shown));
		Gem(In + R + 2, Middle, R, Name, Skill.Rank ? Glint : Of, false, Shown);
		Say(Name, In + 2 * R + 16, Middle - 22, Fit(Name, 14, Half - 2 * R - 70), Faded(White, Shown));
		for (int32 n = 0; n < Skill.MostRanks; n++) Diamond(In + 2 * R + 24 + n * 20, Middle + 13, 7, Faded(n < Skill.Rank ? Glint : Hair, Shown), n < Skill.Rank ? 0 : 1.5f);
		if (bCan)
		{
			const float X = In + Half - 26;
			const bool bPlus = Spot(In, Y, Half, Tall, [this, Id, Key] { if (FGuild::Train(Id, Key)) Game->Reread(); });
			Diamond(X, Middle, 22, Faded(Brass, (bPlus ? 0.6f : 0.2f) * Shown), 0, bPlus ? 10 : 0);
			Diamond(X, Middle, 22, Faded(bPlus ? Glint : Brass, Shown), 1.5f);
			Fill(X - 7, Middle - 1, 14, 2, Faded(Glint, Shown));
			Fill(X - 1, Middle - 7, 2, 14, Faded(Glint, Shown));
		}
		if (bOver) Tip(Name, FRules::Text(Skill.Text) + (Skill.Next ? TEXT(" Next rank: ") + FRules::Text(Skill.Next) : FString()), In + Half + 8, Y);
	}

	// ---- talents: one of each row ----
	Section(TEXT("Talents"), Right, 386, Half);
	TFunction<void(const FString&)> Learn;
	if (!bRecruit) Learn = [this, Id](const FString& Talent) { if (FGuild::Learn(Id, Talent)) Game->Reread(); };
	DrawTalents(Right, 434, Half, 170, Learn);
}

void ALoungeHud::DrawTalents(float X, float Y, float W, float Tall, TFunction<void(const FString&)> Do)
{
	TMap<int32, int32> Places;
	for (const RfPick& Pick : Game->Talents)
	{
		const int32 At = Places.FindOrAdd(Pick.Row)++;
		const float Each = W / 2, Left = X + At * Each, Top = Y + Pick.Row * Tall, Middle = Left + Each / 2, R = FMath::Min(46.f, Tall * 0.27f);
		const FString Name = FRules::Text(Pick.Name);
		const bool bCan = Pick.Open && Do, bOver = Over(Left, Top, Each, Tall - 10);
		if (bCan) Spot(Left, Top, Each, Tall - 10, [Do, Key = FRules::Text(Pick.Id)] { Do(Key); });
		const float Lit = Shown * (Pick.Chosen || bOver ? 1 : Pick.Open ? 0.75f : 0.3f);
		Gem(Middle, Top + R + 12, R, Name, Pick.Chosen ? Glint : bOver && bCan ? Brass : Bronze, Pick.Chosen != 0, Lit);
		Say(Name, Middle, Top + 2 * R + 20, Fit(Name, 12, Each - 10), Faded(Pick.Chosen ? Glint : White, Lit), 0.5f);
		if (!Pick.Open && At == 0) // between the two
		{
			Symbol(TEXT("key/lock"), X + W / 2, Top + R - 2, 26, Faded(Grey, Shown));
			Say(FString::FromInt(Pick.OpensAt), X + W / 2, Top + R + 12, 14, Faded(Grey, Shown), 0.5f);
		}
		if (Pick.Row && At == 0) Fill(X, Top - 6, W, 1, Faded(Hair, 0.5f * Shown));
		if (bOver) Tip(Name, FRules::Text(Pick.Text), X - 360, Top + 20);
	}
}

// ---- the merchant ----

void ALoungeHud::DrawMerchant()
{
	Page();
	const TArray<RfItem>& Shelf = Game->Shelf;
	const TArray<RfOffer>& Offers = Game->Offers;
	const int32 Purse = Game->Town.Gold;
	auto Price = [&](int32 Costs, bool bBought, float X, float Y, float W, float Tall)
	{
		Fill(X, Y + Tall + 4, W, 38, Faded(Night, 0.8f * Shown));
		if (bBought) Symbol(TEXT("key/packed"), X + W / 2, Y + Tall + 22, 26, Faded(Better, Shown));
		else Coins(Costs, X + W / 2, Y + Tall + 12, 13, Faded(Costs > Purse ? Worse : Glint, Shown), 0.5f);
	};
	Section(TEXT("Merchant"), PX, 118, LW);
	constexpr float Gap = 18;
	const float W = (LW - 2 * Gap) / 3;
	for (int32 i = 0; i < Shelf.Num(); i++)
	{
		const float X = PX + i * (W + Gap), Y = 170;
		const bool bOver = Spot(X, Y, W, 350, [this, i] { Game->Look(i); });
		ItemCard(Shelf[i], X, Y, W, 308, i == Game->Wanted);
		Lift(X, Y, W, 308, TEXT("ware"), i, [this, Of = Shelf[i]](float MX, float MY) { DrawPiece(Of, MX, MY); });
		if (bOver && i != Game->Wanted) Iron(X, Y, W, 308, 12, EIron::Rim, Glint, Shown);
		Price(Shelf[i].Price, false, X, Y, W, 308);
	}
	if (Shelf.IsEmpty()) Say(TEXT("Sold out"), PX + LW / 2, 320, 16, Faded(Grey, Shown), 0.5f);
	Section(TEXT("Supplies"), PX, 570, LW);
	const float Small = (LW - 3 * Gap) / 4;
	for (int32 i = 0; i < Offers.Num(); i++)
	{
		const RfOffer& Offer = Offers[i];
		const int32 Place = Shelf.Num() + i;
		const float X = PX + i * (Small + Gap), Y = 622, Tall = 250;
		const bool bOver = Spot(X, Y, Small, Tall + 42, [this, Place] { Game->Look(Place); }), bOn = Place == Game->Wanted;
		const FString Name = FRules::Text(Offer.Name);
		Iron(X, Y, Small, Tall, 12, bOn ? EIron::Chosen : EIron::Dull, bOn ? Glint : bOver ? Brass : FLinearColor::Transparent, Shown);
		Iron(X + 9, Y + 9, Small - 18, Tall - 60, 5, EIron::Hollow, FLinearColor::Transparent, Shown);
		if (!Picture(TEXT("Items/") + Filed(Name), X + 12, Y + 12, Small - 24, Tall - 66, Shown * (Offer.Bought ? 0.45f : 1)))
		{
			Mist(X + 12, Y + 12, Small - 24, Tall - 66, Brass, Shown * 0.8f);
			Relic(TEXT("offer/") + FRules::Text(Offer.Id), X + Small / 2, Y + (Tall - 54) / 2, 150, Shown * (Offer.Bought ? 0.45f : 1));
		}
		Say(Name, X + Small / 2, Y + Tall - 40, Fit(Name, 13, Small - 14), Faded(White, Shown), 0.5f);
		Price(Offer.Price, Offer.Bought != 0, X, Y, Small, Tall);
	}

	// ---- the one chosen ----
	const RfItem* Item = Shelf.IsValidIndex(Game->Wanted) ? &Shelf[Game->Wanted] : nullptr;
	const RfOffer* Offer = !Item && Offers.IsValidIndex(Game->Wanted - Shelf.Num()) ? &Offers[Game->Wanted - Shelf.Num()] : nullptr;
	if (!Item && !Offer) return;
	const float In = SX + 40, Room = SW - 80, Middle = SX + SW / 2;
	Sheet(SX, 118, SW, 920);
	const FString Name = FRules::Text(Item ? Item->Name : Offer->Name), Id = FRules::Text(Item ? Item->Id : Offer->Id);
	const FLinearColor Colour = Item ? QualityColour(Item->Quality) : Brass;
	const int32 Costs = Item ? Item->Price : Offer->Price;
	const float Big = 300;
	Iron(Middle - Big / 2, 160, Big, Big, 14, EIron::Hollow, Colour, Shown);
	if (Item) Treasure(*Item, Middle - Big / 2 + 5, 165, Big - 10, Big - 10, Big * 0.84f);
	else if (!Picture(TEXT("Items/") + Filed(Name), Middle - Big / 2 + 5, 165, Big - 10, Big - 10, Shown)) { Mist(Middle - Big / 2 + 5, 165, Big - 10, Big - 10, Brass, Shown * 0.8f); Relic(TEXT("offer/") + Id, Middle, 160 + Big / 2, Big * 0.8f, Shown); }
	const float Long = HeadWide(Name, 32), Size = Long > Room ? 32 * Room / Long : 32;
	Head(Name, Middle, 500, Size, Faded(FLinearColor::White, Shown), 0.5f);
	const FString Text = Item ? FGuild::Says(*Item) + (Item->Text ? TEXT(". ") + FRules::Text(Item->Text) : FString()) : FRules::Text(Offer->Text);
	if (Wide(Text, 14) < Room) Say(Text, Middle, 548, 14, Faded(White, Shown), 0.5f, false);
	else Tell(Text, In, 548, Room, 14, Faded(White, Shown));
	if (Item)
	{
		Section(TEXT("Who gains"), In, 640, Room);
		DrawTakers(Game->Wanting, INDEX_NONE, In, 752, Room, nullptr, TEXT("ware"), [this](int32 To, int32 Which)
		{
			// bought and handed over in one go
			if (!Game->Shelf.IsValidIndex(Which)) return;
			const int32 Item1 = Game->Shelf[Which].Id;
			if (!FGuild::Buy(FRules::Text(Item1))) return;
			Game->Reread();
			const int32 At = Game->Chest.IndexOfByPredicate([Item1](const RfItem& One) { return One.Id == Item1; });
			if (At != INDEX_NONE) { Game->Pick(At); Game->Give(To); }
		});
	}
	const bool bBought = Offer && Offer->Bought, bCan = !bBought && Costs <= Purse;
	const bool bOver = Spot(In, 918, Room, 76, [this, Id] { if (FGuild::Buy(Id)) Game->Reread(); });
	Priced(In, 918, Room, 76, bBought ? TEXT("Packed") : TEXT("Buy"), bBought ? 0 : Costs, bOver && bCan, bCan);
}

// ---- the board ----

void ALoungeHud::DrawQuests()
{
	Page();
	const TArray<RfQuest>& Quests = Game->Quests;
	const int32 Count = Quests.Num();
	if (!Count) return;
	constexpr float Gap = 32, Y = 190, H = 720;
	const float All = SX + SW - PX, W = FMath::Min(540.f, (All - (Count - 1) * Gap) / Count), First = PX + (All - Count * W - (Count - 1) * Gap) / 2;
	Section(TEXT("Quests"), First, 118, Across - 2 * First);
	for (int32 i = 0; i < Count; i++)
	{
		const RfQuest& Quest = Quests[i];
		const float X = First + i * (W + Gap), Middle = X + W / 2;
		const FString Name = FRules::Text(Quest.Name), Id = FRules::Text(Quest.Id);
		const FString Drawn = Name.StartsWith(TEXT("A song")) ? FString(TEXT("quest/a_song")) : TEXT("quest/") + Filed(Name);
		Iron(X, Y, W, H, 26, EIron::Page, FLinearColor::Transparent, Shown);
		Iron(X + 26, Y + 26, W - 52, 306, 10, EIron::Hollow, FLinearColor::Transparent, Shown);
		Mist(X + 30, Y + 30, W - 60, 298, Hex(TEXT("a5763a")), Shown);
		Relic(Drawn, Middle, Y + 168, 230, Shown, TEXT("quest/bring_back_news"));
		const float Long = HeadWide(Name, 28), Size = Long > W - 50 ? 28 * (W - 50) / Long : 28;
		Head(Name, Middle, Y + 366, Size, Faded(FLinearColor::White, Shown), 0.5f);
		const FString Text = FRules::Text(Quest.Text);
		if (Wide(Text, 15) < W - 60) Say(Text, Middle, Y + 412, 15, Faded(White, Shown), 0.5f, false);
		else Tell(Text, X + 32, Y + 412, W - 64, 15, Faded(White, Shown));
		if (Quest.Counts)
		{
			const float Bar1 = FMath::Min(46.f, (W - 80) / FMath::Max(1, Quest.Goal));
			for (int32 n = 0; n < Quest.Goal; n++)
			{
				const float MX = Middle + (n - (Quest.Goal - 1) / 2.f) * Bar1;
				Diamond(MX, Y + 528, 13, Faded(n < Quest.Done ? Glint : Hair, Shown), n < Quest.Done ? 0 : 1.5f);
			}
		}
		Coins(Quest.Gold, Middle, Y + 582, 26, Faded(Glint, Shown), 0.5f);
		if (!Game->Town.CanSwap) continue;
		constexpr float SwapW = 200;
		const bool bOver = Spot(Middle - SwapW / 2, Y + H - 66, SwapW, 42, [this, Id] { if (FGuild::Swap(Id)) Game->Reread(); });
		Press(Middle - SwapW / 2, Y + H - 66, SwapW, 42, TEXT("Another"), bOver);
	}
}
