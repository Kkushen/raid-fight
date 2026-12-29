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

bool APaintedHud::IsPainted(const FString& Name) { return HasPainting(PaintingFor(Name)); }

bool APaintedHud::Picture(const FString& File, float X, float Y, float W, float H, float Strength, bool bDiamond)
{
	if (!HasPainting(File)) return false;
	const FVector2D From = Snap(X, Y), Size = Snap(X + W, Y + H) - From;
	const int32 PW = FMath::RoundToInt(Size.X), PH = FMath::RoundToInt(Size.Y);
	if (PW < 2 || PH < 2) return true;
	const FPainting* Of = nullptr;
	const bool bItem = File.StartsWith(TEXT("Items/"));
	float Scale = 1, Left = 0, Top = 0;
	Stamp(Painted(FString::Printf(TEXT("picture %d %d %d "), PW, PH, bDiamond) + File, PW, PH, [&](float PX, float PY)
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
		float R = 0, G = 0, B = 0, All = 0;
		for (int32 IY = FMath::FloorToInt(MY - Reach); IY < MY + Reach; IY++)
			for (int32 IX = FMath::FloorToInt(MX - Reach); IX < MX + Reach; IX++)
			{
				const float Part = (FMath::Min(MX + Reach, IX + 1.f) - FMath::Max(MX - Reach, (float)IX)) * (FMath::Min(MY + Reach, IY + 1.f) - FMath::Max(MY - Reach, (float)IY));
				const FColor& At = Is.Colours[FMath::Clamp(IY, 0, Is.H - 1) * Is.W + FMath::Clamp(IX, 0, Is.W - 1)];
				R += At.R * Part; G += At.G * Part; B += At.B * Part; All += Part;
			}
		return FColor(FMath::RoundToInt(R / All), FMath::RoundToInt(G / All), FMath::RoundToInt(B / All), FMath::RoundToInt(255 * Covers));
	}, false, true), From, FVector2D(PW, PH), FLinearColor(1, 1, 1, Strength));
	return true;
}
