#include "LoungeGame.h"

#include "InputKeyEventArgs.h"
#include "Looks.h"
#include "LoungeParts.h"

using namespace Paints;
using namespace Lounge;

// ---- the one they are making ----

FString FNewcomer::Id() const { return Classes.IsValidIndex(Class) ? FRules::Text(Classes[Class].Id) : FString(); }

int32 FNewcomer::Left() const
{
	int32 Spent = 0;
	for (const int32 One : Points) Spent += One;
	return All - Spent;
}

int32 FNewcomer::Outfit(int32 Which, const TArray<RfMember>& Members, bool bFounding) const
{
	const FString Of = Id();
	const int32 Looks = LooksOf(Of);
	auto Taken = [&](int32 Number) { return !bFounding && Members.ContainsByPredicate([&](const RfMember& One) { return One.Outfit == Number && ClassOf(One) == Of; }); };
	if (!Taken(Which)) return Which;
	for (int32 i = 0; i < Looks; i++) if (!Taken(i)) return INDEX_NONE;
	while (Taken(Which)) Which += Looks; // CastFor starts over after the last one
	return Which;
}

void FNewcomer::Read(const TArray<RfMember>& Members, bool bFounding)
{
	if (Classes.IsEmpty())
	{
		Classes = FPractice::Classes();
		if (Classes.IsEmpty()) return;
		Classes.StableSort([](const RfClass& A, const RfClass& B) { return A.Role < B.Role; });
		Points.Init(0, 5);
		Become(0, Members, bFounding);
		return;
	}
	Habits = FGuild::OwnStats(Id(), Points);
	Problem = FGuild::OwnProblem(Name, Id(), Look);
	if (bFounding && Problem == TEXT("Somebody in the guild looks like that already.")) Problem.Empty();
}

void FNewcomer::Become(int32 Which, const TArray<RfMember>& Members, bool bFounding)
{
	Class = Which;
	Look = 0;
	for (int32 i = LooksOf(Id()) - 1; i >= 0; i--) if (const int32 Free = Outfit(i, Members, bFounding); Free != INDEX_NONE) Look = Free;
	Traits = FGuild::OwnTraits(Id());
	if (Traits.Num() && !Traits.ContainsByPredicate([this](const RfTalent& One) { return One.Id == Trait; })) Trait = Traits[0].Id;
	Read(Members, bFounding);
}

void FNewcomer::Spend(int32 Habit, int32 By)
{
	if (Points.IsValidIndex(Habit)) Points[Habit] = FMath::Clamp(Points[Habit] + FMath::Min(By, Left()), 0, Most);
}

bool ALoungePlayer::InputKey(const FInputKeyEventArgs& Args)
{
	if (Args.Event == IE_Pressed) IdleTime = 0;
	// Remembered as they come: letters like oe only become a key of the engine when somebody presses them for the first time.
	if (Types() && !bOptions && (Args.Event == IE_Pressed || Args.Event == IE_Repeat)) Typed.Add(Args.Key);
	return Super::InputKey(Args);
}

void ALoungePlayer::Type(FString& Name)
{
	const bool bLarge = IsInputKeyDown(EKeys::LeftShift) || IsInputKeyDown(EKeys::RightShift);
	for (const FKey& Key : Typed)
	{
		if (Key == EKeys::BackSpace) { Name = Name.LeftChop(1); continue; }
		if (Name.Len() >= (bNaming ? 24 : FNewcomer::Longest)) continue;
		if (bNaming && Key == EKeys::SpaceBar)
		{
			if (!Name.IsEmpty() && !Name.EndsWith(TEXT(" "))) Name += TEXT(" ");
			continue;
		}
		// the key says which letter it is on this keyboard
		const FString Is = Key == EKeys::Hyphen ? FString(TEXT("-")) : Key == EKeys::Apostrophe ? FString(TEXT("'")) : Key.GetDisplayName().ToString();
		if (Is.Len() != 1 || !(FChar::IsAlpha(Is[0]) || (bNaming && FChar::IsDigit(Is[0])) || Is[0] >= 0xC0 || Is[0] == TEXT('-') || Is[0] == TEXT('\''))) continue;
		Name += Name.IsEmpty() || bLarge ? Is.ToUpper() : Is.ToLower();
	}
	Typed.Reset();
}

// ---- the page ----

void ALoungeHud::Crown(float X, float Y, float R)
{
	Symbol(TEXT("key/own"), X + 1, Y + 1.5f, 2 * R, Faded(Night, Shown));
	Symbol(TEXT("key/own"), X, Y, 2 * R, Faded(Glint, Shown));
}

void ALoungeHud::DrawEnding()
{
	Page();
	const float Middle = Across / 2;
	float Y = 200;
	for (const RfNews& Line : Game->Ending) Y = Tell(FRules::Text(Line.Text), Middle, Y, 900, 20, Faded(White, Shown), 0.5f) + 30;
	Press(Middle - 160, Y + 30, 320, 72, TEXT("Come home"), Spot(Middle - 160, Y + 30, 320, 72, [this] { Player->CloseEnding(); }), true, true);
}

void ALoungeHud::DrawOwn()
{
	Page();
	if (!Game->Town.CanMakeOwn) { Player->Opened = EPlace::Roster; return; }
	FNewcomer& New = Game->Newcomer;
	const TArray<FString> Starting = { TEXT("varedan"), TEXT("mythmaster"), TEXT("wurstbrot"), TEXT("cruella"), TEXT("yolofant") };
	bool bFounding = Game->Rounds.IsEmpty() && Game->Members.Num() == 5;
	for (const RfMember& Member : Game->Members) bFounding &= Starting.Contains(FRules::Text(Member.Id));
	New.Read(Game->Members, bFounding);
	if (New.Classes.IsEmpty()) return;
	const FString Class = New.Id();
	const FLinearColor Of = ClassColour(Class);
	const auto PictureOf = [&New](int32 Which) { return -3000 - New.Classes[New.Class].Id * 16 - Which; };

	// ---- who they are ----
	Section(TEXT("Your child"), PX, 42, LW);
	constexpr int32 Columns = 6;
	constexpr float Gap = 12, Tall = 98;
	const float Wide1 = (LW - (Columns - 1) * Gap) / Columns;
	Tell(TEXT("Your son or daughter has volunteered. Choose their class, look and trait, then spend eight points on habits."), PX, 93, LW, 15, Faded(White, Shown));
	for (int32 i = 0; i < New.Classes.Num(); i++)
	{
		const RfClass& One = New.Classes[i];
		const FString Is = FRules::Text(One.Id), Called = FRules::Text(One.Name);
		const float X = PX + i % Columns * (Wide1 + Gap), Y = 168 + i / Columns * (Tall + 10);
		const bool bOn = New.Class == i, bOver = Spot(X, Y, Wide1, Tall, [this, i, bFounding] { if (Game->Newcomer.Class != i) Game->Newcomer.Become(i, Game->Members, bFounding); });
		Slab(X, Y, Wide1, Tall, 8, bOn ? ESlab::Chosen : ESlab::Dull, bOver && !bOn ? Brass : FLinearColor::Transparent, Shown);
		Crest(TEXT("class/") + Is, X + Wide1 / 2, Y + 39, 28, bOn, Shown * (bOn || bOver ? 1 : 0.8f));
		Say(Called, X + Wide1 / 2, Y + Tall - 27, Fit(Called, 12, Wide1 - 14), Faded(bOn || bOver ? FLinearColor::White : White, Shown), 0.5f);
		Symbol(FString::Printf(TEXT("role/%d"), FMath::Clamp(One.Role, 0, 3)), X + Wide1 - 17, Y + 17, 16, Faded(Grey, Shown));
		if (bOver) Tip(Called, FRules::Text(One.Text), X + Wide1 / 2 - 170, Y + Tall + 8);
	}

	Section(TEXT("Look"), PX, 510, LW);
	const int32 Looks = LooksOf(Class);
	const float Size = FMath::Min(166.f, (LW - (Looks - 1) * 16) / Looks);
	for (int32 i = 0; i < Looks; i++)
	{
		const float X = PX + i * (Size + 16), Y = 560;
		const int32 Number = New.Outfit(i, Game->Members, bFounding);
		const bool bGone = Number == INDEX_NONE, bOn = New.Look == Number && !bGone;
		const bool bOver = !bGone && Spot(X, Y, Size, Size, [this, Number] { Game->Newcomer.Look = Number; });
		Meet(PictureOf(i), CastFor(Class, New.Classes[New.Class].Role, i));
		Slab(X, Y, Size, Size, 8, ESlab::Dull, bOn ? Glint : bOver ? Brass : FLinearColor::Transparent, Shown);
		Painting(PictureOf(i), Class, X + 5, Y + 5, Size - 10, Shown * (bGone ? 0.3f : bOn || bOver ? 1 : 0.8f));
		if (bGone) Symbol(TEXT("key/lock"), X + Size / 2, Y + Size / 2, 34, Faded(Grey, Shown));
		if (bGone && Over(X, Y, Size, Size))
			if (const RfMember* Who = Game->Members.FindByPredicate([&](const RfMember& One) { return One.Outfit == i && ClassOf(One) == Class; })) Tip(FRules::Text(Who->Name), FString(TEXT("Looks like this already.")), X, Y + Size + 8);
	}

	Section(TEXT("Trait"), PX, 752, LW);
	const float Quarter = (LW - 3 * Gap) / 4;
	for (int32 i = 0; i < New.Traits.Num(); i++)
	{
		const RfTalent& One = New.Traits[i];
		const FString Called = FRules::Text(One.Name);
		const float X = PX + i % 4 * (Quarter + Gap), Y = 802 + i / 4 * 70;
		const bool bOn = New.Trait == One.Id, bOver = Spot(X, Y, Quarter, 60, [this, Is = One.Id] { Game->Newcomer.Trait = Is; });
		Slab(X, Y, Quarter, 60, 8, bOn ? ESlab::Chosen : ESlab::Dull, bOver && !bOn ? Brass : FLinearColor::Transparent, Shown);
		Tile(Called, X + 32, Y + 30, 36, Bronze, Shown);
		Say(Called, X + 60, Y + 19, Fit(Called, 14, Quarter - 72), Faded(bOn || bOver ? FLinearColor::White : White, Shown));
		if (bOver) Tip(Called, FRules::Text(One.Text), X + Quarter / 2 - 170, Y - 96);
	}

	// ---- what comes of it ----
	const float In = SX + 40, Room = SW - 80, Text = In + 264;
	PreviewTabs(Player->ChildTab, TEXT("Your child"), SX, 42, SW);
	Sheet(SX, 118, SW, 920);
	if (Player->ChildTab)
	{
		if (Class != PreviewClass || New.Trait != PreviewTrait)
		{
			PreviewClass = Class;
			PreviewTrait = New.Trait;
			const FString TraitId = FRules::Text(New.Trait);
			ChildSkills = FGuild::OwnSkills(Class, TraitId);
			ChildTalents = FGuild::OwnTalents(Class, TraitId);
		}
		Crest(TEXT("class/") + Class, In + 30, 185, 29, false, Shown);
		Head(FRules::Text(New.Classes[New.Class].Name), In + 80, 153, 27, White, 0, false);
		Tell(FRules::Text(New.Classes[New.Class].Text), In + 80, 195, Room - 80, 14, Glint);
		PreviewKit(Player->ChildTab, Class, ChildSkills, ChildTalents, In, 269, Room, 637);
		Press(In, 934, Room, 66, TEXT("Back to your child"), Spot(In, 934, Room, 66, [this] { Player->ChildTab = 0; }));
		return;
	}
	Shine(In + 118, 276, 260, Faded(Of, 0.3f * Shown));
	Slab(In, 158, 236, 236, 10, ESlab::Hollow, Brass, Shown);
	Painting(PictureOf(New.Look % Looks), Class, In + 6, 164, 224, Shown);
	Slab(Text, 158, Room - 264, 68, 8, ESlab::Hollow, Brass, Shown);
	const bool bNamed = !New.Name.IsEmpty();
	const float Letters = 36 * (bNamed ? FMath::Min(1.f, (Room - 310) / HeadWide(New.Name, 36, false)) : 1);
	Head(bNamed ? New.Name : FString(TEXT("Name")), Text + 20, 192 - Letters / 2 + 4, Letters, Faded(bNamed ? FLinearColor::White : Grey, Shown * (bNamed ? 1 : 0.5f)), 0, false);
	if (FMath::Fmod(Player->Since, 1.f) < 0.55f) Fill(Text + 20 + (bNamed ? HeadWide(New.Name, Letters, false) + 3 : -5), 174, 2, 36, Faded(Glint, Shown));
	if (bNamed && !New.Problem.IsEmpty()) Say(New.Problem, Text + 2, 238, Fit(New.Problem, 14, Room - 266), Faded(Worse, Shown));
	Crest(TEXT("class/") + Class, Text + 26, 300, 24, false, Shown);
	Say(FRules::Text(New.Classes[New.Class].Name), Text + 62, 288, 16, Faded(Of, Shown));
	if (const RfTalent* Has = New.Traits.FindByPredicate([&New](const RfTalent& One) { return One.Id == New.Trait; }))
	{
		const FString Called = FRules::Text(Has->Name);
		Tile(Called, Text + 26, 360, 44, Bronze, Shown);
		Say(Called, Text + 62, 337, 14, Faded(Glint, Shown));
		const FString Means = FRules::Text(Has->Text);
		Tell(Means, Text + 62, 361, Room - 326, 12, Faded(Grey, Shown));
	}

	Section(TEXT("Habits"), In, 446, Room);
	const int32 Left = New.Left();
	for (int32 i = 0; i < FNewcomer::All; i++) Diamond(In + Room - 12 - (FNewcomer::All - 1 - i) * 24, 456, 9, Faded(i < Left ? Glint : Bronze, Shown * (i < Left ? 1 : 0.7f)), i < Left ? 0 : 1.5f);
	for (int32 i = 0; i < New.Habits.Num() && i < New.Points.Num(); i++)
	{
		const RfStat& Stat = New.Habits[i];
		const FString Called = FRules::Text(Stat.Name), Value = FRules::Text(Stat.Value);
		const float Y = 502 + i * 78, Right = In + Room, Half = Room - 236;
		const int32 Has = New.Points[i];
		StatTile(TEXT("trait/") + FRules::Text(Stat.Id), In, Y, 32);
		Say(Called, In + 42, Y + 4, 15, Faded(White, Shown), 0, false);
		Say(Value, In + Half, Y + 4, 15, Faded(FLinearColor::White, Shown), 1);
		Thin(In, Y + 42, Half, FCString::Atof(*Value) / 100, Faded(White, Shown));
		if (Over(In, Y - 6, Half, 60)) Tip(Called, FRules::Text(Stat.Means) + TEXT(" ") + FRules::Text(Stat.Now), In + Half / 2 - 170, Y + 54);
		for (int32 n = 0; n < FNewcomer::Most; n++) Diamond(Right - 100 - 33 + n * 22, Y + 25, 8, Faded(n < Has ? Glint : Bronze, Shown * (n < Has ? 1 : 0.7f)), n < Has ? 0 : 1.5f);
		for (int32 Side = 0; Side < 2; Side++) // less, more
		{
			constexpr float Box1 = 42;
			const float X = Side ? Right - Box1 : Right - 200;
			const bool bCan = Side ? Left > 0 && Has < FNewcomer::Most : Has > 0;
			const bool bOver = bCan && Spot(X, Y + 4, Box1, Box1, [this, i, Side] { Game->Newcomer.Spend(i, Side ? 1 : -1); });
			Press(X, Y + 4, Box1, Box1, FString(), bOver, bCan);
			const FLinearColor Sign = Faded(bOver ? FLinearColor::White : Glint, Shown * (bCan ? 1 : 0.35f));
			Fill(X + 14, Y + 24, 14, 2, Sign);
			if (Side) Fill(X + 20, Y + 18, 2, 14, Sign);
		}
	}

	constexpr float Y = 928, H = 76, Aside = 190;
	if (!Game->Rounds.IsEmpty())
	{
		const bool bLater = Spot(In, Y + 8, Aside, 60, [this] { Player->Opened = EPlace::Nothing; });
		Press(In, Y + 8, Aside, 60, TEXT("Later"), bLater);
	}
	const bool bCan = !Left && New.Problem.IsEmpty();
	const FString Says = !bNamed ? FString(TEXT("Give them a name")) : !New.Problem.IsEmpty() ? FString(TEXT("Join the guild")) : Left ? FString::Printf(TEXT("%d %ls left"), Left, Left == 1 ? TEXT("point") : TEXT("points")) : FString(TEXT("Join the guild"));
	const float Offset = Game->Rounds.IsEmpty() ? 0 : Aside + 16;
	const bool bOver = Spot(In + Offset, Y, Room - Offset, H, [this, bCan]
	{
		const FNewcomer& Is = Game->Newcomer;
		if (!bCan || !FGuild::MakeOwn(Is.Name, Is.Id(), FRules::Text(Is.Trait), Is.Look, Is.Points)) return;
		Game->Changed();
		Player->Intro = ALoungePlayer::IntroPages() - 2;
		Player->bTraining = false;
		Player->Opened = EPlace::Opening;
	});
	Press(In + Offset, Y, Room - Offset, H, Says, bOver && bCan, bCan, true);
}
