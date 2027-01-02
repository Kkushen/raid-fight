#include "PaintedHud.h"

#include "ShaderCompiler.h"
#include "Async/ParallelFor.h"
#include "BossLooks.h"
#include "CanvasItem.h"
#include "Engine/Canvas.h"
#include "Engine/Font.h"
#include "Engine/Texture2D.h"
#include "Fonts/CompositeFont.h"
#include "Fonts/FontMeasure.h"
#include "Framework/Application/SlateApplication.h"
#include "HandPlayer.h"
#include "Misc/App.h"
#include "Misc/FileHelper.h"
#include "Misc/Paths.h"
#include "FightKeys.h"
#include "Options.h"
#include "Rules.h"
#include "Styling/CoreStyle.h"
#include "TextureResource.h"

using namespace Paints;

DEFINE_LOG_CATEGORY_STATIC(LogPaint, Log, All);

namespace
{
	FString Interface(const TCHAR* File) { return FPaths::ConvertRelativePathToFull(FPaths::ProjectDir() / TEXT("Interface") / File); }

	/** The game's own letters, straight from the files. */
	const TSharedPtr<const FCompositeFont>& Letters()
	{
		static const TSharedPtr<const FCompositeFont> All = []() -> TSharedPtr<const FCompositeFont>
		{
			const TPair<const TCHAR*, const TCHAR*> Files[] = { { TEXT("Regular"), TEXT("Fonts/OpenSans-400.ttf") }, { TEXT("Bold"), TEXT("Fonts/OpenSans-600.ttf") }, { TEXT("Head"), TEXT("Fonts/Jost-400.ttf") }, { TEXT("Press"), TEXT("Fonts/Jost-500.ttf") } };
			TSharedRef<FStandaloneCompositeFont> Made = MakeShared<FStandaloneCompositeFont>();
			for (const auto& File : Files)
			{
				if (!FPaths::FileExists(Interface(File.Value))) { UE_LOGF(LogPaint, Error, "Missing: %ls", *Interface(File.Value)); return nullptr; }
				Made->DefaultTypeface.AppendFont(File.Key, Interface(File.Value), EFontHinting::Default, EFontLoadingPolicy::LazyLoad);
			}
			return Made;
		}();
		return All;
	}

	FSlateFontInfo FontOf(const TCHAR* Face, float Size)
	{
		const int32 Points = FMath::Max(6, FMath::RoundToInt(Size));
		if (Letters()) return FSlateFontInfo(Letters(), Points, FName(Face));
		return FCoreStyle::GetDefaultFontStyle(FCString::Strcmp(Face, TEXT("Regular")) ? "Bold" : "Regular", Points);
	}

	FSlateFontInfo FontOf(float Size, bool bBold) { return FontOf(bBold ? TEXT("Bold") : TEXT("Regular"), Size); }

	constexpr float Points = 0.75f; // of a unit: letters are measured in 72 to an inch, pixels in 96

	FSlateFontInfo HeadOf(float Size) { return FontOf(TEXT("Head"), Size * Points); }

	double WideOf(const FString& Text, const FSlateFontInfo& Font) { return FSlateApplication::Get().GetRenderer()->GetFontMeasureService()->Measure(Text, Font).X; }

	void Write(UCanvas* Canvas, const FString& Text, FVector2D At, const FSlateFontInfo& Font, const FLinearColor& Colour, float Align, float Shadow)
	{
		if (Align > 0) At.X -= WideOf(Text, Font) * Align;
		FCanvasTextItem Item(FVector2D(FMath::RoundToDouble(At.X), FMath::RoundToDouble(At.Y)), FText::FromString(Text), Font, Colour);
		static TWeakObjectPtr<const UFont> Any; // the canvas skips text without one, even though it draws with the info above
		if (!Any.IsValid()) Any = LoadObject<UFont>(nullptr, TEXT("/Engine/EngineFonts/Roboto.Roboto"));
		Item.Font = Any.Get();
		if (Colour.GetLuminance() > 0.05f) Item.EnableShadow(FLinearColor(0, 0, 0, 0.75f * Colour.A), FVector2D(Shadow)); // dark letters stand on gold
		Canvas->DrawItem(Item);
	}

	/** Where every letter of a heading begins, and at last where it ends. The canvas knows no space between letters, so they are set one by one. */
	const TArray<float>& Apart(const FString& Text, float Size)
	{
		static TMap<FString, TArray<float>> Known;
		const FString Name = FString::Printf(TEXT("%d %ls"), FMath::RoundToInt(Size * 10), *Text);
		if (const TArray<float>* Is = Known.Find(Name)) return *Is;
		if (Known.Num() > 500) Known.Reset();
		TArray<float>& At = Known.Add(Name);
		const FSlateFontInfo Font = HeadOf(Size);
		const float Space = Size * 0.07f;
		for (int32 i = 0; i < Text.Len(); i++) At.Add(WideOf(Text.Left(i + 1), Font) - WideOf(Text.Mid(i, 1), Font) + i * Space); // so that A and V still stand close
		At.Add(WideOf(Text, Font) + FMath::Max(0, Text.Len() - 1) * Space);
		return At;
	}
}

/** The drawings by their names, each as corners on a field of 512. */
const TArray<TArray<FVector2f>>* Paints::Drawing(const FString& Name, FString* Of)
{
	static TMap<FString, FString> Kinds; // "steel+gold"
	static TMap<FString, int32> Names;
	static TArray<FString> Lines;
	static TMap<int32, TArray<TArray<FVector2f>>> Read;
	if (Lines.IsEmpty())
	{
		if (!FFileHelper::LoadFileToStringArray(Lines, *Interface(TEXT("symbols.txt")))) UE_LOGF(LogPaint, Error, "Missing: %ls", *Interface(TEXT("symbols.txt")));
		if (Lines.IsEmpty()) Lines.Add(FString()); // once is enough
		for (int32 i = 0; i < Lines.Num(); i++)
		{
			FString Ours, Rest;
			if (!Lines[i].Split(TEXT("|"), &Ours, &Rest)) continue;
			TArray<FString> Each;
			Ours.ParseIntoArray(Each, TEXT(" "));
			for (const FString& One : Each)
			{
				FString Name1, Stuff;
				if (One.Split(TEXT(":"), &Name1, &Stuff)) Kinds.Add(Name1, Stuff);
				Names.Add(Stuff.IsEmpty() ? One : Name1, i);
			}
			Lines[i] = Rest;
		}
	}
	const int32* Line = Names.Find(Name);
	if (!Line) return nullptr;
	if (Of) *Of = Kinds.FindRef(Name);
	TArray<TArray<FVector2f>>* Known = Read.Find(*Line);
	if (Known) return Known;
	TArray<TArray<FVector2f>>& Into = Read.Add(*Line);
	TArray<FString> Rounds, Numbers;
	Lines[*Line].ParseIntoArray(Rounds, TEXT("|"));
	for (const FString& Round : Rounds)
	{
		Round.ParseIntoArray(Numbers, TEXT(" "));
		TArray<FVector2f>& Corners = Into.AddDefaulted_GetRef();
		for (int32 n = 0; n + 1 < Numbers.Num(); n += 2) Corners.Add(FVector2f(FCString::Atof(*Numbers[n]), FCString::Atof(*Numbers[n + 1])));
	}
	return &Into;
}

/** How much of each pixel lies inside, for a picture of Size by Size. */
TArray<float> Paints::Covered(const TArray<TArray<FVector2f>>& Rounds, int32 Size)
{
	constexpr int32 Rows = 5; // looked at in each pixel
	TArray<float> Is;
	Is.SetNumZeroed(Size * Size);
	const float Scale = Size / 512.f;
	struct FCross { float X; int32 Way; };
	TArray<FCross> Line;
	for (int32 Row = 0; Row < Size * Rows; Row++)
	{
		const float Y = (Row + 0.5f) / Rows;
		Line.Reset();
		for (const TArray<FVector2f>& Round : Rounds)
			for (int32 i = 0; i < Round.Num(); i++)
			{
				const FVector2f A = Round[i] * Scale, B = Round[(i + 1) % Round.Num()] * Scale;
				if ((A.Y <= Y) != (B.Y <= Y)) Line.Add({ A.X + (B.X - A.X) * (Y - A.Y) / (B.Y - A.Y), A.Y <= Y ? 1 : -1 });
			}
		Line.Sort([](const FCross& A, const FCross& B) { return A.X < B.X; });
		for (int32 i = 0, Deep = 0; i + 1 < Line.Num(); i++)
		{
			Deep += Line[i].Way;
			if (!Deep) continue;
			const float From = FMath::Clamp(Line[i].X, 0.f, (float)Size), To = FMath::Clamp(Line[i + 1].X, 0.f, (float)Size);
			for (int32 X = FMath::FloorToInt(From); X < Size && X < To; X++) Is[Row / Rows * Size + X] += FMath::Max(0.f, FMath::Min(To, X + 1.f) - FMath::Max(From, (float)X)) / Rows;
		}
	}
	return Is;
}

FString Paints::Pretty(const FString& Id)
{
	FString Text = Id.Replace(TEXT("_"), TEXT(" "));
	if (!Text.IsEmpty()) Text[0] = FChar::ToUpper(Text[0]);
	return Text;
}

void APaintedHud::Measure(float Least)
{
	Unit = Canvas->SizeY / 1080.f;
	if (Least > 0) Unit = FMath::Min(Unit, Canvas->SizeX / Least);
	Across = Canvas->SizeX / Unit;
	Lowest = Canvas->SizeY / Unit;
}

/** Outside of a packed game the paint of things is only made ready when somebody first looks at them. */
static bool AllThere()
{
#if WITH_EDITOR
	return !GShaderCompilingManager || !GShaderCompilingManager->IsCompiling();
#else
	return true;
#endif
}

void APaintedHud::PostRender()
{
	Super::PostRender();
	if (!Canvas) return;
	constexpr int32 Rough = 4; // the first frames of a level take long, so nobody should watch them
	if (Leaving > 0) Veil += FApp::GetDeltaTime() / Leaving;
	else if (Fresh < Rough) Fresh++;
	else if (Veil >= 1 && !AllThere() && GetWorld()->GetRealTimeSeconds() < 3) {} // stone without its paint is grey
	else Veil -= FMath::Min(FApp::GetDeltaTime(), 1 / 30.0) / 0.22;
	Veil = FMath::Clamp(Veil, 0.f, 1.f);
	if (Veil <= 0) return;
	Measure();
	Fill(0, 0, Across + 1, 1081, FLinearColor(0, 0, 0, FMath::SmoothStep(0.f, 1.f, Veil)));
}

FLinearColor APaintedHud::ClassColour(const FString& Class)
{
	static const TMap<FString, FLinearColor> Known = [] {
		TMap<FString, FLinearColor> Map;
		const TCHAR* All[][2] = {
			{ TEXT("dawnguard"), TEXT("f0c04a") }, { TEXT("wildkeeper"), TEXT("6fdc5a") }, { TEXT("shadowblade"), TEXT("b98aff") }, { TEXT("pyromancer"), TEXT("ff7a45") }, { TEXT("ranger"), TEXT("45d6c8") },
			{ TEXT("nightfang"), TEXT("e8486a") }, { TEXT("reaver"), TEXT("cf8f5c") }, { TEXT("frostweaver"), TEXT("8fd2ff") }, { TEXT("sunwing"), TEXT("ffe884") }, { TEXT("hexweaver"), TEXT("b9d048") }, { TEXT("revenant"), TEXT("d873f0") },
			{ TEXT("tinker"), TEXT("c9b48c") }, { TEXT("warden"), TEXT("a9bacb") }, { TEXT("painbearer"), TEXT("d79fae") }, { TEXT("tidecaller"), TEXT("4a9cff") }, { TEXT("lightbringer"), TEXT("fff4d0") }, { TEXT("stormkeeper"), TEXT("7d8cff") },
			{ TEXT("dummy"), TEXT("c9a46a") } };
		for (const auto& One : All) Map.Add(One[0], FLinearColor(FColor::FromHex(One[1])));
		for (const auto& One : BossSheets()) Map.Add(One.Key, FLinearColor(FColor::FromHex(One.Value.Colour)));
		return Map;
	}();
	const FLinearColor* Found = Known.Find(Class);
	return Found ? *Found : FLinearColor(0.7f, 0.7f, 0.7f);
}

FLinearColor APaintedHud::QualityColour(int32 Quality)
{
	static const TCHAR* All[] = { TEXT("b8b2a4"), TEXT("62d15a"), TEXT("5aa9ff"), TEXT("c070ff"), TEXT("ffa030") };
	return FLinearColor(FColor::FromHex(All[FMath::Clamp(Quality, 0, 4)]));
}

float APaintedHud::Wide(const FString& Text, int32 Size) const { return WideOf(Text, FontOf(Size * Unit, true)) / Unit; }

void APaintedHud::Say(const FString& Text, float X, float Y, int32 Size, const FLinearColor& Colour, float Align, bool bBold)
{
	const float Up = Letters() ? Size / Points * 0.14f : 0; // these letters sit lower in their line than the engine's, for which all places were chosen
	Write(Canvas, Text, FVector2D(X, Y - Up) * Unit, FontOf(Size * Unit, bBold), Colour, Align, FMath::Max(1, FMath::RoundToInt(Unit)));
}

int32 APaintedHud::Fit(const FString& Text, int32 Size, float Room) const
{
	while (Size > 8 && Wide(Text, Size) > Room) Size--;
	return Size;
}

float APaintedHud::Tell(const FString& Text, float X, float Y, float Room, int32 Size, const FLinearColor& Colour, float Align)
{
	for (const FString& Line : Broken(Text, Size, Room))
	{
		Say(Line, X, Y, Size, Colour, Align, false);
		Y += Size * 1.95f;
	}
	return Y;
}

TArray<FString> APaintedHud::Broken(const FString& Text, int32 Size, float Room) const
{
	TArray<FString> Lines, Words;
	// Keep separate effects and talent alternatives on separate lines.
	if (Text.Contains(TEXT("\n")))
	{
		TArray<FString> Parts;
		Text.ParseIntoArrayLines(Parts, false);
		for (const FString& Part : Parts)
		{
			if (Part.IsEmpty()) Lines.Add(FString());
			else Lines.Append(Broken(Part, Size, Room));
		}
		return Lines;
	}
	Text.ParseIntoArray(Words, TEXT(" "));
	for (const FString& Word : Words)
	{
		if (Lines.Num() && Wide(Lines.Last() + TEXT(" ") + Word, Size) <= Room) Lines.Last() += TEXT(" ") + Word;
		else Lines.Add(Word);
	}
	return Lines;
}

FString APaintedHud::Cut(const FString& Text, int32 Size, float Room) const
{
	if (Wide(Text, Size) <= Room) return Text;
	int32 Long = Text.Len() - 1;
	while (Long > 1 && Wide(Text.Left(Long).TrimEnd() + TEXT("\u2026"), Size) > Room) Long--;
	return Text.Left(Long).TrimEnd() + TEXT("\u2026");
}

// ---- the style ----

UTexture2D* APaintedHud::Made(const FString& Name, int32 W, int32 H, TFunctionRef<float(float X, float Y)> How)
{
	return Painted(Name, W, H, [&How](float X, float Y) { return FColor(255, 255, 255, FMath::RoundToInt(255 * FMath::Clamp(How(X, Y), 0.f, 1.f))); });
}

UTexture2D* APaintedHud::Painted(const FString& Name, int32 W, int32 H, TFunctionRef<FColor(float X, float Y)> How, bool bMany, bool bCrisp)
{
	if (const TObjectPtr<UTexture2D>* Known = Pictures.Find(Name)) return *Known;
	if (Pictures.Num() > 600) Pictures.Reset(); // another window size, over and over
	UTexture2D* Picture = UTexture2D::CreateTransient(W, H, PF_B8G8R8A8);
	if (!Picture) return nullptr;
	Picture->Filter = TF_Bilinear;
	Picture->AddressX = Picture->AddressY = TA_Clamp;
	Picture->NeverStream = true;
	FTexture2DMipMap& Mip = Picture->GetPlatformData()->Mips[0];
	FColor* Into = static_cast<FColor*>(Mip.BulkData.Lock(LOCK_READ_WRITE));
	auto Line = [&](int32 Y) { for (int32 X = 0; X < W; X++) Into[Y * W + X] = How(X + 0.5f, Y + 0.5f); };
	if (bMany) ParallelFor(H, Line);
	else for (int32 Y = 0; Y < H; Y++) Line(Y);
	if (bCrisp) // every pixel a little further from its neighbours
	{
		const TArray<FColor> Soft(Into, W * H);
		for (int32 Y = 1; Y < H - 1; Y++)
			for (int32 X = 1; X < W - 1; X++)
			{
				const int32 At = Y * W + X;
				const FColor &Is = Soft[At], &Up = Soft[At - W], &Down = Soft[At + W], &Left = Soft[At - 1], &Right = Soft[At + 1];
				if (!Up.A || !Down.A || !Left.A || !Right.A) continue; // there is nothing beside an edge
				auto More = [](int32 One, int32 Four) { return (uint8)FMath::Clamp(FMath::RoundToInt(One + 0.4f * (One - Four / 4.f)), 0, 255); };
				Into[At] = FColor(More(Is.R, Up.R + Down.R + Left.R + Right.R), More(Is.G, Up.G + Down.G + Left.G + Right.G), More(Is.B, Up.B + Down.B + Left.B + Right.B), Is.A);
			}
	}
	Mip.BulkData.Unlock();
	Picture->UpdateResource();
	Pictures.Add(Name, Picture);
	return Picture;
}

void APaintedHud::Stamp(UTexture2D* Picture, const FVector2D& At, const FVector2D& Size, const FLinearColor& Colour)
{
	if (!Picture || !Picture->GetResource() || Colour.A <= 0) return;
	FCanvasTileItem Item(At, Picture->GetResource(), Size, Colour);
	Item.BlendMode = SE_BLEND_Translucent;
	Canvas->DrawItem(Item);
}

void APaintedHud::Fill(float X, float Y, float W, float H, const FLinearColor& Colour)
{
	const FVector2D From = Snap(X, Y);
	FVector2D Size = Snap(X + W, Y + H) - From;
	if (W > 0.3f) Size.X = FMath::Max(1.0, Size.X); // thin lines stay
	if (H > 0.3f) Size.Y = FMath::Max(1.0, Size.Y);
	if (Size.X < 1 || Size.Y < 1) return;
	FCanvasTileItem Item(From, Size, Colour);
	Item.BlendMode = SE_BLEND_Translucent;
	Canvas->DrawItem(Item);
}

void APaintedHud::Frame(float X, float Y, float W, float H, float Thick, const FLinearColor& Colour)
{
	Fill(X, Y, W, Thick, Colour); Fill(X, Y + H - Thick, W, Thick, Colour);
	Fill(X, Y + Thick, Thick, H - 2 * Thick, Colour); Fill(X + W - Thick, Y + Thick, Thick, H - 2 * Thick, Colour);
}

void APaintedHud::Shape(TConstArrayView<FVector2D> Corners, const FLinearColor& Colour, float Thick, float Glow)
{
	FBox2D Room(ForceInit);
	for (const FVector2D& Corner : Corners) Room += Corner * Unit;
	const float Around = FMath::CeilToFloat(Glow * Unit) + 1;
	const FVector2D From(FMath::FloorToDouble(Room.Min.X) - Around, FMath::FloorToDouble(Room.Min.Y) - Around);
	const int32 W = FMath::CeilToInt(Room.Max.X - From.X + Around), H = FMath::CeilToInt(Room.Max.Y - From.Y + Around);
	TArray<FVector2f, TInlineAllocator<8>> At;
	FString Name = FString::Printf(TEXT("%.1f %.1f"), Thick * Unit, Glow * Unit);
	for (const FVector2D& Corner : Corners)
	{
		const FVector2D Is = Corner * Unit - From;
		At.Add(FVector2f(FMath::RoundToFloat(Is.X * 4) / 4, FMath::RoundToFloat(Is.Y * 4) / 4)); // quarters of a pixel, so that what moves does not make new pictures without end
		Name += FString::Printf(TEXT(" %.2f %.2f"), At.Last().X, At.Last().Y);
	}
	const float Line = FMath::Max(1.f, Thick * Unit), Light = Glow * Unit;
	Stamp(Made(Name, W, H, [&](float X, float Y)
	{
		float Out = -1e6f; // how far outside, below zero inside
		for (int32 i = 0; i < At.Num(); i++)
		{
			const FVector2f A = At[i], Way = (At[(i + 1) % At.Num()] - A).GetSafeNormal();
			Out = FMath::Max(Out, (X - A.X) * Way.Y - (Y - A.Y) * Way.X);
		}
		if (Light > 0) return Out < 0 ? 0.f : FMath::Square(FMath::Max(0.f, 1 - Out / Light));
		return FMath::Clamp(0.5f - Out, 0.f, 1.f) * (Thick > 0 ? FMath::Clamp(0.5f + Out + Line, 0.f, 1.f) : 1);
	}), From, FVector2D(W, H), Colour);
}

void APaintedHud::Diamond(float X, float Y, float R, const FLinearColor& Colour, float Thick, float Glow)
{
	X = FMath::RoundToFloat(X * Unit) / Unit; Y = FMath::RoundToFloat(Y * Unit) / Unit;
	Shape({ FVector2D(X, Y - R), FVector2D(X + R, Y), FVector2D(X, Y + R), FVector2D(X - R, Y) }, Colour, Thick, Glow);
}

// Opening talents use the painting of the spell they change.
static const FString& TalentPainting(const FString& Name)
{
    static const TMap<FString, FString> Spells = {
        { TEXT("Banked Flame"), TEXT("fireball") },
        { TEXT("Blood Price"), TEXT("slice") },
        { TEXT("Cheap Guard"), TEXT("counter_guard") },
        { TEXT("Cheap Shot"), TEXT("eviscerate") },
        { TEXT("Early Spring"), TEXT("regrowth") },
        { TEXT("Falling Star"), TEXT("dive") },
        { TEXT("First Aid"), TEXT("quick_mend") },
        { TEXT("Last Cut"), TEXT("hack") },
        { TEXT("Last Vigil"), TEXT("bulwark") },
        { TEXT("Rolling Wave"), TEXT("healing_wave") },
        { TEXT("Running Shot"), TEXT("aimed_shot") },
        { TEXT("Second Skin"), TEXT("stone_wall") },
        { TEXT("Soul Tithe"), TEXT("soul_bolt") },
        { TEXT("Storm Watch"), TEXT("storm_shield") },
        { TEXT("Walking Curse"), TEXT("siphon") },
        { TEXT("Wide Scatter"), TEXT("grenade") },
        { TEXT("Winter's End"), TEXT("shatter") },
    };
    if (const FString* Spell = Spells.Find(Name)) return *Spell;
    return Name;
}

void APaintedHud::Tree(const TArray<FTwig>& Twigs, float X, float Y, float W, float H, float TipX)
{
	TArray<TArray<const FTwig*>> Rows;
	for (const FTwig& One : Twigs)
	{
		if (Rows.Num() <= One.Row) Rows.SetNum(One.Row + 1);
		Rows[One.Row].Add(&One);
	}
	if (Rows.IsEmpty()) return;
	const float Tall = FMath::Min(H / Rows.Num(), 130.f), R = FMath::Min(Tall * 0.3f, 40.f), Letters = Tall < 100 ? 11 : 12;
	auto Along = [&](int32 Row, int32 i) { return X + W * (i + 0.5f) / Rows[Row].Num(); };
	// the lines: down from each, across, and down to each of the next
	for (int32 Row = 0; Row + 1 < Rows.Num(); Row++)
	{
		const TArray<const FTwig*>&From = Rows[Row], &To = Rows[Row + 1];
		if (From.IsEmpty() || To.IsEmpty()) continue;
		const float Start = Y + Row * Tall + 2 * R + Letters + 8, End = Y + (Row + 1) * Tall, Cross = (Start + End) / 2;
		auto Lines = [&](bool bLit)
		{
			float Left = 1e6f, Right = -1e6f;
			int32 Above = 0, Below = 0;
			auto Reach = [&](float At) { Left = FMath::Min(Left, At); Right = FMath::Max(Right, At); };
			for (int32 i = 0; i < From.Num(); i++) if (!bLit || From[i]->bOn) { Above++; Reach(Along(Row, i)); }
			for (int32 i = 0; i < To.Num(); i++) if (!bLit || To[i]->bOn) { Below++; Reach(Along(Row + 1, i)); }
			if (!Above || !Below) return;
			const float Thick = bLit ? 2 : 1;
			const FLinearColor Colour = bLit ? Faded(Glint, 0.9f * Shown) : Faded(Bronze, 0.8f * Shown);
			for (int32 i = 0; i < From.Num(); i++) if (!bLit || From[i]->bOn) Fill(Along(Row, i) - Thick / 2, Start, Thick, Cross - Start, Colour);
			for (int32 i = 0; i < To.Num(); i++) if (!bLit || To[i]->bOn) Fill(Along(Row + 1, i) - Thick / 2, Cross, Thick, End - Cross, Colour);
			Fill(Left - Thick / 2, Cross - Thick / 2, Right - Left + Thick, Thick, Colour);
		};
		Lines(false);
		Lines(true); // the way that was chosen
	}
	for (int32 Row = 0; Row < Rows.Num(); Row++)
	{
		bool bTaken = false, bWaits = Rows[Row].Num() > 1;
		for (const FTwig* One : Rows[Row]) { bTaken |= One->bOn; bWaits &= One->bOpen && !One->bOn && One->Do; }
		if (bWaits) // for the player to choose
		{
			const float Top = Y + Row * Tall - 7, High = 2 * R + Letters + 20;
			Fill(X, Top, W, High, Faded(Glint, 0.13f * Shown));
			Frame(X, Top, W, High, 2, Faded(Glint, Shown));
		}
		for (int32 i = 0; i < Rows[Row].Num(); i++)
		{
			const FTwig& One = *Rows[Row][i];
			const float At = Along(Row, i), Top = Y + Row * Tall, Each = FMath::Min(W / Rows[Row].Num(), 170.f), High = 2 * R + Letters + 8;
			const bool bCan = One.bOpen && One.Do, bOver = Over(At - Each / 2, Top, Each, High);
			if (bCan) Spot(At - Each / 2, Top, Each, High, One.Do);
			const bool bNew = bCan && !bTaken; // can be taken
			const float Lit = Shown * (One.bOn || bOver || bNew ? 1 : One.bOpen ? 0.78f : 0.52f); // what was not chosen steps back
			if (One.bPicked) Slab(At - Each / 2, Top - 7, Each, High + 12, 8, ESlab::Rim, Glint, Shown);
			Gem(At, Top + R, R, TalentPainting(One.Name), One.bOn || (bWaits && bOver) ? Glint : bNew || (bOver && bCan) ? Brass : Bronze, One.bOn || (bWaits && bOver), Lit);
			for (int32 n = 0; One.Ranks > 1 && n < One.Ranks; n++) Diamond(At + R + 14 + n * 18, Top + R, 6, Faded(n < One.Rank ? Glint : bCan ? Brass : Hair, Lit), n < One.Rank ? 0 : 1.5f);
			Say(One.Name, At, Top + 2 * R + 2, Fit(One.Name, Letters, Each - 8), Faded(One.bOn ? Glint : bOver || bNew ? White : Grey, Shown), 0.5f);
			if (!One.bOpen && !i) // from which level on
			{
				Symbol(TEXT("key/lock"), X + 8, Top + R - 8, 18, Faded(Grey, Shown));
				Say(FString::FromInt(One.OpensAt), X + 8, Top + R + 2, 12, Faded(Grey, Shown), 0.5f);
			}
			if (bOver)
			{
				Tip(One.Name, One.Text, TipX - 360, Top);
				if (!One.Next.IsEmpty()) TipRow(TEXT("stat/power"), TEXT("Next rank"), One.Next);
			}
		}
	}
}

void APaintedHud::Gem(float X, float Y, float R, const FString& Name, const FLinearColor& Line, bool bLit, float Strength)
{
	if (Name.StartsWith(TEXT("class/")) || Name.StartsWith(TEXT("boss/"))) { Crest(Name, X, Y, R, bLit, Strength); return; }
	const FVector2D At = Snap(X, Y) / Unit;
	if (R >= 14 && Picture(PaintingFor(Name), At.X - R, At.Y - R, 2 * R, 2 * R, Strength, true, 0, Name)) { Mount(X, Y, R, Line, bLit, Strength); return; } // smaller ones are clearer as a drawing
	Diamond(X, Y, R, Faded(Plate, 0.95f * Strength));
	Mount(X, Y, R, Line, bLit, Strength);
	Symbol(Name, X, Y, R * 0.98f, Faded(White, Strength), TEXT("key/talent"));
}

void APaintedHud::Card(float X, float Y, float W, float H, float Cut, const FLinearColor& Colour, float Thick)
{
	const FVector2D A = Snap(X, Y) / Unit, B = Snap(X + W, Y + H) / Unit;
	Shape({ A, FVector2D(B.X, A.Y), FVector2D(B.X, B.Y - Cut), FVector2D(B.X - Cut, B.Y), FVector2D(A.X, B.Y) }, Colour, Thick);
}

void APaintedHud::Slant(float X, float Y, float W, float H, const FLinearColor& Colour)
{
	const float End = FMath::Min(H * 0.32f, 10.f);
	if (W <= End) return;
	const FVector2D From = Snap(X, Y), To = Snap(X + W - End, Y + H);
	const int32 Pixels = FMath::Max(1, FMath::RoundToInt(End * Unit)), Rows = To.Y - From.Y;
	if (Rows < 1) return;
	Fill(X, Y, W - End, H, Colour);
	Stamp(Made(FString::Printf(TEXT("slant %d %d"), Pixels, Rows), Pixels, Rows, [=](float PX, float PY) { return 0.5f + (Rows - PY - PX) * UE_INV_SQRT_2; }), FVector2D(To.X, From.Y), FVector2D(Pixels, Rows), Colour);
}

void APaintedHud::VisitDot(float X, float Y)
{
	Stamp(Painted(TEXT("visit dot"), 48, 48, [](float U, float V)
	{
		const float R = FMath::Sqrt(FMath::Square(U - 24) + FMath::Square(V - 24));
		return R < 14 ? FColor(248, 59, 49) : R < 17 ? FColor(255, 213, 163) : R < 23 ? FColor(10, 14, 18, 220) : FColor::Transparent;
	}), Snap(X - 12, Y - 12), FVector2D(24 * Unit), FLinearColor::White);
}

void APaintedHud::Shine(float X, float Y, float R, const FLinearColor& Colour)
{
	Stamp(Made(TEXT("shine"), 128, 128, [](float PX, float PY) { return FMath::Square(FMath::Max(0.f, 1 - FMath::Sqrt(FMath::Square(PX - 64) + FMath::Square(PY - 64)) / 64)); }), Snap(X - R, Y - R), FVector2D(2 * R * Unit), Colour);
}

void APaintedHud::Fade(float X, float Y, float W, float H, const FLinearColor& Colour, bool bDown)
{
	const FVector2D From = Snap(X, Y);
	Stamp(Made(bDown ? TEXT("fade down") : TEXT("fade up"), 1, 128, [bDown](float, float PY) { return FMath::SmoothStep(0.f, 1.f, bDown ? 1 - PY / 128 : PY / 128); }), From, Snap(X + W, Y + H) - From, Colour);
}

void APaintedHud::Symbol(const FString& Name, float X, float Y, float Size, const FLinearColor& Colour, const FString& Else)
{
	FString Is = Filed(Name);
	if (!Drawing(Is)) Is = Filed(Else);
	const TArray<TArray<FVector2f>>* Rounds = Drawing(Is);
	if (!Rounds) return;
	const int32 Pixels = FMath::Max(8, FMath::RoundToInt(Size * Unit));
	const FString Known = FString::Printf(TEXT("%ls %d"), *Is, Pixels);
	TArray<float> Part;
	if (!Pictures.Contains(Known)) Part = Covered(*Rounds, Pixels);
	UTexture2D* Drawn = Painted(Known, Pixels, Pixels, [&](float PX, float PY)
	{
		const float Alpha = Part[int32(PY) * Pixels + int32(PX)];
		const float Stroke = Brush(PX / Pixels, PY / Pixels);
		const uint8 Light = FMath::Clamp(FMath::RoundToInt(246 - 35 * PY / Pixels + Stroke * 35), 0, 255);
		return FColor(Light, Light, Light, FMath::RoundToInt(255 * FMath::Clamp(Alpha, 0.f, 1.f)));
	}, false);
	const FVector2D At(FMath::RoundToDouble(X * Unit - Pixels / 2.f), FMath::RoundToDouble(Y * Unit - Pixels / 2.f));
	Stamp(Drawn, At, FVector2D(Pixels), Colour);
}

void APaintedHud::Tile(const FString& Name, float X, float Y, float Size, const FLinearColor& Line, float Strength, const FString& Else)
{
	const float Left = X - Size / 2, Top = Y - Size / 2;
	if (!Picture(PaintingFor(Name), Left, Top, Size, Size, Strength, false, 0, Name))
	{
		Fill(Left, Top, Size, Size, Faded(Night, Strength));
		Symbol(Name, X, Y, Size * 0.72f, Faded(White, Strength), Else);
	}
	Frame(Left, Top, Size, Size, Size > 40 ? 1.5f : 1, Faded(Line, Line.A * Strength));
}

float APaintedHud::HeadWide(const FString& Text, float Size, bool bWide) const { return (bWide ? Apart(Text.ToUpper(), Size * Unit).Last() : WideOf(Text, HeadOf(Size * Unit))) / Unit; }

void APaintedHud::Head(const FString& Text, float X, float Y, float Size, const FLinearColor& Colour, float Align, bool bWide)
{
	const float Shadow = FMath::Max(1, FMath::RoundToInt(Unit));
	const FVector2D From = FVector2D(X, Y - Size * 0.37f) * Unit;
	const FSlateFontInfo Font = HeadOf(Size * Unit);
	if (!bWide) { Write(Canvas, Text, From, Font, Colour, Align, Shadow); return; }
	const FString Big = Text.ToUpper();
	const TArray<float>& At = Apart(Big, Size * Unit);
	for (int32 i = 0; i < Big.Len(); i++)
		if (Big[i] != TEXT(' ')) Write(Canvas, Big.Mid(i, 1), From + FVector2D(At[i] - At.Last() * Align, 0), Font, Colour, 0, Shadow);
}

void APaintedHud::Thin(float X, float Y, float W, float Part, const FLinearColor& Colour, float More, float H)
{
	const float Has = W * FMath::Clamp(Part, 0.f, 1.f), Then = W * FMath::Clamp(Part + More, 0.f, 1.f);
	Fill(X, Y, W, H, Faded(FLinearColor::White, 0.14f * Shown));
	Fill(X, Y, FMath::Min(Has, Then), H, Colour);
	if (More > 0) Fill(X + Has, Y, Then - Has, H, Faded(Better, Shown));
	else if (More < 0) Fill(X + Then, Y, Has - Then, H, Faded(Worse, Shown));
}

float APaintedHud::KeyBox(float X, float Y, const FString& Key, const FLinearColor& Colour, float H)
{
	const float W = FMath::Max(24.f, Wide(Key, 10) + 14);
	const bool bOnGold = Colour.GetLuminance() < 0.05f;
	Fill(X + 1, Y, W - 2, H, Faded(Hex(bOnGold ? TEXT("3a2f1c") : TEXT("45464b")), Colour.A)); // a key cap, a little darker at its foot
	Fill(X, Y + 1, W, H - 2, Faded(Hex(bOnGold ? TEXT("3a2f1c") : TEXT("45464b")), Colour.A));
	Fill(X + 1, Y + H - 2, W - 2, 2, Faded(Hex(bOnGold ? TEXT("2a2114") : TEXT("2b2c30")), Colour.A));
	Say(Key, X + W / 2, Y + H / 2 - 8, 10, bOnGold ? Faded(Glint, Colour.A) : Colour, 0.5f);
	return W;
}

void APaintedHud::DrawReview(const TArray<RfReview>& Events, float X, float Y, float W, int32& PageIndex)
{
	Section(TEXT("Dispels"), X, Y, W);
	if (Events.IsEmpty())
	{
		Say(TEXT("No dispels, missed effects or deaths recorded for this fight."), X, Y + 64, 15, Grey);
		return;
	}
	struct FHealerLine { int32 Count = 0, Unsafe = 0; float Delay = 0; };
	TMap<int32, FHealerLine, TInlineSetAllocator<8>> Totals;
	int32 Missed = 0, DeathCount = 0;
	for (const RfReview& Event : Events)
	{
		if (Event.Result == 3) { DeathCount++; continue; }
		if (Event.Result >= 2) { Missed++; continue; }
		FHealerLine& Line = Totals.FindOrAdd(Event.Healer);
		Line.Count++;
		Line.Delay += Event.Delay;
		Line.Unsafe += Event.Result;
	}
	Say(FString::Printf(TEXT("Raid    %d expired or lost on death    /    %d %s"), Missed, DeathCount, DeathCount == 1 ? TEXT("death") : TEXT("deaths")), X + W, Y + 3, 14, Glint, 1);
	Y += 54;
	for (const auto& Pair : Totals)
	{
		const FHealerLine& H = Pair.Value;
		Say(FRules::Text(Pair.Key), X + 12, Y, 15, White);
		Say(FString::Printf(TEXT("%d dispelled      %.1fs average      %d unsafe"), H.Count, H.Delay / H.Count, H.Unsafe), X + W, Y, 14, H.Unsafe ? Worse : Better, 1);
		Y += 32;
	}
	Y += 16;
	Section(TEXT("What happened"), X, Y, W);
	const int32 Rows = FMath::Max(1, FMath::FloorToInt((1000 - Y - 50) / 42));
	const int32 Pages = FMath::DivideAndRoundUp(Events.Num(), Rows);
	PageIndex = FMath::Clamp(PageIndex, 0, Pages - 1);
	if (Pages > 1)
	{
		Press(X + W - 260, Y, 90, 34, TEXT("Prev"), Spot(X + W - 260, Y, 90, 34, [&PageIndex] { PageIndex = FMath::Max(0, PageIndex - 1); }), PageIndex > 0);
		Say(FString::Printf(TEXT("%d / %d"), PageIndex + 1, Pages), X + W - 130, Y + 5, 13, Grey, 0.5f);
		Press(X + W - 90, Y, 90, 34, TEXT("Next"), Spot(X + W - 90, Y, 90, 34, [&PageIndex, Pages] { PageIndex = FMath::Min(Pages - 1, PageIndex + 1); }), PageIndex + 1 < Pages);
	}
	Y += 50;
	for (int32 i = PageIndex * Rows; i < FMath::Min(Events.Num(), (PageIndex + 1) * Rows); i++, Y += 42)
	{
		const RfReview& E = Events[i];
		const int32 S = FMath::Max(0, FMath::FloorToInt(E.At));
		const TCHAR* Labels[] = { TEXT("Dispel"), TEXT("Unsafe"), TEXT("Expired"), TEXT("Killed by"), TEXT("Died with") };
		const FString Detail = E.Result <= 1 ? FString::Printf(TEXT("%s    %.1fs"), *FRules::Text(E.Healer), E.Delay) : FString();
		if (i % 2 == 0) Fill(X, Y, W, 40, Faded(Plate, 0.65f));
		Say(FString::Printf(TEXT("%d:%02d"), S / 60, S % 60), X + 10, Y + 8, 14, Grey);
		Say(FRules::Text(E.Target), X + W * 0.11f, Y + 8, Fit(FRules::Text(E.Target), 14, W * 0.18f), White);
		Say(Labels[FMath::Clamp(E.Result, 0, 4)], X + W * 0.3f, Y + 8, 14, E.Result == 0 ? Better : E.Result == 2 ? Brass : Worse);
		Say(FRules::Text(E.Effect), X + W * 0.46f, Y + 8, Fit(FRules::Text(E.Effect), 14, W * 0.28f), White);
		if (!Detail.IsEmpty()) Say(Detail, X + W - 10, Y + 8, Fit(Detail, 14, W * 0.23f), Grey, 1);
	}
}

void APaintedHud::Section(const FString& Text, float X, float Y, float W)
{
	if (!Text.IsEmpty())
	{
		Diamond(X + 8, Y + 10, 8, Faded(Brass, Shown), 1.5f);
		Diamond(X + 8, Y + 10, 3, Faded(Glint, Shown));
		Head(Text, X + 28, Y, 26, Faded(Glint, Shown));
	}
	Fill(X, Y + 33, W, 1, Faded(Brass, 0.45f * Shown));
}

void APaintedHud::Press(float X, float Y, float W, float H, const FString& Text, bool bOver, bool bCan, bool bMain)
{
	const bool bGold = bMain && bCan;
	Slab(X, Y, W, H, FMath::Min(13.f, H * 0.24f), bGold ? ESlab::Main : bCan ? ESlab::Button : ESlab::Dull, bOver && bCan ? Glint : FLinearColor::Transparent, Shown);
	const float Size = FMath::Min(H * 0.42f, bMain ? 26.f : 22.f), Room = HeadWide(Text, Size), Fits = Room > W - 24 ? Size * (W - 24) / Room : Size;
	Head(Text, X + W / 2, Y + (H - Fits * 0.7f) / 2, Fits, Faded(bGold ? OnGold : bOver && bCan ? FLinearColor::White : White, Shown * (bCan ? 1 : 0.45f)), 0.5f);
}

float APaintedHud::Coins(int32 Count, float X, float Y, int32 Size, const FLinearColor& Colour, float Align)
{
	const FString Text = FString::FormatAsNumber(Count);
	const float Coin = Size * 1.9f, W = Coin + 6 + Wide(Text, Size), Left = X - W * Align;
	Relic(TEXT("key/coins"), Left + Coin / 2, Y + Size * 0.86f, Coin, Colour.A);
	Say(Text, Left + Coin + 6, Y, Size, Colour);
	return W;
}

void APaintedHud::Priced(float X, float Y, float W, float H, const FString& Text, int32 Price, bool bOver, bool bCan, bool bMain)
{
	if (!Price) { Press(X, Y, W, H, Text, bOver, bCan, bMain); return; }
	Press(X, Y, W, H, FString(), bOver && bCan, bCan, bMain);
	const int32 Size = FMath::Min(16, FMath::RoundToInt(H * 0.28f));
	const float Big = FMath::Min(H * 0.4f, bMain ? 26.f : 22.f), Long = Text.IsEmpty() ? 0 : HeadWide(Text, Big) + 18, All = Long + Size * 1.9f + 6 + Wide(FString::FormatAsNumber(Price), Size), Left = X + (W - All) / 2;
	const FLinearColor Colour = Faded(bMain && bCan ? OnGold : bOver && bCan ? FLinearColor::White : White, Shown * (bCan ? 1 : 0.45f));
	if (!Text.IsEmpty()) Head(Text, Left, Y + (H - Big * 0.7f) / 2, Big, Colour);
	Coins(Price, Left + Long, Y + H / 2 - Size * 0.86f, Size, Colour);
}

void APaintedHud::Sheet(float X, float Y, float W, float H) { Slab(X, Y, W, H, 20, ESlab::Page, FLinearColor::Transparent, Shown); }

void APaintedHud::Halves(const FString& Name, FString& First, FString& Second)
{
	if (!Name.Split(TEXT(", "), &First, &Second)) { First = Name; Second.Empty(); }
}

FLinearColor APaintedHud::StatColour(const FString& Key)
{
	if (Key == TEXT("stat/main/1")) return Hex(TEXT("ff665a"));
	if (Key == TEXT("stat/main/2")) return Hex(TEXT("61e589"));
	if (Key == TEXT("stat/main/3")) return Hex(TEXT("579aff"));
	if (Key == TEXT("stat/spirit")) return Hex(TEXT("8de6ff"));
	if (Key == TEXT("stat/haste")) return Hex(TEXT("ffeb50"));
	if (Key == TEXT("role/0")) return Hex(TEXT("74e1d6"));
	if (Key == TEXT("stat/crit")) return Hex(TEXT("ff963c"));
	if (Key == TEXT("stat/power")) return Hex(TEXT("eec273"));
	if (Key == TEXT("trait/rotation") || Key == TEXT("lead/off")) return Hex(TEXT("c697ff"));
	if (Key == TEXT("trait/footwork") || Key == TEXT("lead/late")) return Hex(TEXT("46e3bf"));
	if (Key == TEXT("trait/awareness") || Key == TEXT("lead/attention")) return Hex(TEXT("ffbc85"));
	if (Key == TEXT("trait/discipline")) return Hex(TEXT("9baeff"));
	if (Key == TEXT("trait/composure") || Key == TEXT("lead/cool")) return Hex(TEXT("4edbec"));
	if (Key == TEXT("trait/greed")) return Hex(TEXT("dfeb83"));
	if (Key == TEXT("habit/mood")) return Hex(TEXT("ff87b1"));
	return FLinearColor::White;
}

void APaintedHud::StatTile(const FString& Key, float X, float Y, float Size)
{
	const FLinearColor Tint = StatColour(Key);
	Slab(X, Y, Size, Size, 4, ESlab::Dull, Tint, Shown);
	Fill(X + 2, Y + 2, Size - 4, Size - 4, Faded(Tint, .18f * Shown));
	Symbol(Key, X + Size / 2, Y + Size / 2, Size - 7, Faded(Tint, Shown));
}

void APaintedHud::ItemStats(const RfItem& Item, float X, float Y, float Width)
{
	static const TCHAR* Kinds[] = { TEXT("stat/power"), TEXT("stat/crit"), TEXT("stat/stamina"), TEXT("stat/spirit"), TEXT("stat/haste"), TEXT("role/0") };
	const int32 Values[] = { Item.Power, Item.Crit, Item.Stamina, Item.Spirit, Item.Haste, Item.Armour };
	int32 Lines = 0;
	for (int32 Value : Values) if (Value > 0) ++Lines;
	if (!Lines && Item.Text)
	{
		const FString Effect = FRules::Text(Item.Text);
		Say(Effect, X, Y, Fit(Effect, 12, Width), Faded(Glint, Shown), .5f);
		return;
	}
	const bool bWrap = Lines > 2 && Width < Lines * 61;
	const int32 Columns = bWrap ? (Lines + 1) / 2 : Lines;
	const bool bCompact = bWrap || Width < Columns * 70;
	const float Step = FMath::Min(78.f, Width / FMath::Max(1, Columns));
	int32 Index = 0;
	for (int32 i = 0; i < UE_ARRAY_COUNT(Values); ++i)
	{
		if (Values[i] <= 0) continue;
		const int32 Row = Index / Columns;
		const int32 AcrossRow = FMath::Min(Columns, Lines - Row * Columns);
		const float At = X + (Index % Columns - (AcrossRow - 1) / 2.f) * Step;
		const float Top = Y + (bWrap ? Row * 18 - 5 : 0);
		const FString Key = !i && Item.Main ? FString::Printf(TEXT("stat/main/%d"), Item.Main) : FString(Kinds[i]);
		const FString Text = FString::Printf(TEXT("+%d%ls"), Values[i], i == 1 || i == 4 || i == 5 ? TEXT("%") : TEXT(""));
		const float Icon = bCompact ? 15 : 20;
		const int32 Size = Fit(Text, bCompact ? 10 : 12, Step - Icon - 4);
		const float Left = At - (Icon + 3 + Wide(Text, Size)) / 2;
		Symbol(Key, Left + Icon / 2, Top + 9, Icon, Faded(StatColour(Key), Shown));
		Say(Text, Left + Icon + 3, Top + (bCompact ? 0 : -1), Size, Faded(White, Shown));
		++Index;
	}
}

void APaintedHud::ItemCard(const RfItem& Item, float X, float Y, float W, float H, bool bLit)
{
	const FString Name = FRules::Text(Item.Name);
	const float Middle = X + W / 2, High = H - 88;
	Slab(X, Y, W, H, 16, bLit ? ESlab::Chosen : ESlab::Dull, FLinearColor::Transparent, Shown);
	Treasure(Item, X + 3, Y + 3, W - 6, High - 3, FMath::Min(W, High) * 0.84f);
	const FLinearColor Edge = bLit ? Glint : Hex(TEXT("968873"));
	if (Item.Level > 0 && High >= 90)
	{
		Diamond(X + 27, Y + 27, 24, Faded(Night, 0.94f * Shown));
		Diamond(X + 27, Y + 27, 24, Faded(Edge, Shown), 1.5f);
		Say(FString::FromInt(Item.Level), X + 27, Y + 18, 13, Faded(White, Shown), 0.5f);
	}
	Slab(X, Y, W, H, 16, ESlab::Rim, Edge, Shown * (bLit ? 1.f : 0.68f));
	Fill(X + 15, Y + H - 49, W - 30, 1, Faded(QualityColour(Item.Quality), 0.32f * Shown));
	Diamond(Middle, Y + H - 49, 3, Faded(QualityColour(Item.Quality), Shown));
	if (Fit(Name, 12, W - 18) > 10) Say(Name, Middle, Y + H - 78, Fit(Name, 12, W - 18), Faded(White, Shown), 0.5f);
	else // two lines sooner than tiny letters
	{
		const TArray<FString> Lines = Broken(Name, 11, W - 18);
		for (int32 i = 0; i < FMath::Min(2, Lines.Num()); i++) Say(Lines[i], Middle, Y + H - 86 + i * 20, Fit(Lines[i], 11, W - 18), Faded(White, Shown), 0.5f);
	}
	ItemStats(Item, Middle, Y + H - 40, W - 12);
	if (Over(X, Y, W, H)) ItemTip(Item, Middle - 170, Y + H + 8);
}

void APaintedHud::ItemTip(const RfItem& Item, float X, float Y)
{
	static const TCHAR* Names[] = { TEXT("main stat"), TEXT("Strength"), TEXT("Agility"), TEXT("Intellect") };
	Tip(FRules::Text(Item.Name), Item.Text ? FRules::Text(Item.Text) : FString(), X, Y);
	const int32 Main = FMath::Clamp(Item.Main, 0, 3);
	if (Item.Power) TipRows.Add({ Main ? FString::Printf(TEXT("stat/main/%d"), Main) : FString(TEXT("stat/power")), FString::Printf(TEXT("+%d %ls"), Item.Power, Names[Main]),
		FString::Printf(TEXT("+%d%% base damage and healing.%ls"), Item.Power, Main ? TEXT("") : TEXT(" Adapts to the wearer's main stat.")) });
	if (Item.Armour) TipRows.Add({ TEXT("role/0"), FString::Printf(TEXT("+%d%% base health"), Item.Armour), TEXT("From armour on chest or leg gear. Adds to Stamina.") });
	if (Item.Crit) TipRows.Add({ TEXT("stat/crit"), FString::Printf(TEXT("+%d%% crit"), Item.Crit), TEXT("Raises critical chance. Critical hits and heals start at 180%.") });
	if (Item.Stamina) TipRows.Add({ TEXT("stat/stamina"), FString::Printf(TEXT("+%d stamina"), Item.Stamina), FString::Printf(TEXT("+%.3g%% of base health. Adds to armour."), Item.Stamina * 1.5f) });
	if (Item.Spirit) TipRows.Add({ TEXT("stat/spirit"), FString::Printf(TEXT("+%d spirit"), Item.Spirit), FString::Printf(TEXT("%d more mana a minute, out of 100. Only for those who use mana."), Item.Spirit) });
	if (Item.Haste) TipRows.Add({ TEXT("stat/haste"), FString::Printf(TEXT("+%d%% haste"), Item.Haste), TEXT("Attacks, casts and everything over time are that much faster.") });
}

void APaintedHud::Strip()
{
	Slab(-20, -20, Across + 40, 98, 0, ESlab::Beam);
	Fill(0, 77, Across, 2, Faded(Bronze, Shown));
}

float APaintedHud::NavTab(float X, const FString& Key, const FString& Text, bool bOn, TFunction<void()> Do, bool bRight)
{
	const float Room = Key.IsEmpty() ? 0 : FMath::Max(24.f, Wide(Key, 10) + 14) + 12, W = 20 + Room + HeadWide(Text, 24) + 20;
	if (bRight) X -= W;
	const bool bOver = Spot(X, 0, W, 78, MoveTemp(Do));
	if (bOn)
	{
		Swash(X - 8, 8, W + 16, 63, Faded(Hex(TEXT("b83f25")), Shown));
		Fill(X + 10, 76, W - 20, 2, Faded(Glint, Shown));
		Diamond(X + W / 2, 77, 6, Faded(Glint, Shown));
	}
	else if (bOver) Swash(X - 4, 10, W + 8, 58, Faded(Brass, 0.35f * Shown));
	if (Room > 0) KeyBox(X + 20, 27, Key, Faded(bOn ? Glint : White, Shown));
	Head(Text, X + 20 + Room, 31, 24, Faded(bOn || bOver ? FLinearColor::White : Grey, Shown));
	return bRight ? X - 8 : X + W + 8;
}

void APaintedHud::DrawTip()
{
	DrawInspect();
	if (TipTitle.IsEmpty()) { TipRows.Reset(); TipFoot = 0; return; }
	constexpr float Room = 300;
	const TArray<FString> Lines = Broken(TipText, 11, Room);
	const float W = Room + 40;
	float H = 52 + Lines.Num() * 22 + (Lines.Num() ? 10 : 0);
	TArray<TArray<FString>> Means;
	for (const FTipRow& One : TipRows) H += 34 + Means.Add_GetRef(Broken(One.Means, 11, Room - 34)).Num() * 20;
	const float X = FMath::Clamp(TipAt.X, 12.0, Across - W - 12.0), Y = FMath::Clamp(TipFoot > 0 ? TipFoot - H : (float)TipAt.Y, 12.f, 1068 - H);
	Slab(X, Y, W, H, 8, ESlab::Key);
	Say(TipTitle, X + 20, Y + 14, 13, FLinearColor::White);
	for (int32 i = 0; i < Lines.Num(); i++) Say(Lines[i], X + 20, Y + 46 + i * 22, 11, Grey, 0, false);
	float Down = Y + 48 + Lines.Num() * 22 + (Lines.Num() ? 6 : 0);
	for (int32 i = 0; i < TipRows.Num(); i++)
	{
		Fill(X + 20, Down - 5, Room, 1, Faded(Hair, .65f));
		Symbol(TipRows[i].Drawn, X + 31, Down + 11, 22, StatColour(TipRows[i].Drawn));
		Say(TipRows[i].Gives, X + 54, Down, 12, White);
		for (int32 k = 0; k < Means[i].Num(); k++) Say(Means[i][k], X + 54, Down + 23 + k * 20, 11, Grey, 0, false);
		Down += 34 + Means[i].Num() * 20;
	}
	TipRows.Reset();
	TipFoot = 0;
	TipTitle.Empty();
}

bool APaintedHud::Over(float X, float Y, float W, float H) const
{
	const AHandPlayer* Hand = Cast<AHandPlayer>(PlayerOwner);
	return Hand && FBox2D(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + H) * Unit).IsInside(Hand->Mouse);
}

bool APaintedHud::Spot(float X, float Y, float W, float H, TFunction<void()> Do)
{
	Spots.Add({ FBox2D(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + H) * Unit), MoveTemp(Do) });
	return Over(X, Y, W, H);
}

bool APaintedHud::Click(const FVector2D& Pixel)
{
	for (int32 i = Spots.Num() - 1; i >= 0; i--) if (Spots[i].Where.IsInside(Pixel)) { const TFunction<void()> Do = Spots[i].Do; Do(); return true; } // the last one drawn is on top
	return false;
}

// ---- drag and drop ----

void APaintedHud::Lift(float X, float Y, float W, float H, FName Kind, int32 Which, TFunction<void(float, float)> Draw)
{
	FLoad& One = Loads.AddDefaulted_GetRef();
	One.Where = FBox2D(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + H) * Unit);
	One.Kind = Kind;
	One.Which = Which;
	One.Draw = MoveTemp(Draw);
}

void APaintedHud::Land(float X, float Y, float W, float H, FName Kind, TFunction<void(int32)> Do)
{
	if (Carries(Kind)) Frame(X, Y, W, H, Over(X, Y, W, H) ? 3 : 1, Faded(Over(X, Y, W, H) ? Glint : Brass, Shown)); // here it can go
	Landings.Add({ FBox2D(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + H) * Unit), Kind, MoveTemp(Do) });
}

void APaintedHud::Grab(const FVector2D& Pixel)
{
	Load = FLoad();
	for (int32 i = Loads.Num() - 1; i >= 0; i--) if (Loads[i].Where.IsInside(Pixel)) { Load = Loads[i]; Load.From = Pixel; return; }
}

void APaintedHud::LetGo(const FVector2D& Pixel)
{
	const FLoad Had = Load;
	Load = FLoad();
	if (!Had.bMoves) return;
	for (int32 i = Landings.Num() - 1; i >= 0; i--)
		if (Landings[i].Kind == Had.Kind && Landings[i].Where.IsInside(Pixel)) { const TFunction<void(int32)> Do = Landings[i].Do; Do(Had.Which); return; }
}

void APaintedHud::DrawLoad()
{
	const AHandPlayer* Hand = Cast<AHandPlayer>(PlayerOwner);
	if (!Hand || !Load.Draw) return;
	if (!Load.bMoves) Load.bMoves = FVector2D::Distance(Load.From, Hand->Mouse) > 8 * Unit; // a click is no drag
	if (!Load.bMoves) return;
	// Draw the pinned slots beneath the dragged item and suppress the old item's tooltip.
	if (Inspected.Id) DrawInspect();
	TipTitle.Empty();
	Load.Draw(Hand->Mouse.X / Unit, Hand->Mouse.Y / Unit);
}

// ---- settings ----

bool APaintedHud::ClickOptions(const FVector2D& Pixel)
{
	Listening = 0;
	for (const FSetting& Setting : Settings) if (Setting.Where.IsInside(Pixel)) { const TFunction<bool()> Do = Setting.Do; return Do(); }
	return !OptionsPage.IsInside(Pixel);
}

void APaintedHud::HearKey(const FKey& Key)
{
	if (Key == EKeys::Escape || Key == EKeys::LeftMouseButton || FFightKeys::Get().Set((EButton)Listening, Key)) Listening = 0;
}

void APaintedHud::DrawKeys(float X, float Y, float W, const FVector2D& Mouse)
{
	const TArray<FFightKeys::FBind>& All = FFightKeys::Get().All();
	constexpr int32 Rows = 13;
	constexpr float Step = 36, Gap = 30;
	const float Each = (W - 2 * Gap) / 3;
	for (int32 i = 0; i < All.Num(); i++)
	{
		const float Left = X + i / Rows * (Each + Gap), Top = Y + i % Rows * Step;
		const FBox2D Where(Snap(Left, Top), Snap(Left + Each, Top + Step));
		const int32 What = (int32)All[i].What;
		const bool bWaits = Listening == What, bOver = Where.IsInside(Mouse);
		if (bWaits || bOver) Fill(Left, Top, Each, Step, Faded(bWaits ? Brass : FLinearColor::White, bWaits ? 0.22f : 0.06f));
		Fill(Left, Top + Step - 1, Each, 1, Faded(Hair, 0.5f));
		Say(All[i].Name, Left + 10, Top + 7, 12, bWaits || bOver ? FLinearColor::White : White);
		const FString Key = bWaits ? FString(TEXT("Press a key")) : FFightKeys::Get().Label(All[i].What);
		KeyBox(Left + Each - 8 - FMath::Max(24.f, Wide(Key, 10) + 14), Top + 6, Key, bWaits ? Glint : White);
		Settings.Add({ Where, [this, What] { Listening = What; return false; } });
	}
	const float Low = Y + Rows * Step + 22;
	const struct { const TCHAR* Key; const TCHAR* Does; } Fixed[] = { { TEXT("Shift 1-5"), TEXT("One raider") }, { TEXT("Ctrl 1-5"), TEXT("A group") }, { TEXT("Alt + drag"), TEXT("Move a button") } };
	float Along = X + 10;
	for (const auto& One : Fixed)
	{
		Along += KeyBox(Along, Low + 6, One.Key, White) + 10;
		Say(One.Does, Along, Low + 8, 12, Grey);
		Along += Wide(One.Does, 12) + 28;
	}
	const FBox2D Back(Snap(X + W - 150, Low), Snap(X + W, Low + 36));
	const bool bBack = Back.IsInside(Mouse);
	Press(X + W - 150, Low, 150, 36, TEXT("Reset keys"), bBack);
	Settings.Add({ Back, [] { FFightKeys::Get().Reset(); return false; } });

	Fill(X, Low + 62, W, 1, Faded(Hair, 0.7f));
	Say(TEXT("Main bar"), X + 10, Low + 88, 16, White);
	constexpr float Pick = 84;
	for (int32 i = FFightKeys::Least; i <= FFightKeys::Most; i++)
	{
		const float Left = X + W - (FFightKeys::Most - i + 1) * (Pick + 8) + 8;
		const FBox2D Where(Snap(Left, Low + 78), Snap(Left + Pick, Low + 126));
		const bool bOn = FFightKeys::Get().Main() == i;
		Slab(Left, Low + 78, Pick, 48, 8, bOn ? ESlab::Chosen : ESlab::Dull, Where.IsInside(Mouse) && !bOn ? Brass : FLinearColor::Transparent);
		Say(FString::FromInt(i), Left + Pick / 2, Low + 90, 13, bOn ? FLinearColor::White : Grey, 0.5f);
		Settings.Add({ Where, [i] { FFightKeys::Get().SetMain(i); return false; } });
	}
}

void APaintedHud::DrawSaves(float X, float Y, float W, float H, const FVector2D& Mouse)
{
	// read when the page opens, and not in every frame
	static TArray<FSave> All;
	static uint64 Last = 0;
	if (!Last || GFrameCounter > Last + 1)
	{
		All = FGuild::Saves();
		SavesPage = DeleteGame = 0;
		SaveNotice.Reset();
	}
	Last = GFrameCounter;
	constexpr int32 Rows = 6;
	constexpr float Step = 98, Tall = 86;
	const bool bCan = CanSwitch();
	const FDateTime Now = FDateTime::Now();
	for (int32 n = 0; n < Rows && SavesPage * Rows + n < All.Num(); n++)
	{
		const FSave& One = All[SavesPage * Rows + n];
		const float Top = Y + n * Step;
		Slab(X, Top, W, Tall, 10, One.bPlaying ? ESlab::Chosen : ESlab::Dull);
		const FString Own = One.Has.Own ? FRules::Text(One.Has.Own) : FString();
		const FString Guild = One.Has.Name ? FRules::Text(One.Has.Name) : FString();
		const FString Label = FString::Printf(TEXT("Game %d   "), One.Number) + Guild + (Own.IsEmpty() ? FString() : TEXT("   /   ") + Own);
		Say(Cut(Label, 16, W - 420), X + 24, Top + 16, 16, FLinearColor::White);
		Say(One.bDamaged ? FString(TEXT("This file is damaged.")) : FString::Printf(TEXT("%d raiders, best level %d, %d %ls beaten, %ls"), One.Has.Raiders, One.Has.Level, One.Has.Bosses, One.Has.Bosses == 1 ? TEXT("boss") : TEXT("bosses"), *FRules::Text(One.Has.Hall)), X + 24, Top + 47, 12, One.bDamaged ? Worse : Grey, 0, false);
		const int32 Days = (Now.GetDate() - One.Played.GetDate()).GetDays();
		const FString Day = Days == 0 ? FString(TEXT("Today")) : Days == 1 ? FString(TEXT("Yesterday")) : One.Played.ToString(TEXT("%d.%m.%Y"));
		const float Right = X + W - 20;
		const FBox2D Action(Snap(Right - 264, Top + 19), Snap(Right - 138, Top + 67));
		const FBox2D Remove(Snap(Right - 126, Top + 19), Snap(Right, Top + 67));
		if (DeleteGame == One.Number)
		{
			Press(Right - 264, Top + 19, 126, 48, TEXT("Confirm"), Action.IsInside(Mouse), bCan);
			Press(Right - 126, Top + 19, 126, 48, TEXT("Cancel"), Remove.IsInside(Mouse));
			Settings.Add({ Remove, [this] { DeleteGame = 0; SaveNotice.Reset(); return false; } });
			if (bCan) Settings.Add({ Action, [this, Number = One.Number, bActive = One.bPlaying]
			{
				if (!CanSwitch() || DeleteGame != Number) return false;
				DeleteGame = 0;
				const FSave* Other = All.FindByPredicate([](const FSave& S) { return !S.bPlaying && !S.bDamaged; });
				if (!FGuild::Archive(Number, bActive && Other ? Other->Number : 0))
				{
					SaveNotice = TEXT("Could not delete the save. Check file permissions.");
					return false;
				}
				Last = 0;
				if (bActive) { Switched(); return true; }
				All = FGuild::Saves();
				Last = GFrameCounter;
				SavesPage = FMath::Min(SavesPage, FMath::Max(0, (All.Num() - 1) / Rows));
				SaveNotice = FString::Printf(TEXT("Game %d moved to Deleted Saves."), Number);
				return false;
			} });
			continue;
		}
		Say(Day + One.Played.ToString(TEXT(", %H:%M")), Right - 282, Top + 32, 12, Grey, 1, false);
		const bool bLoads = bCan && !DeleteGame && !One.bDamaged;
		if (One.bPlaying) Say(TEXT("Playing now"), Right - 201, Top + 31, 13, Glint, 0.5f);
		else
		{
			Press(Right - 264, Top + 19, 126, 48, TEXT("Load"), Action.IsInside(Mouse), bLoads);
			if (bLoads) Settings.Add({ Action, [this, Number = One.Number] { if (!FGuild::Load(Number)) return false; Switched(); return true; } });
		}
		Press(Right - 126, Top + 19, 126, 48, TEXT("Delete"), Remove.IsInside(Mouse), bCan && !DeleteGame);
		if (bCan && !DeleteGame) Settings.Add({ Remove, [this, Number = One.Number, bActive = One.bPlaying]
		{
			DeleteGame = Number;
			SaveNotice = FString::Printf(TEXT("Delete Game %d? "), Number);
			const FSave* Other = All.FindByPredicate([](const FSave& S) { return !S.bPlaying && !S.bDamaged; });
			if (!bActive) SaveNotice += TEXT("A copy will stay in Deleted Saves.");
			else if (Other) SaveNotice += FString::Printf(TEXT("Game %d will open."), Other->Number);
			else SaveNotice += TEXT("A new game will start.");
			return false;
		} });
	}
	const int32 Pages = FMath::DivideAndRoundUp(All.Num(), Rows);
	for (int32 i = 0; Pages > 1 && i < Pages; i++)
	{
		const float DX = X + W / 2 + (i - (Pages - 1) / 2.f) * 34, DY = Y + Rows * Step + 8;
		const FBox2D Where(Snap(DX - 16, DY - 16), Snap(DX + 16, DY + 16));
		Diamond(DX, DY, 7, i == SavesPage || Where.IsInside(Mouse) ? Glint : Bronze);
		if (!DeleteGame) Settings.Add({ Where, [this, i] { SavesPage = i; return false; } });
	}
	const float Low = Y + H - 60;
	const FBox2D New(Snap(X + W - 300, Low), Snap(X + W, Low + 60));
	Press(X + W - 300, Low, 300, 60, TEXT("New game"), New.IsInside(Mouse), bCan && !DeleteGame, true);
	if (!SaveNotice.IsEmpty()) Say(SaveNotice, X, Low + 20, 14, DeleteGame ? Worse : Glint);
	else Say(bCan ? TEXT("A new game starts from nothing. The others stay here.") : TEXT("You can change games in the lounge."), X, Low + 20, 12, bCan ? Grey : Glint, 0, false);
	if (bCan && !DeleteGame) Settings.Add({ New, [this] { if (!FGuild::Begin()) return false; Switched(); return true; } });
}

void APaintedHud::DrawMechanics(float X, float Y, float W)
{
	struct FEntry { const TCHAR* Icon; const TCHAR* Label; const TCHAR* Note; };
	static const FEntry Stats[] = {
		{ TEXT("stat/power"), TEXT("Main stat"), TEXT("Each class uses one. +1 adds 1% base damage and healing.") },
		{ TEXT("stat/main/1"), TEXT("Strength"), TEXT("All tanks, Reaver and Sunwing.") },
		{ TEXT("stat/main/2"), TEXT("Agility"), TEXT("Ranger, Revenant, Shadowblade and Nightfang.") },
		{ TEXT("stat/main/3"), TEXT("Intellect"), TEXT("All healers, Pyromancer, Tinker, Hexweaver and Frostweaver.") },
		{ TEXT("stat/crit"), TEXT("Crit"), TEXT("Critical hits and heals land for 180%. Some talents raise hits to 200%.") },
		{ TEXT("stat/haste"), TEXT("Haste"), TEXT("+1% speeds up attacks, casts and periodic effects by 1%.") },
		{ TEXT("stat/stamina"), TEXT("Stamina"), TEXT("+1 adds 1.5% of base health.") },
		{ TEXT("stat/spirit"), TEXT("Spirit"), TEXT("+1 restores 1 extra mana per minute for mana users.") }
	};
	static const FEntry Gear[] = {
		{ TEXT("role/0"), TEXT("Armour"), TEXT("Chest and leg gear add 1% base health per item level.") },
		{ TEXT("slot/3"), TEXT("Rings"), TEXT("Any class can wear a ring. Its main stat adapts to the wearer.") },
		{ TEXT("slot/4"), TEXT("Trinkets"), TEXT("One slot per raider. Some grant only a special effect.") },
		{ TEXT("trait/footwork"), TEXT("Paw Print in Amber"), TEXT("Run 15% faster. Only the strongest passive speed bonus applies.") },
		{ TEXT("trait/composure"), TEXT("First Howl"), TEXT("Gain 25% less stress from damage, pressure and setbacks.") },
		{ TEXT("key/chest"), TEXT("Awarding gear"), TEXT("Gear binds to the wearer. Replaced items sell automatically.") },
		{ TEXT("order/14"), TEXT("Undo"), TEXT("Take back the last award before leaving the loot screen.") }
	};
	static const FEntry Habits[] = {
		{ TEXT("trait/rotation"), TEXT("Rotation"), TEXT("Choose the right spells and leave fewer gaps between casts.") },
		{ TEXT("trait/footwork"), TEXT("Footwork"), TEXT("Move faster and waste less time repositioning.") },
		{ TEXT("trait/awareness"), TEXT("Awareness"), TEXT("Spot danger, enemy casts and new enemies sooner.") },
		{ TEXT("trait/discipline"), TEXT("Discipline"), TEXT("Follow orders sooner and remember calls longer.") },
		{ TEXT("trait/composure"), TEXT("Composure"), TEXT("Gain less stress when taking damage.") },
		{ TEXT("trait/greed"), TEXT("Greed"), TEXT("Greedy raiders risk a hit to finish a cast.") },
		{ TEXT("habit/mood"), TEXT("Mood"), TEXT("Below 50, raiders react later and pause longer between casts.") },
		{ TEXT("order/24"), TEXT("Stress"), TEXT("High stress slows reactions and makes movement less reliable.") }
	};
	static const FEntry Combat[] = {
		{ TEXT("lead/cool"), TEXT("Calls"), TEXT("Warn before danger. Too early and raiders forget.") },
		{ TEXT("lead/late"), TEXT("Voice"), TEXT("Calling too often can briefly silence you.") },
		{ TEXT("lead/attention"), TEXT("Co-leader"), TEXT("Book one fight at the War Table (B) or ten in Guild (G). Wipes count. They take a share of wins.") },
		{ TEXT("call/2"), TEXT("Kick"), TEXT("Interrupt an enemy cast. Healers cannot kick.") },
		{ TEXT("order/10"), TEXT("Spread"), TEXT("Move apart to avoid hitting teammates.") },
		{ TEXT("order/11"), TEXT("Gather"), TEXT("Move together to share damage or meet a group requirement.") },
		{ TEXT("order/9"), TEXT("Bloodlust"), TEXT("Once per fight, gain 20% Haste for 27 seconds.") }
	};

	const float Column = (W - 40) / 2;
	const auto Group = [this, Column](const TCHAR* Title, float Left, float Top, TConstArrayView<FEntry> Entries)
	{
		Section(Title, Left, Top, Column);
		float At = Top + 42;
		for (const FEntry& Entry : Entries)
		{
			StatTile(Entry.Icon, Left, At + 4, 33);
			Say(Entry.Label, Left + 44, At, 14, White);
			Say(Entry.Note, Left + 44, At + 21, Fit(Entry.Note, 12, Column - 44), Grey, 0, false);
			At += 46;
		}
	};
	Group(TEXT("Stats"), X, Y, Stats);
	Group(TEXT("Habits"), X + Column + 40, Y, Habits);
	Group(TEXT("Equipment"), X, Y + 420, Gear);
	Group(TEXT("Combat"), X + Column + 40, Y + 420, Combat);
}

void APaintedHud::DrawOptions(const FVector2D& Mouse)
{
	FOptions& Options = FOptions::Get();
	Curves = Options.bCurve;
	Pilots = Options.bPilot;
	Smooth = FMath::Lerp(Smooth, (float)FApp::GetDeltaTime() * 1000, 0.05f);
	struct FRow { const TCHAR* Name; const TCHAR* Note; int32* What; TArray<TPair<const TCHAR*, int32>> Picks; };
	const FRow Rows[] = {
		{ TEXT("Graphics"), TEXT("The biggest difference for your graphics card."), &Options.Quality, { { TEXT("Low"), 0 }, { TEXT("Medium"), 1 }, { TEXT("High"), 2 }, { TEXT("Best"), 3 } } },
		{ TEXT("Shadows"), TEXT("Auto follows Graphics. Performance caps shadows at Medium and reduces fog. Off removes dynamic shadows."), &Options.Shadows, { { TEXT("Auto"), -1 }, { TEXT("Performance"), 1 }, { TEXT("Off"), 0 } } },
		{ TEXT("Picture"), TEXT("Draws the world with fewer pixels. Text and buttons stay sharp."), &Options.Picture, { { TEXT("60%"), 60 }, { TEXT("75%"), 75 }, { TEXT("85%"), 85 }, { TEXT("Full"), 100 } } },
		{ TEXT("Window"), TEXT("Borderless fills the screen too, and lets you change to other programs faster."), &Options.Window, { { TEXT("Fullscreen"), 0 }, { TEXT("Borderless"), 1 }, { TEXT("Window"), 2 } } },
		{ TEXT("Frame limit"), TEXT("Fewer frames a second, a cooler and quieter computer."), &Options.Frames, { { TEXT("30"), 30 }, { TEXT("60"), 60 }, { TEXT("90"), 90 }, { TEXT("120"), 120 }, { TEXT("None"), 0 } } },
		{ TEXT("Fight speed"), TEXT("Slower gives you more time to think. The fight stays the same."), &Options.Pace, { { TEXT("50%"), 50 }, { TEXT("70%"), 70 }, { TEXT("85%"), 85 }, { TEXT("Full"), 100 } } },
		{ TEXT("Music"), TEXT("Plays from the pull until the fight is over."), &Options.Music, { { TEXT("Off"), 0 }, { TEXT("25%"), 25 }, { TEXT("50%"), 50 }, { TEXT("75%"), 75 }, { TEXT("Full"), 100 } } },
		{ TEXT("Buttons"), TEXT("Step by step brings a few new ones with every stage. The basics are only the calls and orders."), &Options.Buttons, { { TEXT("Step by step"), 0 }, { TEXT("The basics"), 1 }, { TEXT("All of them"), 2 } } },
		{ TEXT("First fight tips"), TEXT("Pause the first Brannoch fight for instructions. Skip keeps combat warnings on and applies to new guilds too."), &Options.Tips, { { TEXT("Show"), 1 }, { TEXT("Skip"), 0 } } },
		{ TEXT("Timing curve"), TEXT("On every timer: how well a call would work at each moment."), &Curves, { { TEXT("On"), 1 }, { TEXT("Off"), 0 } } },
		{ TEXT("Autopilot"), TEXT("For testing: a script can lead the fight. In the game, hire a co-leader at the war table instead."), &Pilots, { { TEXT("Off"), 0 }, { TEXT("On"), 1 } } },
	};
	constexpr float W = 1000;
	const float H = CanArrange() ? 1018 : 920;
	const float X = (Across - W) / 2, Y = (Lowest - H) / 2, Was = Shown;
	Shown = 1;
	Settings.Reset();
	OptionsPage = FBox2D(Snap(X, Y), Snap(X + W, Y + H));
	Fill(0, 0, Across, Lowest, FLinearColor(0, 0, 0, 0.5f));
	Sheet(X, Y, W, H);
	Head(TEXT("Settings"), X + 40, Y + 36, 34, FLinearColor::White);
	float Along = X + 80 + HeadWide(TEXT("Settings"), 34);
	const TCHAR* Pages[] = { TEXT("Game"), TEXT("Keys"), TEXT("Saves"), TEXT("Mechanics"), TEXT("Close game") };
	for (int32 i = 0; i < (int32)UE_ARRAY_COUNT(Pages); i++)
	{
		const float Long = HeadWide(Pages[i], 18) + 26;
		const FBox2D Where(Snap(Along, Y + 26), Snap(Along + Long, Y + 70));
		Head(Pages[i], Along + 13, Y + 42, 18, i == OptionsTab ? Glint : Where.IsInside(Mouse) ? FLinearColor::White : Grey);
		if (i == OptionsTab) Fill(Along + 12, Y + 67, Long - 24, 2, Brass);
		Settings.Add({ Where, [this, i] { OptionsTab = i; DeleteGame = 0; SaveNotice.Reset(); return false; } });
		Along += Long;
	}
	Say(FString::Printf(TEXT("%.0f fps"), 1000 / FMath::Max(1.f, Smooth)), Along + 20, Y + 38, 12, Grey, 0, false);
	const float Room = 24 + 12 + HeadWide(TEXT("Close"), 22);
	const FBox2D Shut(Snap(X + W - 54 - Room, Y + 26), Snap(X + W - 26, Y + 70));
	KeyBox(X + W - 40 - Room, Y + 36, TEXT("O"), White);
	Head(TEXT("Close"), X + W - 40 - Room + 36, Y + 41, 22, Shut.IsInside(Mouse) ? FLinearColor::White : White);
	Settings.Add({ Shut, [] { return true; } });
	if (OptionsTab == 3) { DrawMechanics(X + 40, Y + 102, W - 80); Shown = Was; return; }
	if (OptionsTab == 4)
	{
		const float Mid = X + W / 2, Top = Y + H / 2;
		Head(TEXT("Close game?"), Mid, Top - 92, 30, Glint, .5f);
		Say(TEXT("You will return to the desktop. A fight in progress cannot be resumed."), Mid, Top - 40, 15, White, .5f);
		const FBox2D Back(Snap(Mid - 252, Top + 20), Snap(Mid - 12, Top + 76));
		const FBox2D Quit(Snap(Mid + 12, Top + 20), Snap(Mid + 252, Top + 76));
		Press(Mid - 252, Top + 20, 240, 56, TEXT("Cancel"), Back.IsInside(Mouse));
		Press(Mid + 12, Top + 20, 240, 56, TEXT("Close game"), Quit.IsInside(Mouse));
		Settings.Add({ Back, [this] { OptionsTab = 0; return false; } });
		Settings.Add({ Quit, [] { FPlatformMisc::RequestExit(false); return true; } });
		Shown = Was;
		return;
	}
	if (OptionsTab == 1) { DrawKeys(X + 40, Y + 92, W - 80, Mouse); DrawTip(); Shown = Was; return; }
	if (OptionsTab == 2) { DrawSaves(X + 40, Y + 106, W - 80, H - 146, Mouse); Shown = Was; return; }
	float Down = Y + 112;
	for (const FRow& Row : Rows)
	{
		Fill(X + 40, Down, W - 80, 1, Faded(Hair, 0.7f));
		Say(Row.Name, X + 40, Down + 26, 16, White);
		if (FBox2D(Snap(X + 40, Down), Snap(X + 250, Down + 71)).IsInside(Mouse)) Tip(Row.Name, Row.Note, X - 100, Down + 80);
		constexpr float Gap = 8, All = 620;
		const float Each = (All - (Row.Picks.Num() - 1) * Gap) / Row.Picks.Num();
		float At = X + W - 40 - All;
		for (const auto& Pick : Row.Picks)
		{
			const FBox2D Where(Snap(At, Down + 16), Snap(At + Each, Down + 64));
			const bool bOn = *Row.What == Pick.Value, bOver = Where.IsInside(Mouse);
			Slab(At, Down + 16, Each, 48, 8, bOn ? ESlab::Chosen : ESlab::Dull, bOver && !bOn ? Brass : FLinearColor::Transparent);
			Say(Pick.Key, At + Each / 2, Down + 28, 13, bOn ? FLinearColor::White : Grey, 0.5f);
			Settings.Add({ Where, [this, What = Row.What, To = Pick.Value]
			{
				*What = To;
				FOptions& Now = FOptions::Get();
				Now.bCurve = Curves != 0;
				Now.bPilot = Pilots != 0;
				Now.Apply();
				Now.Save();
				return false;
			} });
			At += Each + Gap;
		}
		Down += 71;
	}
	if (CanArrange())
	{
		Fill(X + 40, Down, W - 80, 1, Faded(Hair, 0.7f));
		Say(TEXT("Fight screen"), X + 40, Down + 26, 16, White);
		constexpr float All = 620;
		const FBox2D Where(Snap(X + W - 40 - All, Down + 16), Snap(X + W - 40, Down + 64));
		Press(X + W - 40 - All, Down + 16, All, 48, TEXT("Move anything"), Where.IsInside(Mouse));
		Settings.Add({ Where, [this] { StartArranging(); return true; } });
	}
	DrawTip();
	Shown = Was;
}
