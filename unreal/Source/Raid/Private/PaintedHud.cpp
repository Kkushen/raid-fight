#include "PaintedHud.h"

#include "CanvasItem.h"
#include "Engine/Canvas.h"
#include "Engine/Font.h"
#include "Fonts/FontMeasure.h"
#include "Framework/Application/SlateApplication.h"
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
			{ TEXT("warden"), TEXT("4aa3ff") }, { TEXT("reaver"), TEXT("e0452f") }, { TEXT("pyromancer"), TEXT("ff8a3c") }, { TEXT("ranger"), TEXT("7ddc5a") },
			{ TEXT("lightbringer"), TEXT("ffe08a") }, { TEXT("graveknight"), TEXT("8fd0c0") }, { TEXT("shadowblade"), TEXT("c98bff") }, { TEXT("frostweaver"), TEXT("6fd6ff") },
			{ TEXT("hexweaver"), TEXT("b06ae0") }, { TEXT("stormcaller"), TEXT("5a86ff") }, { TEXT("wildkeeper"), TEXT("ff9d45") }, { TEXT("tidecaller"), TEXT("35d6c0") } };
		for (const auto& One : All) Map.Add(One[0], FLinearColor(FColor::FromHex(One[1])));
		return Map;
	}();
	const FLinearColor* Found = Known.Find(Class);
	return Found ? *Found : FLinearColor(0.7f, 0.7f, 0.7f);
}

void APaintedHud::Box(float X, float Y, float W, float H, const FLinearColor& Colour)
{
	FCanvasTileItem Item(FVector2D(X, Y) * Unit, FVector2D(W, H) * Unit, FLinearColor(Colour.R * Colour.R * 0.9f + Colour.R * 0.35f, Colour.G * Colour.G * 0.9f + Colour.G * 0.35f, Colour.B * Colour.B * 0.9f + Colour.B * 0.35f, Colour.A)); // deeper than the plain colour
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
	FCanvasTextItem Item(FVector2D(X, Y) * Unit, FText::FromString(Text), Font, Colour);
	static TWeakObjectPtr<const UFont> Any; // the canvas skips text without one, even though it draws with the info above
	if (!Any.IsValid()) Any = LoadObject<UFont>(nullptr, TEXT("/Engine/EngineFonts/Roboto.Roboto"));
	Item.Font = Any.Get();
	if (Align > 0) Item.Position.X -= FSlateApplication::Get().GetRenderer()->GetFontMeasureService()->Measure(Text, Font).X * Align;
	Item.EnableShadow(FLinearColor(0, 0, 0, 0.9f * Colour.A), FVector2D(1.2f, 1.2f) * Unit);
	Canvas->DrawItem(Item);
}
