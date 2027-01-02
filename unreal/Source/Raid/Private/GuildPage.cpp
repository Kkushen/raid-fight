#include "LoungeGame.h"

#include "Looks.h"
#include "LoungeParts.h"

using namespace Paints;
using namespace Lounge;

// The page about the guild itself: where it lives, what happened, and how it stands against the other one.

namespace
{
	const FLinearColor RivalRed = Hex(TEXT("c8452e"));
}

void ALoungeHud::DrawHall(float X, float Y, float W)
{
	const RfTown& Town = Game->Town;
	auto Card = [&](float Left, float Wide1, const FString& Name, int32 Which, int32 Room, int32 Raid, int32 Parties, bool bHere)
	{
		Slab(Left, Y, Wide1, 196, 12, bHere ? ESlab::Chosen : ESlab::Dull, FLinearColor::Transparent, Shown);
		Symbol(FString::Printf(TEXT("hall/%d"), Which), Left + 78, Y + 78, 96, Faded(bHere ? Glint : Grey, Shown));
		Head(Name, Left + 146, Y + 30, 26, Faded(bHere ? FLinearColor::White : White, Shown));
		Symbol(TEXT("key/roster"), Left + 158, Y + 84, 24, Faded(Grey, Shown));
		Say(Parties > 1 ? FString::Printf(TEXT("%d raiders, %d groups"), Room, Parties) : FString::Printf(TEXT("%d raiders"), Room), Left + 182, Y + 73, 14, Faded(White, Shown), 0, false);
		Symbol(TEXT("key/Table"), Left + 158, Y + 114, 24, Faded(Grey, Shown));
		Say(Raid ? FString::Printf(TEXT("Raids of %d"), Raid) : FString(TEXT("No raids yet")), Left + 182, Y + 103, 14, Faded(Raid ? White : Grey, Shown), 0, false);
	};
	if (!Town.NextHall) { Card(X, W, FRules::Text(Town.HallName), Town.Hall, Town.MostRaiders, Town.RaidSize, Town.Groups, true); return; }
	const float Half = (W - 40) / 2, Next = X + W - Half;
	Card(X, Half, FRules::Text(Town.HallName), Town.Hall, Town.MostRaiders, Town.RaidSize, Town.Groups, true);
	Shape({ FVector2D(X + W / 2 - 7, Y + 86), FVector2D(X + W / 2 + 7, Y + 98), FVector2D(X + W / 2 - 7, Y + 110) }, Faded(Brass, Shown));
	Card(Next, Half, FRules::Text(Town.NextHall), Town.Hall + 1, Town.NextRoom, Town.NextRaid, Town.NextGroups, false);
	const bool bCan = !Town.NextNeeds && Town.Gold >= Town.NextPrice;
	if (Town.NextNeeds)
	{
		const FString Needs = FRules::Text(Town.NextNeeds);
		Symbol(TEXT("key/lock"), Next + 32, Y + 166, 22, Faded(Grey, Shown));
		Say(Needs, Next + 52, Y + 155, Fit(Needs, 13, Half - 150), Faded(Grey, Shown));
		Coins(Town.NextPrice, Next + Half - 18, Y + 155, 13, Faded(Glint, 0.7f * Shown), 1);
		return;
	}
	const bool bOver = Spot(Next + 14, Y + 142, Half - 28, 44, [this] { if (FGuild::Grow()) Game->Changed(); });
	Priced(Next + 14, Y + 142, Half - 28, 44, TEXT("Move in"), Town.NextPrice, bOver && bCan, bCan);
}

void ALoungeHud::DrawAgainst(const FString& Name, float Ours, float Theirs, float X, float Y, float W, bool bWhole)
{
	const float Middle = X + W / 2, Side = W / 2 - 96, Most = FMath::Max3(Ours, Theirs, 0.01f);
	auto Number = [bWhole](float Is) { return bWhole ? FString::FromInt(FMath::RoundToInt(Is)) : FString::Printf(TEXT("%.1f"), Is); };
	Say(Name, Middle, Y, 14, Faded(Grey, Shown), 0.5f, false);
	Say(Number(Ours), X, Y - 5, 20, Faded(Ours >= Theirs ? FLinearColor::White : Grey, Shown));
	Say(Number(Theirs), X + W, Y - 5, 20, Faded(Theirs >= Ours ? FLinearColor::White : Grey, Shown), 1);
	constexpr float Far = 62;
	Fill(X + Far, Y + 11, Side - Far + 20, 4, Faded(Hair, 0.5f * Shown));
	Fill(Middle + 76, Y + 11, Side - Far + 20, 4, Faded(Hair, 0.5f * Shown));
	const float Mine = (Side - Far + 20) * Ours / Most, Other = (Side - Far + 20) * Theirs / Most;
	Fill(Middle - 76 - Mine, Y + 11, Mine, 4, Faded(Brass, Shown));
	Fill(Middle + 76, Y + 11, Other, 4, Faded(RivalRed, Shown));
}

void ALoungeHud::DrawRace(float X, float Y, float W, float H)
{
	const TArray<RfRound>& Rounds = Game->Rounds;
	const int32 Count = Rounds.Num();
	if (!Count)
	{
		Say(TEXT("The race begins after your first fight."), X + W / 2, Y + 24, 14, Grey, .5f);
		return;
	}
	const FString Them = FRules::Text(Game->Rival.Name);
	const float Step = W / Count;
	auto RoundX = [&](int32 i) { return X + (i + 1) * Step; };
	const bool bHover = Over(X - 6, Y - 8, W + 12, H + 16);
	const int32 Focus = bHover ? FMath::Clamp(FMath::RoundToInt((Player->Mouse.X / Unit - X) / Step) - 1, 0, Count - 1) : Count - 1;
	const RfRound& One = Rounds[Focus];
	const int32 Lead = One.Ours - One.Theirs;
	const FString Standing = Lead == 0 ? FString(TEXT("Tied")) : Lead > 0 ? FString::Printf(TEXT("You lead by %d"), Lead) : FString::Printf(TEXT("%s lead by %d"), *Them, -Lead);
	Say(FString::Printf(TEXT("Round %d    /    %d - %d    /    %s"), One.Round, One.Ours, One.Theirs, *Standing), X, Y - 35, 13, Glint);
	Say(TEXT("Bosses cleared by round"), X + W, Y - 35, 12, Grey, 1);
	if (bHover) Fill(RoundX(Focus) - .5f, Y, 1, H, Faded(White, .7f * Shown));
	const int32 Most = FMath::Max3(4, Rounds.Last().Ours, Rounds.Last().Theirs);
	for (int32 Side = 1; Side >= 0; --Side)
	{
		const FLinearColor Colour = Faded(Side ? RivalRed : Brass, Shown);
		auto Height = [&](int32 Score) { return Y + H - 6 - (H - 12) * Score / Most + (Side ? 2 : -2); };
		float Last = Height(Rounds[0].Round == 1 ? 0 : (Side ? Rounds[0].Theirs : Rounds[0].Ours));
		for (int32 i = 0; i < Count; ++i)
		{
			const float At = Height(Side ? Rounds[i].Theirs : Rounds[i].Ours);
			const float CX = RoundX(i);
			Fill(RoundX(i - 1), Last - 1, Step, 2, Colour);
			if (At != Last)
			{
				Fill(CX - 1, FMath::Min(At, Last) - 1, 2, FMath::Abs(At - Last) + 2, Colour);
				if (Step >= 10) Diamond(CX, At, 4, Colour);
			}
			Last = At;
		}
		const float Mark = Height(Side ? One.Theirs : One.Ours);
		Diamond(RoundX(Focus), Mark, 6, Colour);
		if (bHover) Diamond(RoundX(Focus), Mark, 8, White, 1);
	}
	if (!bHover) return;
	auto Result = [](const FString& Boss, int32 Won, float Left)
	{
		return Won ? TEXT("beat ") + Boss : FString::Printf(TEXT("wiped on %s (%.0f%% left)"), *Boss, Left * 100);
	};
	FString Boss = FRules::Text(One.Name);
	if (One.Difficulty) Boss += One.Difficulty == 1 ? TEXT(" (Heroic)") : TEXT(" (Mythic)");
	// Earlier saves only kept our running total.
	FString Ours;
	if (One.OurBoss) Ours = TEXT("You ") + Result(FRules::Text(One.OurBoss), One.OurWin, One.OurLeft);
	else if (Focus > 0) Ours = One.Ours > Rounds[Focus - 1].Ours ? TEXT("You cleared a new boss.") : TEXT("No new clear for you.");
	else Ours = FString::Printf(TEXT("Your record: %d cleared"), One.Ours);
	Tip(FString::Printf(TEXT("Round %d    /    %d - %d"), One.Round, One.Ours, One.Theirs),
		Ours + TEXT("\n") + Them + TEXT(" ") + Result(Boss, One.Won, One.Left), X - 366, Y - 32);
}

void ALoungeHud::GuildTab(int32 Index)
{
	if (Player->GuildIndex == Index) return;
	Player->GuildIndex = Index;
	Player->Picked.Empty();
	Game->Leading = Sacking = 0;
	if (Index == 3)
	{
		PastFights = FGuild::History();
		if (!PastFights.IsEmpty()) SelectPull(0, 0);
	}
}

void ALoungeHud::DrawGuildTabs()
{
	int32 Active = 0;
	for (const RfLeader& Leader : Game->Leaders) if (Leader.Hired && Leader.FightsLeft) ++Active;
	const int32 Points = Game->Manager.Points;
	const TCHAR* Titles[] = { TEXT("Overview"), TEXT("Manager talents"), TEXT("Co-leaders"), TEXT("Fight logs") };
	const TCHAR* Icons[] = { TEXT("key/banner"), TEXT("key/own"), TEXT("key/leader"), TEXT("key/book") };
	const FString Info[] = {
		TEXT("Hall, news and rival guild"),
		FString::Printf(TEXT("Level %d    /    %d %s available"), Game->Manager.Level, Points, Points == 1 ? TEXT("point") : TEXT("points")),
		Active ? FString::Printf(TEXT("%d hired    /    Manage contracts"), Active) : FString(TEXT("Hire and train callers")),
		TEXT("Last 12 fights by ability")
	};
	const float W = (SX + SW - PX - 36) / 4;
	for (int32 i = 0; i < 4; ++i)
	{
		const float X = PX + i * (W + 12);
		const bool bOn = Player->GuildIndex == i;
		const bool bOver = Spot(X, 94, W, 70, [this, i] { GuildTab(i); });
		Slab(X, 94, W, 70, 9, bOn ? ESlab::Chosen : ESlab::Button, bOn || bOver ? Glint : Bronze, Shown);
		Symbol(Icons[i], X + 36, 129, 34, Faded(bOn || bOver ? Glint : Brass, Shown));
		Head(Titles[i], X + 70, 105, 19, Faded(White, Shown));
		Say(Info[i], X + 70, 133, Fit(Info[i], 12, W - 132), Faded(i == 1 && Points ? Glint : Grey, Shown));
		KeyBox(X + W - 42, 117, FString::FromInt(i + 1), Faded(White, Shown));
	}
}

void ALoungeHud::DrawContracts()
{
	Page();
	Tell(TEXT("A contract covers ten fights. Only fights they lead count, including wipes. Renew to keep their drills and talents. For just one fight, use the War Table (B)."), PX, 194, LW, 16, White);
	const float Step = FMath::Min(120.f, 740.f / FMath::Max(1, Game->Leaders.Num()));
	const RfLeader* Selected = Game->Leaders.FindByPredicate([this](const RfLeader& One) { return One.Id == Game->Leading; });
	if (!Selected && Game->Leaders.Num()) Selected = &Game->Leaders[0];
	for (int32 i = 0; i < Game->Leaders.Num(); i++)
	{
		const RfLeader& Who = Game->Leaders[i];
		const float Top = 282 + i * Step;
		const bool bOn = Selected == &Who, bOver = Spot(PX, Top, LW, Step - 10, [this, Id = Who.Id] { Game->Leading = Id; Sacking = 0; });
		Slab(PX, Top, LW, Step - 10, 8, bOn ? ESlab::Chosen : ESlab::Dull, bOn ? Glint : bOver ? Brass : Bronze, Shown);
		DrawEyes(Who, PX + 84, Top + 45, 19);
		Say(FRules::Text(Who.Name), PX + 124, Top + 15, 18, White);
		Say(FRules::Text(Who.Temper), PX + 124, Top + 50, 13, Glint);
		Say(FString::Printf(TEXT("%.0f%% attention"), Who.Attention * 100), PX + LW * .44f, Top + 18, 14, White);
		Say(FString::Printf(TEXT("%d%% of winnings"), Who.Share), PX + LW * .44f, Top + 50, 13, Grey);
		const float Right = PX + LW - 24;
		if (Who.Hired && Who.FightsLeft)
		{
			Say(Who.Guest ? FString(TEXT("Next fight")) : FString::Printf(TEXT("%d / 10 left"), Who.FightsLeft), Right, Top + 16, 16, Glint, 1);
			Say(Who.Group ? FString::Printf(TEXT("Group %d"), Who.Group) : FString(TEXT("At home")), Right, Top + 50, 13, White, 1);
		}
		else
		{
			Coins(Who.Fee, Right, Top + 15, 16, Who.Fee > Game->Town.Gold ? Worse : Glint, 1);
			Say(Who.Hired ? TEXT("Renew") : TEXT("10 fights"), Right, Top + 50, 13, White, 1);
		}
	}
	if (Selected) DrawLeader(*Selected);
}

void ALoungeHud::DrawGuild()
{
	Page();
	const RfTown& Town = Game->Town;
	const RfRival& Rival = Game->Rival;

	// ---- at home ----
	Section(Cut(FRules::Text(Town.Name), 24, LW - 160), PX, 190, LW);
	const float EditX = PX + LW - 146;
	Press(EditX, 180, 140, 36, TEXT("Rename"), Spot(EditX, 180, 140, 36, [this]
	{
		Player->GuildDraft.Reset();
		Player->bNaming = true;
	}));
	DrawHall(PX, 240, LW);
	Section(TEXT("News"), PX, 460, LW);
	float Y = 514;
	for (const RfNews& One : Game->News)
	{
		if (Y > 1000) break;
		const FLinearColor Colour = One.Kind == 1 ? Better : One.Kind == 2 ? Worse : One.Kind == 3 ? QualityColour(2) : One.Kind == 4 ? RivalRed : Grey;
		Diamond(PX + 10, Y + 11, 6, Faded(Colour, Shown));
		Y = Tell(FRules::Text(One.Text), PX + 32, Y, LW - 40, 13, Faded(White, Shown)) + 10;
	}

	// ---- the other one ----
	const float In = SX + 40, Room = SW - 80, Middle = SX + SW / 2;
	Sheet(SX, 182, SW, 856);
	if (!Rival.Name) return;
	const FString Name = FRules::Text(Rival.Name), Motto = FRules::Text(Rival.Motto);
	Head(Name, Middle, 200, 28 * FMath::Min(1.f, Room / HeadWide(Name, 28)), Faded(FLinearColor::White, Shown), 0.5f);
	const FString Detail = FString::Printf(TEXT("%s    /    %d raiders    /    %s"), *FRules::Text(Rival.Hall), Rival.Raiders,
		Rival.Leader ? *FString::Printf(TEXT("%s, level %d co-leader"), *FRules::Text(Rival.Leader), Rival.LeaderLevel) : TEXT("No co-leader"));
	Say(Detail, Middle, 238, Fit(Detail, 13, Room), Faded(Glint, Shown), .5f);
	if (Over(In, 195, Room, 64)) Tip(Name, Motto, In - 350, 260);
	int32 Party = 0;
	for (const RfMember& One : Game->Theirs) if (One.InParty) Party++;
	const float Spacing = FMath::Min(88.f, Room / FMath::Max(1, Party));
	int32 At = 0;
	for (const RfMember& One : Game->Theirs)
	{
		if (!One.InParty) continue;
		const float X = Middle + (At++ - (Party - 1) / 2.f) * Spacing;
		Meet(One.Id, CastFor(ClassOf(One), One.Role, One.Outfit));
		Face(One.Id, ClassOf(One), X, 300, FMath::Min(30.f, Spacing * .44f), ClassColour(ClassOf(One)), false, Shown);
		const FString Who = FRules::Text(One.Name);
		Say(Who, X, 332, Fit(Who, 11, Spacing - 4), Faded(White, Shown), 0.5f);
		if (Over(X - Spacing / 2, 266, Spacing, 90))
			Tip(Who, FString::Printf(TEXT("Level %d %s    /    Gear %.1f\n%s    /    %s\n%d kills    /    %d deaths"), One.Level,
				*Pretty(ClassOf(One)), One.GearTenths / 10.f, *FRules::Text(One.Temper), *FRules::Text(One.Trait), One.Kills, One.Deaths), X - 170, 356);
	}
	Say(Cut(FRules::Text(Town.Name), 13, Room / 2 - 8), In, 366, 13, Faded(Brass, Shown));
	Say(Name, In + Room, 366, 13, Faded(RivalRed, Shown), 1);
	DrawAgainst(TEXT("Bosses"), Rival.OurBosses, Rival.TheirBosses, In, 401, Room, true);
	DrawAgainst(TEXT("First kills"), Rival.OurFirsts, Rival.TheirFirsts, In, 435, Room, true);
	DrawAgainst(TEXT("Level"), Rival.OurLevel, Rival.TheirLevel, In, 469, Room, false);
	DrawAgainst(TEXT("Gear power"), Rival.OurPower, Rival.TheirPower, In, 503, Room, true);
	DrawRace(In, 580, Room - 8, 98);

	// ---- who has beaten what. Ours above theirs, and whoever was first is lit ----
	TArray<int32> Ids;
	for (int32 i = 0; i < ALoungeGame::Bosses().Num(); i++) if (const RfRung* One = Game->RungOf(i, 0)) Ids.Add(One->Boss);
	const int32 Lines = FMath::DivideAndRoundUp(FMath::Max(1, Ids.Num()), 2);
	const float Tall = FMath::Min(48.f, 312.f / Lines), Half = (Room - 36) / 2;
	for (int32 i = 0; i < Ids.Num(); i++)
	{
		const float X = In + i / Lines * (Half + 36), Top = 708 + i % Lines * Tall;
		if (i % Lines) Fill(X, Top - 1, Half, 1, Faded(Hair, 0.4f * Shown));
		for (const RfRung& One : Game->Ladder)
		{
			if (One.Boss != Ids[i]) continue;
			FString First, Second;
			Halves(FRules::Text(One.Name), First, Second);
			if (!One.Difficulty) Say(First, X, Top + Tall / 2 - 12, 13, Faded(White, Shown), 0, false);
			const float MX = X + Half - 92 + One.Difficulty * 36, MY = Top + Tall / 2;
			for (int32 Side = 0; Side < 2; Side++)
			{
				const bool bHas = (Side ? One.TheirWins : One.OurWins) > 0;
				Diamond(MX + (Side ? 7 : -7), MY, One.First == Side + 1 ? 8 : 6, Faded(bHas ? Side ? RivalRed : Glint : Hair, Shown * (bHas ? 1 : 0.8f)), bHas ? 0 : 1.2f);
			}
			if (i % Lines == 0)
			{
				const TCHAR* Labels[] = { TEXT("N"), TEXT("H"), TEXT("M") };
				Say(Labels[FMath::Clamp(One.Difficulty, 0, 2)], MX, 686, 11, Grey, .5f);
			}
			if (Over(MX - 18, Top, 36, Tall))
			{
				const TCHAR* In1[] = { TEXT("Normal"), TEXT("Heroic"), TEXT("Mythic") };
				auto Says = [](int32 Wins, float Best) { return Wins ? FString::Printf(TEXT("%d won"), Wins) : Best < 1 ? FString::Printf(TEXT("best %.0f%%"), Best * 100) : FString(TEXT("not tried")); };
				const FString Winner = One.First == 1 ? TEXT("You") : Name;
				Tip(First + TEXT(", ") + In1[FMath::Clamp(One.Difficulty, 0, 2)], FString::Printf(TEXT("You: %ls. %ls: %ls."), *Says(One.OurWins, One.OurBest), *Name, *Says(One.TheirWins, One.TheirBest)) + (One.First ? TEXT("\nFirst kill: ") + Winner : FString()), MX - 360, Top - 40);
			}
		}
	}
}

void ALoungeHud::SelectPull(int32 Pull, int32 Kind, int32 Who)
{
	PastPage = 0;
	if (Who < 0)
	{
		PastPull = Pull;
		PastKind = Kind;
		if (Kind == 3) { PastReview = FRules::ReadReview(0, Pull); PastWho = -1; return; }
		PastTeam = FGuild::History(Pull, Kind);
		if (!PastTeam.IsEmpty()) Who = PastTeam[0].Index;
	}
	PastWho = Who;
	PastAbilities = Who < 0 ? TArray<RfPast>() : FGuild::History(Pull, Kind, Who);
}

void ALoungeHud::DrawHistory()
{
	Page();
	const float End = SX + SW, TeamX = PX + 414, Right = TeamX + 390, Width = End - Right;
	if (PastFights.IsEmpty())
	{
		Say(TEXT("Your next guild fight will appear here. The last 12 fights are saved."), PX, 206, 16, Grey);
		return;
	}
	Say(TEXT("Latest first    /    Last 12 fights"), PX, 196, 14, Grey);
	for (int32 i = 0; i < PastFights.Num(); ++i)
	{
		const RfPast& F = PastFights[i];
		const float Y = 246 + i * 64;
		const bool Hover = Spot(PX, Y, 380, 58, [this, i] { SelectPull(i, PastKind); });
		Slab(PX, Y, 380, 58, 7, i == PastPull ? ESlab::Chosen : ESlab::Dull, Hover ? Glint : Bronze);
		const FString Boss = FRules::Text(F.Name);
		Say(Boss, PX + 16, Y + 6, Fit(Boss, 14, 346), White);
		Say(F.Won ? TEXT("Victory") : TEXT("Wipe"), PX + 16, Y + 33, 12, F.Won ? Better : Worse);
		const int32 Sec = FMath::FloorToInt(F.Seconds);
		Say(FString::Printf(TEXT("%d:%02d"), Sec / 60, Sec % 60), PX + 362, Y + 33, 12, Grey, 1);
	}
	const TCHAR* Tabs[] = { TEXT("Damage"), TEXT("Healing"), TEXT("Taken"), TEXT("Dispels") };
	for (int32 i = 0; i < UE_ARRAY_COUNT(Tabs); i++)
	{
		const float X = TeamX + i * 172;
		const bool Hover = Spot(X, 184, 164, 44, [this, i] { SelectPull(PastPull, i); });
		Press(X, 184, 164, 44, Tabs[i], Hover, true, i == PastKind);
	}
	if (PastKind == 3) { DrawReview(PastReview, TeamX, 244, End - TeamX, PastPage); return; }
	const float Duration = FMath::Max(1.f, PastFights[PastPull].Seconds);
	const float Step = FMath::Min(62.f, 740.f / FMath::Max(1, PastTeam.Num()));
	float Total = 0;
	for (const RfPast& R : PastTeam) Total += R.Amount;
	Say(TEXT("Raider"), TeamX, 244, 13, Glint);
	Say(FString::Printf(TEXT("%.0f total"), Total), TeamX + 356, 244, 13, Glint, 1);
	for (int32 i = 0; i < PastTeam.Num(); i++)
	{
		const RfPast& R = PastTeam[i];
		const float Y = 278 + i * Step, H = Step - 5, Ratio = R.Amount / FMath::Max(1.f, PastTeam[0].Amount);
		const bool Hover = Spot(TeamX, Y, 356, H, [this, Index = R.Index] { SelectPull(PastPull, PastKind, Index); });
		const FLinearColor Tint = ClassColour(FRules::Text(R.Class));
		Slab(TeamX, Y, 356, H, 5, ESlab::Dull);
		Fill(TeamX + 4, Y + 3, 348 * Ratio, H - 6, Faded(Tint, .32f));
		if (Hover || R.Index == PastWho) Slab(TeamX, Y, 356, H, 5, ESlab::Rim, R.Index == PastWho ? Glint : Bronze);
		Say(FRules::Text(R.Name), TeamX + 14, Y + H / 2 - 11, 13, White);
		Say(FString::Printf(TEXT("%.0f   /   %.1f/s"), R.Amount, R.Amount / Duration), TeamX + 342, Y + H / 2 - 11, 12, White, 1);
	}
	const RfPast* Selected = PastTeam.FindByPredicate([this](const RfPast& R) { return R.Index == PastWho; });
	if (!Selected) return;
	Say(FRules::Text(Selected->Name) + TEXT("    /    Ability"), Right, 244, 13, Glint);
	const TCHAR* Columns[] = { TEXT("Hits"), TEXT("Crits"), TEXT("Largest"), TEXT("Total"), TEXT("Share") };
	for (int32 i = 0; i < 5; ++i) Say(Columns[i], End - 14 - (4 - i) * 100, 244, 12, Glint, 1);
	constexpr int32 Rows = 12;
	for (int32 i = 0; i < Rows && PastPage * Rows + i < PastAbilities.Num(); ++i)
	{
		const RfPast& A = PastAbilities[PastPage * Rows + i];
		const float Y = 278 + i * 56, Share = A.Amount / FMath::Max(1.f, Selected->Amount);
		Slab(Right, Y, Width, 50, 5, ESlab::Dull);
		Fill(Right + 4, Y + 45, (Width - 8) * Share, 3, Brass);
		const FString Name = FRules::Text(A.Name);
		Tile(Name, Right + 25, Y + 24, 34, Bronze, Shown, PastKind == 1 ? TEXT("role/1") : TEXT("role/2"));
		Say(Cut(Name, 13, Width - 540), Right + 54, Y + 13, 13, White);
		const float Values[] = { (float)A.Hits, (float)A.Crits, A.Largest, A.Amount, Share * 100 };
		for (int32 k = 0; k < 5; ++k)
			Say(k == 4 ? FString::Printf(TEXT("%.1f%%"), Values[k]) : FString::Printf(TEXT("%.0f"), Values[k]), End - 14 - (4 - k) * 100, Y + 13, 13, k == 3 ? Glint : White, 1);
		if (Over(Right, Y, Width, 50))
		{
			FString Detail = FString::Printf(TEXT("%.1f per second    /    %.1f per hit"), A.Amount / Duration, A.Amount / FMath::Max(A.Hits, 1));
			if (A.Casts) Detail += FString::Printf(TEXT("\n%d casts"), A.Casts);
			if (PastKind) Detail += FString::Printf(TEXT("\n%.0f %ls"), A.Wasted, PastKind == 1 ? TEXT("overhealing") : TEXT("avoidable"));
			Tip(Name, Detail, End - 340, Y + 54);
		}
	}
	if (!PastAbilities.Num()) Say(TEXT("No recorded hits"), Right, 286, 14, Grey);
	if (PastPage > 0) Press(Right, 964, 168, 44, TEXT("Previous"), Spot(Right, 964, 168, 44, [this] { --PastPage; }));
	if ((PastPage + 1) * Rows < PastAbilities.Num()) Press(End - 168, 964, 168, 44, TEXT("Next"), Spot(End - 168, 964, 168, 44, [this] { ++PastPage; }));
}
