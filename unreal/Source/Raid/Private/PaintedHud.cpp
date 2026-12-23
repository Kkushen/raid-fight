#include "PaintedHud.h"

#include "CanvasItem.h"
#include "Engine/Canvas.h"
#include "Engine/Font.h"
#include "Fonts/FontMeasure.h"
#include "Framework/Application/SlateApplication.h"
#include "HandPlayer.h"
#include "Misc/App.h"
#include "Options.h"
#include "Styling/CoreStyle.h"

using namespace Paints;

namespace
{
	FSlateFontInfo FontOf(float Size, bool bBold) { return FCoreStyle::GetDefaultFontStyle(bBold ? "Bold" : "Regular", FMath::Max(6, FMath::RoundToInt(Size))); }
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

FLinearColor APaintedHud::ClassColour(const FString& Class)
{
	static const TMap<FString, FLinearColor> Known = [] {
		TMap<FString, FLinearColor> Map;
		const TCHAR* All[][2] = {
			{ TEXT("dawnguard"), TEXT("ffd766") }, { TEXT("wildkeeper"), TEXT("6fdc4f") }, { TEXT("shadowblade"), TEXT("c98bff") }, { TEXT("pyromancer"), TEXT("ff7a3c") }, { TEXT("ranger"), TEXT("4fc8c0") } };
		for (const auto& One : All) Map.Add(One[0], FLinearColor(FColor::FromHex(One[1])));
		return Map;
	}();
	const FLinearColor* Found = Known.Find(Class);
	return Found ? *Found : FLinearColor(0.7f, 0.7f, 0.7f);
}

FLinearColor APaintedHud::QualityColour(int32 Quality)
{
	static const TCHAR* All[] = { TEXT("b8b2a4"), TEXT("5fd84a"), TEXT("4f9dff"), TEXT("c070ff"), TEXT("ffa030") };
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

float APaintedHud::Wide(const FString& Text, int32 Size) const
{
	return FSlateApplication::Get().GetRenderer()->GetFontMeasureService()->Measure(Text, FontOf(Size * Unit, true)).X / Unit;
}

void APaintedHud::Say(const FString& Text, float X, float Y, int32 Size, const FLinearColor& Colour, float Align, bool bBold)
{
	const FSlateFontInfo Font = FontOf(Size * Unit, bBold);
	FCanvasTextItem Item(Snap(X, Y), FText::FromString(Text), Font, Colour);
	static TWeakObjectPtr<const UFont> Any; // the canvas skips text without one, even though it draws with the info above
	if (!Any.IsValid()) Any = LoadObject<UFont>(nullptr, TEXT("/Engine/EngineFonts/Roboto.Roboto"));
	Item.Font = Any.Get();
	if (Align > 0) Item.Position.X -= FSlateApplication::Get().GetRenderer()->GetFontMeasureService()->Measure(Text, Font).X * Align;
	Item.Position.X = FMath::RoundToDouble(Item.Position.X);
	Item.EnableShadow(FLinearColor(0, 0, 0, 0.9f * Colour.A), FVector2D(FMath::Max(1, FMath::RoundToInt(Unit))));
	Canvas->DrawItem(Item);
}

int32 APaintedHud::Fit(const FString& Text, int32 Size, float Room) const
{
	while (Size > 8 && Wide(Text, Size) > Room) Size--;
	return Size;
}

float APaintedHud::Tell(const FString& Text, float X, float Y, float Room, int32 Size, const FLinearColor& Colour)
{
	TArray<FString> Words;
	Text.ParseIntoArray(Words, TEXT(" "));
	FString Line;
	for (const FString& Word : Words)
	{
		const FString Longer = Line.IsEmpty() ? Word : Line + TEXT(" ") + Word;
		if (Wide(Longer, Size) <= Room) { Line = Longer; continue; }
		Say(Line, X, Y, Size, Colour, 0, false);
		Y += Size * 1.95f;
		Line = Word;
	}
	Say(Line, X, Y, Size, Colour, 0, false);
	return Y + Size * 1.95f;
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

// ---- settings ----

bool APaintedHud::ClickOptions(const FVector2D& Pixel)
{
	for (const FSetting& Setting : Settings)
	{
		if (!Setting.Where.IsInside(Pixel)) continue;
		if (!Setting.What) return true;
		*Setting.What = Setting.To;
		FOptions& Options = FOptions::Get();
		Options.bFew = Few != 0;
		Options.Apply();
		Options.Save();
		return false;
	}
	return !OptionsPage.IsInside(Pixel);
}

void APaintedHud::DrawOptions(const FVector2D& Mouse)
{
	FOptions& Options = FOptions::Get();
	Few = Options.bFew;
	Smooth = FMath::Lerp(Smooth, (float)FApp::GetDeltaTime() * 1000, 0.05f);
	struct FRow { const TCHAR* Name; const TCHAR* Note; int32* What; TArray<TPair<const TCHAR*, int32>> Picks; };
	const FRow Rows[] = {
		{ TEXT("Graphics"), TEXT("The biggest difference for your graphics card."), &Options.Quality, { { TEXT("Low"), 0 }, { TEXT("Medium"), 1 }, { TEXT("High"), 2 }, { TEXT("Best"), 3 } } },
		{ TEXT("Picture"), TEXT("Draws the world with fewer pixels. Text and buttons stay sharp."), &Options.Picture, { { TEXT("60%"), 60 }, { TEXT("75%"), 75 }, { TEXT("85%"), 85 }, { TEXT("Full"), 100 } } },
		{ TEXT("Frame limit"), TEXT("Fewer frames a second, a cooler and quieter computer."), &Options.Frames, { { TEXT("30"), 30 }, { TEXT("60"), 60 }, { TEXT("90"), 90 }, { TEXT("120"), 120 }, { TEXT("None"), 0 } } },
		{ TEXT("Fight speed"), TEXT("Slower gives you more time to think. The fight stays the same."), &Options.Pace, { { TEXT("50%"), 50 }, { TEXT("70%"), 70 }, { TEXT("85%"), 85 }, { TEXT("Full"), 100 } } },
		{ TEXT("Buttons"), TEXT("Only the basics hides commands, rage and the list of specials."), &Few, { { TEXT("The basics"), 1 }, { TEXT("All of them"), 0 } } },
	};
	constexpr float W = 860, H = 690;
	const float X = (Across - W) / 2, Y = (1080 - H) / 2;
	Settings.Reset();
	OptionsPage = FBox2D(Snap(X, Y), Snap(X + W, Y + H));
	Box(0, 0, Across, 1080, FLinearColor(0, 0, 0, 0.35f));
	Box(X, Y, W, H, FLinearColor(0.016f, 0.012f, 0.011f, 0.96f));
	Outline(X, Y, W, H, 2, Edge);
	Say(TEXT("Settings"), X + 36, Y + 24, 24, Gold);
	Say(FString::Printf(TEXT("%.0f frames a second"), 1000 / FMath::Max(1.f, Smooth)), X + 36, Y + 68, 12, Dim);
	const FBox2D Shut(Snap(X + W - 150, Y + 28), Snap(X + W - 36, Y + 62));
	Box(X + W - 150, Y + 28, 114, 34, Shut.IsInside(Mouse) ? FLinearColor(0.3f, 0.17f, 0.05f) : FLinearColor(0.09f, 0.06f, 0.04f));
	Outline(X + W - 150, Y + 28, 114, 34, 1, Edge);
	Say(TEXT("O  Close"), X + W - 93, Y + 35, 12, Paper, 0.5f);
	Settings.Add({ Shut, nullptr, 0 });
	float Down = Y + 112;
	for (const FRow& Row : Rows)
	{
		Box(X + 36, Down, W - 72, 1, Faded(Edge, 0.5f));
		Say(Row.Name, X + 36, Down + 18, 16, Paper);
		Say(Row.Note, X + 36, Down + 74, 11, Dim, 0, false);
		constexpr float Each = 100, Gap = 8;
		const float Wider = Row.Picks.Num() == 2 ? 154 : Each;
		float At = X + W - 36 - Row.Picks.Num() * (Wider + Gap) + Gap;
		for (const auto& Pick : Row.Picks)
		{
			const FBox2D Where(Snap(At, Down + 18), Snap(At + Wider, Down + 54));
			const bool bOn = *Row.What == Pick.Value, bOver = Where.IsInside(Mouse);
			Box(At, Down + 18, Wider, 36, bOn ? FLinearColor(0.48f, 0.22f, 0.05f) : bOver ? FLinearColor(0.2f, 0.13f, 0.07f) : FLinearColor(0.07f, 0.05f, 0.04f));
			Outline(At, Down + 18, Wider, 36, bOn ? 2 : 1, bOn || bOver ? Gold : Edge);
			Say(Pick.Key, At + Wider / 2, Down + 26, 13, bOn ? Paper : Dim, 0.5f);
			Settings.Add({ Where, Row.What, Pick.Value });
			At += Wider + Gap;
		}
		Down += 112;
	}
}
