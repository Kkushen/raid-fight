#include "FightHud.h"

#include "CanvasItem.h"
#include "Engine/Canvas.h"
#include "Engine/Font.h"
#include "FightDirector.h"
#include "Fonts/FontMeasure.h"
#include "Framework/Application/SlateApplication.h"
#include "Rules.h"
#include "Styling/CoreStyle.h"

namespace
{
	const FLinearColor Ink(0.012f, 0.011f, 0.014f, 0.82f), Edge(0.42f, 0.30f, 0.14f, 0.9f), Paper(0.93f, 0.89f, 0.80f), Dim(0.55f, 0.52f, 0.46f);

	FLinearColor RoleColour(int32 Role)
	{
		switch (Role) { case 0: return FLinearColor(0.10f, 0.26f, 0.52f); case 1: return FLinearColor(0.10f, 0.42f, 0.16f); case 2: return FLinearColor(0.50f, 0.17f, 0.06f); default: return FLinearColor(0.32f, 0.13f, 0.48f); }
	}
}

void AFightHud::Box(float X, float Y, float W, float H, const FLinearColor& Colour)
{
	FCanvasTileItem Item(FVector2D(X, Y) * Unit, FVector2D(W, H) * Unit, FLinearColor(Colour.R * Colour.R * 0.9f + Colour.R * 0.35f, Colour.G * Colour.G * 0.9f + Colour.G * 0.35f, Colour.B * Colour.B * 0.9f + Colour.B * 0.35f, Colour.A)); // deeper than the plain colour
	Item.BlendMode = SE_BLEND_Translucent;
	Canvas->DrawItem(Item);
}

void AFightHud::Bar(float X, float Y, float W, float H, float Part, const FLinearColor& Colour)
{
	Box(X - 2, Y - 2, W + 4, H + 4, Edge);
	Box(X - 1, Y - 1, W + 2, H + 2, FLinearColor(Ink.R, Ink.G, Ink.B, 1));
	const float Full = W * FMath::Clamp(Part, 0.f, 1.f);
	Box(X, Y, Full, H, Colour);
	Box(X, Y, Full, H * 0.42f, FLinearColor(1, 1, 1, 0.07f));
	Box(X, Y + H * 0.8f, Full, H * 0.2f, FLinearColor(0, 0, 0, 0.22f));
}

void AFightHud::Say(const FString& Text, float X, float Y, int32 Size, const FLinearColor& Colour, float Align, bool bBold)
{
	const FSlateFontInfo Font = FCoreStyle::GetDefaultFontStyle(bBold ? "Bold" : "Regular", FMath::Max(6, FMath::RoundToInt(Size * Unit)));
	FCanvasTextItem Item(FVector2D(X, Y) * Unit, FText::FromString(Text), Font, Colour);
	static TWeakObjectPtr<const UFont> Any; // the canvas skips text without one, even though it draws with the info above
	if (!Any.IsValid()) Any = LoadObject<UFont>(nullptr, TEXT("/Engine/EngineFonts/Roboto.Roboto"));
	Item.Font = Any.Get();
	if (Align > 0)
	{
		const TSharedRef<FSlateFontMeasure> Measure = FSlateApplication::Get().GetRenderer()->GetFontMeasureService();
		Item.Position.X -= Measure->Measure(Text, Font).X * Align;
	}
	Item.EnableShadow(FLinearColor(0, 0, 0, 0.9f), FVector2D(1.2f, 1.2f) * Unit);
	Canvas->DrawItem(Item);
}

void AFightHud::DrawHUD()
{
	Super::DrawHUD();
	const FRules* Rules = Director ? Director->Rules() : nullptr;
	if (!Rules || !Canvas) return;
	Unit = Canvas->SizeY / 1080.f;
	const float Wide = Canvas->SizeX / Unit;
	const int32 Raid = Director->RaidSize();

	if (Rules->Units.IsValidIndex(Raid))
	{
		const RfUnit& Boss = Rules->Units[Raid];
		constexpr float W = 620;
		const float X = (Wide - W) / 2;
		Say(FRules::Text(Boss.Name), Wide / 2, 26, 17, Paper, 0.5f);
		Bar(X, 60, W, 24, Boss.Hp / Boss.MaxHp, FLinearColor(0.48f, 0.035f, 0.02f));
		Say(FString::Printf(TEXT("%.0f%%"), FMath::Max(0.f, Boss.Hp) / Boss.MaxHp * 100), Wide / 2, 62, 11, Paper, 0.5f);
		if (Boss.Casting && Boss.CastEnd > Boss.CastStart)
		{
			FString Spell = FRules::Text(Boss.Casting).Replace(TEXT("_"), TEXT(" "));
			if (!Spell.IsEmpty()) Spell[0] = FChar::ToUpper(Spell[0]);
			Bar(X + 110, 98, W - 220, 18, (Rules->State.Time - Boss.CastStart) / (Boss.CastEnd - Boss.CastStart), FLinearColor(0.80f, 0.40f, 0.04f));
			Say(Spell, Wide / 2, 98, 10, Paper, 0.5f);
		}
		Say(FString::Printf(TEXT("%d:%02d"), int32(Rules->State.Time) / 60, int32(Rules->State.Time) % 60), X + W + 16, 62, 12, Dim);
	}

	// up to ten below each other, then more columns
	const bool bSmall = Raid > 10;
	const float W = bSmall ? 104 : 190, H = bSmall ? 30 : 38, Gap = 7;
	const float Top = 1080 - 40 - 10 * (H + Gap);
	for (int32 i = 0; i < FMath::Min(Raid, Rules->Units.Num()); i++)
	{
		const RfUnit& Who = Rules->Units[i];
		const int32 Row = i % 10, Column = i / 10, Below = 10 - FMath::Min(10, Raid);
		const float X = 28 + Column * (W + Gap), Y = Top + (Row + Below) * (H + Gap);
		const FLinearColor Colour = RoleColour(Who.Role);
		Bar(X, Y, W, H, Who.Alive ? Who.Hp / Who.MaxHp : 0, Colour);
		Say(FRules::Text(Who.Name), X + 7, Y + (bSmall ? 6 : 8), bSmall ? 9 : 12, Who.Alive ? Paper : Dim);
		if (!bSmall && !Who.Alive) Say(TEXT("dead"), X + W - 7, Y + 11, 9, Dim, 1);
	}

	if (Rules->State.Over) Say(Rules->State.Won ? TEXT("Victory") : TEXT("The raid has fallen"), Wide / 2, 300, 44, Rules->State.Won ? FLinearColor(1, 0.75f, 0.25f) : FLinearColor(0.8f, 0.1f, 0.05f), 0.5f);
}
