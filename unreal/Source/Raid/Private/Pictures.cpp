#include "PaintedHud.h"

#include "ImageCore.h"
#include "ImageUtils.h"
#include "Misc/Paths.h"

using namespace Paints;

// The paintings of items and spells: files in unreal/Interface/Items and Spells, named like the thing in small letters.

namespace
{
	struct FPainting { TArray<FColor> Colours; int32 W = 0, H = 0; };

	/** Read once. Without colours if there is no such file. */
	const FPainting& PaintingOf(const FString& File)
	{
		static TMap<FString, FPainting> Known;
		if (const FPainting* Is = Known.Find(File)) return *Is;
		FPainting& New = Known.Add(File);
		const FString Path = FPaths::ConvertRelativePathToFull(FPaths::ProjectDir() / TEXT("Interface") / *(File + TEXT(".jpg")));
		FImage Image;
		if (FPaths::FileExists(Path) && FImageUtils::LoadImage(*Path, Image))
		{
			Image.ChangeFormat(ERawImageFormat::BGRA8, EGammaSpace::sRGB);
			New.W = Image.SizeX;
			New.H = Image.SizeY;
			New.Colours.Append(Image.AsBGRA8().GetData(), New.W * New.H);
		}
		return New;
	}
}

bool APaintedHud::Picture(const FString& File, float X, float Y, float W, float H, float Strength, bool bDiamond)
{
	const FPainting& Is = PaintingOf(File);
	if (!Is.W) return false;
	const FVector2D From = Snap(X, Y), Size = Snap(X + W, Y + H) - From;
	const int32 PW = FMath::RoundToInt(Size.X), PH = FMath::RoundToInt(Size.Y);
	if (PW < 2 || PH < 2) return true;
	const float Scale = FMath::Min((float)Is.W / PW, (float)Is.H / PH), Left = (Is.W - PW * Scale) / 2, Top = (Is.H - PH * Scale) / 2; // the middle of it, if the place has another shape
	Stamp(Painted(FString::Printf(TEXT("picture %d %d %d "), PW, PH, bDiamond) + File, PW, PH, [&](float PX, float PY)
	{
		const float Covers = bDiamond ? FMath::Clamp(0.5f + (PW / 2.f - FMath::Abs(PX - PW / 2.f) - FMath::Abs(PY - PH / 2.f)) * UE_INV_SQRT_2, 0.f, 1.f) : 1;
		if (Covers <= 0) return FColor(0, 0, 0, 0);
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
	}), From, FVector2D(PW, PH), FLinearColor(1, 1, 1, Strength));
	return true;
}
