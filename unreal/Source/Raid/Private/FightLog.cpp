#include "FightHud.h"

#include "FightDirector.h"
#include "RaidCommander.h"
#include "Rules.h"

using namespace Paints;

// Which ability did how much: a note beside the meter, and a page after the fight for looking at any part of it.

namespace
{
	const TCHAR* Kinds[] = { TEXT("Damage"), TEXT("Healing"), TEXT("Taken"), TEXT("Deaths"), TEXT("Avoidable"), TEXT("Overheal"), TEXT("Dispels") };
	const TCHAR* Ends[] = { TEXT("Targets"), TEXT("Healed"), TEXT("From"), TEXT(""), TEXT("From"), TEXT("Healed") }; // who was at the other end
	constexpr int32 Deaths = 3;
	FString Minutes(float Seconds) { const int32 S = FMath::Max(0, FMath::FloorToInt(Seconds)); return FString::Printf(TEXT("%d:%02d"), S / 60, S % 60); }
	FString Number(float Much) { return FString::FormatAsNumber(FMath::RoundToInt(Much)); }
	FString Percent(float Part) { return FString::Printf(TEXT("%.0f%%"), 100 * Part); }
	FLinearColor Deep(const FLinearColor& Colour, float Alpha = 0.95f) { return Dulled(Colour, Alpha); }
}

void AFightHud::DrawWork(const RfUnit& Who, float X, float Y, float W)
{
	// The combat meter only needs fresh totals four times per second.
	if (WorkId != Who.Id || WorkMeter != Meter || Rules->State.Time - WorkAt >= 0.25f || (Rules->State.Over && WorkAt != Rules->State.Time))
	{
		WorkId = Who.Id;
		WorkMeter = Meter;
		WorkAt = Rules->State.Time;
		Work = Rules->Sums((ELog)Meter, ESplit::Ability, FRules::Text(Who.Id));
	}
	const TArray<RfSum>& Sums = Work;
	if (Sums.IsEmpty()) return;
	const int32 Rows = FMath::Min(Sums.Num(), 9);
	const float H = 40 + Rows * 24 + 6, Top = FMath::Max(20.f, FMath::Min(Y, (Rules->State.Over ? 980.f : 860.f) - H)); // above the buttons
	const FLinearColor Class = ClassColour(FRules::Text(Who.Kind));
	float All = 0;
	for (const RfSum& One : Sums) All += One.Amount;
	Fill(X, Top, W, H, Faded(Night, 0.95f));
	Fill(X, Top, 3, H, Class);
	Say(FRules::Text(Who.Name), X + 14, Top + 9, 13, FMath::Lerp(Class, FLinearColor::White, 0.3f));
	Say(Number(All), X + W - 14, Top + 10, 12, White, 1);
	for (int32 i = 0; i < Rows; i++)
	{
		const RfSum& One = Sums[i];
		const float Line = Top + 40 + i * 24;
		const FString Name = FRules::Text(One.Key);
		Fill(X + 12, Line, (W - 24) * One.Amount / FMath::Max(1.f, Sums[0].Amount), 22, Deep(Class));
		if (Meter == (int32)ELog::Taken) Fill(X + 12, Line + 19, (W - 24) * One.Wasted / FMath::Max(1.f, Sums[0].Amount), 3, Hurt); // what nobody had to stand in
		Symbol(Name, X + 26, Line + 11, 17, FLinearColor::White, FString::Printf(TEXT("school/%d"), One.School));
		Say(Name, X + 42, Line + 2, Fit(Name, 11, W - 172), FLinearColor::White);
		Say(Number(One.Amount), X + W - 62, Line + 2, 11, White, 1);
		Say(Percent(One.Amount / FMath::Max(1.f, All)), X + W - 18, Line + 2, 11, FLinearColor::White, 1);
	}
}

void AFightHud::TurnLog(int32 Tab)
{
	LogTab = FMath::Clamp(Tab, 0, (int32)UE_ARRAY_COUNT(Kinds) - 1);
	LogFirst = 0;
	LogRow = 0;
}

void AFightHud::StepLog(int32 By)
{
	// up and down through the raiders in the order they stand there, and everybody comes first
	const int32 Now = LogOrder.IndexOfByKey(LogWho);
	if (LogOrder.Num()) LogWho = LogOrder[FMath::Clamp(Now + By, 0, LogOrder.Num() - 1)];
	LogRow = 0;
}

void AFightHud::ReadLog()
{
	// it is over and nothing changes any more, so it is only added up when something else is chosen
	const FString Asked = FString::Printf(TEXT("%d %d %d %.1f %.1f"), LogTab, LogWho, bLogEnds, LogFrom, LogTo);
	if (Asked == LogAsked) return;
	LogAsked = Asked;
	if (LogTab == 6)
	{
		DispelReview = Rules->Review();
		LogOrder.Reset();
		return;
	}
	const ELog Kind = LogTab == Deaths ? ELog::Taken : (ELog)LogTab;
	const float Pulled = FMath::Max(0.f, Rules->State.PulledAt), From = LogTo > 0 ? Pulled + LogFrom : 0, To = LogTo > 0 ? Pulled + LogTo : 1e9f;
	const FString Who = LogWho && LogTab != Deaths ? FRules::Text(LogWho) : FString(); // the deaths are always those of the raid
	LogRaid = Rules->Sums(Kind, ESplit::Raider, FString(), From, To);
	LogRows = Rules->Sums(Kind, bLogEnds ? ESplit::Other : ESplit::Ability, Who, From, To);
	LogFlow = Rules->Flow(Kind, Who);
	Smoothed.Reset(LogFlow.Num());
	LogPeak = 1;
	for (int32 i = 0; i < LogFlow.Num(); i++)
	{
		const int32 A = FMath::Max(0, i - 1), B = FMath::Min(LogFlow.Num() - 1, i + 1);
		float Sum = 0;
		for (int32 n = A; n <= B; n++) Sum += LogFlow[n];
		LogPeak = FMath::Max(LogPeak, Smoothed.Add_GetRef(Sum / (B - A + 1)));
	}
	LogOrder.Reset();
	LogOrder.Add(0);
	for (const RfSum& One : LogRaid) LogOrder.Add(One.Key);
	for (int32 i = 0; i < Director->RaidSize() && i < Rules->Units.Num(); i++) LogOrder.AddUnique(Rules->Units[i].Id); // did nothing of the kind
}

void AFightHud::Wheel(int32& First, int32 Rows, int32 All, float X, float Y, float W, float H)
{
	const int32 Most = FMath::Max(0, All - Rows);
	if (Over(X, Y, W, H) && !Leader->bOptions) First += (Leader->WasInputKeyJustPressed(EKeys::MouseScrollDown) ? 1 : 0) - (Leader->WasInputKeyJustPressed(EKeys::MouseScrollUp) ? 1 : 0);
	First = FMath::Clamp(First, 0, Most);
	if (!Most) return;
	Fill(X + W + 5, Y, 3, H, Hair);
	Fill(X + W + 5, Y + H * First / All, 3, H * Rows / All, Brass);
}

void AFightHud::DrawLog()
{
	Places.Reset();
	Places.Add({ FBox2D(FVector2D::ZeroVector, FVector2D(Across, 1080) * Unit), EButton::Covered }); // nothing behind it
	Rolls = Places[0].Where; // the wheel is for the lists
	Shown = 1;
	ReadLog();
	Wall();
	Strip();
	float Along = 40;
	for (int32 i = 0; i < UE_ARRAY_COUNT(Kinds); i++) Along = NavTab(Along, FString::FromInt(i + 1), Kinds[i], i == LogTab, [this, i] { TurnLog(i); });
	NavTab(Across - 40, TEXT("Esc"), TEXT("Back"), false, [this] { bLog = false; }, true);

	const float PX = 40, All = Across - 80, Long = FMath::Max(1.f, Rules->Clock());
	if (LogTab == 6) { DrawReview(DispelReview, PX, 126, All, LogRow); return; }
	const bool bPart = LogTo > 0;
	DrawFlow(PX, 104, All, Long);
	const float Seconds = bPart ? FMath::Max(1.f, LogTo - LogFrom) : Long, Top = 356;
	if (LogTab == Deaths) { DrawLogDeaths(PX, Top, All); return; }

	// ---- who, on the left ----
	const float LW = FMath::Min(600.f, All * 0.36f), Low = 1040;
	Section(TEXT("Raid"), PX, Top, LW);
	Say(TEXT("Total"), PX + LW - 144, Top + 4, 12, Grey, 1);
	Say(TEXT("Per sec"), PX + LW - 76, Top + 4, 12, Grey, 1);
	Say(TEXT("Share"), PX + LW - 14, Top + 4, 12, Grey, 1);
	const int32 Many = LogOrder.Num();
	const float From = Top + 46, Step = FMath::Clamp((Low - From) / Many, 30.f, 46.f), Tall = Step - 4;
	const int32 Fits = FMath::Max(1, FMath::FloorToInt((Low - From + 4) / Step));
	Wheel(LogFirst, Fits, Many, PX, From, LW, Fits * Step - 4);
	float Total = 0, Largest = 1;
	for (const RfSum& One : LogRaid) { Total += One.Amount; Largest = FMath::Max(Largest, One.Amount); }
	for (int32 i = LogFirst; i < FMath::Min(Many, LogFirst + Fits); i++)
	{
		const int32 Id = LogOrder[i];
		const RfUnit* Who = Rules->Units.FindByPredicate([Id](const RfUnit& U) { return Id && U.Id == Id; });
		const RfSum* Sum = LogRaid.FindByPredicate([Id](const RfSum& One) { return One.Key == Id; });
		const float Y = From + (i - LogFirst) * Step, Text = Y + Tall / 2 - 11, Much = Id ? Sum ? Sum->Amount : 0 : Total;
		const bool bOn = Id == LogWho, bOver = Spot(PX, Y, LW, Tall, [this, Id] { LogWho = Id; LogRow = 0; });
		const FString Class = Who ? FRules::Text(Who->Kind) : FString(), Name = Who ? FRules::Text(Who->Name) : FString(TEXT("Everybody"));
		const FLinearColor Colour = Who ? ClassColour(Class) : Brass;
		Slab(PX, Y, LW, Tall, 6, bOn ? ESlab::Chosen : ESlab::Dull, bOn ? Glint : bOver ? Brass : FLinearColor::Transparent);
		if (Who) Face(Id, Class, PX + 24, Y + Tall / 2, Tall / 2 - 2, Colour);
		else Symbol(TEXT("key/roster"), PX + 24, Y + Tall / 2, Tall * 0.6f, Glint);
		Say(Name, PX + 50, Text, Fit(Name, 13, LW - 278), Much > 0 ? FLinearColor::White : Grey);
		if (Who) Thin(PX + 50, Y + Tall - 5, LW - 66, Much / Largest, Colour, 0, 3);
		Say(Number(Much), PX + LW - 144, Text, 13, White, 1);
		Say(FString::Printf(TEXT("%.1f"), Much / Seconds), PX + LW - 76, Text, 13, FLinearColor::White, 1);
		Say(Percent(Much / FMath::Max(1.f, Total)), PX + LW - 14, Text, 13, White, 1);
	}

	// ---- with what, on the sheet ----
	const float SX = PX + LW + 36, SW = Across - 40 - SX, In = SX + 30, Room = SW - 60;
	Sheet(SX, Top, SW, Low - Top);
	const RfUnit* Chosen = Rules->Units.FindByPredicate([this](const RfUnit& U) { return LogWho && U.Id == LogWho; });
	Head(Chosen ? FRules::Text(Chosen->Name) : FString(TEXT("Everybody")), In, Top + 28, 28, Chosen ? FMath::Lerp(ClassColour(FRules::Text(Chosen->Kind)), FLinearColor::White, 0.3f) : FLinearColor::White);
	const FString Views[] = { TEXT("Abilities"), Ends[LogTab] };
	float At = In + Room;
	for (int32 i = 1; i >= 0; i--)
	{
		const float Wide1 = Wide(Views[i], 14) + 24;
		At -= Wide1;
		const bool bOn = bLogEnds == (i == 1), bOver = Spot(At, Top + 20, Wide1, 38, [this, i] { bLogEnds = i == 1; LogRow = 0; });
		Say(Views[i], At + Wide1 / 2, Top + 26, 14, bOn ? Glint : bOver ? FLinearColor::White : Grey, 0.5f);
		if (bOn) Fill(At + 12, Top + 54, Wide1 - 24, 2, Brass);
		At -= 6;
	}
	KeyBox(At - 34, Top + 27, TEXT("Tab"), White);

	// a narrow window has no room for the less important ones
	struct FColumn { const TCHAR* Name; int32 Weight; TFunction<FString(const RfSum&)> Says; };
	float Sum1 = 0, Most = 1;
	for (const RfSum& One : LogRows) { Sum1 += One.Amount; Most = FMath::Max(Most, One.Amount); }
	const FString None = TEXT("-");
	TArray<FColumn> Columns;
	Columns.Add({ TEXT("Amount"), 9, [](const RfSum& S) { return Number(S.Amount); } });
	Columns.Add({ TEXT("Per sec"), 7, [Seconds](const RfSum& S) { return FString::Printf(TEXT("%.1f"), S.Amount / Seconds); } });
	Columns.Add({ TEXT("Share"), 8, [Sum1](const RfSum& S) { return Percent(S.Amount / FMath::Max(1.f, Sum1)); } });
	if (!bLogEnds && LogTab < 2) Columns.Add({ TEXT("Casts"), 4, [None](const RfSum& S) { return S.Casts ? FString::FromInt(S.Casts) : None; } });
	Columns.Add({ TEXT("Hits"), 5, [](const RfSum& S) { return FString::FromInt(S.Hits); } });
	Columns.Add({ TEXT("Average"), 3, [](const RfSum& S) { return FString::Printf(TEXT("%.1f"), S.Amount / FMath::Max(1, S.Hits)); } });
	Columns.Add({ TEXT("Largest"), 1, [](const RfSum& S) { return Number(S.Largest); } });
	if (LogTab < 2) Columns.Add({ TEXT("Crit"), 2, [](const RfSum& S) { return Percent((float)S.Criticals / FMath::Max(1, S.Hits)); } });
	if (LogTab == 1) Columns.Add({ TEXT("Overheal"), 6, [](const RfSum& S) { return Percent(S.Wasted / FMath::Max(1.f, S.Amount + S.Wasted)); } });
	if (LogTab == 2) Columns.Add({ TEXT("Avoidable"), 6, [None](const RfSum& S) { return S.Wasted >= 0.5f ? Number(S.Wasted) : None; } });
	constexpr float Step1 = 88;
	while (Columns.Num() > 2 && Room - Columns.Num() * Step1 < 230)
	{
		int32 Least = 0;
		for (int32 i = 1; i < Columns.Num(); i++) if (Columns[i].Weight < Columns[Least].Weight) Least = i;
		Columns.RemoveAt(Least);
	}
	const float NameRoom = Room - Columns.Num() * Step1, Line0 = Top + 78, First = Line0 + 30;
	for (int32 c = 0; c < Columns.Num(); c++) Say(Columns[c].Name, In + NameRoom + (c + 1) * Step1, Line0, 11, Grey, 1);
	constexpr float Row1 = 40;
	const int32 Lines = FMath::FloorToInt((Low - 20 - First) / Row1);
	Wheel(LogRow, Lines, LogRows.Num(), In, First, Room, Lines * Row1);
	if (LogRows.IsEmpty()) Say(TEXT("Nothing"), In, First + 8, 13, Grey);
	for (int32 i = LogRow; i < FMath::Min(LogRows.Num(), LogRow + Lines); i++)
	{
		const RfSum& One = LogRows[i];
		const float Y = First + (i - LogRow) * Row1;
		const FString Name = FRules::Text(One.Key);
		const RfUnit* Unit1 = bLogEnds ? Rules->Units.FindByPredicate([&](const RfUnit& U) { return U.Name == One.Key; }) : nullptr;
		const FLinearColor Colour = Unit1 ? ClassColour(FRules::Text(Unit1->Kind)) : AFightDirector::ColourOf(One.School);
		if (Over(In, Y, Room, Row1 - 2))
		{
			Fill(In - 8, Y, Room + 12, Row1 - 2, Faded(FLinearColor::White, 0.05f));
			const float Pull = FMath::Max(0.f, Rules->State.PulledAt);
			FString Detail = FString::Printf(TEXT("First hit %.1fs     Last hit %.1fs\n%d hits     %d critical     Largest %ls"), One.First - Pull, One.Last - Pull, One.Hits, One.Criticals, *Number(One.Largest));
			if (One.Casts) Detail += FString::Printf(TEXT("\n%d casts     %.1f per cast"), One.Casts, One.Amount / One.Casts);
			if (One.Wasted > 0) Detail += FString::Printf(TEXT("\n%ls %ls"), *Number(One.Wasted), LogTab == 1 ? TEXT("overheal") : TEXT("avoidable"));
			Tip(Name, Detail, In - 378, Y);
		}
		if (Unit1 && Unit1->Role < RoleBoss) Face(Unit1->Id, FRules::Text(Unit1->Kind), In + 16, Y + 18, 15, Colour);
		else if (Unit1) Symbol(TEXT("boss/") + FRules::Text(Unit1->Kind), In + 16, Y + 18, 28, FLinearColor::White, TEXT("key/dead"));
		else Tile(Name, In + 16, Y + 18, 30, Faded(Colour, 0.7f), 1, FString::Printf(TEXT("school/%d"), One.School));
		Say(Name, In + 42, Y + 3, Fit(Name, 13, NameRoom - 52), FLinearColor::White);
		Thin(In + 42, Y + 29, NameRoom - 60, One.Amount / Most, Colour, 0, 4);
		if (LogTab == 2 && One.Wasted > 0) Fill(In + 42, Y + 34, (NameRoom - 60) * One.Wasted / Most, 2, Hurt); // what nobody had to stand in
		for (int32 c = 0; c < Columns.Num(); c++)
		{
			const FString Says = Columns[c].Says(One);
			const bool bBad = Says != None && FCString::Strcmp(Columns[c].Name, TEXT("Avoidable")) == 0;
			Say(Says, In + NameRoom + (c + 1) * Step1, Y + 7, 13, bBad ? Worse : c ? White : FLinearColor::White, 1);
		}
	}
}

void AFightHud::DrawFlow(float X, float Y, float W, float Long)
{
	// ---- how much there was when. Dragging over it picks a part of the fight ----
	const bool bPart = LogTo > 0;
	FString First, Second;
	if (Rules->Units.IsValidIndex(Director->RaidSize())) Halves(FRules::Text(Rules->Units[Director->RaidSize()].Name), First, Second);
	Section(First, X, Y, W);
	Say(bPart ? Minutes(LogFrom) + TEXT(" - ") + Minutes(LogTo) : Minutes(Long), X + W, Y + 1, 14, bPart ? Glint : White, 1);
	if (bPart)
	{
		constexpr float BW = 150;
		const float BX = X + W - 130 - BW;
		Press(BX, Y - 6, BW, 32, TEXT("Whole fight"), Spot(BX, Y - 6, BW, 32, [this] { LogFrom = LogTo = 0; }));
	}
	const float Top = Y + 46, H = 160, Foot = Top + H;
	Fill(X, Top, W, H, Faded(Night, 0.7f));
	const int32 Many = LogFlow.Num();
	const TArray<float>& Soft = Smoothed;
	const float Peak = LogPeak;
	const RfUnit* Who = Rules->Units.FindByPredicate([this](const RfUnit& U) { return LogWho && LogTab != Deaths && U.Id == LogWho; });
	const FLinearColor Colour = Who ? ClassColour(FRules::Text(Who->Kind)) : (LogTab == 1 || LogTab == 5) ? Better : LogTab >= 2 ? Hurt : Brass;
	const float Each = W / Long;
	for (int32 i = 0; i < Many; i++)
	{
		const float Left = X + i * Each, Room = FMath::Min(Each - (Each > 3 ? 1 : 0), X + W - Left), Tall = (H - 24) * Soft[i] / Peak;
		const bool bIn = !bPart || (i + 1 > LogFrom && i < LogTo);
		if (Room <= 0) break;
		Fill(Left, Foot - Tall, Room, Tall, Faded(Colour, bIn ? 0.5f : 0.15f));
		Fill(Left, Foot - Tall, Room, 2, Faded(Colour, bIn ? 1 : 0.3f));
	}
	Fill(X, Foot, W, 1, Hair);
	Say(FString::Printf(TEXT("%.0f"), Peak), X + 8, Top + 4, 11, Grey);
	const int32 Gap = Long > 400 ? 60 : Long > 150 ? 30 : 10;
	for (int32 S = 0; S < Long; S += Gap) { Fill(X + S * Each, Foot, 1, 6, Hair); if (S * Each < W - 30) Say(Minutes(S), X + S * Each + 5, Foot + 3, 11, Grey); }

	const float Under = FMath::Clamp((Leader->Mouse.X / Unit - X) / Each, 0.f, Long);
	const bool bOver = Over(X, Top, W, H) && !Leader->bOptions;
	bool bNamed = false;
	for (const FFall& Fall : Falls)
	{
		const float At = X + FMath::Clamp(Fall.At - FMath::Max(0.f, Rules->State.PulledAt), 0.f, Long) * Each;
		const RfUnit* One = Rules->Units.FindByPredicate([&](const RfUnit& U) { return U.Id == Fall.Who; });
		if (!One || (LogWho && LogTab != Deaths && LogWho != Fall.Who)) continue;
		Fill(At, Top + 22, 1, H - 22, Faded(Hurt, 0.6f));
		Symbol(TEXT("key/dead"), At, Top + 13, 17, Hurt);
		if (Over(At - 9, Top, 18, 26)) { Tip(FRules::Text(One->Name), FString(), At - 170, Top + 34); bNamed = true; }
	}
	if (bOver && Leader->WasInputKeyJustPressed(EKeys::LeftMouseButton)) LogGrab = Under;
	if (LogGrab >= 0)
	{
		const float A = FMath::Min(LogGrab, Under), B = FMath::Max(LogGrab, Under);
		Fill(X + A * Each, Top, (B - A) * Each, H, Faded(Glint, 0.18f));
		if (!Leader->IsInputKeyDown(EKeys::LeftMouseButton))
		{
			LogGrab = -1;
			const bool bAll = B - A < 1.5f; // only a click
			LogFrom = bAll ? 0 : FMath::FloorToFloat(A);
			LogTo = bAll ? 0 : FMath::CeilToFloat(B);
			LogFirst = LogRow = 0;
		}
	}
	if (bPart) for (const float Side : { LogFrom, FMath::Min(LogTo, Long) }) Fill(X + Side * Each - 1, Top, 2, H, Glint);
	if (bOver && !bNamed && Soft.Num())
	{
		const float Much = LogFlow[FMath::Clamp(FMath::FloorToInt(Under), 0, LogFlow.Num() - 1)];
		const FString Says = FString::Printf(TEXT("%ls   %.0f"), *Minutes(Under), Much);
		const float Wide1 = Wide(Says, 11) + 16, Left = FMath::Clamp(X + Under * Each + 12, X, X + W - Wide1);
		Fill(X + Under * Each, Top, 1, H, Faded(FLinearColor::White, 0.5f));
		Fill(Left, Foot - 30, Wide1, 24, Faded(Night, 0.9f));
		Say(Says, Left + 8, Foot - 28, 11, FLinearColor::White);
	}
}

void AFightHud::DrawLogDeaths(float X, float Y, float W)
{
	TArray<const FFall*> Shows;
	for (const FFall& Fall : Falls)
		if (const float At = Fall.At - FMath::Max(0.f, Rules->State.PulledAt); LogTo <= 0 || (At >= LogFrom && At <= LogTo)) Shows.Add(&Fall);
	if (Shows.IsEmpty()) { Say(TEXT("Nobody"), X, Y + 8, 14, Grey); return; }
	constexpr float Gap = 20, Tall = 34 + 8 * 24 + 6;
	const int32 Columns = FMath::Max(1, FMath::FloorToInt((W + Gap) / (400 + Gap))), Rows = FMath::DivideAndRoundUp(Shows.Num(), Columns), Fits = FMath::FloorToInt((1060 - Y + Gap) / (Tall + Gap));
	const float Each = (W + Gap) / Columns - Gap;
	Wheel(LogRow, Fits, Rows, X, Y, W, Fits * (Tall + Gap) - Gap);
	for (int32 i = LogRow * Columns; i < FMath::Min(Shows.Num(), (LogRow + Fits) * Columns); i++)
		DrawFall(*Shows[i], X + i % Columns * (Each + Gap), Y + (i / Columns - LogRow) * (Tall + Gap), Each, 8);
}
