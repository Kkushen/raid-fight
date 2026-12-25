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
			const TPair<const TCHAR*, const TCHAR*> Files[] = { { TEXT("Regular"), TEXT("Fonts/OpenSans-400.ttf") }, { TEXT("Bold"), TEXT("Fonts/OpenSans-600.ttf") }, { TEXT("Head"), TEXT("Fonts/Jost-400.ttf") }, { TEXT("Press"), TEXT("Fonts/Jost-500.ttf") }, { TEXT("Old"), TEXT("Fonts/Almendra-Bold.ttf") } };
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
	/** Of a page of iron. Larger, because most of its letters are small ones. Numbers look strange in it, so they stay plain. */
	FSlateFontInfo OldOf(const FString& Text, float Size)
	{
		for (const TCHAR Letter : Text) if (FChar::IsAlpha(Letter)) return FontOf(TEXT("Old"), Size * Points * 1.18f);
		return FontOf(TEXT("Bold"), Size * Points * 0.9f);
	}

	double WideOf(const FString& Text, const FSlateFontInfo& Font) { return FSlateApplication::Get().GetRenderer()->GetFontMeasureService()->Measure(Text, Font).X; }

	void Write(UCanvas* Canvas, const FString& Text, FVector2D At, const FSlateFontInfo& Font, const FLinearColor& Colour, float Align, float Shadow)
	{
		if (Align > 0) At.X -= WideOf(Text, Font) * Align;
		FCanvasTextItem Item(FVector2D(FMath::RoundToDouble(At.X), FMath::RoundToDouble(At.Y)), FText::FromString(Text), Font, Colour);
		static TWeakObjectPtr<const UFont> Any; // the canvas skips text without one, even though it draws with the info above
		if (!Any.IsValid()) Any = LoadObject<UFont>(nullptr, TEXT("/Engine/EngineFonts/Roboto.Roboto"));
		Item.Font = Any.Get();
		Item.EnableShadow(FLinearColor(0, 0, 0, 0.75f * Colour.A), FVector2D(Shadow));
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

void APaintedHud::Measure()
{
	Unit = Canvas->SizeY / 1080.f;
	Across = Canvas->SizeX / Unit;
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

void APaintedHud::Box(float X, float Y, float W, float H, const FLinearColor& Colour)
{
	const FVector2D From = Snap(X, Y);
	FVector2D Size = Snap(X + W, Y + H) - From;
	if (W > 0.3f) Size.X = FMath::Max(1.0, Size.X); // thin lines stay
	if (H > 0.3f) Size.Y = FMath::Max(1.0, Size.Y);
	if (Size.X < 1 || Size.Y < 1) return;
	FCanvasTileItem Item(From, Size, FLinearColor(Colour.R * Colour.R * 0.9f + Colour.R * 0.35f, Colour.G * Colour.G * 0.9f + Colour.G * 0.35f, Colour.B * Colour.B * 0.9f + Colour.B * 0.35f, Colour.A)); // deeper than the plain colour
	Item.BlendMode = SE_BLEND_Translucent;
	Canvas->DrawItem(Item);
}

void APaintedHud::Outline(float X, float Y, float W, float H, float Thick, const FLinearColor& Colour)
{
	Box(X, Y, W, Thick, Colour); Box(X, Y + H - Thick, W, Thick, Colour);
	Box(X, Y + Thick, Thick, H - 2 * Thick, Colour); Box(X + W - Thick, Y + Thick, Thick, H - 2 * Thick, Colour);
}

void APaintedHud::Bar(float X, float Y, float W, float H, float Part, const FLinearColor& Colour)
{
	Box(X - 2, Y - 2, W + 4, H + 4, Edge);
	Box(X - 1, Y - 1, W + 2, H + 2, FLinearColor(Ink.R, Ink.G, Ink.B, 1));
	const float Full = W * FMath::Clamp(Part, 0.f, 1.f);
	Box(X, Y, Full, H, Colour);
	Box(X, Y, Full, H * 0.42f, FLinearColor(1, 1, 1, 0.07f));
	Box(X, Y + H * 0.8f, Full, H * 0.2f, FLinearColor(0, 0, 0, 0.22f));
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
	TArray<FString> Words;
	Text.ParseIntoArray(Words, TEXT(" "));
	FString Line;
	for (const FString& Word : Words)
	{
		const FString Longer = Line.IsEmpty() ? Word : Line + TEXT(" ") + Word;
		if (Wide(Longer, Size) <= Room) { Line = Longer; continue; }
		Say(Line, X, Y, Size, Colour, Align, false);
		Y += Size * 1.95f;
		Line = Word;
	}
	Say(Line, X, Y, Size, Colour, Align, false);
	return Y + Size * 1.95f;
}

// ---- the style ----

UTexture2D* APaintedHud::Made(const FString& Name, int32 W, int32 H, TFunctionRef<float(float X, float Y)> How)
{
	return Painted(Name, W, H, [&How](float X, float Y) { return FColor(255, 255, 255, FMath::RoundToInt(255 * FMath::Clamp(How(X, Y), 0.f, 1.f))); });
}

UTexture2D* APaintedHud::Painted(const FString& Name, int32 W, int32 H, TFunctionRef<FColor(float X, float Y)> How, bool bMany)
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
			const float Lit = Shown * (One.bOn || bOver || bWaits ? 1 : One.bOpen && !bTaken ? 0.75f : 0.35f); // what was not chosen steps back
			Gem(At, Top + R, R, One.Name, One.bOn || (bWaits && bOver) ? Glint : bWaits || (bOver && bCan) ? Brass : Bronze, One.bOn || (bWaits && bOver), Lit);
			Say(One.Name, At, Top + 2 * R + 2, Fit(One.Name, Letters, Each - 8), Faded(One.bOn ? Glint : White, Lit), 0.5f);
			if (!One.bOpen && !i) // from which level on
			{
				Symbol(TEXT("key/lock"), X + 8, Top + R - 8, 18, Faded(Grey, Shown));
				Say(FString::FromInt(One.OpensAt), X + 8, Top + R + 2, 12, Faded(Grey, Shown), 0.5f);
			}
			if (bOver) Tip(One.Name, One.Text, TipX - 360, Top);
		}
	}
}

void APaintedHud::Gem(float X, float Y, float R, const FString& Name, const FLinearColor& Line, bool bLit, float Strength)
{
	if (Name.StartsWith(TEXT("class/")) || Name.StartsWith(TEXT("boss/"))) { Crest(Name, X, Y, R, bLit, Strength); return; }
	if (bLit) Diamond(X, Y, R, Faded(Glint, 0.55f * Strength), 0, R * 0.45f);
	const FVector2D At = Snap(X, Y) / Unit;
	const FVector2D Corners[] = { FVector2D(At.X, At.Y - R), FVector2D(At.X + R, At.Y), FVector2D(At.X, At.Y + R), FVector2D(At.X - R, At.Y) };
	if (R >= 20 && Picture(TEXT("Spells/") + Filed(Name), At.X - R, At.Y - R, 2 * R, 2 * R, Strength, true)) // smaller ones are clearer as a drawing
	{
		if (bIron) Iron(Corners, EIron::Rim, bLit ? Glint : Line, Strength);
		else Diamond(X, Y, R, Faded(bLit ? Glint : Line, Strength), bLit ? 3 : 2);
		return;
	}
	if (bIron && R > 13) Iron(Corners, EIron::Dull, bLit ? Glint : Line, Strength);
	else
	{
		Diamond(X, Y, R, Faded(Night, 0.92f * Strength));
		Diamond(X, Y, R, Faded(bLit ? Glint : Line, Strength), bLit ? 2.5f : 1.5f);
	}
	Symbol(Name, X, Y, R * 0.98f, Faded(White, Strength), TEXT("key/talent"));
}

void APaintedHud::Card(float X, float Y, float W, float H, float Cut, const FLinearColor& Colour, float Thick)
{
	const FVector2D A = Snap(X, Y) / Unit, B = Snap(X + W, Y + H) / Unit;
	Shape({ A, FVector2D(B.X, A.Y), FVector2D(B.X, B.Y - Cut), FVector2D(B.X - Cut, B.Y), FVector2D(A.X, B.Y) }, Colour, Thick);
}

void APaintedHud::Slant(float X, float Y, float W, float H, const FLinearColor& Colour)
{
	const float End = H * 0.32f;
	if (W <= End) return;
	const FVector2D From = Snap(X, Y), To = Snap(X + W - End, Y + H);
	const int32 Pixels = FMath::Max(1, FMath::RoundToInt(End * Unit)), Rows = To.Y - From.Y;
	if (Rows < 1) return;
	Fill(X, Y, W - End, H, Colour);
	Stamp(Made(FString::Printf(TEXT("slant %d %d"), Pixels, Rows), Pixels, Rows, [=](float PX, float PY) { return 0.5f + (1 - PY / Rows) * Pixels - PX; }), FVector2D(To.X, From.Y), FVector2D(Pixels, Rows), Colour);
}

void APaintedHud::Ring(float X, float Y, float R, float Thick, float Part, const FLinearColor& Colour)
{
	const int32 Size = FMath::CeilToInt(2 * R * Unit) + 2, Steps = FMath::RoundToInt(FMath::Clamp(Part, 0.f, 1.f) * 100);
	const float Middle = Size / 2.f, Out = R * Unit, Line = FMath::Max(1.f, Thick * Unit);
	if (!Steps) return;
	Stamp(Made(FString::Printf(TEXT("ring %d %.1f %d"), Size, Line, Steps), Size, Size, [=](float PX, float PY)
	{
		const float Far = FMath::Sqrt(FMath::Square(PX - Middle) + FMath::Square(PY - Middle));
		float Turn = FMath::Atan2(PX - Middle, Middle - PY) / UE_TWO_PI;
		if (Turn < 0) Turn += 1;
		return FMath::Clamp(Out + 0.5f - Far, 0.f, 1.f) * FMath::Clamp(Far - Out + Line + 0.5f, 0.f, 1.f) * (Steps == 100 ? 1 : FMath::Clamp((Steps / 100.f - Turn) * UE_TWO_PI * Out + 0.5f, 0.f, 1.f));
	}), FVector2D(FMath::RoundToDouble(X * Unit - Middle), FMath::RoundToDouble(Y * Unit - Middle)), FVector2D(Size), Colour);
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
	UTexture2D* Drawn = Made(Known, Pixels, Pixels, [&](float PX, float PY) { return Part[(int32)PY * Pixels + (int32)PX]; });
	const FVector2D At(FMath::RoundToDouble(X * Unit - Pixels / 2.f), FMath::RoundToDouble(Y * Unit - Pixels / 2.f));
	if (bIron && Size > 15) // cut into the metal
	{
		const double Deep = Size > 34 ? 2 : 1;
		Stamp(Drawn, At + FVector2D(1, Deep), FVector2D(Pixels), FLinearColor(0.9f, 0.8f, 0.65f, 0.16f * Colour.A));
		Stamp(Drawn, At - FVector2D(1, Deep), FVector2D(Pixels), FLinearColor(0, 0, 0, 0.9f * Colour.A));
	}
	Stamp(Drawn, At, FVector2D(Pixels), Colour);
}

float APaintedHud::HeadWide(const FString& Text, float Size, bool bWide) const { return (bIron ? WideOf(Text, OldOf(Text, Size * Unit)) : bWide ? Apart(Text.ToUpper(), Size * Unit).Last() : WideOf(Text, HeadOf(Size * Unit))) / Unit; }

void APaintedHud::Head(const FString& Text, float X, float Y, float Size, const FLinearColor& Colour, float Align, bool bWide)
{
	const float Shadow = FMath::Max(1, FMath::RoundToInt(Unit));
	if (bIron)
	{
		const FSlateFontInfo Old = OldOf(Text, Size * Unit);
		Write(Canvas, Text, FVector2D(X, Y - Size * 0.46f) * Unit, Old, Colour, Align, Shadow + (Size > 30));
		return;
	}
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

float APaintedHud::KeyBox(float X, float Y, const FString& Key, const FLinearColor& Colour)
{
	const float W = FMath::Max(24.f, Wide(Key, 10) + 14);
	if (bIron) Iron(X, Y, W, 24, 3, EIron::Key, FLinearColor::Transparent, Colour.A);
	else { Fill(X, Y, W, 24, Faded(Night, 0.8f * Colour.A)); Frame(X, Y, W, 24, 1, Faded(Colour, 0.8f)); }
	Say(Key, X + W / 2, Y + 4, 10, Colour, 0.5f);
	return W;
}

void APaintedHud::Section(const FString& Text, float X, float Y, float W)
{
	Head(Text, X, Y, 26, Faded(White, Shown));
	if (bIron) { Fill(X, Y + 33, W, 2, Faded(FLinearColor::Black, 0.75f * Shown)); Fill(X, Y + 35, W, 1, Faded(FLinearColor::White, 0.13f * Shown)); } // a groove
	else Fill(X, Y + 33, W, 1, Faded(Hair, Shown));
}

void APaintedHud::Press(float X, float Y, float W, float H, const FString& Text, bool bOver, bool bCan)
{
	const float Lit = Shown * (bCan ? 1 : 0.35f);
	if (bIron)
	{
		const float Cut = H > 65 ? 20 : FMath::Min(8.f, H * 0.18f);
		Iron(X, Y, W, H, Cut, bCan ? H > 65 ? EIron::Coal : EIron::Button : EIron::Dull, bOver ? Glint : FLinearColor::Transparent, Shown, H > 65);
		if (bOver && bCan) Fade(X + Cut, Y + 5, W - 2 * Cut, H - 10, Faded(Hex(TEXT("ff9a4a")), 0.22f * Lit));
	}
	else
	{
		Fill(X, Y, W, H, Faded(Hex(TEXT("2a2018")), Lit));
		Fade(X, Y, W, H, Faded(Brass, (bOver ? 0.45f : 0.16f) * Lit));
		Frame(X, Y, W, H, 2, Faded(bOver ? Glint : Brass, Lit));
	}
	const float Size = FMath::Min(H * 0.42f, 28.f), Room = HeadWide(Text, Size);
	const float Fits = Room > W - 30 ? Size * (W - 30) / Room : Size;
	Head(Text, X + W / 2, Y + (H - Fits * 0.7f) / 2, Fits, Faded(bOver ? FLinearColor::White : Glint, Lit), 0.5f);
}

float APaintedHud::Coins(int32 Count, float X, float Y, int32 Size, const FLinearColor& Colour, float Align)
{
	const FString Text = FString::FormatAsNumber(Count);
	const float Coin = Size * 1.9f, W = Coin + 6 + Wide(Text, Size), Left = X - W * Align;
	Relic(TEXT("key/coins"), Left + Coin / 2, Y + Size * 0.86f, Coin, Colour.A);
	Say(Text, Left + Coin + 6, Y, Size, Colour);
	return W;
}

void APaintedHud::Priced(float X, float Y, float W, float H, const FString& Text, int32 Price, bool bOver, bool bCan)
{
	if (!Price) { Press(X, Y, W, H, Text, bOver, bCan); return; }
	Press(X, Y, W, H, FString(), bOver && bCan, bCan);
	const int32 Size = FMath::Min(16, FMath::RoundToInt(H * 0.28f));
	const float Big = FMath::Min(H * 0.4f, 26.f), Long = Text.IsEmpty() ? 0 : HeadWide(Text, Big) + 18, All = Long + Size * 1.9f + 6 + Wide(FString::FormatAsNumber(Price), Size), Left = X + (W - All) / 2;
	const FLinearColor Colour = Faded(bOver && bCan ? FLinearColor::White : Glint, Shown * (bCan ? 1 : 0.4f));
	if (!Text.IsEmpty()) Head(Text, Left, Y + (H - Big * 0.7f) / 2, Big, Colour);
	Coins(Price, Left + Long, Y + H / 2 - Size * 0.86f, Size, Colour);
}

void APaintedHud::Curtain()
{
	if (bIron) { Wall(); return; }
	Fill(0, 0, Across, 1080, Faded(Hex(TEXT("060709")), 0.88f * Shown));
}

void APaintedHud::Sheet(float X, float Y, float W, float H)
{
	if (bIron)
	{
		Iron(X, Y, W, H, 28, EIron::Page, FLinearColor::Transparent, Shown);
		for (int32 i = 0; i < 8; i++) Rivet(i & 1 ? X + W - (i & 4 ? 17 : 34) : X + (i & 4 ? 17 : 34), i & 2 ? Y + H - (i & 4 ? 34 : 17) : Y + (i & 4 ? 34 : 17), 3.6f);
		return;
	}
	Fill(X, Y, W, H, Faded(Night, 0.86f * Shown));
	Frame(X, Y, W, H, 1, Faded(Hair, Shown));
	Fill(X, Y, W, 3, Faded(Brass, Shown));
}

void APaintedHud::Halves(const FString& Name, FString& First, FString& Second)
{
	if (!Name.Split(TEXT(", "), &First, &Second)) { First = Name; Second.Empty(); }
}

void APaintedHud::ItemStats(const RfItem& Item, float X, float Y)
{
	static const TCHAR* Kinds[] = { TEXT("stat/power"), TEXT("stat/crit"), TEXT("stat/stamina"), TEXT("stat/spirit"), TEXT("stat/haste") };
	const FString Main = Item.Main ? FString::Printf(TEXT("stat/main/%d"), Item.Main) : FString(Kinds[0]);
	const int32 Bonus = Item.Amount ? FMath::Clamp(Item.Bonus, 0, 4) : 0;
	const FString Texts[] = { FString::Printf(TEXT("+%d"), Item.Power), FString::Printf(TEXT("+%d%ls"), Item.Amount, Bonus == 2 || Bonus == 3 ? TEXT("") : TEXT("%")) };
	const int32 Count = Bonus ? 2 : 1;
	for (int32 i = 0; i < Count; i++)
	{
		const float At = X + (i - (Count - 1) / 2.f) * 78;
		Symbol(i ? FString(Kinds[Bonus]) : Main, At - 17, Y + 9, 20, Faded(White, Shown));
		Say(Texts[i], At - 3, Y - 1, 12, Faded(White, Shown));
	}
}

void APaintedHud::ItemCard(const RfItem& Item, float X, float Y, float W, float H, bool bLit)
{
	constexpr float Cut = 22;
	const FLinearColor Colour = QualityColour(Item.Quality);
	const FString Name = FRules::Text(Item.Name);
	const float Middle = X + W / 2, High = H - 92;
	if (bIron)
	{
		Iron(X, Y, W, H, 12, bLit ? EIron::Chosen : EIron::Dull, bLit ? Glint : Colour, Shown);
		Iron(X + 9, Y + 9, W - 18, High - 9, 5, EIron::Hollow, FLinearColor::Transparent, Shown);
		Treasure(Item, X + 12, Y + 12, W - 24, High - 15, FMath::Min(W, High) * 0.84f);
		Say(Name, Middle, Y + H - 82, Fit(Name, 12, W - 22), Faded(White, Shown), 0.5f);
		ItemStats(Item, Middle, Y + H - 44);
		return;
	}
	Card(X, Y, W, H, Cut, Faded(Hex(TEXT("101214")), Shown));
	Treasure(Item, X, Y, W, High, FMath::Min(W, High) * 0.84f);
	Fill(X, Y + High, W, 2, Faded(Colour, 0.8f * Shown));
	Shape({ FVector2D(X + W - 26, Y), FVector2D(X + W, Y), FVector2D(X + W, Y + 26) }, Faded(Colour, Shown));
	Card(X, Y, W, H, Cut, Faded(bLit ? Glint : Bronze, Shown), bLit ? 3 : 1.5f);
	Say(Name, Middle, Y + H - 80, Fit(Name, 12, W - 10), Faded(White, Shown), 0.5f);
	ItemStats(Item, Middle, Y + H - 40);
}

void APaintedHud::Strip()
{
	if (bIron) { Iron(-20, -20, Across + 40, 84, 0, EIron::Beam); return; }
	Fade(0, 0, Across, 130, Faded(FLinearColor::Black, 0.75f * Shown), true);
	Fill(0, 0, Across, 78, Faded(Night, 0.7f * Shown));
	Fill(0, 78, Across, 2, Faded(Brass, Shown));
}

float APaintedHud::NavTab(float X, const FString& Key, const FString& Text, bool bOn, TFunction<void()> Do, bool bRight)
{
	const float Room = Key.IsEmpty() ? 0 : FMath::Max(24.f, Wide(Key, 10) + 14) + 12, W = 20 + Room + HeadWide(Text, 24) + 20;
	if (bRight) X -= W;
	const bool bOver = Spot(X, 0, W, 78, MoveTemp(Do));
	const float Low = bIron ? bOn ? 4 : -9 : 0;
	if (bOn && bIron) Iron(X, -30, W, 112, 9, EIron::Chosen);
	else if (bOn) { Fade(X, 0, W, 78, Faded(FLinearColor::White, 0.16f * Shown)); Fill(X, 76, W, 4, Faded(FLinearColor::White, Shown)); }
	if (Room > 0) KeyBox(X + 20, 27 + Low, Key, Faded(Brass, Shown));
	Head(Text, X + 20 + Room, 31 + Low, 24, Faded(bOn || bOver ? FLinearColor::White : Hex(TEXT("c4c7ca")), Shown));
	return bRight ? X - 8 : X + W + 8;
}

void APaintedHud::DrawTip()
{
	if (TipTitle.IsEmpty()) return;
	TArray<FString> Lines, Words;
	TipText.ParseIntoArray(Words, TEXT(" "));
	constexpr float Room = 300;
	for (const FString& Word : Words)
	{
		if (Lines.Num() && Wide(Lines.Last() + TEXT(" ") + Word, 11) <= Room) Lines.Last() += TEXT(" ") + Word;
		else Lines.Add(Word);
	}
	const float W = Room + 40, H = 52 + Lines.Num() * 22 + (Lines.Num() ? 10 : 0), X = FMath::Clamp(TipAt.X, 12.0, Across - W - 12.0), Y = FMath::Clamp(TipAt.Y, 12.0, 1068.0 - H);
	if (bIron) Iron(X, Y, W, H, 7, EIron::Key, Brass);
	else
	{
		Fill(X, Y, W, H, Faded(Night, 1)); // text under it must not show through
		Frame(X, Y, W, H, 1, Bronze);
		Fill(X, Y, W, 2, Brass);
	}
	Say(TipTitle, X + 20, Y + 14, 13, FLinearColor::White);
	for (int32 i = 0; i < Lines.Num(); i++) Say(Lines[i], X + 20, Y + 46 + i * 22, 11, Grey, 0, false);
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

bool APaintedHud::Row(float X, float Y, float W, float H, bool bChosen, TFunction<void()> Do)
{
	const FBox2D Where(FVector2D(X, Y) * Unit, FVector2D(X + W, Y + H) * Unit);
	const AHandPlayer* Hand = Cast<AHandPlayer>(PlayerOwner);
	const bool bOver = Hand && Where.IsInside(Hand->Mouse);
	if (bChosen) { Box(X, Y, W, H, Faded(FLinearColor(0.42f, 0.20f, 0.05f, 0.75f), Shown)); Outline(X, Y, W, H, 1.5f, Faded(Gold, Shown)); }
	else if (bOver) Box(X, Y, W, H, FLinearColor(1, 0.85f, 0.6f, 0.07f * Shown));
	Spots.Add({ Where, MoveTemp(Do) });
	return bOver;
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
		KeyBox(Left + Each - 8 - FMath::Max(24.f, Wide(Key, 10) + 14), Top + 6, Key, bWaits ? Glint : Brass);
		Settings.Add({ Where, [this, What] { Listening = What; return false; } });
	}
	const float Low = Y + Rows * Step + 22;
	const struct { const TCHAR* Key; const TCHAR* Does; } Fixed[] = { { TEXT("Shift 1-5"), TEXT("One raider") }, { TEXT("Ctrl 1-5"), TEXT("A group") }, { TEXT("Alt + drag"), TEXT("Move a button") } };
	float Along = X + 10;
	for (const auto& One : Fixed)
	{
		Along += KeyBox(Along, Low + 6, One.Key, Brass) + 10;
		Say(One.Does, Along, Low + 8, 12, Grey);
		Along += Wide(One.Does, 12) + 28;
	}
	const FBox2D Back(Snap(X + W - 150, Low), Snap(X + W, Low + 36));
	const bool bBack = Back.IsInside(Mouse);
	Frame(X + W - 150, Low, 150, 36, 1, bBack ? Glint : Hair);
	Say(TEXT("Reset keys"), X + W - 75, Low + 8, 12, bBack ? FLinearColor::White : White, 0.5f);
	Settings.Add({ Back, [] { FFightKeys::Get().Reset(); return false; } });

	Fill(X, Low + 62, W, 1, Faded(Hair, 0.7f));
	Say(TEXT("Main bar"), X + 10, Low + 88, 16, White);
	constexpr float Pick = 84;
	for (int32 i = FFightKeys::Least; i <= FFightKeys::Most; i++)
	{
		const float Left = X + W - (FFightKeys::Most - i + 1) * (Pick + 8) + 8;
		const FBox2D Where(Snap(Left, Low + 78), Snap(Left + Pick, Low + 126));
		const bool bOn = FFightKeys::Get().Main() == i;
		Iron(Left, Low + 78, Pick, 48, 8, bOn ? EIron::Chosen : EIron::Dull, Where.IsInside(Mouse) && !bOn ? Brass : FLinearColor::Transparent);
		Say(FString::FromInt(i), Left + Pick / 2, Low + 90, 13, bOn ? FLinearColor::White : Grey, 0.5f);
		Settings.Add({ Where, [i] { FFightKeys::Get().SetMain(i); return false; } });
	}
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
		{ TEXT("Picture"), TEXT("Draws the world with fewer pixels. Text and buttons stay sharp."), &Options.Picture, { { TEXT("60%"), 60 }, { TEXT("75%"), 75 }, { TEXT("85%"), 85 }, { TEXT("Full"), 100 } } },
		{ TEXT("Frame limit"), TEXT("Fewer frames a second, a cooler and quieter computer."), &Options.Frames, { { TEXT("30"), 30 }, { TEXT("60"), 60 }, { TEXT("90"), 90 }, { TEXT("120"), 120 }, { TEXT("None"), 0 } } },
		{ TEXT("Fight speed"), TEXT("Slower gives you more time to think. The fight stays the same."), &Options.Pace, { { TEXT("50%"), 50 }, { TEXT("70%"), 70 }, { TEXT("85%"), 85 }, { TEXT("Full"), 100 } } },
		{ TEXT("Buttons"), TEXT("Step by step brings a few new ones with every stage. The basics are only the calls and orders."), &Options.Buttons, { { TEXT("Step by step"), 0 }, { TEXT("The basics"), 1 }, { TEXT("All of them"), 2 } } },
		{ TEXT("Timing curve"), TEXT("On every timer: how well a call would work at each moment."), &Curves, { { TEXT("On"), 1 }, { TEXT("Off"), 0 } } },
		{ TEXT("Autopilot"), TEXT("For testing: a script can lead the fight. In the game, hire a co-leader at the war table instead."), &Pilots, { { TEXT("Off"), 0 }, { TEXT("On"), 1 } } },
	};
	constexpr float W = 1000;
	const float H = CanArrange() ? 920 : 822;
	const float X = (Across - W) / 2, Y = (1080 - H) / 2, Was = Shown;
	const bool bWasIron = bIron;
	bIron = true;
	Shown = 1;
	Settings.Reset();
	OptionsPage = FBox2D(Snap(X, Y), Snap(X + W, Y + H));
	Fill(0, 0, Across, 1080, FLinearColor(0, 0, 0, 0.5f));
	Sheet(X, Y, W, H);
	Head(TEXT("Settings"), X + 40, Y + 36, 34, FLinearColor::White);
	float Along = X + 80 + HeadWide(TEXT("Settings"), 34);
	const TCHAR* Pages[] = { TEXT("Game"), TEXT("Keys") };
	for (int32 i = 0; i < 2; i++)
	{
		const float Long = HeadWide(Pages[i], 20) + 32;
		const FBox2D Where(Snap(Along, Y + 26), Snap(Along + Long, Y + 70));
		Head(Pages[i], Along + 16, Y + 42, 20, i == OptionsTab ? Glint : Where.IsInside(Mouse) ? FLinearColor::White : Grey);
		if (i == OptionsTab) Fill(Along + 12, Y + 67, Long - 24, 2, Brass);
		Settings.Add({ Where, [this, i] { OptionsTab = i; return false; } });
		Along += Long;
	}
	Say(FString::Printf(TEXT("%.0f fps"), 1000 / FMath::Max(1.f, Smooth)), Along + 20, Y + 38, 12, Grey, 0, false);
	const float Room = 24 + 12 + HeadWide(TEXT("Close"), 22);
	const FBox2D Shut(Snap(X + W - 54 - Room, Y + 26), Snap(X + W - 26, Y + 70));
	KeyBox(X + W - 40 - Room, Y + 36, TEXT("O"), Brass);
	Head(TEXT("Close"), X + W - 40 - Room + 36, Y + 41, 22, Shut.IsInside(Mouse) ? FLinearColor::White : White);
	Settings.Add({ Shut, [] { return true; } });
	if (OptionsTab == 1) { DrawKeys(X + 40, Y + 92, W - 80, Mouse); DrawTip(); Shown = Was; bIron = bWasIron; return; }
	float Down = Y + 112;
	for (const FRow& Row : Rows)
	{
		Fill(X + 40, Down, W - 80, 1, Faded(Hair, 0.7f));
		Say(Row.Name, X + 40, Down + 34, 16, White);
		if (FBox2D(Snap(X + 40, Down), Snap(X + 250, Down + 96)).IsInside(Mouse)) Tip(Row.Name, Row.Note, X - 100, Down + 80);
		constexpr float Gap = 8, All = 620;
		const float Each = (All - (Row.Picks.Num() - 1) * Gap) / Row.Picks.Num();
		float At = X + W - 40 - All;
		for (const auto& Pick : Row.Picks)
		{
			const FBox2D Where(Snap(At, Down + 24), Snap(At + Each, Down + 72));
			const bool bOn = *Row.What == Pick.Value, bOver = Where.IsInside(Mouse);
			Iron(At, Down + 24, Each, 48, 8, bOn ? EIron::Chosen : EIron::Dull, bOver && !bOn ? Brass : FLinearColor::Transparent);
			Say(Pick.Key, At + Each / 2, Down + 36, 13, bOn ? FLinearColor::White : Grey, 0.5f);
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
		Down += 98;
	}
	if (CanArrange())
	{
		Fill(X + 40, Down, W - 80, 1, Faded(Hair, 0.7f));
		Say(TEXT("Fight screen"), X + 40, Down + 34, 16, White);
		constexpr float All = 620;
		const FBox2D Where(Snap(X + W - 40 - All, Down + 24), Snap(X + W - 40, Down + 72));
		Press(X + W - 40 - All, Down + 24, All, 48, TEXT("Move anything"), Where.IsInside(Mouse));
		Settings.Add({ Where, [this] { StartArranging(); return true; } });
	}
	DrawTip();
	Shown = Was;
	bIron = bWasIron;
}
