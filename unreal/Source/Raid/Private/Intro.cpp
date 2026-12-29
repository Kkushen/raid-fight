#include "LoungeGame.h"

#include "Looks.h"
#include "LoungeParts.h"

using namespace Paints;
using namespace Lounge;

// What a new guild sees first: the story, the five, what they can do, how they grow, and what they will wear. One page each, and it can be skipped.

namespace
{
const TCHAR* const IntroNames[] = { TEXT("First Try"), TEXT("Your five"), TEXT("Talents"), TEXT("Gear"), TEXT("You"), TEXT("The way there") };
	constexpr float IntroFoot = 960;
}

int32 ALoungePlayer::IntroPages() { return UE_ARRAY_COUNT(IntroNames); }

void ALoungePlayer::SkipIntro()
{
	Intro = 0;
	const ALoungeGame* Game = GetWorld()->GetAuthGameMode<ALoungeGame>();
	Opened = Game && Game->Town.CanMakeOwn ? EPlace::Own : EPlace::Roster;
}

void ALoungePlayer::TurnIntro(int32 By)
{
	Intro += By;
	if (Intro >= IntroPages()) SkipIntro();
	Intro = FMath::Max(0, Intro);
}

void ALoungeHud::DrawOpening()
{
	Page();
	const int32 At = FMath::Clamp(Player->Intro, 0, ALoungePlayer::IntroPages() - 1);
	const float Middle = Across / 2, Left = PX, Room = SX + SW - PX;
	Section(IntroNames[At], Left, 60, Room);
	switch (At)
	{
		case 0: IntroStory(Left, Room); break;
		case 1: IntroFive(Left, Room); break;
		case 2: IntroTalents(Left, Room); break;
		case 3: IntroGear(Left, Room); break;
		case 4: IntroManager(Left, Room); break;
		default: IntroWay(Left, Room); break;
	}
	for (int32 i = 0; i < ALoungePlayer::IntroPages(); i++)
	{
		const float X = Middle + (i - (ALoungePlayer::IntroPages() - 1) / 2.f) * 34;
		const bool bOver = Spot(X - 15, IntroFoot + 15, 30, 30, [this, i] { Player->Intro = i; });
		Diamond(X, IntroFoot + 30, i == At ? 10 : 7, Faded(i == At || bOver ? Glint : Bronze, Shown), i == At ? 0 : 1.5f);
	}
	const bool bLast = At == ALoungePlayer::IntroPages() - 1;
	if (At) Press(Left, IntroFoot, 180, 60, TEXT("Back"), Spot(Left, IntroFoot, 180, 60, [this] { Player->TurnIntro(-1); }));
	if (!bLast) Press(Left + Room - 520, IntroFoot, 180, 60, TEXT("Skip"), Spot(Left + Room - 520, IntroFoot, 180, 60, [this] { Player->SkipIntro(); }));
	Press(Left + Room - 320, IntroFoot, 320, 60, bLast ? TEXT("Begin") : TEXT("Next"), Spot(Left + Room - 320, IntroFoot, 320, 60, [this] { Player->TurnIntro(1); }), true, true);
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
		TEXT("You manage a guild that trains a team of twenty. The old heroes defeated these bosses, then vanished on their final mission."),
		TEXT("Your recruits practise against simulations made from the old fights. Here they can fall, learn, and try again."),
		TEXT("The Machine now trains a rival guild. You race through the known bosses and build the strongest roster you can."),
		TEXT("The winner sends twenty raiders into a live fight against an unknown boss. That is First Try: one real attempt, with no second chance for the team you send."),
	};
	constexpr float Wide1 = 1120;
	Sheet(X + (W - Wide1) / 2, 330, Wide1, 580);
	float Y = 400;
	for (const TCHAR* Line : Lines) Y = Tell(Line, X + W / 2, Y, Wide1 - 160, 22, Faded(White, Shown), 0.5f) + 40;
}

const RfMember* ALoungeHud::IntroFaces(float X, float W, float Y, float Size)
{
	TArray<int32> Five;
	for (int32 i = 0; i < Game->Members.Num(); i++) if (Game->Members[i].InParty) Five.Add(i);
	if (Five.IsEmpty()) return nullptr;
	if (!Five.Contains(IntroWho)) IntroWho = Five[0];
	const float Step = W / Five.Num();
	for (int32 n = 0; n < Five.Num(); n++)
	{
		const RfMember& Who = Game->Members[Five[n]];
		const float Left = X + n * Step + (Step - Size) / 2;
		const bool bOn = Five[n] == IntroWho, bOver = Spot(Left, Y, Size, Size + 58, [this, Is = Five[n]] { IntroWho = Is; });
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
	Tell(TEXT("They fight on their own judgement, with good habits and bad ones. You lead them, and you never swing a sword yourself. Tanks, melee, and ranged raiders can all interrupt; healers cannot."), X + W / 2, 116, W - 200, 18, Faded(White, Shown), 0.5f);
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
	Tell(TEXT("Every fight teaches them something, even a lost one. New levels bring points for abilities and a choice of talents."), X + W / 2, 116, W - 200, 18, Faded(White, Shown), 0.5f);
	const RfMember* Who = IntroFaces(X, W, 180, 130);
	if (!Who) return;
	Section(Pretty(ClassOf(*Who)), X, 410, W);
	DrawTalents(X + W * 0.2f, 462, W * 0.6f, 480, nullptr, X + W + 20); // only to look at, and what a talent does is said on its right
}

void ALoungeHud::IntroGear(float X, float W)
{
	Tell(TEXT("Every boss carries things, and you decide who gets them. The further a boss is up the road, the better they are."), X + W / 2, 116, W - 200, 18, Faded(White, Shown), 0.5f);
	const RfMember* Who = IntroFaces(X, W, 180, 130);
	if (!Who) return;
	const FString Id = FRules::Text(Who->Id);
	if (IntroPathOf != Id) { IntroPathOf = Id; IntroPath = FGuild::Path(Id); }
	if (IntroPath.IsEmpty()) return;
	constexpr float Gap = 40;
	const float Each = FMath::Min(270.f, (W - (IntroPath.Num() - 1) * Gap) / IntroPath.Num()), High = CardHigh(Each), Start = X + (W - IntroPath.Num() * Each - (IntroPath.Num() - 1) * Gap) / 2;
	for (int32 i = 0; i < IntroPath.Num(); i++)
	{
		const RfItem& Item = IntroPath[i];
		const float Left = Start + i * (Each + Gap), Y = 440;
		FString First, Second;
		Halves(FRules::Text(Item.From), First, Second);
		ItemCard(Item, Left, Y, Each, High, false);
		Say(First, Left + Each / 2, Y + High + 14, 14, Faded(Brass, Shown), 0.5f);
		if (i) Shape({ FVector2D(Left - Gap / 2 - 7, Y + High / 2 - 12), FVector2D(Left - Gap / 2 + 7, Y + High / 2), FVector2D(Left - Gap / 2 - 7, Y + High / 2 + 12) }, Faded(Brass, Shown));
		if (Over(Left, Y, Each, High)) ItemTip(Item, Left + Each / 2 - 170, Y - 160);
	}
}

void ALoungeHud::IntroManager(float X, float W)
{
	Tell(TEXT("You learn from every fight as well. Each level is a point for a talent of your own, and what you pick stays for good."), X + W / 2, 116, W - 200, 18, Faded(White, Shown), 0.5f);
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
		Tree(Twigs, Left, 296, Each, 600, Branch ? Left : Left + Each + 380);
	}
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
		TEXT("Your first party has one tank, one healer, and three damage raiders. Your child is on the bench; swap them with someone in the same role."),
		TEXT("The Machine leads the rival guild, Team Fluid. It learns from its own fights and wants to reach the final attempt before you do."),
		TEXT("Brannoch is the first simulation. The fight pauses at key moments to show you the calls and orders you can give."),
		TEXT("Your best twenty will be chosen for the live attempt after the known bosses are cleared."),
	};
	float Y = 260;
	for (const TCHAR* Line : Lines) Y = Tell(Line, X, Y, W * 0.52f, 22, Faded(White, Shown)) + 40;
}
