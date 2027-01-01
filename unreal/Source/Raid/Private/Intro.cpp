#include "LoungeGame.h"

#include "Looks.h"
#include "LoungeParts.h"

using namespace Paints;
using namespace Lounge;

namespace
{
	const TCHAR* const IntroNames[] = { TEXT("First Try"), TEXT("Stats and equipment"), TEXT("Abilities"), TEXT("Talents"), TEXT("Choose your five"), TEXT("Leading the guild"), TEXT("Your first mission") };
	constexpr int32 DraftPage = 4;
	constexpr float IntroFoot = 960;
}

int32 ALoungePlayer::IntroPages() { return UE_ARRAY_COUNT(IntroNames); }

int32 ALoungePlayer::PickCount(int32 Job) const
{
	const ALoungeGame* Game = GetWorld()->GetAuthGameMode<ALoungeGame>();
	int32 Count = 0;
	for (int32 i = 0; i < Game->Members.Num(); i++)
		if ((Picks & (1 << i)) && FMath::Min(2, Game->Members[i].Role) == Job) Count++;
	return Count;
}

void ALoungePlayer::SkipIntro()
{
	if (GetWorld()->GetAuthGameMode<ALoungeGame>()->Town.Drafting) Intro = DraftPage;
	else Opened = EPlace::Roster;
}

void ALoungePlayer::TurnIntro(int32 By)
{
	ALoungeGame* Game = GetWorld()->GetAuthGameMode<ALoungeGame>();
	if (Game->Town.Drafting)
	{
		if (Intro == DraftPage && By > 0)
		{
			if (PickCount(0) != 1 || PickCount(1) != 1 || PickCount(2) != 3 || !FGuild::Draft(Picks)) return;
			Game->Changed();
			Opened = EPlace::Own;
		}
		else Intro = FMath::Clamp(Intro + By, 0, DraftPage);
	}
	else if (Intro + By >= IntroPages()) SkipIntro();
	else Intro = FMath::Max(DraftPage + 1, Intro + By);
}

void ALoungeHud::DrawOpening()
{
	Page();
	const bool bDrafting = Game->Town.Drafting != 0;
	const int32 First = bDrafting ? 0 : DraftPage + 1, Last = bDrafting ? DraftPage : ALoungePlayer::IntroPages() - 1;
	const int32 At = FMath::Clamp(Player->Intro, First, Last);
	const float Middle = Across / 2, Left = PX, Room = SX + SW - PX;
	Section(IntroNames[At], Left, 60, Room);
	switch (At)
	{
		case 0: IntroStory(Left, Room); break;
		case 1: IntroGear(Left, Room); break;
		case 2: IntroFive(Left, Room); break;
		case 3: IntroTalents(Left, Room); break;
		case DraftPage: IntroDraft(Left, Room); break;
		case 5: IntroManager(Left, Room); break;
		default: IntroWay(Left, Room); break;
	}
	for (int32 i = First; i <= Last; i++)
	{
		const float X = Middle + (i - (First + Last) / 2.f) * 34;
		const bool bOver = Spot(X - 15, IntroFoot + 15, 30, 30, [this, i] { Player->Intro = i; });
		Diamond(X, IntroFoot + 30, i == At ? 10 : 7, Faded(i == At || bOver ? Glint : Bronze, Shown), i == At ? 0 : 1.5f);
	}
	if (At > First) Press(Left, IntroFoot, 180, 60, TEXT("Back"), Spot(Left, IntroFoot, 180, 60, [this] { Player->TurnIntro(-1); }));
	if (At < Last) Press(Left + Room - 580, IntroFoot, 240, 60, bDrafting ? TEXT("Skip to draft") : TEXT("Skip"), Spot(Left + Room - 580, IntroFoot, 240, 60, [this] { Player->SkipIntro(); }));
	const bool bReady = At != DraftPage || (Player->PickCount(0) == 1 && Player->PickCount(1) == 1 && Player->PickCount(2) == 3);
	Press(Left + Room - 320, IntroFoot, 320, 60, At == DraftPage ? TEXT("Confirm five") : At == Last ? TEXT("Open roster") : TEXT("Next"), bReady && Spot(Left + Room - 320, IntroFoot, 320, 60, [this] { Player->TurnIntro(1); }), bReady, true);
}

void ALoungeHud::PreviewTabs(int32& Current, const FString& First, float X, float Y, float W)
{
	const FString Names[] = { First, TEXT("Abilities"), TEXT("Talents") };
	const float Each = W / 3;
	for (int32 i = 0; i < 3; i++)
	{
		const float L = X + Each * i;
		const bool bOn = Current == i;
		const bool bHover = Spot(L, Y, Each, 54, [&Current, i] { Current = i; });
		if (bOn || bHover) Fade(L, Y, Each, 54, Faded(Brass, bOn ? 0.21f : 0.1f));
		Fill(L, Y + 52, Each, bOn ? 3 : 1, bOn ? Glint : Bronze);
		Head(Names[i], L + Each / 2, Y + 13, 19, bOn || bHover ? White : Grey, 0.5f);
	}
}

void ALoungeHud::PreviewKit(int32 At, const FString& Class, const TArray<RfSkill>& Spells, const TArray<RfPick>& Picks, float X, float Y, float W, float H)
{
	if (At == 2)
	{
		TArray<FTwig> Twigs;
		for (const RfPick& Pick : Picks)
			Twigs.Add_GetRef({ FRules::Text(Pick.Name), FRules::Text(Pick.Text), Pick.Row, false, Pick.Open != 0, Pick.OpensAt, nullptr });
		Tree(Twigs, X, Y, W, H, X);
		return;
	}
	const float Tall = FMath::Min(112.f, H / FMath::Max(1, Spells.Num()));
	for (int32 i = 0; i < Spells.Num(); i++)
	{
		const RfSkill& Spell = Spells[i];
		const float Top = Y + i * Tall;
		const FString Name = FRules::Text(Spell.Name), Description = FRules::Text(Spell.Text);
		const bool bHover = Over(X, Top, W, Tall);
		if (bHover) Fill(X, Top, W, Tall, Faded(White, 0.06f));
		Tile(Name, X + 32, Top + Tall / 2, FMath::Min(Tall - 10, 54.f), ClassColour(Class), Shown);
		Say(Name, X + 76, Top + 4, 15, White);
		const TArray<FString> Lines = Broken(Description, 12, W - 88);
		const int32 Count = FMath::Min(Lines.Num(), FMath::Max(1, FMath::FloorToInt((Tall - 32) / 19)));
		for (int32 j = 0; j < Count; j++)
			Say(Lines[j] + (j == Count - 1 && Count < Lines.Num() ? TEXT("...") : TEXT("")), X + 76, Top + 31 + 19 * j, 12, Grey, 0, false);
		Fill(X, Top + Tall - 1, W, 1, Hair);
		if (bHover)
		{
			Tip(Name, Description, X - 360, Top);
			if (Spell.Next) TipRow(TEXT("stat/power"), TEXT("Next rank"), FRules::Text(Spell.Next));
		}
	}
}

void ALoungeHud::IntroDraft(float X, float W)
{
	const int32 Tanks = Player->PickCount(0), Healers = Player->PickCount(1), Damage = Player->PickCount(2);
	Say(TEXT("Ten raiders volunteered for the first run. Pick one tank, one healer and any three damage dealers."), X + W / 2, 122, 18, White, 0.5f);
	Say(FString::Printf(TEXT("Tank  %d / 1          Healer  %d / 1          Damage  %d / 3"), Tanks, Healers, Damage), X + W / 2, 167, 19, Glint, 0.5f);
	const int32 Order[] = { 0, 2, 4, 5, 7, 1, 3, 6, 8, 9 };
	const TCHAR* Roles[] = { TEXT("Tank"), TEXT("Healer"), TEXT("Melee"), TEXT("Ranged") };
	const float Panel = FMath::Min(620.f, W * 0.36f), Step = (W - Panel - 22) / 5, Width = Step - 12;
	if (!Game->Members.IsValidIndex(IntroWho)) IntroWho = 0;
	for (int32 n = 0; n < 10; n++)
	{
		const int32 i = Order[n], Bit = 1 << i;
		if (!Game->Members.IsValidIndex(i)) continue;
		const RfMember& M = Game->Members[i];
		const float L = X + n % 5 * Step, Y = 221 + n / 5 * 341;
		const bool bOn = (Player->Picks & Bit) != 0, bDamageFull = !bOn && M.Role >= 2 && Damage == 3;
		const bool bHover = Spot(L, Y, Width, 278, [this, i, Bit, bOn, bDamageFull]
		{
			if (!bPinnedVolunteer) IntroWho = i;
			if (bDamageFull) return;
			const int32 Job = Game->Members[i].Role;
			if (!bOn && Job < 2)
				for (int32 j = 0; j < Game->Members.Num(); j++)
					if (Game->Members[j].Role == Job) Player->Picks &= ~(1 << j);
			Player->Picks ^= Bit;
		});
		if (bHover && !bPinnedVolunteer) IntroWho = i;
		Slab(L, Y, Width, 278, 10, bOn ? ESlab::Chosen : ESlab::Dull, bOn ? Glint : bHover ? Brass : Bronze, Shown);
		const float Light = Shown * (bDamageFull ? 0.45f : bOn || bHover || IntroWho == i ? 1.f : 0.8f);
		if (!Illustration(M.Id, L + 5, Y + 5, Width - 10, 205, Light))
			Painting(M.Id, ClassOf(M), L + 5, Y + 5, FMath::Min(205.f, Width - 10), Light);
		Fade(L + 5, Y + 105, Width - 10, 105, Faded(Night, Shown));
		Fill(L + 5, Y + 5, 74, 30, Faded(Night, 0.8f));
		Stars(M.Tier, L + 20, Y + 20, 10);
		if (bOn) { Fill(L + Width - 90, Y + 5, 85, 30, Night); Say(TEXT("Picked"), L + Width - 48, Y + 9, 13, Glint, 0.5f); }
		Say(FRules::Text(M.Name), L + Width / 2, Y + 166, 18, White, 0.5f);
		const FString Label = FString(Roles[M.Role]) + TEXT("   /   ") + Pretty(ClassOf(M));
		Say(Label, L + Width / 2, Y + 215, Fit(Label, 15, Width - 14), Glint, 0.5f);
		Say(FRules::Text(M.Trait), L + Width / 2, Y + 247, 13, White, 0.5f);
		const bool bPin = Spot(L, Y + 281, Width, 43, [this, i]
		{
			bPinnedVolunteer = !bPinnedVolunteer || IntroWho != i;
			IntroWho = i;
		});
		const bool bPinned = bPinnedVolunteer && IntroWho == i;
		Press(L, Y + 281, Width, 43, bPinned ? TEXT("Unpin") : TEXT("Inspect"), bPin || bPinned);
	}
	Say(TEXT("Hover to compare. Pin a raider with Inspect to read their abilities and talents."), X + Step * 2.5f, 910, 14, Grey, 0.5f);
	if (!Game->Members.IsValidIndex(IntroWho)) return;
	const RfMember& Who = Game->Members[IntroWho];
	Game->Study(Who);
	const float Left = X + W - Panel, In = Left + 28, Room = Panel - 56;
	Sheet(Left, 218, Panel, 714);
	Head(FRules::Text(Who.Name), In, 244, 27, White, 0, false);
	Say(Pretty(ClassOf(Who)) + TEXT("   /   ") + FRules::Text(Who.Temper), In + Room, 249, 14, Glint, 1);
	PreviewTabs(DraftTab, TEXT("Attributes"), In, 288, Room);
	if (DraftTab)
	{
		PreviewKit(DraftTab, ClassOf(Who), Game->Skills, Game->Talents, In, 362, Room, 546);
		return;
	}
	Tile(FRules::Text(Who.Trait), In + 24, 399, 46, Bronze, Shown);
	Say(FRules::Text(Who.Trait), In + 62, 364, 16, Glint);
	Tell(FRules::Text(Who.TraitText), In + 62, 395, Room - 62, 13, White);
	const float Half = Room / 2 - 15;
	Section(TEXT("Stats"), In, 463, Half);
	Section(TEXT("Habits"), In + Room - Half, 463, Half);
	int32 Rows[2] = {};
	for (const RfStat& Stat : Game->Stats)
	{
		const FString Key = FRules::Text(Stat.Id);
		const int32 Side = Stat.Habit ? 1 : 0;
		const float L = Side ? In + Room - Half : In, Top = 518 + Rows[Side]++ * 55;
		const FString Icon = Side ? (Key == TEXT("mood") ? FString(TEXT("habit/mood")) : TEXT("trait/") + Key) :
			Rows[0] == 1 ? FString::Printf(TEXT("stat/main/%d"), Who.Main) : TEXT("stat/") + Key;
		DrawStat(Stat, Icon, L, Top, Half, Side ? FCString::Atof(*FRules::Text(Stat.Value)) / 100 : -1,
			Key == TEXT("greed") ? Hurt : Key == TEXT("mood") ? MoodColour(Who.Mood) : White, nullptr);
	}
	if (Who.GearGuide) Tell(FRules::Text(Who.GearGuide), In, 795, Half, 12, Glint);
}

void ALoungeHud::IntroStory(float X, float W)
{
	// everything the twenty beat, in the order the player will meet it
	TArray<int32> Beaten;
	for (int32 i = 0; i < ALoungeGame::Bosses().Num(); i++) if (ALoungeGame::Bosses()[i].Size > 1) Beaten.Add(i);
	const float Step = W / FMath::Max(1, Beaten.Num()), R = FMath::Min(54.f, Step * 0.42f);
	for (int32 n = 0; n < Beaten.Num(); n++)
	{
		const FString Id = ALoungeGame::Bosses()[Beaten[n]].Id;
		Meet(-1000 - Beaten[n], CastFor(Id, RoleBoss, 0), nullptr, true);
		Medal(-1000 - Beaten[n], Id, X + (n + 0.5f) * Step, 220, R, false);
	}
	const TCHAR* const Lines[] =
	{
		TEXT("Command has hired you as raid manager. Twenty seats are waiting on the last ship out. Your job is to build the best team alive and bring it home."),
		TEXT("The last crew defeated every boss in our archive. Then they sailed beyond the coast to face the creature waiting there. Nobody came back."),
		TEXT("We rebuilt their battles from the combat logs. In the simulation chamber, you can wipe at dawn and fight again by breakfast. Start with five raiders. Train twenty."),
		TEXT("Team Fluid wants those seats too. Their manager, the Machine, is an AI that studies every run. Beat it to the ship. Out there, you have to win on your first try."),
	};
	constexpr float Wide1 = 1120;
	Sheet(X + (W - Wide1) / 2, 330, Wide1, 580);
	float Y = 375;
	for (const TCHAR* Line : Lines) Y = Tell(Line, X + W / 2, Y, Wide1 - 140, 20, Faded(White, Shown), 0.5f) + 30;
}

const RfMember* ALoungeHud::IntroFaces(float X, float W, float Y, float Size)
{
	TArray<int32> Volunteers;
	for (int32 i = 0; i < Game->Members.Num(); i++) if (Game->Town.Drafting || Game->Members[i].InParty) Volunteers.Add(i);
	if (Volunteers.IsEmpty()) return nullptr;
	if (!Volunteers.Contains(IntroWho)) IntroWho = Volunteers[0];
	const float Step = W / Volunteers.Num();
	Size = FMath::Min(Size, Step - 12);
	for (int32 n = 0; n < Volunteers.Num(); n++)
	{
		const RfMember& Who = Game->Members[Volunteers[n]];
		const float Left = X + n * Step + (Step - Size) / 2;
		const bool bOn = Volunteers[n] == IntroWho, bOver = Spot(Left, Y, Size, Size + 58, [this, Is = Volunteers[n]] { IntroWho = Is; });
		Slab(Left, Y, Size, Size, 8, ESlab::Dull, bOn ? Glint : bOver ? Brass : FLinearColor::Transparent, Shown);
		Painting(Who.Id, ClassOf(Who), Left + 5, Y + 5, Size - 10, Shown * (bOn || bOver ? 1 : 0.75f));
		Symbol(FString::Printf(TEXT("role/%d"), FMath::Clamp(Who.Role, 0, 3)), Left + Size - 20, Y + 20, 22, Faded(White, Shown));
		Say(FRules::Text(Who.Name), Left + Size / 2, Y + Size + 8, 16, Faded(bOn ? FLinearColor::White : White, Shown), 0.5f);
		Say(Pretty(ClassOf(Who)), Left + Size / 2, Y + Size + 34, 13, Faded(ClassColour(ClassOf(Who)), Shown), 0.5f, false);
	}
	const RfMember& Is = Game->Members[IntroWho];
	Game->Study(Is);
	return &Is;
}

void ALoungeHud::IntroFive(float X, float W)
{
	Tell(TEXT("Raiders use abilities on their own. Pick a portrait to see who can interrupt a cast or heal an ally."), X + W / 2, 116, W - 200, 18, Faded(White, Shown), 0.5f);
	const RfMember* Who = IntroFaces(X, W, 180, 200);
	if (!Who) return;
	Say(FRules::Text(Who->Name) + TEXT(", ") + FRules::Text(Who->Temper), X, 474, 15, Faded(Glint, Shown));
	Section(TEXT("Abilities"), X, 510, W);
	constexpr float Gap = 16;
	const float Each = (W - 2 * Gap) / 3;
	int32 Most = 1;
	for (int32 i = 0; i < Game->Skills.Num() && i < 9; i++) Most = FMath::Clamp(Broken(FRules::Text(Game->Skills[i].Text), 12, Each - 96).Num(), Most, 4);
	const float Tall = FMath::Max(74.f, 46 + Most * 19.f);
	for (int32 i = 0; i < Game->Skills.Num() && i < 9; i++)
	{
		const RfSkill& Skill = Game->Skills[i];
		const FString Name = FRules::Text(Skill.Name);
		const float Left = X + i % 3 * (Each + Gap), Y = 562 + i / 3 * (Tall + 10);
		Slab(Left, Y, Each, Tall, 8, ESlab::Dull, FLinearColor::Transparent, Shown);
		Tile(Name, Left + 40, Y + Tall / 2, 52, ClassColour(ClassOf(*Who)), Shown);
		Say(Name, Left + 80, Y + 10, 15, Faded(FLinearColor::White, Shown));
		const TArray<FString> Lines = Broken(FRules::Text(Skill.Text), 12, Each - 96);
		for (int32 n = 0; n < Lines.Num() && n < 4; n++) Say(Lines[n], Left + 80, Y + 36 + n * 19, 12, Faded(Grey, Shown), 0, false);
		if (Lines.Num() > 4 && Over(Left, Y, Each, Tall)) Tip(Name, FRules::Text(Skill.Text), Left, Y - 120);
	}
}

void ALoungeHud::IntroTalents(float X, float W)
{
	Tell(TEXT("XP unlocks skill points and talent rows. Improve an ability or change how it works. Pick one talent per row and switch freely between fights."), X + W / 2, 116, W - 200, 18, Faded(White, Shown), 0.5f);
	const RfMember* Who = IntroFaces(X, W, 180, 130);
	if (!Who) return;
	Section(Pretty(ClassOf(*Who)), X, 410, W);
	DrawTalents(X + W * 0.2f, 462, W * 0.6f, 480, nullptr, X + W + 20); // only to look at, and what a talent does is said on its right
}

void ALoungeHud::IntroGear(float X, float W)
{
	const RfMember* First = Game->Members.IsEmpty() ? nullptr : &Game->Members[0];
	if (!First) return;
	const FString Id = FRules::Text(First->Id);
	if (IntroPathOf != Id) { IntroPathOf = Id; IntroPath = FGuild::Path(Id); }
	const float Left = X + 92, Span = W - 184, Each = Span * 0.47f;
	Head(TEXT("What a drop changes"), Left, 148, 32, White);
	Tell(TEXT("Each class uses one main stat. Match the icon on a drop to the stat on your raider. Rings adapt to whoever wears them."), Left, 208, Each, 16, White);
	const struct { const TCHAR* Icon; const TCHAR* Name; const TCHAR* Text; } Stats[] = {
		{ TEXT("main/1"), TEXT("Strength"), TEXT("Plate") }, { TEXT("main/2"), TEXT("Agility"), TEXT("Leather") }, { TEXT("main/3"), TEXT("Intellect"), TEXT("Cloth") }
	};
	for (int32 i = 0; i < 3; i++)
	{
		const float At = Left + i * Each / 3;
		StatTile(FString(TEXT("stat/")) + Stats[i].Icon, At, 333, 40);
		Say(Stats[i].Name, At + 56, 326, 16, White);
		Say(Stats[i].Text, At + 56, 358, 13, Grey);
	}
	Tell(TEXT("Each main point adds 1% base damage and healing. All healers use Intellect. Chest pieces and legwear also grant health. Check the tooltip for the exact bonus."), Left, 416, Each, 15, White);
	const float Right = Left + Span - Each;
	Head(TEXT("Secondary stats"), Right, 148, 32, White);
	Tell(TEXT("Every point works on its own. Your one trinket slot can also give you a special effect, like faster movement or less stress."), Right, 208, Each, 16, White);
	const struct { const TCHAR* Icon; const TCHAR* Name; const TCHAR* Text; const TCHAR* Hint; } Rows[] = {
		{ TEXT("crit"), TEXT("Crit"), TEXT("Critical hits and heals land for 180%."), TEXT("Some talents raise critical damage to 200%.") },
		{ TEXT("haste"), TEXT("Haste"), TEXT("Faster casts, attacks and periodic effects."), TEXT("Faster casts can drain mana sooner.") },
		{ TEXT("stamina"), TEXT("Stamina"), TEXT("+1.5% base health per point."), TEXT("Helps a raider survive a heavy hit.") },
		{ TEXT("spirit"), TEXT("Spirit"), TEXT("+1 mana per minute per point."), TEXT("Only raiders who use mana benefit.") }
	};
	for (int32 i = 0; i < 4; i++)
	{
		const float Y = 330 + i * 134;
		Fill(Right, Y - 14, Each, 1, Hair);
		StatTile(FString(TEXT("stat/")) + Rows[i].Icon, Right + 5, Y + 15, 50);
		Say(Rows[i].Name, Right + 82, Y, 17, White);
		Say(Rows[i].Text, Right + 82, Y + 35, 14, Grey);
		Say(Rows[i].Hint, Right + 82, Y + 65, 14, Glint);
	}
	const int32 Count = FMath::Min(3, IntroPath.Num());
	const float Width = (Each - 40) / 3;
	for (int32 i = 0; i < Count; i++)
		ItemCard(IntroPath[i], Left + i * (Width + 20), 550, Width, 278, false);
	Say(TEXT("Hover to inspect a drop. Undo an award before you leave loot."), Left, 850, 14, Grey);
}

void ALoungeHud::IntroManager(float X, float W)
{
	Tell(TEXT("You learn from every challenge too. Spend your manager points wisely in Guild (G, then Tab). Once spent, they are permanent."), X + W / 2, 116, W - 200, 18, Faded(White, Shown), 0.5f);
	const TCHAR* Names[] = { TEXT("Fights"), TEXT("Gold"), TEXT("Recruiting") };
	constexpr float Gap = 60;
	const float Each = (W - 2 * Gap) / 3;
	for (int32 Branch = 0; Branch < 3; Branch++)
	{
		const float Left = X + Branch * (Each + Gap);
		TArray<FTwig> Twigs; // only to look at, points are spent on the page of the guild
		for (const RfManagerTalent& One : Game->ManagerTalents)
		{
			if (One.Branch != Branch) continue;
			FTwig& Twig = Twigs.Add_GetRef({ FRules::Text(One.Name), FRules::Text(One.Text), One.Row, One.Rank > 0, One.Spent >= One.Needs, One.Needs });
			Twig.Rank = One.Rank;
			Twig.Ranks = One.MostRanks;
		}
		Section(Names[Branch], Left, 230, Each);
		Tree(Twigs, Left, 296, Each, 500, Branch ? Left : Left + Each + 380);
	}
	Head(TEXT("Co-leaders"), X, 818, 25, Glint);
	Tell(TEXT("Hire a co-leader at the War Table (B) to make calls alongside you. Check their habits first. A late call can cost a life, and their pay comes out of your winnings."), X, 868, W, 17, White);
}

void ALoungeHud::IntroWay(float X, float W)
{
	const int32 First = ALoungeGame::PlaceOnTable(TEXT("brannoch"));
	if (First != INDEX_NONE)
	{
		Meet(-1000 - First, CastFor(TEXT("brannoch"), RoleBoss, 0), nullptr, true);
		Figure(-1000 - First, TEXT("brannoch"), X + W - 760, 120, 760);
	}
	const TCHAR* const Lines[] =
	{
		TEXT("Your five are ready. Your child starts on the bench. Open Roster (R) to swap raiders, train habits or recruit. Spend talent points in Training (Tab)."),
		TEXT("Spend gold wisely. Buy gear and supplies at the Quartermaster (M), or save for a co-leader at the War Table (B)."),
		TEXT("Check Quests (J) before you fight. Complete them for gold and hand out the gear you earn in Loot (L)."),
		TEXT("Open the War Table (B), select Brannoch and start the simulation (Enter). Time will stop for your first Dodge, Kick and Brace."),
	};
	float Y = 260;
	for (const TCHAR* Line : Lines) Y = Tell(Line, X, Y, W * 0.52f, 22, Faded(White, Shown)) + 40;
}
