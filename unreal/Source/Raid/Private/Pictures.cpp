#include "PaintedHud.h"

#include "ImageCore.h"
#include "ImageUtils.h"
#include "Misc/Paths.h"

using namespace Paints;

// The paintings of items, spells and quests: files in unreal/Interface/Items, Spells, Quests and Ground, named like the thing in small letters.

namespace
{
	struct FPainting { FString File; TArray<FColor> Colours; int32 W = 0, H = 0; };

	FString PathOf(const FString& File) { return FPaths::ConvertRelativePathToFull(FPaths::ProjectDir() / TEXT("Interface") / *(File + TEXT(".jpg"))); }

	/** Whether there is such a file. Looked up once. */
	bool HasPainting(const FString& File)
	{
		static TMap<FString, bool> Known;
		if (const bool* bIs = Known.Find(File)) return *bIs;
		return Known.Add(File, FPaths::FileExists(PathOf(File)));
	}

	/** Only the last one is kept: what is on the screen has been painted at its size already. */
	const FPainting& PaintingOf(const FString& File)
	{
		static FPainting Last;
		if (Last.File == File) return Last;
		Last.File = File;
		Last.Colours.Reset();
		Last.W = Last.H = 0;
		FImage Image;
		if (FImageUtils::LoadImage(*PathOf(File), Image))
		{
			Image.ChangeFormat(ERawImageFormat::BGRA8, EGammaSpace::sRGB);
			Last.W = Image.SizeX;
			Last.H = Image.SizeY;
			Last.Colours.Append(Image.AsBGRA8().GetData(), Last.W * Last.H);
		}
		return Last;
	}
}

// Sample the paper only when a picture is first painted at its display size.
float APaintedHud::Brush(float U, float V)
{
	static const FImage Paper = []()
	{
		FImage Image;
		const FString Path = FPaths::ProjectDir() / TEXT("Interface/Art/brush.png");
		if (FImageUtils::LoadImage(*Path, Image)) Image.ChangeFormat(ERawImageFormat::BGRA8, EGammaSpace::sRGB);
		return Image;
	}();
	if (!Paper.SizeX || !Paper.SizeY) return 0.5f;
	const int32 X = FMath::Clamp(int32(U * Paper.SizeX), 0, Paper.SizeX - 1);
	const int32 Y = FMath::Clamp(int32(V * Paper.SizeY), 0, Paper.SizeY - 1);
	return FMath::Clamp((Paper.AsBGRA8()[Y * Paper.SizeX + X].G - 65.f) / 160.f, 0.f, 1.f);
}

bool APaintedHud::IsPainted(const FString& Name) { return HasPainting(PaintingFor(Name)); }

bool APaintedHud::Picture(const FString& File, float X, float Y, float W, float H, float Strength, bool bDiamond, int32 Rarity)
{
	if (!HasPainting(File)) return false;
	const FVector2D From = Snap(X, Y), Size = Snap(X + W, Y + H) - From;
	const int32 PW = FMath::RoundToInt(Size.X), PH = FMath::RoundToInt(Size.Y);
	if (PW < 2 || PH < 2) return true;
	const FPainting* Of = nullptr;
	const bool bItem = File.StartsWith(TEXT("Items/"));
	float Scale = 1, Left = 0, Top = 0;
	Stamp(Painted(FString::Printf(TEXT("picture %d %d %d %d "), PW, PH, bDiamond, Rarity) + File, PW, PH, [&](float PX, float PY)
	{
		if (!Of) // the first pixel
		{
			Of = &PaintingOf(File);
			Scale = bItem ? FMath::Max((float)Of->W / PW, (float)Of->H / PH) * 1.04f : FMath::Min((float)Of->W / PW, (float)Of->H / PH);
			Left = (Of->W - PW * Scale) / 2; // the middle of it, if the place has another shape
			Top = (Of->H - PH * Scale) / 2;
		}
		const FPainting& Is = *Of;
		const float Covers = bDiamond ? FMath::Clamp(0.5f + (PW / 2.f - FMath::Abs(PX - PW / 2.f) - FMath::Abs(PY - PH / 2.f)) * UE_INV_SQRT_2, 0.f, 1.f) : 1;
		if (Covers <= 0 || !Is.W) return FColor(0, 0, 0, 0);
		// everything that falls into this pixel, or it would flicker
		const float Reach = FMath::Max(1.f, Scale) / 2, MX = Left + PX * Scale, MY = Top + PY * Scale;
		float R = 0, G = 0, B = 0, All = 0, Wall = 0;
		for (int32 IY = FMath::FloorToInt(MY - Reach); IY < MY + Reach; IY++)
			for (int32 IX = FMath::FloorToInt(MX - Reach); IX < MX + Reach; IX++)
			{
				const float Part = (FMath::Min(MX + Reach, IX + 1.f) - FMath::Max(MX - Reach, (float)IX)) * (FMath::Min(MY + Reach, IY + 1.f) - FMath::Max(MY - Reach, (float)IY));
				const FColor& At = Is.Colours[FMath::Clamp(IY, 0, Is.H - 1) * Is.W + FMath::Clamp(IX, 0, Is.W - 1)];
				if (bItem)
				{
					// The studio backdrop is a smooth neutral grey vignette. Keep the edges of dark metal.
					const int32 Spread = FMath::Max3(At.R, At.G, At.B) - FMath::Min3(At.R, At.G, At.B);
					if (Is.W >= 5 && Is.H >= 5 && Spread <= 10 && At.G >= 18 && At.G <= 72)
					{
						const int32 SX = FMath::Clamp(IX, 2, Is.W - 3), SY = FMath::Clamp(IY, 2, Is.H - 3);
						const FColor* P = &Is.Colours[SY * Is.W + SX];
						const int32 Edge = FMath::Abs(P[-2].G - P[2].G) + FMath::Abs(P[-2 * Is.W].G - P[2 * Is.W].G);
						Wall += Part * (1 - FMath::SmoothStep(4.f, 14.f, float(Edge)));
					}
				}
				R += At.R * Part; G += At.G * Part; B += At.B * Part; All += Part;
			}
		if (bItem)
		{
			const float U = PX / PW, V = PY / PH;
			const float Tone = (0.32f + 0.86f * Brush(U, V)) * (1 - 0.95f * (FMath::Square(U - 0.5f) + FMath::Square(V - 0.5f)));
			const FColor Colours[] = { FColor(148, 139, 126), FColor(46, 154, 134), FColor(65, 130, 192), FColor(145, 98, 182), FColor(211, 135, 47) };
			const FColor Tint = Colours[FMath::Clamp(Rarity, 0, 4)];
			auto Channel = [&](float Sum, float Ink)
			{
				return uint8(FMath::Clamp(FMath::RoundToInt(FMath::Lerp(Sum / All * 1.24f, Ink * Tone, Wall / All)), 0, 255));
			};
			return FColor(Channel(R, Tint.R), Channel(G, Tint.G), Channel(B, Tint.B), FMath::RoundToInt(255 * Covers));
		}
		return FColor(FMath::RoundToInt(R / All), FMath::RoundToInt(G / All), FMath::RoundToInt(B / All), FMath::RoundToInt(255 * Covers));
	}, false, true), From, FVector2D(PW, PH), FLinearColor(1, 1, 1, Strength));
	return true;
}
