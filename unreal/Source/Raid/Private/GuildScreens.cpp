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
	Pool = FGuild::Pool();
	Rival = FGuild::Rival();
	Ladder = FGuild::Ladder();
	Rounds = FGuild::Rounds();
	News = FGuild::News();
	Theirs = FGuild::RivalMembers();
	Studied = 0;
	Worn.Reset();
	for (const RfMember& One : Members) Worn.Add(FGuild::Worn(FRules::Text(One.Id)));
	Picked = FMath::Clamp(Picked, 0, FMath::Max(0, Chest.Num() - 1));
	Above0 = FMath::Clamp(Above0, 0, LastAbove());
	Gains = Chest.IsEmpty() ? TArray<RfGain>() : FGuild::Gains(FRules::Text(Chest[Picked].Id));
	Finer.Reset();
	Spare.Reset();
	TMap<int32, TArray<int32>> Most;
	for (const RfMember& One : Members) { Finer.Add(One.Id).Init(INDEX_NONE, 5); Most.Add(One.Id).Init(0, 5); }
	for (int32 i = 0; i < Chest.Num(); i++)
	{
		const int32 Slot = FMath::Clamp(Chest[i].Slot, 0, 4);
		bool bWanted = false;
		for (const RfGain& Gain : FGuild::Gains(FRules::Text(Chest[i].Id)))
		{
			if (!Gain.CanWear || Gain.Gain <= 0) continue;
			bWanted = true;
			if (!Most.Contains(Gain.Member) || Gain.Gain <= Most[Gain.Member][Slot]) continue;
			Most[Gain.Member][Slot] = Gain.Gain;
			Finer[Gain.Member][Slot] = i;
		}
		if (!bWanted) Spare.Add(i);
	}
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

const RfRung* ALoungeGame::RungOf(int32 Which, int32 In) const
{
	return Ladder.FindByPredicate([&](const RfRung& One) { return One.Difficulty == In && FRules::Text(One.Boss) == Bosses[Which].Id; });
}

FString ALoungeGame::Closed() const
{
	if (Bosses[Boss].Size < 2) return FString();
	const RfRung* Rung = RungOf(Boss, Difficulty);
	if (Rung && Rung->Locked) return FRules::Text(Rung->Locked);
	return (Bosses[Boss].Size > 5 ? Town.InRaid : Town.InParty) ? FString() : FString(TEXT("Nobody comes along."));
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
	// of a big guild only those who can use it, and in two rows
	TArray<int32> Asked;
	for (int32 i = 0; i < FMath::Min(Game->Members.Num(), Gains.Num()); i++) if (Gains[i].CanWear || Gains.Num() <= 12) Asked.Add(i);
	const int32 Count = Asked.Num(), Rows = Count > 14 ? 2 : 1, Columns = FMath::DivideAndRoundUp(FMath::Max(1, Count), Rows), Best = BestOf(Gains), Most = Best == INDEX_NONE ? 0 : Gains[Best].Gain;
	int32 Same = 0;
	for (const RfGain& Gain : Gains) if (Gain.CanWear && Gain.Gain == Most) Same++;
	const float Step = W / Columns, R = FMath::Min(58.f, Step * 0.4f), Middle0 = Y;
	const int32 Letters = Step < 90 ? 10 : 12;
	for (int32 n = 0; n < Count; n++)
	{
		const int32 i = Asked[n];
		const RfGain& Gain = Gains[i];
		const RfMember& Who = Game->Members[i];
		const float Middle = X + (n % Columns + 0.5f) * Step, Lit = Shown * (Gain.CanWear ? 1 : 0.35f);
		Y = Middle0 + (Rows > 1 ? (n / Columns - 0.5f) * 112 : 0);
		const float Under = Y + R + 38;
		const bool bOver = Do ? Spot(Middle - Step / 2, Y - R, Step, 2 * R + 60, [Do, i] { Do(i); }) : false;
		Face(Who.Id, ClassOf(Who), Middle, Y, R, bOver ? Brass : ClassColour(ClassOf(Who)), i == Chosen, Lit);
		if (Get && Gain.CanWear) Land(Middle - Step / 2 + 4, Y - R - 6, Step - 8, 2 * R + 66, Kind, [Get, i](int32 Which) { Get(i, Which); });
		Say(Named(i), Middle, Y + R + 5, Fit(Named(i), Letters, Step - 4), Faded(i == Chosen ? FLinearColor::White : White, Lit), 0.5f);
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
	// raiders by their number, recruits from 100 on. On the page of the raid it is about that
	auto Take = [this](const FString& Whom, bool bComes) { return Player->bRaid ? FGuild::PickForRaid(Whom, bComes) : FGuild::Pick(Whom, bComes); };
	if (Which >= 100)
	{
		if (!Game->Recruits.IsValidIndex(Which - 100)) return;
		const FString New = FRules::Text(Game->Recruits[Which - 100].Id);
		if (!FGuild::Hire(New)) return;
		if (bParty) Take(New, true); // if there is room
	}
	else
	{
		if (!Game->Members.IsValidIndex(Which) || Comes(Game->Members[Which]) == bParty) return;
		const FString Who = FRules::Text(Game->Members[Which].Id), Other = Game->Members.IsValidIndex(Instead) ? FRules::Text(Game->Members[Instead].Id) : FString();
		if (!bParty) Take(Who, false);
		if (!Other.IsEmpty()) Take(Other, !bParty); // they change places
		if (bParty) Take(Who, true);
	}
	Player->Opened = EPlace::Roster; // the numbers may have changed
	Game->Changed();
}

void ALoungeHud::Quick(const FVector2D& Pixel)
{
	const FLoad* On = nullptr;
	for (const FLoad& One : Loads) if (One.Where.IsInside(Pixel)) On = &One;
	if (!On) return;
	const int32 Which = On->Which;
	if (On->Kind == TEXT("raider") && Game->Members.IsValidIndex(Which)) Reseat(Which, !Comes(Game->Members[Which])); // recruits cost money, so they are asked for
	else if (On->Kind == TEXT("loot"))
	{
		Game->Pick(Which);
		const int32 Best = BestOf(Game->Gains);
		if (Best != INDEX_NONE && Game->Gains[Best].Gain > 0) { Game->Give(Best); TakerOf = 0; }
	}
}

void ALoungeHud::Turn(int32 By)
{
	const int32 At = Player->Opened == EPlace::Roster ? 0 : (int32)Player->Opened - (int32)EPlace::Raider, All = Game->Members.Num();
	if (!All || At < 0 || At >= All) return;
	Player->Opened = (EPlace)((int32)EPlace::Raider + (At + By + All) % All);
	Sacking = 0;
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
	const float Small = FMath::Clamp(Size / 178, 0.62f, 1.f); // of a big guild
	const int32 Letters = Small < 0.8f ? 10 : 11;
	Crest(TEXT("class/") + ClassOf(*Who), X + 24 * Small, Y + Size - 24 * Small, 18 * Small, false, Shown);
	const int32 Fits = Fit(Name, Small < 0.8f ? 11 : 13, Size - 46 * Small - 6);
	Say(Name, X + 46 * Small, Y + Size - 24 * Small - Fits * 0.95f, Fits, Faded(White, Shown));
	Fill(X, Y + Size + 6, Size * FMath::Clamp(Who->Mood, 0.f, 1.f), 3, Faded(MoodColour(Who->Mood), Shown));
	Say(FString::Printf(TEXT("%ls %d"), bNew && Size < 100 ? TEXT("Lv") : TEXT("Level"), Who->Level), X, Y + Size + 14, Letters, Faded(White, Shown), 0, false);
	if (bNew) Coins(Who->Fee, X + Size, Y + Size + 14, Letters, Faded(Who->Fee > Game->Town.Gold ? Worse : Glint, Shown), 1);
	else if (Who->Power) Say(FString::Printf(TEXT("+%d"), Who->Power), X + Size, Y + Size + 14, Letters, Faded(Brass, Shown), 1);
	if (const TArray<int32>* Finds = bNew ? nullptr : Game->Finer.Find(Who->Id); Finds && Finds->ContainsByPredicate([](int32 One) { return One != INDEX_NONE; })) // something in the chest is better
	{
		const float GX = X + 16 * Small, GY = Y + 16 * Small, R = 8 * Small;
		Diamond(GX, GY, 2 * R, Faded(Night, 0.85f * Shown));
		Shape({ FVector2D(GX, GY - R), FVector2D(GX + R, GY + R * 0.7f), FVector2D(GX - R, GY + R * 0.7f) }, Faded(Better, Shown));
	}
	if (Who->Undecided && !bNew) { const float In = 16 * Small; Shine(X + Size - In, Y + In, 26 * Small, Faded(Glint, 0.5f * Shown)); Diamond(X + Size - In, Y + In, 12 * Small, Faded(Night, Shown)); Diamond(X + Size - In, Y + In, 9 * Small, Faded(Glint, Shown)); }
}

void ALoungeHud::DrawRoster()
{
	Page();
	const RfTown& Town = Game->Town;
	if (!Town.RaidSize) Player->bRaid = false;
	const bool bRaid = Player->bRaid;
	const int32 Places = bRaid ? Town.RaidSize : Town.PartySize, In1 = bRaid ? Town.InRaid : Town.InParty;
	const int32 Seats = FMath::Max(Town.MostRaiders - Places, Town.Raiders - In1);
	// as large as the whole guild still fits
	constexpr float Gap = 16, Top = 118, End = 1038, Heading = 52, Under = 34;
	const int32 New = FMath::Max(1, Game->Recruits.Num());
	int32 Columns = 5, Rows = 0;
	float Size = 0;
	for (;; Columns++)
	{
		Size = FMath::Min(178.f, (LW - (Columns - 1) * Gap) / Columns);
		Rows = FMath::DivideAndRoundUp(Places, Columns) + FMath::DivideAndRoundUp(FMath::Max(1, Seats), Columns) + FMath::DivideAndRoundUp(New, Columns);
		if (Columns >= 12 || 3 * Heading + Rows * (Size + Under) + (Rows - 3) * 8 <= End - Top) break;
	}
	const float Step = Size + Gap, Down = Size + Under + 8, Spare = FMath::Min(38.f, (End - Top - 3 * Heading - Rows * Down + 24) / 2);
	const float LowTop = Top + Heading + FMath::DivideAndRoundUp(Places, Columns) * Down + Spare, NewTop = LowTop + Heading + FMath::DivideAndRoundUp(FMath::Max(1, Seats), Columns) * Down + Spare;

	// ---- who fights ----
	if (!Town.RaidSize) Section(TEXT("Party"), PX, Top, LW);
	else
	{
		Section(FString(), PX, Top, LW);
		float X = PX;
		const TCHAR* Names[] = { TEXT("Party"), TEXT("Raid") };
		for (int32 i = 0; i < 2; i++)
		{
			const float W = HeadWide(Names[i], 26);
			const bool bOn = bRaid == (i == 1), bOver = Spot(X - 8, Top - 12, W + 16, 46, [this, i] { Player->bRaid = i == 1; Sacking = 0; });
			Head(Names[i], X, Top, 26, Faded(bOn || bOver ? FLinearColor::White : Grey, Shown * (bOn || bOver ? 1 : 0.7f)));
			if (bOn) Fill(X, Top + 33, W, 3, Faded(Brass, Shown));
			X += W + 34;
		}
	}
	const FString Many = FString::Printf(TEXT("%d / %d"), In1, Places);
	Head(Many, PX + LW, Top, 22, Faded(In1 < Places ? Worse : Grey, Shown), 1, false);
	if (bRaid)
	{
		const float W = 128, X = PX + LW - HeadWide(Many, 22, false) - W - 18;
		const bool bOver = Spot(X, Top - 10, W, 34, [this] { if (FGuild::FillRaid()) Game->Changed(); });
		Press(X, Top - 10, W, 34, TEXT("Best raid"), bOver);
	}
	Section(bRaid ? TEXT("Not on raids") : TEXT("Bench"), PX, LowTop, LW);
	Head(FString::Printf(TEXT("%d / %d"), Town.Raiders, Town.MostRaiders), PX + LW, LowTop, 22, Faded(Grey, Shown), 1, false);

	int32 Count[2] = {};
	auto Seat = [&](bool bIn, int32 At) { return FVector2D(PX + At % Columns * Step, (bIn ? Top : LowTop) + Heading + At / Columns * Down); };
	for (int32 i = 0; i < Game->Members.Num(); i++)
	{
		const RfMember& One = Game->Members[i];
		const bool bIn = Comes(One);
		const FVector2D At = Seat(bIn, Count[bIn]++);
		DrawRaider(&One, (EPlace)((int32)EPlace::Raider + i), At.X, At.Y, Size);
		if (Load.Which < 100 && Game->Members.IsValidIndex(Load.Which) && Comes(Game->Members[Load.Which]) != bIn) Land(At.X, At.Y, Size, Size, TEXT("raider"), [this, i, bIn](int32 Which) { Reseat(Which, bIn, i); });
	}
	for (int32 Side = 0; Side < 2; Side++)
		for (const int32 Most = Side ? Places : FMath::Min(Seats, Town.MostRaiders - In1); Count[Side] < Most; Count[Side]++)
		{
			const FVector2D At = Seat(Side == 1, Count[Side]);
			DrawRaider(nullptr, EPlace::Nothing, At.X, At.Y, Size);
			Land(At.X, At.Y, Size, Size, TEXT("raider"), [this, Side](int32 Which) { Reseat(Which, Side == 1); });
		}

	// ---- who would like to join, and whom the guild asks for ----
	Section(TEXT("Recruits"), PX, NewTop, LW);
	const int32 Free[] = { Game->Pool.Tanks, Game->Pool.Healers, Game->Pool.Melee, Game->Pool.Ranged };
	const TCHAR* Roles[] = { TEXT("Tanks"), TEXT("Healers"), TEXT("Melee"), TEXT("Ranged") };
	for (int32 Job = 0; Job < 4; Job++)
	{
		constexpr float W = 46;
		const float X = PX + LW - (4 - Job) * (W + 8) + 8, Y = NewTop - 12;
		const bool bOn = Game->Pool.Seeks == Job, bOver = Spot(X, Y, W, 36, [this, Job, bOn] { if (FGuild::Seek(bOn ? -1 : Job)) Game->Reread(); });
		Iron(X, Y, W, 36, 6, bOn ? EIron::Chosen : EIron::Dull, bOver && !bOn ? Brass : FLinearColor::Transparent, Shown);
		Symbol(FString::Printf(TEXT("role/%d"), Job), X + W / 2, Y + 18, 22, Faded(bOn ? Glint : bOver ? FLinearColor::White : Grey, Shown));
		if (bOver) Tip(Roles[Job], FString::Printf(TEXT("%d without a guild. %ls"), Free[Job], bOn ? TEXT("You ask for them.") : TEXT("Ask for them: three of the next five.")), X - 300, Y - 120);
	}
	for (int32 i = 0; i < Game->Recruits.Num(); i++) DrawRaider(&Game->Recruits[i], (EPlace)((int32)EPlace::Recruit + i), PX + i % Columns * Step, NewTop + Heading + i / Columns * Down, Size);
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
	const bool bRaid = Player->bRaid, bCome = !Comes(Who), bCan = !bCome || (bRaid ? Town.InRaid < Town.RaidSize : Town.InParty < Town.PartySize), bFire = Town.Raiders > Town.PartySize;
	const float W = bFire ? Room - Aside - 16 : Room;
	const bool bOver = Spot(In, Y, W, H, [this, Id, bCome, bRaid] { if (bRaid ? FGuild::PickForRaid(Id, bCome) : FGuild::Pick(Id, bCome)) Game->Changed(); });
	Press(In, Y, W, H, !bCome ? bRaid ? TEXT("Stays at home") : TEXT("To the bench") : bCan ? bRaid ? TEXT("Along on raids") : TEXT("Into the party") : bRaid ? TEXT("The raid is full") : TEXT("The party is full"), bOver && bCan, bCan);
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
		const TArray<int32>* Finds = bRecruit ? nullptr : Game->Finer.Find(Who.Id);
		if (Finds && Game->Chest.IsValidIndex((*Finds)[Slot]) && Index != INDEX_NONE) // one click puts on the better one
		{
			const int32 Find = (*Finds)[Slot];
			const RfItem New = Game->Chest[Find];
			const bool bOver = Spot(X, Y, Size, Size, [this, Find, Index] { Game->Pick(Find); Game->Give(Index); });
			Iron(X, Y, Size, Size, 7, EIron::Rim, Faded(Better, bOver ? 1 : 0.7f), Shown);
			const float GX = X + Size - 18, GY = Y + 18;
			Diamond(GX, GY, 17, Faded(Night, 0.85f * Shown));
			Shape({ FVector2D(GX, GY - 9), FVector2D(GX + 9, GY + 6), FVector2D(GX - 9, GY + 6) }, Faded(Better, Shown));
			if (bOver) { DrawPiece(New, X + Size / 2, Y + Size / 2); Tip(TEXT("Put on ") + FRules::Text(New.Name), FGuild::Says(New) + (New.Text ? TEXT(". ") + FRules::Text(New.Text) : FString()), X + Size / 2 - 170, Y + Size + 40); }
			continue;
		}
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
	DrawTalents(Right, 438, Half, 510, Learn);
}

void ALoungeHud::DrawTalents(float X, float Y, float W, float H, TFunction<void(const FString&)> Do)
{
	TMap<int32, int32> Count;
	for (const RfPick& Pick : Game->Talents) Count.FindOrAdd(Pick.Row)++;
	TArray<FTwig> Twigs;
	for (const RfPick& Pick : Game->Talents)
	{
		FTwig& One = Twigs.Add_GetRef({ FRules::Text(Pick.Name), FRules::Text(Pick.Text), Pick.Row, Pick.Chosen != 0, Pick.Open != 0, Pick.OpensAt, nullptr });
		if (Do && Count[Pick.Row] > 1) One.Do = [Do, Key = FRules::Text(Pick.Id)] { Do(Key); }; // one by itself is learned without asking
	}
	Tree(Twigs, X, Y, W, H, X);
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
		if (Offer.Bought) { Price(0, true, X, Y, Small, Tall); continue; }
		const bool bCan = Offer.Price <= Purse, bBuys = Spot(X, Y + Tall + 6, Small, 40, [this, bCan, What = FRules::Text(Offer.Id)] { if (bCan && FGuild::Buy(What)) Game->Reread(); });
		Priced(X, Y + Tall + 6, Small, 40, TEXT("Buy"), Offer.Price, bBuys && bCan, bCan);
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
