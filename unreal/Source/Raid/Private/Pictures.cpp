#include "PaintedHud.h"

#include "ImageCore.h"
#include "ImageUtils.h"
#include "Misc/Paths.h"

using namespace Paints;

// The paintings of items, spells and quests: files in unreal/Interface/Items, Spells, Quests and Ground, named like the thing in small letters.

namespace
{
	struct FPainting { FString File; TArray<FColor> Colours; int32 W = 0, H = 0; FIntRect Subject = FIntRect(0, 0, 0, 0); };

	FString PathOf(const FString& File) { return FPaths::ConvertRelativePathToFull(FPaths::ProjectDir() / TEXT("Interface") / *(File + TEXT(".jpg"))); }

	/** Whether there is such a file. Looked up once. */
	bool HasPainting(const FString& File)
	{
		static TMap<FString, bool> Known;
		if (const bool* bIs = Known.Find(File)) return *bIs;
		return Known.Add(File, FPaths::FileExists(PathOf(File)));
	}

	// The original JPEGs have a grey studio wall. Keep only broad, smooth patches
	// of it, including the opening through a ring. Small patches belong to the gear.
	void MarkWall(FPainting& Art)
	{
		const int32 W = Art.W, H = Art.H;
		if (W < 5 || H < 5) return;
		FColor* Pixels = Art.Colours.GetData();
		for (int32 Y = 0; Y < H; Y++)
			for (int32 X = 0; X < W; X++)
			{
				FColor& C = Pixels[Y * W + X];
				C.A = 0;
				if (C.G < 18 || C.G > 72 || FMath::Max3(C.R, C.G, C.B) - FMath::Min3(C.R, C.G, C.B) > 10) continue;
				const FColor* P = Pixels + FMath::Clamp(Y, 2, H - 3) * W + FMath::Clamp(X, 2, W - 3);
				if (FMath::Abs(P[-2].G - P[2].G) + FMath::Abs(P[-2 * W].G - P[2 * W].G) < 10) C.A = 1;
			}
		TArray<int32> Region;
		Region.Reserve(W * H);
		auto Visit = [&](int32 N) { if (Pixels[N].A == 1) { Pixels[N].A = 0; Region.Add(N); } };
		for (int32 i = 0; i < W * H; i++)
		{
			if (Pixels[i].A != 1) continue;
			Region.Reset();
			Visit(i);
			for (int32 j = 0; j < Region.Num(); j++)
			{
				const int32 N = Region[j];
				if (N % W) Visit(N - 1);
				if (N % W < W - 1) Visit(N + 1);
				if (N >= W) Visit(N - W);
				if (N < W * (H - 1)) Visit(N + W);
			}
			if (Region.Num() > W * H / 100) for (int32 N : Region) Pixels[N].A = 255;
		}

		// Frame the body of the object. A stray glint should not move the camera.
		TArray<int32> Columns, Rows;
		Columns.SetNumZeroed(W);
		Rows.SetNumZeroed(H);
		int32 Area = 0;
		for (int32 Y = 0; Y < H; Y++)
			for (int32 X = 0; X < W; X++)
				if (!Pixels[Y * W + X].A) { Columns[X]++; Rows[Y]++; Area++; }
		auto Margin = [Area](const TArray<int32>& Counts, bool bReverse)
		{
			int32 Sum = 0;
			for (int32 i = 0; i < Counts.Num(); i++)
			{
				Sum += Counts[bReverse ? Counts.Num() - 1 - i : i];
				if (Sum > Area / 100) return i;
			}
			return 0;
		};
		Art.Subject = FIntRect(Margin(Columns, false), Margin(Rows, false), W - Margin(Columns, true), H - Margin(Rows, true));
	}

	// The command paintings share one sheet. Leave a few pixels between crops.
	const FPainting* CommandArt(const FString& File)
	{
		static const TMap<FString, int32> Cells = {
			{TEXT("Spells/call_0"), 0}, {TEXT("Spells/call_1"), 1}, {TEXT("Spells/call_2"), 2},
			{TEXT("Spells/call_3"), 3}, {TEXT("Spells/order_23"), 4}, {TEXT("Spells/order_10"), 5},
			{TEXT("Spells/call_4"), 6}, {TEXT("Spells/order_26"), 7}, {TEXT("Spells/order_5"), 8},
			{TEXT("Spells/order_21"), 9}, {TEXT("Spells/order_22"), 10}, {TEXT("Spells/order_19"), 11},
			{TEXT("Spells/order_14"), 12}, {TEXT("Spells/order_15"), 13}, {TEXT("Spells/order_17"), 14},
			{TEXT("Spells/order_18"), 15}, {TEXT("Spells/order_13"), 16}, {TEXT("Spells/order_20"), 17}
		};
		const int32* Cell = Cells.Find(File);
		if (!Cell) return nullptr;
		auto ReadSheet = [](const TCHAR* Sheet, bool bOrders)
		{
			TArray<FPainting> Result;
			FImage Image;
			const FString Path = FPaths::ProjectDir() / TEXT("Interface/Art") / Sheet;
			if (!FPaths::FileExists(Path) || !FImageUtils::LoadImage(*Path, Image) || Image.SizeX < 96 || Image.SizeY < 96) return Result;
			Image.ChangeFormat(ERawImageFormat::BGRA8, EGammaSpace::sRGB);
			const int32 Rows[] = {0, Image.SizeY / 3, bOrders ? Image.SizeY * 2 / 3 : Image.SizeY * 811 / 1254, Image.SizeY};
			for (int32 i = 0; i < 9; i++)
			{
				FPainting& Tile = Result.AddDefaulted_GetRef();
				Tile.W = Image.SizeX / 3 - 8;
				Tile.H = Rows[i / 3 + 1] - Rows[i / 3] - 8;
				Tile.Subject = FIntRect(0, 0, Tile.W, Tile.H);
				const FColor* Start = Image.AsBGRA8().GetData() + (Rows[i / 3] + 4) * Image.SizeX + i % 3 * Image.SizeX / 3 + 4;
				Tile.Colours.Reserve(Tile.W * Tile.H);
				for (int32 y = 0; y < Tile.H; y++) Tile.Colours.Append(Start + y * Image.SizeX, Tile.W);
			}
			return Result;
		};
		static const TArray<FPainting> Calls = ReadSheet(TEXT("commands.png"), false);
		static const TArray<FPainting> Orders = ReadSheet(TEXT("orders.png"), true);
		const TArray<FPainting>& Tiles = *Cell < 9 ? Calls : Orders;
		const int32 Index = *Cell % 9;
		return Tiles.IsValidIndex(Index) ? &Tiles[Index] : nullptr;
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
			Last.Subject = FIntRect(0, 0, Last.W, Last.H);
			Last.Colours.Append(Image.AsBGRA8().GetData(), Last.W * Last.H);
			if (File.StartsWith(TEXT("Items/"))) MarkWall(Last);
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
	const bool bItem = File.StartsWith(TEXT("Items/")), bSpell = File.StartsWith(TEXT("Spells/"));
	bool bCommand = false;
	FVector3f Hue(0, 0, 0);
	float Scale = 1, Left = 0, Top = 0;
	Stamp(Painted(FString::Printf(TEXT("picture %d %d %d %d "), PW, PH, bDiamond, Rarity) + File, PW, PH, [&](float PX, float PY)
	{
		if (!Of) // the first pixel
		{
			Of = bSpell ? CommandArt(File) : nullptr;
			bCommand = Of != nullptr;
			if (!Of) Of = &PaintingOf(File);
			if (bSpell && !bCommand)
			{
				// Borrow the school's strongest pigment, even on a mostly silver emblem.
				for (int32 n = 0; n < Of->Colours.Num(); n += 17)
				{
					const FColor& C = Of->Colours[n];
					const float Floor = FMath::Min3(C.R, C.G, C.B);
					Hue += FVector3f(C.R - Floor, C.G - Floor, C.B - Floor);
				}
				const float Peak = Hue.GetMax();
				Hue = Peak > 0 ? Hue * (1.f / Peak) : FVector3f(1, 0.65f, 0.32f);
			}
			const FIntRect& Box = Of->Subject;
			Scale = bItem ? FMath::Max(float(Box.Width()) / PW, float(Box.Height()) / PH) : FMath::Min(float(Of->W) / PW, float(Of->H) / PH);
			if (bCommand && bDiamond) Scale *= 1.28f;
			else if (bSpell && !bCommand) Scale *= bDiamond ? 0.93f : 0.85f;
			Left = (Box.Min.X + Box.Max.X - PW * Scale) / 2;
			Top = (Box.Min.Y + Box.Max.Y - PH * Scale) / 2;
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
				if (bItem && (IX < 0 || IX >= Is.W || IY < 0 || IY >= Is.H)) { Wall += Part; All += Part; continue; }
				const FColor& At = Is.Colours[FMath::Clamp(IY, 0, Is.H - 1) * Is.W + FMath::Clamp(IX, 0, Is.W - 1)];
				if (bItem) Wall += Part * (At.A / 255.f);
				R += At.R * Part; G += At.G * Part; B += At.B * Part; All += Part;
			}
		if (bSpell && !bCommand)
		{
			const float U = PX / PW, V = PY / PH, Stroke = Brush(U, V);
			const float Peak = FMath::Max3(R, G, B) / All;
			const float Paper = (0.25f + Stroke * 0.75f) * (1 - FMath::SmoothStep(24.f, 124.f, Peak));
			const float Lum = (R + 2 * G + B) / (4 * All);
			const float Shade = FMath::RoundToFloat((Lum + 20 * (Stroke - 0.5f)) / 26) * 26;
			auto Ink = [&](float Sum, float Pigment)
			{
				const float Paint = 1.14f * Sum / All + (Shade - Lum) * 0.72f;
				return uint8(FMath::Clamp(FMath::RoundToInt(Paint + Paper * (12 + 87 * Pigment)), 0, 255));
			};
			return FColor(Ink(R, Hue.X), Ink(G, Hue.Y), Ink(B, Hue.Z), FMath::RoundToInt(255 * Covers));
		}
		if (bItem)
		{
			const float U = PX / PW, V = PY / PH;
			const float Tone = (0.32f + 0.81f * Brush(U, V)) * (1 - 0.95f * (FMath::Square(U - 0.5f) + FMath::Square(V - 0.5f)));
			const FColor Colours[] = { FColor(148, 139, 126), FColor(46, 154, 134), FColor(65, 130, 192), FColor(145, 98, 182), FColor(211, 135, 47) };
			const FColor Tint = Colours[FMath::Clamp(Rarity, 0, 4)];
			// Ink the dark side of a contour and break up the light into strokes.
			const int32 Radius = FMath::Max(2, FMath::RoundToInt(Scale * 1.25f));
			auto LightAt = [&](int32 DX, int32 DY)
			{
				const int32 SX = FMath::Clamp(int32(MX) + DX, 0, Is.W - 1);
				const int32 SY = FMath::Clamp(int32(MY) + DY, 0, Is.H - 1);
				const FColor& P = Is.Colours[SY * Is.W + SX];
				return P.A ? 160.f : float(P.G);
			};
			const float High = FMath::Max(FMath::Max(LightAt(-Radius, 0), LightAt(Radius, 0)), FMath::Max(LightAt(0, -Radius), LightAt(0, Radius)));
			const float Light = (R + G * 2 + B) / (4 * All);
			const float Edge = 1 - 0.56f * FMath::SmoothStep(30.f, 95.f, High - Light);
			const float Grain = Brush(V, 1 - U) - 0.55f;
			const float Value = Light * 1.24f + Grain * 27;
			const float Mark = FMath::Lerp(Value, FMath::RoundToFloat(Value / 26) * 26, 0.62f);
			auto Channel = [&](float Sum, float Ink, float Shadow)
			{
				const float Dye = Mark + (Sum / All - Light) * 1.55f;
				const float Paint = FMath::Max(0.f, Dye * Edge) + Shadow * (1 - FMath::Clamp(Light / 110, 0.f, 1.f));
				return uint8(FMath::Clamp(FMath::RoundToInt(FMath::Lerp(Paint, Ink * Tone, Wall / All)), 0, 255));
			};
			return FColor(Channel(R, Tint.R, 10), Channel(G, Tint.G, 8), Channel(B, Tint.B, 19), FMath::RoundToInt(255 * Covers));
		}
		return FColor(FMath::RoundToInt(R / All), FMath::RoundToInt(G / All), FMath::RoundToInt(B / All), FMath::RoundToInt(255 * Covers));
	}, false, true), From, FVector2D(PW, PH), FLinearColor(1, 1, 1, Strength));
	return true;
}
