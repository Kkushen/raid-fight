#include "PaintedHud.h"

#include "Async/ParallelFor.h"
#include "Engine/Canvas.h"

using namespace Paints;

// Worn iron: the walls, plates and buttons of every page of the lounge. Each piece is worked out once for its size, from how deep a pixel lies in it.

namespace
{
	constexpr int32 Tile = 1024; // pixels, and after them it all begins again

	float Dust(int32 X, int32 Y, int32 Seed)
	{
		uint32 Is = (uint32)X * 374761393u + (uint32)Y * 668265263u + (uint32)Seed * 2246822519u;
		Is = (Is ^ (Is >> 13)) * 1274126177u;
		return ((Is ^ (Is >> 16)) & 0xffff) / 65535.f;
	}

	/** Soft spots from 0 to 1 that fit together at the ends of the tile. Cell is 1024, 512, 256 and so on. */
	float Spots(float X, float Y, int32 Cell, int32 Seed)
	{
		const int32 Most = Tile / Cell, IX = (int32)X / Cell, IY = (int32)Y / Cell;
		const float U = FMath::SmoothStep(0.f, 1.f, X / Cell - IX), V = FMath::SmoothStep(0.f, 1.f, Y / Cell - IY);
		auto At = [&](int32 A, int32 B) { return Dust((IX + A) % Most, (IY + B) % Most, Seed); };
		return FMath::Lerp(FMath::Lerp(At(0, 0), At(1, 0), U), FMath::Lerp(At(0, 1), At(1, 1), U), V);
	}

	float Read(const TArray<float>& From, float X, float Y)
	{
		const int32 IX = FMath::FloorToInt(X), IY = FMath::FloorToInt(Y);
		const float U = X - IX, V = Y - IY;
		auto At = [&](int32 A, int32 B) { return From[((IY + B) & (Tile - 1)) * Tile + ((IX + A) & (Tile - 1))]; };
		return FMath::Lerp(FMath::Lerp(At(0, 0), At(1, 0), U), FMath::Lerp(At(0, 1), At(1, 1), U), V);
	}

	/** Clouds of every size, 0 to 1. */
	const TArray<float>& Fog()
	{
		static const TArray<float> Is = []
		{
			TArray<float> Made1;
			Made1.SetNumUninitialized(Tile * Tile);
			ParallelFor(Tile, [&Made1](int32 Y)
			{
				for (int32 X = 0; X < Tile; X++)
				{
					float Sum = 0;
					for (int32 n = 0, Cell = 256; n < 5; n++, Cell /= 2) Sum += Spots(X, Y, Cell, n) / FMath::Pow(1.7f, (float)n);
					Made1[Y * Tile + X] = FMath::Clamp((Sum / 2.26f - 0.5f) * 1.9f + 0.5f, 0.f, 1.f);
				}
			});
			return Made1;
		}();
		return Is;
	}

	/** Beaten, scratched metal: how bright, about 1. */
	const TArray<float>& Beaten()
	{
		static const TArray<float> Is = []
		{
			TArray<float> High, Made1;
			High.SetNumUninitialized(Tile * Tile);
			Made1.SetNumUninitialized(Tile * Tile);
			ParallelFor(Tile, [&High](int32 Y)
			{
				for (int32 X = 0; X < Tile; X++)
					High[Y * Tile + X] = 4.4f * (Spots(X, Y, 64, 11) + Spots(X, Y, 32, 12) * 0.6f) + 1.1f * (Spots(X, Y, 8, 13) + Spots(X, Y, 4, 14) * 0.6f + Spots(X, Y, 2, 15) * 0.35f);
			});
			ParallelFor(Tile, [&High, &Made1](int32 Y)
			{
				for (int32 X = 0; X < Tile; X++)
				{
					auto At = [&](int32 A, int32 B) { return High[((Y + B) & (Tile - 1)) * Tile + ((X + A) & (Tile - 1))]; };
					Made1[Y * Tile + X] = 1 + ((At(1, 0) - At(-1, 0)) * 0.55f + (At(0, 1) - At(0, -1)) * 0.8f) * 0.40f;
				}
			});
			for (int32 n = 0; n < Tile * Tile / 9000; n++) // scratches
			{
				const float Turn = -0.5f + (Dust(n, 3, 21) + Dust(n, 4, 21) - 1) * 0.8f, Long = 8 - 40 * FMath::Loge(FMath::Max(0.02f, Dust(n, 5, 21))), Bright = 0.03f + 0.10f * Dust(n, 6, 21);
				const float FromX = Dust(n, 1, 21) * Tile, FromY = Dust(n, 2, 21) * Tile;
				for (float Along = 0; Along < Long; Along += 1) Made1[((int32)(FromY + FMath::Sin(Turn) * Along) & (Tile - 1)) * Tile + ((int32)(FromX + FMath::Cos(Turn) * Along) & (Tile - 1))] += Bright * (1 - Along / Long);
			}
			return Made1;
		}();
		return Is;
	}

	struct FIron { FVector3f Body, Rim; float Band, Drop, Dark; }; // the colours as they look, the width of the rim, how far it stands out, and how dark it gets towards the rim
	const FVector3f Steel(0.34f, 0.33f, 0.34f), OldBrass(0.46f, 0.35f, 0.22f), BrightBrass(0.80f, 0.62f, 0.38f);
	const FIron Kinds[] = { // as EIron
		{ FVector3f(0.128f, 0.128f, 0.137f), Steel, 3.2f, 5, 0.5f }, { FVector3f(0.200f, 0.196f, 0.198f), BrightBrass, 4.8f, 10, 0.5f }, { FVector3f(0.250f, 0.185f, 0.125f), OldBrass, 4, 6, 0.5f },
		{ FVector3f(0.290f, 0.205f, 0.135f), BrightBrass, 7, 12, 0.5f }, { FVector3f(0.105f, 0.110f, 0.119f), OldBrass, 10, 20, 0.65f }, { FVector3f(0.150f, 0.150f, 0.158f), OldBrass, 5.5f, 11, 0.8f },
		{ FVector3f(0.100f, 0.100f, 0.108f), Steel, 2.4f, 2.5f, 0.4f }, { FVector3f(0.058f, 0.058f, 0.064f), Steel, 3.2f, 0, 0.8f },
		{ FVector3f(0, 0, 0), BrightBrass, 3.2f, 0, 0 } };

	FColor Shade(const FVector3f& Is, float Alpha)
	{
		auto To = [](float Value) { return (uint8)FMath::Clamp(FMath::RoundToInt(Value * 255), 0, 255); };
		return FColor(To(Is.X), To(Is.Y), To(Is.Z), To(Alpha));
	}
}

void APaintedHud::Iron(TConstArrayView<FVector2D> Corners, EIron Kind, const FLinearColor& Rim, float Strength)
{
	const FIron& Is = Kinds[(int32)Kind];
	FBox2D Room(ForceInit);
	for (const FVector2D& Corner : Corners) Room += Corner * Unit;
	const float Drop = Is.Drop * Unit, Aside = FMath::CeilToFloat(Drop * 2.2f) + 2, Band = Is.Band * Unit;
	const FVector2D From(FMath::FloorToDouble(Room.Min.X) - Aside, FMath::FloorToDouble(Room.Min.Y) - Aside);
	const int32 W = FMath::CeilToInt(Room.Max.X - From.X + Aside), H = FMath::CeilToInt(Room.Max.Y - From.Y + Aside);
	const FColor Tint = Rim.ToFColorSRGB();
	FString Name = FString::Printf(TEXT("iron %d %d %d %d %d"), (int32)Kind, Rim.A > 0, Tint.R, Tint.G, Tint.B);
	struct FSide { FVector2f At, Way; };
	TArray<FSide, TInlineAllocator<8>> Sides;
	for (int32 i = 0; i < Corners.Num(); i++)
	{
		const FVector2D A = Corners[i] * Unit - From, B = Corners[(i + 1) % Corners.Num()] * Unit - From;
		const FVector2f At(FMath::RoundToFloat(A.X * 2) / 2, FMath::RoundToFloat(A.Y * 2) / 2);
		Sides.Add({ At, FVector2f(B - A).GetSafeNormal() });
		Name += FString::Printf(TEXT(" %.1f %.1f"), At.X, At.Y);
	}
	const TArray<float>& Metal = Beaten();
	const TArray<float>& Cloud = Fog();
	const FVector3f Edge1 = Rim.A > 0 ? FVector3f(Tint.R, Tint.G, Tint.B) / 255.f * 0.85f : Is.Rim;
	const float Top = Aside, Tall = H - 2 * Aside, Broad = W - 2 * Aside, OffX = GetTypeHash(Name) % 977, OffY = GetTypeHash(Name) / 977 % 983;
	Stamp(Painted(Name, W, H, [&](float X, float Y)
	{
		float Out = -1e6f, Under = -1e6f; // how far outside, and the same for the shadow
		FVector2f In(0, 0);
		for (const FSide& Side : Sides)
		{
			const float Far = (X - Side.At.X) * Side.Way.Y - (Y - Side.At.Y) * Side.Way.X;
			if (Far > Out) { Out = Far; In = FVector2f(-Side.Way.Y, Side.Way.X); }
			Under = FMath::Max(Under, Far - Drop * 0.6f * (Side.Way.Y - Side.Way.X));
		}
		const float Covers = FMath::Clamp(0.5f - Out, 0.f, 1.f), Shadow = Drop > 0 ? 0.85f * (1 - FMath::SmoothStep(-Drop, Drop * 1.5f, Under)) : 0;
		if (Covers <= 0) return Shade(FVector3f(0, 0, 0), Shadow);
		const float PX = X + OffX, PY = Y + OffY, Wear = Read(Cloud, PX * 1.6f, PY * 1.6f), Deep = -Out + (Read(Cloud, PX * 4, PY * 4) - 0.5f) * 3 * FMath::Min(1.f, Band / 6);
		FVector3f Colour;
		if (Deep < Band)
		{
			// a rounded rim, lit from above and a little from the left
			const float Part = FMath::Clamp(Deep / Band, 0.02f, 0.98f), Slope = 1.04f * FMath::Cos(Part * UE_PI) / FMath::Pow(FMath::Sin(Part * UE_PI), 0.4f);
			const float Light = (0.62f + (In.X * 0.5f + In.Y * 0.85f) * FMath::Clamp(Slope, -1.5f, 1.5f) * 0.75f) * (0.62f + 0.75f * Wear);
			Colour = Edge1 * FMath::Clamp(Light, 0.05f, 1.7f);
		}
		else if (Kind == EIron::Rim) return FColor(0, 0, 0, 0);
		else
		{
			const float Light = Read(Metal, PX, PY) * (0.72f + 0.56f * Read(Cloud, PX * 0.5f, PY * 0.5f)) * FMath::Lerp(1.16f, 0.80f, (Y - Top) / Tall) * (1 - Is.Dark * FMath::Exp(-(Deep - Band) / (Band * 1.6f + 8 * Unit)));
			Colour = Is.Body * Light;
			if (Kind == EIron::Coal) // it still glows underneath
			{
				const float Glow = FMath::Exp(-FMath::Square((X - W / 2.f) / (Broad * 0.34f))) * FMath::Pow(FMath::Clamp((Y - Top) / Tall, 0.f, 1.f), 1.2f) * (0.35f + Wear);
				Colour += FVector3f(0.42f, 0.15f, 0.035f) * Glow;
			}
		}
		if (Band > 0) Colour *= 1 - 0.75f * FMath::Exp(-FMath::Square((Deep - Band - 1) / 1.6f)); // a groove along the rim
		const float Alpha = Covers + (1 - Covers) * Shadow;
		return Shade(Colour * (Covers / Alpha), Alpha);
	}, true), From, FVector2D(W, H), FLinearColor(1, 1, 1, Strength));
}

void APaintedHud::Iron(float X, float Y, float W, float H, float Cut, EIron Kind, const FLinearColor& Rim, float Strength, bool bPoints)
{
	const FVector2D A = Snap(X, Y) / Unit, B = Snap(X + W, Y + H) / Unit;
	const double Half = (A.Y + B.Y) / 2;
	if (Cut <= 0) Iron({ A, FVector2D(B.X, A.Y), B, FVector2D(A.X, B.Y) }, Kind, Rim, Strength);
	else if (bPoints) Iron({ FVector2D(A.X + Cut, A.Y), FVector2D(B.X - Cut, A.Y), FVector2D(B.X, Half), FVector2D(B.X - Cut, B.Y), FVector2D(A.X + Cut, B.Y), FVector2D(A.X, Half) }, Kind, Rim, Strength);
	else Iron({ FVector2D(A.X + Cut, A.Y), FVector2D(B.X - Cut, A.Y), FVector2D(B.X, A.Y + Cut), FVector2D(B.X, B.Y - Cut), FVector2D(B.X - Cut, B.Y), FVector2D(A.X + Cut, B.Y), FVector2D(A.X, B.Y - Cut), FVector2D(A.X, A.Y + Cut) }, Kind, Rim, Strength);
}

void APaintedHud::Rivet(float X, float Y, float R)
{
	const float Out = R * Unit, Half = FMath::CeilToFloat(Out) + 4;
	const int32 Size = FMath::RoundToInt(Half * 2);
	Stamp(Painted(FString::Printf(TEXT("rivet %.1f"), Out), Size, Size, [=](float PX, float PY)
	{
		const float DX = (PX - Half) / Out, DY = (PY - Half) / Out, Far = FMath::Sqrt(DX * DX + DY * DY), High = FMath::Sqrt(FMath::Max(0.f, 1 - Far * Far));
		const float Covers = FMath::Clamp((1 - Far) * Out + 0.5f, 0.f, 1.f), Shadow = 0.8f * FMath::Clamp(1.6f - FMath::Sqrt(FMath::Square(DX - 0.35f) + FMath::Square(DY - 0.45f)), 0.f, 1.f);
		const float Light = (0.30f + 0.75f * FMath::Clamp(-DY * 0.65f - DX * 0.5f + High * 0.35f, 0.f, 1.2f)) * 1.5f, Alpha = Covers + (1 - Covers) * Shadow;
		return Alpha > 0 ? Shade(FVector3f(0.42f, 0.36f, 0.28f) * (Light * Covers / Alpha), Alpha) : FColor(0, 0, 0, 0);
	}), FVector2D(FMath::RoundToDouble(X * Unit) - Half, FMath::RoundToDouble(Y * Unit) - Half), FVector2D(Size), FLinearColor(1, 1, 1, Shown));
}

void APaintedHud::Wall()
{
	const int32 W = Canvas->SizeX, H = Canvas->SizeY;
	const TArray<float>& Metal = Beaten();
	const TArray<float>& Cloud = Fog();
	Stamp(Painted(FString::Printf(TEXT("wall %d %d"), W, H), W, H, [&](float X, float Y)
	{
		const float U = X / W, V = Y / H;
		const float Lamp = FMath::Clamp(1.15f - 1.25f * FMath::Sqrt(FMath::Square(U - 0.30f) + FMath::Square((V - 0.32f) * 0.75f)), 0.3f, 1.f), Edge1 = FMath::Clamp(1.12f - 1.2f * FMath::Square(FMath::Square(U - 0.5f) + FMath::Square(V - 0.5f)) * 4, 0.5f, 1.f);
		const float Fire = FMath::Square(FMath::Clamp(1 - FMath::Sqrt(FMath::Square((U - 0.15f) * 1.6f) + FMath::Square((V - 1.02f) * 1.4f)), 0.f, 1.f)); // from somewhere down on the left
		const float Light = Read(Metal, X, Y) * (0.72f + 0.56f * Read(Cloud, X * 0.37f, Y * 0.37f)) * Lamp;
		return Shade((FVector3f(0.135f, 0.140f, 0.152f) * Light + FVector3f(0.10f, 0.045f, 0.012f) * Fire) * Edge1, 1);
	}, true), FVector2D::ZeroVector, FVector2D(W, H), FLinearColor(1, 1, 1, Shown));
}

void APaintedHud::Carve(const FString& Name, float X, float Y, float Size, float Strength)
{
	// shallow: a dark edge above, and the light catches the one below
	const float Step = 1.2f;
	const bool bWas = bIron;
	bIron = false;
	Symbol(Name, X + Step, Y + Step * 1.6f, Size, FLinearColor(0.75f, 0.85f, 1, 0.055f * Strength));
	Symbol(Name, X, Y, Size, FLinearColor(0, 0, 0, 0.30f * Strength));
	for (const float R : { 0.62f, 0.67f })
	{
		Ring(X + Step, Y + Step * 1.6f, Size * R, 3, 1, FLinearColor(0.75f, 0.85f, 1, 0.045f * Strength));
		Ring(X, Y, Size * R, 3, 1, FLinearColor(0, 0, 0, 0.28f * Strength));
	}
	bIron = bWas;
}
