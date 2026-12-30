#include "LoungeGame.h"

#include "Looks.h"
#include "LoungeParts.h"

using namespace Paints;
using namespace Lounge;

// ---- what the screens know ----

void ALoungeGame::Reread()
{
	bScreensDirty = true;
	Town = FGuild::Town();
	Manager = FGuild::Manager();
	ManagerTalents = FGuild::ManagerTalents();
	Loot.Read();
	Members = Loot.Members;
	Recruits = FGuild::Recruits();
	Shelf = FGuild::Shelf();
	Offers = FGuild::Offers();
	Leaders = FGuild::Leaders();
	Groups = FGuild::Groups();
	Quests = FGuild::Quests();
	Pool = FGuild::Pool();
	Rival = FGuild::Rival();
	Ladder = FGuild::Ladder();
	Rounds = FGuild::Rounds();
	News = FGuild::News();
	if (Ending.IsEmpty()) Ending = FGuild::Ending();
	Theirs = FGuild::RivalMembers();
	Studied = 0;
	Worn = Loot.Worn;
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
	return Ladder.FindByPredicate([&](const RfRung& One) { return One.Difficulty == In && FRules::Text(One.Boss) == Bosses()[Which].Id; });
}

FString ALoungeGame::Closed() const
{
	if (Bosses()[Boss].Size < 2) return FString();
	const RfRung* Rung = RungOf(Boss, Difficulty);
	if (Rung && Rung->Locked) return FRules::Text(Rung->Locked);
	const int32 Warning = Bosses()[Boss].Size > 5 ? Town.RaidWarning : Town.Warning;
	return Warning ? FRules::Text(Warning) : FString();
}

const RfMember* ALoungeGame::Who(EPlace What) const
{
	const int32 Index = (int32)What - (int32)EPlace::Raider, New = (int32)What - (int32)EPlace::Recruit;
	return Recruits.IsValidIndex(New) ? &Recruits[New] : Members.IsValidIndex(Index) ? &Members[Index] : nullptr;
}

// ---- the raiders ----

FString ALoungeHud::Named(int32 Member) const { return Game->Members.IsValidIndex(Member) ? FRules::Text(Game->Members[Member].Name) : FString(); }

void ALoungeHud::Reseat(int32 Which, bool bParty, int32 Instead)
{
	// raiders by their number, recruits from 100 on. On the page of the raid it is about that
	const int32 Page = Player->Page;
	auto Take = [Page](const FString& Whom, bool bComes, int32 Else = 0) { return Page ? FGuild::Assign(Whom, bComes ? Page : Else) : FGuild::PickForRaid(Whom, bComes); };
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
		// they change places, also with somebody from another party
		const int32 From = Game->Members[Which].Group, Back = Game->Members.IsValidIndex(Instead) ? Game->Members[Instead].Group : 0;
		// A refused swap must leave both line-ups intact.
		if (!Other.IsEmpty() && (Page == 1 || (Page && (From == 1 || Back == 1))) &&
			FMath::Min(2, Game->Members[Which].Role) != FMath::Min(2, Game->Members[Instead].Role)) return;
		if (!Other.IsEmpty() && !Take(Other, false)) return;
		if (!Take(Who, bParty, Back))
		{
			if (!Other.IsEmpty()) Take(Other, bParty, Back);
			Game->Changed();
			return;
		}
		if (!Other.IsEmpty()) Take(Other, !bParty, From);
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
}

TArray<int32> ALoungeHud::RosterOrder() const
{
	TArray<int32> Order;
	for (int32 i = 0; i < Game->Members.Num(); i++) Order.Add(i);
	auto Rank = [this](const RfMember& One) { return (Comes(One) ? 0 : 100) + (Player->Page ? One.Group * 10 : 0) + One.Role; };
	Order.StableSort([&](int32 A, int32 B) { return Rank(Game->Members[A]) < Rank(Game->Members[B]); });
	return Order;
}

void ALoungeHud::Turn(int32 By, bool bUnspent)
{
	Sacking = 0;
	const int32 Pick = (int32)Player->Opened;
	if (!bUnspent && Pick >= (int32)EPlace::Recruit && Game->Recruits.Num())
	{
		const int32 Base = (int32)EPlace::Recruit, Count = Game->Recruits.Num();
		Player->Opened = (EPlace)(Base + (Pick - Base + By + Count) % Count);
		return;
	}
	const TArray<int32> Order = RosterOrder();
	const int32 At = Player->Opened == EPlace::Roster ? 0 : Order.IndexOfByKey(Pick - (int32)EPlace::Raider);
	for (int32 n = 1; n <= Order.Num(); n++)
	{
		const int32 i = Order[(At + By * n + Order.Num()) % Order.Num()];
		if (bUnspent && !Game->Members[i].Undecided) continue;
		Player->Opened = (EPlace)((int32)EPlace::Raider + i);
		if (bUnspent) Player->bTraining = true;
		break;
	}
}

void ALoungeHud::Note(float X, float Y, float R)
{
	Shine(X, Y, 2.2f * R, Faded(Glint, 0.5f * Shown));
	Diamond(X, Y, R + 2, Faded(Night, Shown));
	Diamond(X, Y, R, Faded(Glint, Shown));
	Fill(X - R * 0.1f, Y - R * 0.55f, R * 0.2f, R * 0.65f, Faded(Night, Shown));
	Fill(X - R * 0.1f, Y + R * 0.28f, R * 0.2f, R * 0.22f, Faded(Night, Shown));
}

void ALoungeHud::Stars(int32 Tier, float X, float Y, float R)
{
	for (int32 n = 0; n <= FMath::Clamp(Tier, 0, 2); n++)
	{
		const float At = X + n * 2 * R;
		Symbol(TEXT("key/star"), At + 1, Y + 1.5f, 2.3f * R, Faded(Night, Shown));
		Symbol(TEXT("key/star"), At, Y, 2.3f * R, Faded(Tier == 2 ? Glint : Tier == 1 ? White : Brass, Shown));
	}
}

void ALoungeHud::DrawRaider(const RfMember* Who, EPlace What, float X, float Y, float Size, float Height)
{
	const float Tall = Height > 0 ? Height : Size;
	if (!Who) // a free place
	{
		Slab(X, Y, Size, Tall, 8, ESlab::Hollow, FLinearColor::Transparent, 0.7f * Shown);
		return;
	}
	const bool bOn = Player->Opened == What || (Player->Opened == EPlace::Roster && (int32)What == (int32)EPlace::Raider + FirstRaider);
	const bool bOver = Spot(X, Y, Size, Tall + 34, [this, What] { if (Player->Opened != What) Player->Open(What); Sacking = 0; });
	const bool bNew = (int32)What >= (int32)EPlace::Recruit;
	const FString Name = FRules::Text(Who->Name);
	Lift(X, Y, Size, Tall, TEXT("raider"), bNew ? 100 + (int32)What - (int32)EPlace::Recruit : (int32)What - (int32)EPlace::Raider, [this, Id = Who->Id, Class = ClassOf(*Who)](float MX, float MY) { Slab(MX - 58, MY - 58, 116, 116, 8, ESlab::Hollow, Glint); Painting(Id, Class, MX - 54, MY - 54, 108); });
	Slab(X, Y, Size, Tall, 8, ESlab::Dull, bOn ? Glint : bOver ? Brass : FLinearColor::Transparent, Shown);
	const float Light = Shown * (bOn || bOver ? 1 : 0.9f);
	if (!Illustration(Who->Id, X + 5, Y + 5, Size - 10, Tall - 10, Light))
		Painting(Who->Id, ClassOf(*Who), X + 5, Y + 5, Size - 10, Light);
	Fade(X + 5, Y + Tall - 105, Size - 10, 100, Faded(Night, 0.95f * Shown));
	const float Small = FMath::Clamp(Size / 178, 0.62f, 1.f); // of a big guild
	const int32 Letters = Size >= 150 ? 12 : 11;
	const bool bNarrow = Small < 0.8f; // then the name has a line of its own
	Crest(TEXT("class/") + ClassOf(*Who), X + 24 * Small, Y + Tall - (bNarrow ? 38 : 24 * Small), 18 * Small, false, Shown);
	const float Aside = bNarrow ? 7 : 46 * Small;
	const int32 Fits = Fit(Name, bNarrow ? 11 : Tall > Size ? 16 : 13, Size - Aside - (bNarrow ? 4 : 6));
	Say(Name, X + Aside, Y + Tall - (bNarrow ? 15 : 24 * Small) - Fits * 0.95f, Fits, Faded(White, Shown));
	Fill(X, Y + Tall + 6, Size * FMath::Clamp(Who->Mood, 0.f, 1.f), 3, Faded(MoodColour(Who->Mood), Shown));
	Say(FString::Printf(TEXT("%ls %d"), Size < 150 ? TEXT("Lv") : TEXT("Level"), Who->Level), X, Y + Tall + 14, Letters, Faded(White, Shown), 0, false);
	if (bNew) Coins(Who->Fee, X + Size, Y + Tall + 14, Letters, Faded(Who->Fee > Game->Town.Gold ? Worse : Glint, Shown), 1);
	else if (Who->GearTenths) Say(FString::Printf(TEXT("%ls%.1f"), Size >= 128 ? TEXT("Gear ") : TEXT(""), Who->GearTenths / 10.f), X + Size, Y + Tall + 14, Letters, Faded(Brass, Shown), 1);
	Fill(X + 5, Y + 5, (25 + 18 * FMath::Clamp(Who->Tier, 0, 2)) * Small, 24 * Small, Faded(Night, 0.8f * Shown));
	Stars(Who->Tier, X + 5 + 12 * Small, Y + 5 + 12 * Small, 9 * Small);
	if (Over(X, Y, Size * 0.52f, 35 * Small))
		Tip(TEXT("Star rating"), TEXT("A snapshot of current habits. Rotation and footwork count most. Stars affect hiring fees and how long a recruit waits. They give no extra XP."), X, Y + 40);
	if (!bNarrow)
	{
		const TCHAR* JobName = Who->Role == 0 ? TEXT("Tank") : Who->Role == 1 ? TEXT("Healer") : Who->Role == 2 ? TEXT("Melee") : TEXT("Ranged");
		if (Tall > Size) Say(JobName, X + Aside, Y + Tall - 63, 12, Faded(Glint, Shown));
		else Say(JobName, X + Size - 10, Y + Tall - 57, 11, Faded(White, Shown), 1);
	}
	if (Who->Own) Crown(X + 19 * Small, Y + 43 * Small, 13 * Small);
	if (!bNew && TalentsOf(*Who)) Note(X + Size - 17 * Small, Y + 17 * Small, 16 * Small);
	else if (Who->Undecided && !bNew) { const float In = 16 * Small; Shine(X + Size - In, Y + In, 26 * Small, Faded(Glint, 0.5f * Shown)); Diamond(X + Size - In, Y + In, 12 * Small, Faded(Night, Shown)); Diamond(X + Size - In, Y + In, 9 * Small, Faded(Glint, Shown)); }
}

void ALoungeHud::DrawRoster()
{
	Page();
	const RfTown& Town = Game->Town;
	if (Player->Page > FMath::Max(1, Town.Groups) || (!Player->Page && !Town.RaidSize)) Player->Page = 1;
	const int32 Page = Player->Page;
	const bool bRaid = !Page, bMany = Town.Groups > 1;
	int32 In1 = 0;
	for (const RfMember& One : Game->Members) In1 += Comes(One);
	const int32 Places = bRaid ? Town.RaidSize : Town.PartySize;
	const RfGroup* Group = Game->Groups.FindByPredicate([Page](const RfGroup& One) { return One.Number == Page; });
	const int32 Warning = bRaid ? Town.RaidWarning : Group ? Group->Warning : 0;
	const float Orders = bMany ? Warning ? 94 : 68 : !bRaid ? Warning ? 64 : 34 : 0; // the row that says where they go
	const int32 Own = Town.CanMakeOwn ? 1 : 0; // the player's own raider always has a place
	const int32 Seats = FMath::Max(Town.MostRaiders - Places, Town.Raiders - In1) + Own;
	// as large as the whole guild still fits
	constexpr float Gap = 16, Top = 118, End = 1038, Heading = 52, Under = 34;
	const int32 New = FMath::Max(1, Game->Recruits.Num());
	int32 Columns = 5, Rows = 0;
	float Size = 0;
	for (;; Columns++)
	{
		Size = FMath::Min(178.f, (LW - (Columns - 1) * Gap) / Columns);
		Rows = FMath::DivideAndRoundUp(Places, Columns) + FMath::DivideAndRoundUp(FMath::Max(1, Seats), Columns) + FMath::DivideAndRoundUp(New, Columns);
		if (Columns >= 12 || 3 * Heading + Rows * (Size + Under) + (Rows - 3) * 8 + Orders <= End - Top) break;
	}
	const bool bLineup = !bRaid && !bMany && Places == 5 && Seats <= 7 && New <= 5 && LW >= 800;
	if (bLineup)
	{
		Columns = 5;
		Size = FMath::Min(178.f, (LW - 4 * Gap) / 5);
	}
	const float Bench = bLineup && Seats > Columns ? (LW + Gap) / Seats - Gap : Size;
	const float Step = Size + Gap, Down = Size + Under + 8, Spare = FMath::Min(38.f, (End - Top - Orders - 3 * Heading - Rows * Down + 24) / 2);
	float LowTop = Top + Heading + Orders + FMath::DivideAndRoundUp(Places, Columns) * Down + Spare, NewTop = LowTop + Heading + FMath::DivideAndRoundUp(FMath::Max(1, Seats), Columns) * Down + Spare;

	float PartyHeight = Size;
	if (bLineup)
	{
		NewTop = End - Heading - Size - Under;
		LowTop = NewTop - Heading - Bench - Under - 28;
		PartyHeight = LowTop - Top - Orders - Heading - Under - 28;
	}

	// ---- who fights ----
	if (!Town.RaidSize) Section(TEXT("Party"), PX, Top, LW);
	else
	{
		Section(FString(), PX, Top, LW);
		float X = PX;
		for (int32 i = 1; i <= Town.Groups + 1; i++)
		{
			const int32 To = i > Town.Groups ? 0 : i;
			const FString Name = !To ? FString(TEXT("Raid")) : bMany ? FString::Printf(TEXT("Group %d"), i) : FString(TEXT("Party"));
			const float W = HeadWide(Name, 24);
			const bool bOn = Page == To, bOver = Spot(X - 8, Top - 12, W + 16, 46, [this, To] { Player->Page = To; Sacking = 0; });
			Head(Name, X, Top, 24, Faded(bOn || bOver ? FLinearColor::White : Grey, Shown * (bOn || bOver ? 1 : 0.7f)));
			if (bOn) Fill(X, Top + 33, W, 3, Faded(Brass, Shown));
			const bool bUnready = bMany && (To ? Game->Groups.IsValidIndex(i - 1) && Game->Groups[i - 1].Warning : Town.RaidWarning);
			if (bUnready) Diamond(X + W + 11, Top + 9, 5, Faded(Worse, Shown));
			X += W + (bUnready ? 44 : 34);
		}
	}
	const FString Many = FString::Printf(TEXT("%d / %d"), In1, Places);
	Head(Many, PX + LW, Top, 22, Faded(In1 < Places ? Worse : Grey, Shown), 1, false);
	if (bMany)
	{
		DrawOrders(Page, Top + Heading);
		if (bRaid) // twenty faces are too many to count
			for (int32 Job = 0; Job < 4; Job++)
			{
				int32 Have = 0;
				for (const RfMember& One : Game->Members) Have += Comes(One) && One.Role == Job;
				Symbol(FString::Printf(TEXT("role/%d"), Job), PX + 13 + Job * 80, Top + Heading + 24, 24, Faded(Have ? White : Worse, Shown));
				Say(FString::FromInt(Have), PX + 34 + Job * 80, Top + Heading + 12, 15, Faded(Have ? White : Worse, Shown));
			}
		if (Warning) Say(FRules::Text(Warning), PX, Top + Heading + 54, 13, Faded(Worse, Shown));
	}
	else if (!bRaid)
	{
		Say(TEXT("1 tank, 1 healer, 3 damage"), PX, Top + Heading + 8, 14, Faded(Grey, Shown));
		if (Warning) Say(FRules::Text(Warning), PX + 250, Top + Heading + 8, 13, Faded(Worse, Shown));
	}
	Section(bRaid ? TEXT("Not on raids") : bMany ? TEXT("Everybody else") : TEXT("Bench"), PX, LowTop, LW);
	const FString All = FString::Printf(TEXT("%d / %d"), Town.Raiders, Town.MostRaiders);
	Head(All, PX + LW, LowTop, 22, Faded(Grey, Shown), 1, false);
	{
		constexpr float W = 150;
		float X = PX + LW - HeadWide(All, 22, false) - W - 18;
		if (bMany)
		{
			const bool bAll = Spot(X, LowTop - 10, W, 34, [this] { if (FGuild::Fill(0)) Game->Changed(); });
			Press(X, LowTop - 10, W, 34, TEXT("Fill all groups"), bAll);
			X -= W + 10;
		}
		if (Town.Raiders > Town.PartySize)
		{
			const bool bBest = Spot(X, LowTop - 10, W, 34, [this, Page] { if (Page ? FGuild::Fill(Page) : FGuild::FillRaid()) Game->Changed(); });
			Press(X, LowTop - 10, W, 34, bRaid ? TEXT("Best raid") : TEXT("Best five"), bBest);
		}
	}

	int32 Count[2] = {};
	auto Seat = [&](bool bIn, int32 At)
	{
		if (bLineup && !bIn) return FVector2D(PX + At * (Bench + Gap), LowTop + Heading);
		return FVector2D(PX + At % Columns * Step, (bIn ? Top + Orders : LowTop) + Heading + At / Columns * Down);
	};
	const TArray<int32> Order = RosterOrder();
	FirstRaider = Order.IsEmpty() ? INDEX_NONE : Order[0];
	int32 Training = 0;
	for (const RfMember& One : Game->Members) Training += One.Undecided > 0;
	if (Training)
	{
		const float X = PX + LW - 312, Y = Top - 11;
		const bool bOver = Spot(X, Y, 204, 38, [this] { Turn(1, true); });
		Slab(X, Y, 204, 38, 6, ESlab::Button, bOver ? Glint : Brass, Shown);
		KeyBox(X + 10, Y + 6, TEXT("T"), Faded(White, Shown));
		Say(FString::Printf(TEXT("Train next  (%d)"), Training), X + 51, Y + 9, 13, Faded(Glint, Shown));
	}
	for (const int32 i : Order)
	{
		const RfMember& One = Game->Members[i];
		const bool bIn = Comes(One);
		const FVector2D At = Seat(bIn, Count[bIn]++);
		DrawRaider(&One, (EPlace)((int32)EPlace::Raider + i), At.X, At.Y, bIn ? Size : Bench, bIn ? PartyHeight : Bench);
		if (bMany && !bRaid && !bIn && One.Group) // in another party
		{
			Fill(At.X + 5, At.Y + 5, Size - 10, Size - 10, Faded(Night, 0.45f * Shown));
			Head(FString::FromInt(One.Group), At.X + Size / 2, At.Y + Size / 2 - 24, 34, Faded(White, 0.9f * Shown), 0.5f, false);
		}
		if (Load.Which < 100 && Game->Members.IsValidIndex(Load.Which) && Comes(Game->Members[Load.Which]) != bIn) Land(At.X, At.Y, bIn ? Size : Bench, bIn ? PartyHeight : Bench, TEXT("raider"), [this, i, bIn](int32 Which) { Reseat(Which, bIn, i); });
	}
	if (Own)
	{
		const FVector2D At = Seat(false, Count[0]++);
		const bool bOver = Spot(At.X, At.Y, Bench, Bench + Under, [this] { Player->Open(EPlace::Own); });
		Slab(At.X, At.Y, Bench, Bench, 8, ESlab::Hollow, bOver ? Glint : Brass, Shown);
		Shine(At.X + Bench / 2, At.Y + Bench * 0.45f, Bench * 0.5f, Faded(Brass, (bOver ? 0.35f : 0.2f) * Shown));
		Symbol(TEXT("key/own"), At.X + Bench / 2, At.Y + Bench * 0.45f, Bench * 0.42f, Faded(bOver ? Glint : Brass, Shown));
		Say(TEXT("Your own"), At.X + Bench / 2, At.Y + Bench - 32, Fit(TEXT("Your own"), 13, Bench - 12), Faded(bOver ? FLinearColor::White : White, Shown), 0.5f);
	}
	for (int32 Side = 0; Side < 2; Side++)
		for (const int32 Most = Side ? Places : FMath::Min(Seats, Town.MostRaiders + Own - In1); Count[Side] < Most; Count[Side]++)
		{
			const FVector2D At = Seat(Side == 1, Count[Side]);
			DrawRaider(nullptr, EPlace::Nothing, At.X, At.Y, Side ? Size : Bench, Side ? PartyHeight : Bench);
			Land(At.X, At.Y, Side ? Size : Bench, Side ? PartyHeight : Bench, TEXT("raider"), [this, Side](int32 Which) { Reseat(Which, Side == 1); });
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
		Slab(X, Y, W, 36, 6, bOn ? ESlab::Chosen : ESlab::Dull, bOver && !bOn ? Brass : FLinearColor::Transparent, Shown);
		Symbol(FString::Printf(TEXT("role/%d"), Job), X + W / 2, Y + 18, 22, Faded(bOn ? Glint : bOver ? FLinearColor::White : Grey, Shown));
		if (bOver) Tip(Roles[Job], FString::Printf(TEXT("%d without a guild. %ls"), Free[Job], bOn ? TEXT("You ask for them.") : TEXT("Ask for them: three of the next five.")), X - 300, Y - 120);
	}
	for (int32 i = 0; i < Game->Recruits.Num(); i++) DrawRaider(&Game->Recruits[i], (EPlace)((int32)EPlace::Recruit + i), PX + i % Columns * Step, NewTop + Heading + i / Columns * Down, Size);
	const RfMember* Who = Player->Opened == EPlace::Roster && Order.Num() ? &Game->Members[FirstRaider] : Game->Who(Player->Opened);
	if (Who) DrawSheet(*Who, (int32)Player->Opened >= (int32)EPlace::Recruit);
}

void ALoungeHud::DrawOrders(int32 Page, float Y)
{
	constexpr float H = 48;
	const RfGroup* Group = Game->Groups.FindByPredicate([Page](const RfGroup& One) { return One.Number == Page; });
	if (Page > 1 && Group) // the player's own party goes where the war table says
	{
		const FString Goes = Group->Chosen ? FRules::Text(Group->Boss) : FString();
		float X = PX;
		{
			const bool bOver = Spot(X, Y, H, H, [this, Page] { if (FGuild::Send(Page, FString())) Game->Reread(); });
			Slab(X, Y, H, H, 8, Group->Chosen ? ESlab::Dull : ESlab::Chosen, bOver && Group->Chosen ? Brass : FLinearColor::Transparent, Shown);
			Symbol(TEXT("key/swap"), X + H / 2, Y + H / 2, 26, Faded(Group->Chosen ? Grey : Glint, Shown));
			if (bOver) Tip(TEXT("They choose"), TEXT("A boss the guild has beaten before, at their level."), X, Y + H + 10);
			X += H + 14;
		}
		for (const RfRung& Rung : Game->Ladder)
		{
			if (Rung.IsRaid || Rung.Difficulty || Rung.Locked) continue;
			const FString Id = FRules::Text(Rung.Boss);
			const int32 Which = Game->PlaceOnTable(Id);
			if (Which == INDEX_NONE) continue;
			const bool bOn = Id == Goes, bNow = Rung.Boss == Group->Boss, bOver = Spot(X, Y, 44, H, [this, Page, Id] { if (FGuild::Send(Page, Id)) Game->Reread(); });
			Meet(-1000 - Which, CastFor(Id, RoleBoss, 0), nullptr, true);
			const float Was = Shown;
			if (!bOn && !bNow && !bOver) Shown *= 0.5f;
			Medal(-1000 - Which, Id, X + 22, Y + H / 2, bOn ? 23 : 19, bOn);
			Shown = Was;
			if (bNow && !bOn) Diamond(X + 22, Y + H + 3, 4, Faded(Glint, Shown)); // their own choice
			if (bOver) Tip(FRules::Text(Rung.Name), FString::Printf(TEXT("Level %d"), Rung.Stage), X, Y + H + 10);
			X += 46;
		}
	}
	// ---- who leads them. The one of the first party also leads the raid ----
	const int32 Leads = FMath::Max(1, Page);
	float X = PX + LW;
	for (int32 i = Game->Leaders.Num() - 1; i >= 0; i--)
	{
		const RfLeader& Who = Game->Leaders[i];
		if (!Who.Hired) continue;
		const FString Name = FRules::Text(Who.Name);
		const bool bOn = Who.Group == Leads, bElse = Who.Group && !bOn;
		const float W = Wide(Name, 13) + (bElse ? 46 : 28);
		X -= W;
		const bool bOver = Spot(X, Y + 5, W, H - 10, [this, bOn, Leads, Id = FRules::Text(Who.Id)] { if (FGuild::LeadGroup(Id, bOn ? 0 : Leads)) Game->Reread(); });
		Slab(X, Y + 5, W, H - 10, 7, bOn ? ESlab::Chosen : ESlab::Dull, bOver && !bOn ? Brass : FLinearColor::Transparent, Shown);
		Say(Name, X + 14, Y + 13, 13, Faded(bOn ? FLinearColor::White : bElse ? Grey : White, Shown));
		if (bElse) Say(FString::FromInt(Who.Group), X + W - 12, Y + 13, 13, Faded(Brass, Shown), 1);
		X -= 8;
	}
	Symbol(TEXT("key/leader"), X - 14, Y + H / 2, 28, Faded(Brass, Shown));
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
	const FString Title = Class + (Who.Role == 0 ? TEXT("   Tank") : Who.Role == 1 ? TEXT("   Healer") : Who.Role == 2 ? TEXT("   Melee") : TEXT("   Ranged"));
	Say(Title, Text + 1, 200, 14, Faded(Of, Shown), 0, false);
	Say(FRules::Text(Who.Temper), Text + 16 + Wide(Title, 14), 200, 14, Faded(Grey, Shown), 0, false);
	Stars(Who.Tier, Text + HeadWide(Name, 38, false) + 26, 180, 13);
	if (Who.Own) Crown(Text + HeadWide(Name, 38, false) + 26 + (FMath::Clamp(Who.Tier, 0, 2) + 1) * 26 + 6, 180, 17);
	if (!bRecruit)
	{
		float Right = In + Room;
		const TPair<int32, const TCHAR*> Counts[] = { { Who.Deaths, TEXT("key/dead") }, { Who.Kills, TEXT("role/2") } };
		for (const auto& One : Counts)
		{
			const FString Text1 = FString::FromInt(One.Key);
			Say(Text1, Right, 156, 13, Faded(White, Shown), 1);
			Right -= Wide(Text1, 13) + 17;
			Symbol(One.Value, Right, 168, 20, Faded(Grey, Shown));
			Right -= 28;
		}
	}
	Say(FString::Printf(TEXT("Level %d"), Who.Level), Text, 238, 14, Faded(White, Shown));
	const FString Progress = Who.XpNeeded ? FString::Printf(TEXT("%d / %d XP"), Who.Xp, Who.XpNeeded) : FString(TEXT("Max level"));
	Say(FString::Printf(TEXT("Gear %.1f     %ls"), Who.GearTenths / 10.f, *Progress), In + Room, 240, 12, Faded(Grey, Shown), 1, false);
	Thin(Text, 268, Room - 176, Who.XpNeeded ? (float)Who.Xp / Who.XpNeeded : 1, Faded(Brass, Shown), 0, 6);

	if (Who.Trait)
	{
		const FString Trait = FRules::Text(Who.Trait);
		Tile(Trait, Text + 12, 292, 24, Bronze, Shown);
		Say(Trait, Text + 32, 281, 13, Faded(Glint, Shown));
		const float Long = Wide(Trait, 13) + 46;
		const FString Means = FRules::Text(Who.TraitText);
		const int32 Letters = FMath::Max(11, Fit(Means, 12, Room - 176 - Long));
		Say(Cut(Means, Letters, Room - 176 - Long), Text + Long, 282, Letters, Faded(Grey, Shown), 0, false);
		if (Over(Text, 278, Room - 176, 28)) Tip(Trait, Means, Text, 312);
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
	KeyBox(In + Room - 40, 320, TEXT("Tab"), Faded(White, Shown));
	if (Player->bTraining) DrawTraining(Who, bRecruit, In, Room);
	else DrawCharacter(Who, bRecruit, In, Room);

	constexpr float Y = 958, H = 60, Aside = 190;
	const RfTown& Town = Game->Town;
	if (bRecruit)
	{
		// Older applicants with no timer also leave on the next win.
		const int32 Wins = FMath::Max(1, Who.Stays);
		const FString Until = FString::Printf(TEXT("Rotates out after %d %ls"), Wins, Wins == 1 ? TEXT("win") : TEXT("wins"));
		constexpr float Offset = 260;
		Slab(In, Y, Offset - 16, H, 8, ESlab::Dull, Bronze, Shown);
		Say(Until, In + 122, Y + 18, Fit(Until, 13, 226), Faded(Glint, Shown), .5f);
		const bool bCan = Who.Fee <= Town.Gold && Town.Raiders < Town.MostRaiders;
		const bool bOver = Spot(In + Offset, Y, Room - Offset, H, [this, Id]
		{
			if (!FGuild::Hire(Id)) return;
			Game->Changed();
			for (int32 i = 0; i < Game->Members.Num(); i++) if (FRules::Text(Game->Members[i].Id) == Id) Player->Opened = (EPlace)((int32)EPlace::Raider + i);
		});
		Priced(In + Offset, Y, Room - Offset, H, Town.Raiders < Town.MostRaiders ? TEXT("Hire") : TEXT("No room left"), Town.Raiders < Town.MostRaiders ? Who.Fee : 0, bOver, bCan, true);
		return;
	}
	const int32 Page = Player->Page;
	int32 In1 = 0;
	for (const RfMember& One : Game->Members) In1 += Comes(One);
	const bool bRaid = !Page, bMany = Town.Groups > 1, bCome = !Comes(Who), bFire = Town.Raiders > Town.PartySize && !Who.Own;
	int32 SameRole = 0;
	for (const RfMember& One : Game->Members) SameRole += Comes(One) && (One.Role == Who.Role || (One.Role >= 2 && Who.Role >= 2));
	const int32 RoleLimit = Who.Role < 2 ? 1 : 3;
	const bool bCan = !bCome || (In1 < (bRaid ? Town.RaidSize : Town.PartySize) && (bRaid || SameRole < RoleLimit));
	const float W = bFire ? Room - Aside - 16 : Room;
	// with no place left, they take that of whoever does the same and is worst off
	int32 Instead = INDEX_NONE;
	if (!bCan)
		for (int32 i = 0; i < Game->Members.Num(); i++)
		{
			const RfMember& One = Game->Members[i];
			if (!Comes(One) || One.Own || (One.Role != Who.Role && (One.Role < 2 || Who.Role < 2))) continue;
			if (Instead == INDEX_NONE || One.Power < Game->Members[Instead].Power) Instead = i;
		}
	const bool bAny = bCan || Instead != INDEX_NONE;
	const bool bOver = Spot(In, Y, W, H, [this, Id, Number = Who.Id, bCome, bCan, Instead, Page]
	{
		if (bCan) { if (Page ? FGuild::Assign(Id, bCome ? Page : 0) : FGuild::PickForRaid(Id, bCome)) Game->Changed(); return; }
		if (Instead == INDEX_NONE) return;
		Reseat(Game->Members.IndexOfByPredicate([Number](const RfMember& One) { return One.Id == Number; }), true, Instead);
		const int32 Now = Game->Members.IndexOfByPredicate([Number](const RfMember& One) { return One.Id == Number; });
		if (Now != INDEX_NONE) Player->Opened = (EPlace)((int32)EPlace::Raider + Now);
	});
	const FString Into = bMany ? FString::Printf(TEXT("Into group %d"), Page) : FString(TEXT("Into the party"));
	const FString Full = Instead != INDEX_NONE ? FString::Printf(TEXT("Swap with %ls"), *Named(Instead)) : FString(bRaid ? TEXT("The raid is full") : bMany ? TEXT("The group is full") : TEXT("The party is full"));
	Press(In, Y, W, H, !bCome ? FString(bRaid ? TEXT("Stays at home") : TEXT("To the bench")) : bCan ? bRaid ? FString(TEXT("Along on raids")) : Into : Full, bOver && bAny, bAny);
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
	if (bSure) Slab(In + Room - Aside, Y, Aside, H, 8, ESlab::Rim, Worse, Shown);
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
		Slab(X, Y, Size, Size, 7, ESlab::Hollow, Has ? QualityColour(Has->Quality) : FLinearColor::Transparent, Shown);
		if (Has) Treasure(*Has, X + 4, Y + 4, Size - 8, Size - 8, Size * 0.82f);
		else Symbol(FString::Printf(TEXT("slot/%d"), Slot), X + Size / 2, Y + Size / 2, Size * 0.5f, Faded(White, 0.12f * Shown));
		if (Has) ItemStats(*Has, X + Size / 2, Y + Size + 10);
		if (Has && Over(X, Y, Size, Size)) ItemTip(*Has, X + Size / 2 - 170, Y + Size + 40);
	}

	// ---- what they are, and how they play. What it means shows under the mouse ----
	const float Half = Room / 2 - 20;
	Section(TEXT("Stats"), In, 548, Half);
	if (Who.Pairs) Say(FRules::Text(Who.Pairs), In, 908, 12, Faded(Glint, Shown));
	Section(TEXT("Habits"), In + Room - Half, 548, Half);
	int32 Rows[2] = {}, Lines = 0;
	for (const RfStat& Stat : Game->Stats) Lines += Stat.Habit ? 1 : 0;
	const float Down = FMath::Min(67.f, 346.f / FMath::Max(1, Lines));
	for (const RfStat& Stat : Game->Stats)
	{
		const FString Key = FRules::Text(Stat.Id);
		const int32 Side = Stat.Habit ? 1 : 0;
		const float X = Side ? In + Room - Half : In, Y = 604 + Rows[Side]++ * Down;
		const FString Drawn = Side ? (Key == TEXT("mood") ? FString(TEXT("habit/mood")) : TEXT("trait/") + Key) : Key == TEXT("crit") || Key == TEXT("stamina") || Key == TEXT("haste") || Key == TEXT("spirit") ? TEXT("stat/") + Key : FString::Printf(TEXT("stat/main/%d"), Who.Main);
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
	const bool bAny = Do && Game->Stats.ContainsByPredicate([](const RfStat& One) { return One.Habit && One.DrillPrice > 0; });
	const float End = Stat.Habit && bAny ? X + W - Buy - 14 : X + W; // the numbers stay in one line
	Tile(Drawn, X + 15, Y + 14, 30, Bronze, Shown);
	Say(Name, X + 42, Y + 2, 14, Faded(White, Shown), 0, false);
	Say(Value, End, Y + 2, 14, Faded(FLinearColor::White, Shown), 1);
	if (Part >= 0) Thin(X, Y + 36, W, Part, Faded(Bar, Shown));
	else Fill(X, Y + 37, W, 1, Faded(Hair, 0.5f * Shown));
	const bool bBuys = bDrill && Over(X + W - Buy, Y - 3, Buy, 32);
	if (bDrill)
	{
		if (bCan) Spot(X + W - Buy, Y - 3, Buy, 32, Do);
		Slab(X + W - Buy, Y - 3, Buy, 32, 5, bCan ? ESlab::Button : ESlab::Dull, bBuys && bCan ? Glint : FLinearColor::Transparent, Shown);
		Coins(Stat.DrillPrice, X + W - Buy / 2, Y + 3, 11, Faded(Glint, Shown * (bCan ? 1 : 0.4f)), 0.5f);
	}
	if (bBuys || Over(X, Y - 6, W, 50))
	{
		FString Description = FRules::Text(Stat.Means) + TEXT("\nNow  ") + FRules::Text(Stat.Now);
		if (bDrill) Description += TEXT("\n") + FRules::Text(Stat.AfterDrill);
		Tip(Name, Description, X + W - 340, Y + 44);
	}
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

void ALoungeHud::DrawTalents(float X, float Y, float W, float H, TFunction<void(const FString&)> Do, float TipX)
{
	TMap<int32, int32> Count;
	for (const RfPick& Pick : Game->Talents) Count.FindOrAdd(Pick.Row)++;
	TArray<FTwig> Twigs;
	for (const RfPick& Pick : Game->Talents)
	{
		FString Description = FRules::Text(Pick.Text);
		if (Count[Pick.Row] > 1)
		{
			for (const RfPick& Other : Game->Talents)
			{
				if (Other.Row != Pick.Row || Other.Id == Pick.Id) continue;
				Description += TEXT("\n\n") + FRules::Text(Other.Name) + (Other.Chosen ? TEXT(" (equipped)  ") : TEXT("  ")) + FRules::Text(Other.Text);
			}
		}
		FTwig& One = Twigs.Add_GetRef({ FRules::Text(Pick.Name), Description, Pick.Row, Pick.Chosen != 0, Pick.Open != 0, Pick.OpensAt, nullptr });
		if (Do && Count[Pick.Row] > 1) One.Do = [Do, Key = FRules::Text(Pick.Id)] { Do(Key); }; // one by itself is learned without asking
	}
	const bool bWaits = Do && Game->Talents.ContainsByPredicate([&](const RfPick& One) { return One.Open && Count[One.Row] > 1 && !Game->Talents.ContainsByPredicate([&](const RfPick& Other) { return Other.Row == One.Row && Other.Chosen; }); });
	if (bWaits) Say(TEXT("Choose one per row"), X + W, Y - 50, 14, Faded(Glint, Shown), 1);
	Tree(Twigs, X, Y, W, H, TipX ? TipX : X);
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
	Section(TEXT("Quartermaster"), PX, 118, LW);
	constexpr float Gap = 18;
	const float W = (LW - 2 * Gap) / 3, High = CardHigh(W), Under = 170 + High + 92;
	for (int32 i = 0; i < Shelf.Num(); i++)
	{
		const float X = PX + i * (W + Gap), Y = 170;
		const bool bOver = Spot(X, Y, W, High + 42, [this, i] { Game->Look(i); });
		ItemCard(Shelf[i], X, Y, W, High, i == Game->Wanted);
		Lift(X, Y, W, High, TEXT("ware"), i, [this, Of = Shelf[i]](float MX, float MY) { DrawPiece(Of, MX, MY); });
		if (bOver && i != Game->Wanted) Slab(X, Y, W, High, 12, ESlab::Rim, Glint, Shown);
		Price(Shelf[i].Price, false, X, Y, W, High);
	}
	if (Shelf.IsEmpty()) Say(TEXT("Sold out"), PX + LW / 2, 320, 16, Faded(Grey, Shown), 0.5f);
	Section(TEXT("Supplies"), PX, Under, LW);
	const float Small = (LW - (Offers.Num() - 1) * Gap) / FMath::Max(1, Offers.Num());
	for (int32 i = 0; i < Offers.Num(); i++)
	{
		const RfOffer& Offer = Offers[i];
		const int32 Place = Shelf.Num() + i;
		const float X = PX + i * (Small + Gap), Y = Under + 52, Tall = 250;
		const bool bOver = Spot(X, Y, Small, Tall + 42, [this, Place] { Game->Look(Place); }), bOn = Place == Game->Wanted;
		const FString Name = FRules::Text(Offer.Name);
		Slab(X, Y, Small, Tall, 12, bOn ? ESlab::Chosen : ESlab::Dull, bOn ? Glint : bOver ? Brass : FLinearColor::Transparent, Shown);
		Slab(X + 9, Y + 9, Small - 18, Tall - 60, 5, ESlab::Hollow, FLinearColor::Transparent, Shown);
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
	const int32 Costs = Item ? Item->Price : Offer->Price;
	if (Item) // straight to somebody
	{
		DrawGains(*Item, Game->Loot, Game->Wanting, Game->Buyer, In, 158, Room, 740, [this](int32 To) { Game->Buyer = To; }, TEXT("ware"), [this](int32 To, int32 Which) { if (Game->Wanted != Which) Game->Look(Which); Game->Buyer = To; });
		const bool bFor = Game->Members.IsValidIndex(Game->Buyer), bPays = bFor && Costs <= Purse;
		const bool bOver = Spot(In, 918, Room, 76, [this, Id, bPays] { if (bPays && FGuild::BuyFor(Id, FRules::Text(Game->Members[Game->Buyer].Id))) { Game->Buyer = INDEX_NONE; Game->Reread(); } });
		Priced(In, 918, Room, 76, bFor ? TEXT("Buy for ") + Named(Game->Buyer) : FString(TEXT("For whom?")), Costs, bOver && bPays, bPays, true);
		return;
	}
	const float Big = 300;
	Slab(Middle - Big / 2, 160, Big, Big, 14, ESlab::Hollow, Brass, Shown);
	if (!Picture(TEXT("Items/") + Filed(Name), Middle - Big / 2 + 5, 165, Big - 10, Big - 10, Shown)) { Mist(Middle - Big / 2 + 5, 165, Big - 10, Big - 10, Brass, Shown * 0.8f); Relic(TEXT("offer/") + Id, Middle, 160 + Big / 2, Big * 0.8f, Shown); }
	const float Long = HeadWide(Name, 32), Size = Long > Room ? 32 * Room / Long : 32;
	Head(Name, Middle, 500, Size, Faded(FLinearColor::White, Shown), 0.5f);
	const FString Text = FRules::Text(Offer->Text);
	if (Wide(Text, 14) < Room) Say(Text, Middle, 548, 14, Faded(White, Shown), 0.5f, false);
	else Tell(Text, In, 548, Room, 14, Faded(White, Shown));
	const bool bBought = Offer->Bought != 0, bCan = !bBought && Costs <= Purse;
	const bool bOver = Spot(In, 918, Room, 76, [this, Id] { if (FGuild::Buy(Id)) Game->Reread(); });
	Priced(In, 918, Room, 76, bBought ? TEXT("Packed") : TEXT("Buy"), bBought ? 0 : Costs, bOver && bCan, bCan, true);
}

// ---- the board ----

void ALoungeHud::QuestArt(const FString& Name, float X, float Y, float W, float H)
{
	const FString Drawn = Name.StartsWith(TEXT("A song")) ? FString(TEXT("quest/a_song")) : TEXT("quest/") + Filed(Name);
	// Keep each objective recognisable when the boss or reward changes.
	static const TMap<FString, int32> Papers = {
		{TEXT("quest/clean_boots"), 1}, {TEXT("quest/before_the_bell_rings"), 3},
		{TEXT("quest/everybody_comes_home"), 2}, {TEXT("quest/a_song"), 3},
		{TEXT("quest/command_wants_a_report"), 2}, {TEXT("quest/command_wants_results"), 1},
		{TEXT("quest/silence,_please"), 4}
	};
	if (!Picture(Drawn.Replace(TEXT("quest/"), TEXT("Quests/")), X, Y, W, H, Shown, false, Papers.FindRef(Drawn)))
	{
		Mist(X, Y, W, H, Hex(TEXT("a5763a")), Shown);
		Relic(Drawn, X + W / 2, Y + H / 2, H * .77f, Shown, TEXT("quest/bring_back_news"));
	}
}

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
		Slab(X, Y, W, H, 20, ESlab::Dull, FLinearColor::Transparent, Shown);
		Slab(X + 26, Y + 26, W - 52, 306, 10, ESlab::Hollow, FLinearColor::Transparent, Shown);
		QuestArt(Name, X + 30, Y + 30, W - 60, 298);
		const float Long = HeadWide(Name, 28), Size = Long > W - 50 ? 28 * (W - 50) / Long : 28;
		Head(Name, Middle, Y + 366, Size, Faded(FLinearColor::White, Shown), 0.5f);
		const FString Text = FRules::Text(Quest.Text);
		Tell(Text, Middle, Y + 412, W - 60, 15, Faded(White, Shown), 0.5f);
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
