#include "PaintedHud.h"

#include "Async/ParallelFor.h"
#include "Engine/Canvas.h"

using namespace Paints;

// The plates and edges of every screen: dark, smooth metal with a thin line of gold. Each piece is worked out once for its size, from how deep a pixel lies in it.
// What they are for and when to use which is in docs/interface.md.

namespace
{
	struct FSlab { const TCHAR *Top, *Low, *Line, *Hook; float Thick, Hooks, Drop; bool bShines; }; // from the top to the bottom, the line around it, the heavier one at two corners, how thick they are, and its shadow
	const FSlab Slabs[] = { // as ESlab
		{ TEXT("313236"), TEXT("26272a"), nullptr, nullptr, 0, 0, 0, false }, { TEXT("453e30"), TEXT("302c25"), TEXT("d9b570"), TEXT("fff0cc"), 1.5f, 3, 0, true }, { TEXT("424348"), TEXT("2b2c30"), nullptr, TEXT("a98b60"), 0, 2, 0, false },
		{ TEXT("ecd6a4"), TEXT("b9985f"), nullptr, nullptr, 0, 0, 0, false }, { TEXT("323337"), TEXT("1d1e20"), nullptr, nullptr, 3.4f, 0, 14, false }, { TEXT("121315"), TEXT("1b1c1f"), nullptr, nullptr, 0, 0, 0, false },
		{ TEXT("1f2023"), TEXT("18191b"), TEXT("a98b60"), nullptr, 1.5f, 0, 8, false }, { TEXT("161719"), TEXT("1a1b1d"), TEXT("3d3e43"), nullptr, 1, 0, 0, false }, { nullptr, nullptr, TEXT("d9b570"), TEXT("fff0cc"), 1.5f, 3, 0, true } };

	FVector3f Read(const TCHAR* Hex1) { const FColor Is = FColor::FromHex(Hex1); return FVector3f(Is.R, Is.G, Is.B); }

	/** One colour over another, and how much of the ground is covered. */
	struct FLayers
	{
		FVector3f Colour = FVector3f(0, 0, 0);
		float Alpha = 0;
		void Add(const FVector3f& New, float Part)
		{
			Part = FMath::Clamp(Part, 0.f, 1.f);
			const float All = Part + Alpha * (1 - Part);
			if (All > 0) Colour = (New * Part + Colour * (Alpha * (1 - Part))) / All;
			Alpha = All;
		}
		FColor Done(float Speck = 0) const
		{
			auto To = [Speck](float Value) { return (uint8)FMath::Clamp(FMath::RoundToInt(Value + Speck), 0, 255); };
			return FColor(To(Colour.X), To(Colour.Y), To(Colour.Z), (uint8)FMath::RoundToInt(255 * Alpha));
		}
	};

	/** From -0.5 to 0.5, different for each pixel. Without it a slow change of a dark colour shows as stripes. */
	float Grain(float X, float Y)
	{
		uint32 Is = (uint32)X * 374761393u + (uint32)Y * 668265263u;
		Is = (Is ^ (Is >> 13)) * 1274126177u;
		return ((Is ^ (Is >> 16)) & 0xffff) / 65535.f - 0.5f;
	}

	/** Old gold, lighter where the light falls on it. */
	FVector3f GoldAt(float Down)
	{
		static const FVector3f Is[] = { Read(TEXT("ecd3a0")), Read(TEXT("b8965f")), Read(TEXT("7d6440")), Read(TEXT("a98753")), Read(TEXT("6b5434")) };
		constexpr float At[] = { 0, 0.18f, 0.5f, 0.85f, 1 };
		for (int32 i = 1; i < 5; i++) if (Down <= At[i]) return FMath::Lerp(Is[i - 1], Is[i], FMath::Clamp((Down - At[i - 1]) / (At[i] - At[i - 1]), 0.f, 1.f));
		return Is[4];
	}
}

void APaintedHud::Slab(float X, float Y, float W, float H, float Cut, ESlab Kind, const FLinearColor& Rim, float Strength)
{
	const FSlab& Is = Slabs[(int32)Kind];
	const bool bPage = Kind == ESlab::Page, bRound = bPage || Kind == ESlab::Key, bRim = Rim.A > 0, bShines = Is.bShines || (Kind == ESlab::Button && bRim); // all four corners cut, or two
	const FVector2D From = Snap(X, Y), To = Snap(X + W, Y + H);
	const float Aside = FMath::CeilToFloat(FMath::Max(Is.Drop * 1.6f, bShines ? 14.f : 0.f) * Unit) + 2, Wide1 = To.X - From.X, Tall = To.Y - From.Y, Off = Cut * Unit;
	if (Wide1 < 2 || Tall < 2) return;
	const int32 PW = FMath::RoundToInt(Wide1 + 2 * Aside), PH = FMath::RoundToInt(Tall + 2 * Aside);
	const FColor Tint = Rim.ToFColorSRGB();
	const FString Name = FString::Printf(TEXT("slab %d %d %d %.1f %d %d %d %d"), (int32)Kind, PW, PH, Off, bRim, Tint.R, Tint.G, Tint.B);
	const float Thick = FMath::Max(bRim ? 1.5f : 0.f, Is.Thick) * Unit, Hooks = Is.Hooks * Unit, Arm = FMath::Min(Off + 22 * Unit, 0.45f * FMath::Min(Wide1, Tall));
	const FVector3f Of(Tint.R, Tint.G, Tint.B), Top = Is.Top ? Read(Is.Top) : FVector3f(0, 0, 0), Low = Is.Low ? Read(Is.Low) : FVector3f(0, 0, 0), Line = bRim ? Of : Is.Line ? Read(Is.Line) : FVector3f(0, 0, 0), Hook = bRim && Kind != ESlab::Chosen ? Of : Is.Hook ? Read(Is.Hook) : Line;
	Stamp(Painted(Name, PW, PH, [&](float FX, float FY)
	{
		const float PX = FX - Aside, PY = FY - Aside, Left = PX, Right = Wide1 - PX, Above = PY, Below = Tall - PY;
		// how deep inside, below zero outside
		auto DeepAt = [&](float L, float R, float A, float B)
		{
			float Deep = FMath::Min(FMath::Min(L, R), FMath::Min(A, B));
			Deep = FMath::Min3(Deep, (L + A - Off) * UE_INV_SQRT_2, (R + B - Off) * UE_INV_SQRT_2);
			return bRound ? FMath::Min3(Deep, (R + A - Off) * UE_INV_SQRT_2, (L + B - Off) * UE_INV_SQRT_2) : Deep;
		};
		const float Deep = DeepAt(Left, Right, Above, Below), Covers = FMath::Clamp(Deep + 0.5f, 0.f, 1.f), Down = FMath::Clamp(PY / Tall, 0.f, 1.f);
		FLayers All;
		if (Is.Drop > 0)
		{
			const float Drop = Is.Drop * Unit, Under = DeepAt(Left, Right, Above - Drop * 0.4f, Below + Drop * 0.4f);
			All.Add(FVector3f(0, 0, 0), 0.6f * FMath::SmoothStep(-Drop * 1.2f, Drop * 0.6f, Under));
		}
		if (bShines && Deep < 0) All.Add(Line, 0.42f * FMath::Square(FMath::Max(0.f, 1 + Deep / (13 * Unit))));
		if (bPage) All.Add(FVector3f(13, 13, 14), FMath::Clamp(Deep + 2 * Unit + 0.5f, 0.f, 1.f)); // a dark line outside the gold
		if (Is.Top) All.Add(FMath::Lerp(Top, Low, bPage ? FMath::Min(1.f, FMath::Sqrt(Down) * 1.05f) : Down), Covers * (Kind == ESlab::Dull ? 0.94f : bPage ? 0.97f : 1));
		else if (bShines) All.Add(Line, Covers * 0.10f);
		if (Kind == ESlab::Main) // a fine line let into the gold
		{
			const float In = Deep - 5 * Unit;
			All.Add(FVector3f(58, 47, 28), 0.42f * FMath::Clamp(1 - FMath::Abs(In) / FMath::Max(1.f, 0.7f * Unit), 0.f, 1.f));
			if (bRim) All.Add(FVector3f(255, 246, 222), 0.35f * Covers);
		}
		else if (bPage)
		{
			All.Add(FVector3f(0, 0, 0), 0.45f * Covers * FMath::Clamp(Thick + 2 * Unit - Deep + 0.5f, 0.f, 1.f));
			All.Add(GoldAt(Down), Covers * FMath::Clamp(Thick - Deep + 0.5f, 0.f, 1.f));
			All.Add(FVector3f(255, 241, 207), 0.30f * Covers * FMath::Clamp(Unit - Deep + 0.5f, 0.f, 1.f));
		}
		else if (Thick > 0) All.Add(Line, Covers * FMath::Clamp(FMath::Max(1.f, Thick) - Deep + 0.5f, 0.f, 1.f) * (Kind == ESlab::Hollow ? 0.7f : 1));
		if (Hooks > 0 && (Left + Above < Arm || Right + Below < Arm)) All.Add(Hook, Covers * FMath::Clamp(Hooks - Deep + 0.5f, 0.f, 1.f));
		return All.Done(Grain(FX, FY));
	}, true), From - FVector2D(Aside), FVector2D(PW, PH), FLinearColor(1, 1, 1, Strength));
}

void APaintedHud::Mount(float X, float Y, float R, const FLinearColor& Line, bool bLit, float Strength)
{
	const FColor Is = Line.ToFColorSRGB();
	const float Out = R * Unit, Half = FMath::CeilToFloat(Out + (bLit ? 13 * Unit : 0)) + 1, Thin1 = FMath::Max(1.f, 1.5f * Unit), Thick = FMath::Clamp(R * 0.06f, 2.4f, 4.f) * Unit;
	const int32 Size = FMath::RoundToInt(2 * Half);
	const FVector3f Edge1 = bLit ? Read(TEXT("d9b570")) : FVector3f(Is.R, Is.G, Is.B), Tip1 = bLit ? Read(TEXT("fff0cc")) : Edge1;
	Stamp(Painted(FString::Printf(TEXT("mount %.1f %d %d %d %d"), Out, bLit, Is.R, Is.G, Is.B), Size, Size, [&](float PX, float PY)
	{
		const float DX = FMath::Abs(PX - Half), DY = FMath::Abs(PY - Half), Deep = (Out - DX - DY) * UE_INV_SQRT_2, Covers = FMath::Clamp(Deep + 0.5f, 0.f, 1.f);
		FLayers All;
		if (bLit && Deep < 0) All.Add(Edge1, 0.5f * FMath::Square(FMath::Max(0.f, 1 + Deep / (12 * Unit))));
		All.Add(Edge1, Covers * FMath::Clamp(Thin1 - Deep + 0.5f, 0.f, 1.f));
		if (DX < Out * 0.34f) All.Add(Tip1, Covers * FMath::Clamp(Thick - Deep + 0.5f, 0.f, 1.f)); // heavier above and below
		return All.Done();
	}), FVector2D(FMath::RoundToDouble(X * Unit) - Half, FMath::RoundToDouble(Y * Unit) - Half), FVector2D(Size), FLinearColor(1, 1, 1, Strength));
}

void APaintedHud::Wall()
{
	const int32 W = Canvas->SizeX, H = Canvas->SizeY;
	Stamp(Painted(FString::Printf(TEXT("wall %d %d"), W, H), W, H, [&](float X, float Y)
	{
		const float Far = FMath::Sqrt(FMath::Square(X / W - 0.5f) + FMath::Square((Y / H - 0.4f) * 0.8f));
		FLayers All;
		All.Add(FMath::Lerp(FVector3f(45, 45, 48), FVector3f(23, 24, 26), FMath::SmoothStep(0.f, 0.62f, Far)), 1);
		return All.Done(Grain(X, Y) * 1.6f);
	}, true), FVector2D::ZeroVector, FVector2D(W, H), FLinearColor(1, 1, 1, Shown));
}

void APaintedHud::Quality(float X, float Y, float W, float H, const FLinearColor& Colour, float Strength)
{
	Fade(X, Y + H * 0.8f, W, H * 0.2f, Faded(Colour, 0.28f * Strength)); // low, or it dyes the thing itself
	Fill(X, Y + H - 3, W, 3, Faded(Colour, Strength));
}

void APaintedHud::Pieces(float X, float Y, float W, float Part, const FLinearColor& Colour, float H, int32 Count)
{
	const float Step = (W + 3) / Count;
	for (int32 i = 0; i < Count; i++) Fill(X + i * Step, Y, Step - 3, H, i + 0.5f < Part * Count ? Colour : Faded(Hex(TEXT("3d3e43")), Colour.A));
}
