#include "LoungeGame.h"

#include "LoungeParts.h"

using namespace Paints;

// The second page of the guild: the player's own level as a manager, and the talents they spend its points on. What is learned stays, so a point takes
// two steps: pick a talent, then learn it.

void ALoungePlayer::Learn()
{
	ALoungeGame* Game = GetWorld()->GetAuthGameMode<ALoungeGame>();
	if (Picked.IsEmpty() || !FGuild::LearnAsManager(Picked)) return;
	Picked.Empty();
	Game->Reread();
}

void ALoungePlayer::Pick(int32 By)
{
	TArray<FString> Ways;
	for (const RfManagerTalent& One : GetWorld()->GetAuthGameMode<ALoungeGame>()->ManagerTalents) if (One.CanLearn) Ways.Add(FRules::Text(One.Id));
	if (Ways.IsEmpty()) return;
	const int32 At = Ways.IndexOfByKey(Picked);
	Picked = Ways[At == INDEX_NONE ? By > 0 ? 0 : Ways.Num() - 1 : (At + By + Ways.Num()) % Ways.Num()];
}

void ALoungeHud::DrawManager()
{
	Page();
	const RfManager& Is = Game->Manager;
	const float In = PX + 40, Room = SX + SW - PX - 80;
	Sheet(PX, 182, Room + 80, 856);

	// ---- how far they are ----
	const FString Level = FString::Printf(TEXT("Level %d manager"), Is.Level);
	Head(Level, In, 200, 25, Faded(FLinearColor::White, Shown));
	const float Bar = In + HeadWide(Level, 25) + 40;
	Thin(Bar, 212, 300, Is.XpNeeded ? (float)Is.Xp / Is.XpNeeded : 1, Faded(Brass, Shown));
	Say(Is.XpNeeded ? FString::Printf(TEXT("%d of %d XP"), Is.Xp, Is.XpNeeded) : FString(TEXT("Highest level")), Bar + 320, 204, 12, Faded(Grey, Shown), 0, false);
	if (Is.Points > 0)
	{
		const FString Left = Is.Points == 1 ? FString(TEXT("1 point")) : FString::Printf(TEXT("%d points"), Is.Points);
		float X = In + Room - Wide(Left, 16);
		Say(Left, X, 201, 16, Faded(Glint, Shown));
		for (int32 i = 0; i < Is.Points; i++) Diamond(X - 18 - i * 20, 212, 8, Faded(Glint, Shown));
	}

	// ---- the three branches ----
	const TCHAR* Names[] = { TEXT("Fights"), TEXT("Gold"), TEXT("Recruiting") };
	constexpr float Gap = 60, Top = 302;
	const float W = (Room - 2 * Gap) / 3;
	const RfManagerTalent* Picked = nullptr;
	for (int32 Branch = 0; Branch < 3; Branch++)
	{
		const float X = In + Branch * (W + Gap);
		TArray<FTwig> Twigs;
		int32 Spent = 0, All = 0;
		for (const RfManagerTalent& One : Game->ManagerTalents)
		{
			if (One.Branch != Branch) continue;
			Spent = One.Spent;
			const FString Id = FRules::Text(One.Id);
			FString Text = FRules::Text(One.Text);
			if (One.RuledOut) Text += TEXT(" You chose the other one.");
			else if (One.Needs > One.Spent) Text += FString::Printf(TEXT(" Opens with %d points in this branch."), One.Needs);
			FTwig& Twig = Twigs.Add_GetRef({ FRules::Text(One.Name), Text, One.Row, One.Rank > 0, One.Spent >= One.Needs, One.Needs });
			if (One.Next) Twig.Next = FRules::Text(One.Next);
			Twig.Rank = One.Rank;
			Twig.Ranks = One.MostRanks;
			if (!One.CanLearn) continue;
			Twig.Do = [this, Id] { Player->Picked = Id; };
			Twig.bPicked = Player->Picked == Id;
			if (Twig.bPicked) Picked = &One;
		}
		TMap<int32, int32> Rows; // of two that exclude each other only one counts
		for (const FTwig& One : Twigs) Rows.Add(One.Row, One.Ranks);
		for (const auto& One : Rows) All += One.Value;
		Section(Names[Branch], X, 246, W);
		Say(FString::Printf(TEXT("%d of %d"), Spent, All), X + W, 250, 13, Faded(Spent ? Glint : Grey, Shown), 1);
		Tree(Twigs, X, Top, W, 520, Branch ? X : X + W + 380); // the first has no room on its left
	}

	// ---- the second step ----
	if (!Picked)
	{
		const TCHAR* Focus[] = { TEXT("Finish early or bring someone back"), TEXT("Take 250 gold or keep supplies after a wipe"), TEXT("Level new recruits or train the bench") };
		for (int32 i = 0; i < 3; i++) Say(Focus[i], In + i * (W + Gap) + W / 2, 882, 14, Faded(Grey, Shown), 0.5f);
		return;
	}
	constexpr float Y = 864, H = 60, Button = 380;
	Fill(In, Y - 22, Room, 1, Faded(Brass, 0.45f * Shown));
	const FString Name = FRules::Text(Picked->Name);
	Gem(In + 56, Y + 62, 52, Name, Glint, true, Shown);
	Head(Name, In + 132, Y + 14, 26, Faded(FLinearColor::White, Shown));
	Tell(FRules::Text(Picked->Next ? Picked->Next : Picked->Text), In + 132, Y + 50, Room - Button - 180, 14, Faded(White, Shown));
	for (const RfManagerTalent& Other : Game->ManagerTalents)
		if (Other.Branch == Picked->Branch && Other.Row == Picked->Row && Other.Id != Picked->Id)
			Say(TEXT("Locks out ") + FRules::Text(Other.Name), In + 132, Y + 92, 12, Faded(Glint, Shown));
	const float X = In + Room - Button;
	const bool bOver = Spot(X, Y + 20, Button, H, [this] { Player->Learn(); });
	Press(X, Y + 20, Button, H, TEXT("Learn"), bOver, true, true);
	KeyBox(X + Button - 80, Y + 20 + H / 2 - 12, TEXT("Enter"), Faded(OnGold, Shown));
	Say(TEXT("For good. Points never come back."), X + Button / 2, Y + 92, 13, Faded(Grey, Shown), 0.5f, false);
}
