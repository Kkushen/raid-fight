#include "PaintedHud.h"

#include "ImageCore.h"
#include "ImageUtils.h"
#include "Misc/Paths.h"

using namespace Paints;

// The paintings of items, spells and quests: files in unreal/Interface/Items, Spells, Quests and Ground, named like the thing in small letters.

namespace
{
	struct FPainting { bool bIllustration = false; FString File; TArray<FColor> Colours; int32 W = 0, H = 0; FIntRect Subject = FIntRect(0, 0, 0, 0); };

	FString PathOf(const FString& File)
	{
		const FString Root = FPaths::ConvertRelativePathToFull(FPaths::ProjectDir() / TEXT("Interface"));
		if (File.StartsWith(TEXT("Items/")) || File.StartsWith(TEXT("Quests/")))
		{
			const FString Panel = File.StartsWith(TEXT("Items/")) ? FString(TEXT("Gear/")) + File.Mid(6) : File;
			const FString Path = Root / (Panel + TEXT(".png"));
			if (FPaths::FileExists(Path)) return Path;
		}
		return Root / (File + TEXT(".jpg"));
	}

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

	}

	void FrameGear(FPainting& Art)
	{
		const int32 W = Art.W, H = Art.H;
		const FColor* Pixels = Art.Colours.GetData();
		// Frame the body of the object. A stray glint should not move the camera.
		TArray<int32> Columns, Rows;
		Columns.SetNumZeroed(W);
		Rows.SetNumZeroed(H);
		int32 Area = 0;
		for (int32 Y = 0; Y < H; Y++)
			for (int32 X = 0; X < W; X++)
				if (Pixels[Y * W + X].A < 128) { Columns[X]++; Rows[Y]++; Area++; }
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

	// Transparent subjects share the paper and lighting of the equipment cards.
	const FPainting* IconArt(const FString& File)
	{
		static const TMap<FString, int32> Cells = {
			{TEXT("stat_main_1"), 0}, {TEXT("stat_main_2"), 1}, {TEXT("stat_main_3"), 2}, {TEXT("stat_power"), 3},
			{TEXT("stat_crit"), 4}, {TEXT("stat_haste"), 5}, {TEXT("stat_stamina"), 6}, {TEXT("stat_spirit"), 7},
			{TEXT("trait_rotation"), 8}, {TEXT("trait_footwork"), 9}, {TEXT("trait_awareness"), 10}, {TEXT("trait_discipline"), 11},
			{TEXT("trait_composure"), 12}, {TEXT("trait_greed"), 13}, {TEXT("habit_mood"), 14}, {TEXT("lead_late"), 15},
			{TEXT("boulder_toss"), 16}, {TEXT("war_chant"), 17}, {TEXT("great_roar"), 18}, {TEXT("pounce"), 19},
			{TEXT("the_pack"), 20}, {TEXT("blood_scent"), 21}, {TEXT("deep_cuts"), 22}, {TEXT("fist_blow"), 23},
			{TEXT("sharp_eyes"), 24}, {TEXT("thick_skin"), 25}, {TEXT("quick_feet"), 26}, {TEXT("nerves_of_rope"), 27},
			{TEXT("fast_kick"), 28}, {TEXT("second_wind"), 29}, {TEXT("always_ready"), 30}, {TEXT("fast_learner"), 31},
			{TEXT("call_0"), 32}, {TEXT("call_1"), 33}, {TEXT("call_2"), 34}, {TEXT("call_3"), 35},
			{TEXT("order_23"), 36}, {TEXT("order_10"), 37}, {TEXT("call_4"), 38}, {TEXT("order_26"), 39},
			{TEXT("order_21"), 40}, {TEXT("order_22"), 41}, {TEXT("order_14"), 42}, {TEXT("order_15"), 43},
			{TEXT("order_19"), 44}, {TEXT("order_20"), 45}, {TEXT("order_5"), 46}, {TEXT("order_12"), 47},
			{TEXT("high_tide"), 48}, {TEXT("tide_ward"), 49}, {TEXT("riptide"), 50}, {TEXT("healing_wave"), 51},
			{TEXT("chain_heal"), 52}, {TEXT("splash"), 53}, {TEXT("old_songs"), 54}, {TEXT("quick_drums"), 55},
			{TEXT("spring_tide"), 56}, {TEXT("coral_shell"), 57}, {TEXT("strong_current"), 58}, {TEXT("deep_water"), 59},
			{TEXT("undertow"), 60}, {TEXT("first_light"), 61}, {TEXT("longer_ward"), 62}, {TEXT("last_toll"), 63}
		};
		const int32* Cell = Cells.Find(File.Mid(7));
		if (!Cell) return nullptr;
		static const TCHAR* Paths[] = { TEXT("stats.png"), TEXT("traits.png"), TEXT("commands.png"), TEXT("tides.png") };
		static TArray<FPainting> Sheets[UE_ARRAY_COUNT(Paths)];
		auto& Tiles = Sheets[*Cell / 16];
		if (Tiles.IsEmpty())
		{
			Tiles.SetNum(16);
			FImage Image;
			const FString Path = FPaths::ProjectDir() / TEXT("Interface/Art") / Paths[*Cell / 16];
			if (!FImageUtils::LoadImage(*Path, Image) || Image.SizeX < 96 || Image.SizeY < 96) return nullptr;
			Image.ChangeFormat(ERawImageFormat::BGRA8, EGammaSpace::sRGB);
			for (int32 i = 0; i < 16; i++)
			{
				FPainting& Tile = Tiles[i];
				Tile.W = Image.SizeX / 4 - 4;
				Tile.H = Image.SizeY / 4 - 4;
				Tile.Subject = FIntRect(0, 0, Tile.W, Tile.H);
				const FColor* Start = Image.AsBGRA8().GetData() + ((i / 4) * Image.SizeY / 4 + 2) * Image.SizeX + i % 4 * Image.SizeX / 4 + 2;
				Tile.Colours.Reserve(Tile.W * Tile.H);
				for (int32 y = 0; y < Tile.H; y++) Tile.Colours.Append(Start + y * Image.SizeX, Tile.W);
			}
		}
		return Tiles[*Cell % 16].W ? &Tiles[*Cell % 16] : nullptr;
	}

	/** Only the last one is kept: what is on the screen has been painted at its size already. */
	const FPainting& PaintingOf(const FString& File)
	{
		static FPainting Last;
		if (Last.File == File) return Last;
		Last.File = File;
		Last.bIllustration = false;
		Last.Colours.Reset();
		Last.W = Last.H = 0;
		FImage Image;
		const FString Path = PathOf(File);
		if (FImageUtils::LoadImage(*Path, Image))
		{
			Image.ChangeFormat(ERawImageFormat::BGRA8, EGammaSpace::sRGB);
			Last.W = Image.SizeX;
			Last.H = Image.SizeY;
			Last.Subject = FIntRect(0, 0, Last.W, Last.H);
			Last.Colours.Append(Image.AsBGRA8().GetData(), Last.W * Last.H);
			Last.bIllustration = Path.EndsWith(TEXT(".png"));
			if (!Last.bIllustration && File.StartsWith(TEXT("Items/")))
			{
				MarkWall(Last);
				FrameGear(Last);
			}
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

bool APaintedHud::Picture(const FString& File, float X, float Y, float W, float H, float Strength, bool bDiamond, int32 Rarity, const FString& SymbolName)
{
	if (!HasPainting(File)) return false;
	const FVector2D From = Snap(X, Y), Size = Snap(X + W, Y + H) - From;
	const int32 PW = FMath::RoundToInt(Size.X), PH = FMath::RoundToInt(Size.Y);
	if (PW < 2 || PH < 2) return true;
	const FPainting* Of = nullptr;
	const bool bItem = File.StartsWith(TEXT("Items/")), bSpell = File.StartsWith(TEXT("Spells/"));
	TArray<float> Mask;
	const int32 Side = FMath::Max(2, FMath::RoundToInt(FMath::Min(PW, PH) * (bDiamond ? 0.63f : 0.84f)));
	bool bCutout = false;
	FVector3f Hue(0, 0, 0);
	float Scale = 1, Left = 0, Top = 0;
	Stamp(Painted(FString::Printf(TEXT("picture %d %d %d %d "), PW, PH, bDiamond, Rarity) + File, PW, PH, [&](float PX, float PY)
	{
		if (!Of) // the first pixel
		{
			Of = &PaintingOf(File);
			if (bSpell)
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
				// Keep the commands legible by colour as well as silhouette.
				if (File == TEXT("Spells/order_10")) Hue = FVector3f(1, 0.39f, 0.03f);
				if (File == TEXT("Spells/call_4")) Hue = FVector3f(0, 0.8f, 1);
				if (File == TEXT("Spells/call_1") || File == TEXT("Spells/order_22")) Hue = FVector3f(0, 0.44f, 1);
				if (File == TEXT("Spells/order_21")) Hue = FVector3f(1, 0, 0);
				if (File == TEXT("Spells/trait_discipline") || File == TEXT("Spells/stat_stamina")) Hue = FVector3f(0, 0.47f, 0.85f);
				if (File == TEXT("Spells/stat_crit") || File == TEXT("Spells/great_roar")) Hue = FVector3f(0.94f, 0.06f, 0.18f);
				if (File == TEXT("Spells/war_chant")) Hue = FVector3f(0.73f, 0.25f, 0.92f);
				if (const FPainting* Art = IconArt(File))
				{
					Of = Art;
					bCutout = true;
				}
				else
				{
					const FString Id = Filed(SymbolName);
					const auto* Shape = Drawing(TEXT("spell/") + Id);
					if (!Shape) Shape = Drawing(Id);
					if (Shape) Mask = Covered(*Shape, Side);
				}
			}
			const FIntRect& Box = Of->Subject;
			Scale = (bItem || Of->bIllustration) ? FMath::Max(float(Box.Width()) / PW, float(Box.Height()) / PH) : FMath::Min(float(Of->W) / PW, float(Of->H) / PH);
			if (Of->bIllustration) Scale *= 1.06f;
			if (bCutout)
			{
				// Diagonal arrows need all four tips inside the diamond.
				const bool bArrows = bDiamond && (File == TEXT("Spells/order_10") || File == TEXT("Spells/call_4"));
				Scale = float(Of->W) / (Side * (bArrows ? 0.81f : 1.08f));
			}
			Left = (Box.Min.X + Box.Max.X - PW * Scale) / 2;
			Top = (Box.Min.Y + Box.Max.Y - PH * Scale) / 2;
		}
		const FPainting& Is = *Of;
		const float Covers = bDiamond ? FMath::Clamp(0.5f + (PW / 2.f - FMath::Abs(PX - PW / 2.f) - FMath::Abs(PY - PH / 2.f)) * UE_INV_SQRT_2, 0.f, 1.f) : 1;
		if (Covers <= 0 || !Is.W) return FColor(0, 0, 0, 0);
		const float U = PX / PW, V = PY / PH;
		const float Tone = (bItem && !Is.bIllustration) || bSpell ? (0.32f + 0.81f * Brush(U, V)) * (1 - 0.95f * (FMath::Square(U - 0.5f) + FMath::Square(V - 0.5f))) : 0.f;
		auto Emblem = [&](float A, float R, float G, float B)
		{
			auto Channel = [&](float Colour, float Ground)
			{
				return uint8(FMath::Clamp(FMath::RoundToInt(FMath::Lerp(Ground * Tone, Colour, A)), 0, 255));
			};
			return FColor(Channel(R, 42 + Hue.X * 125), Channel(G, 57 + Hue.Y * 105), Channel(B, 78 + Hue.Z * 122), FMath::RoundToInt(255 * Covers));
		};
		if (Mask.Num())
		{
			const int32 Col = int32(PX) - (PW - Side) / 2, Row = int32(PY) - (PH - Side) / 2;
			auto Coverage = [&](int32 I, int32 J)
			{
				return I >= 0 && J >= 0 && I < Side && J < Side ? FMath::Clamp(Mask[J * Side + I], 0.f, 1.f) : 0.f;
			};
			const float A = Coverage(Col, Row);
			const float Edge = Coverage(Col + 1, Row + 1) - Coverage(Col - 1, Row - 1);
			const float Metal = (V < 0.56f - U * 0.22f ? 228.f : 166.f + V * 54) + Edge * 42 + Brush(V, U) * 22;
			return Emblem(A, Metal + 9, Metal, Metal - 14);
		}
		// Average all the source pixels inside this pixel.
		const float Reach = FMath::Max(1.f, Scale) / 2, MX = Left + PX * Scale, MY = Top + PY * Scale;
		float R = 0, G = 0, B = 0, All = 0, Wall = 0;
		for (int32 IY = FMath::FloorToInt(MY - Reach); IY < MY + Reach; IY++)
			for (int32 IX = FMath::FloorToInt(MX - Reach); IX < MX + Reach; IX++)
			{
				const float Part = (FMath::Min(MX + Reach, IX + 1.f) - FMath::Max(MX - Reach, (float)IX)) * (FMath::Min(MY + Reach, IY + 1.f) - FMath::Max(MY - Reach, (float)IY));
				if ((bItem || bCutout || Is.bIllustration) && (IX < 0 || IX >= Is.W || IY < 0 || IY >= Is.H)) { Wall += Part; All += Part; continue; }
				const FColor& At = Is.Colours[FMath::Clamp(IY, 0, Is.H - 1) * Is.W + FMath::Clamp(IX, 0, Is.W - 1)];
				if (bCutout || Is.bIllustration)
				{
					const float Weight = Part * At.A / 255.f;
					R += At.R * Weight; G += At.G * Weight; B += At.B * Weight;
					Wall += Part - Weight; All += Part;
					continue;
				}
				if (bItem) Wall += Part * (At.A / 255.f);
				R += At.R * Part; G += At.G * Part; B += At.B * Part; All += Part;
			}
		if (bCutout)
		{
			const float Mass = FMath::Max(All - Wall, 0.001f);
			return Emblem(1 - Wall / All, 1.18f * R / Mass, 1.18f * G / Mass, 1.18f * B / Mass);
		}
		if (bItem || Is.bIllustration)
		{
			const FColor Colours[] = { FColor(148, 139, 126), FColor(46, 154, 134), FColor(65, 130, 192), FColor(145, 98, 182), FColor(211, 135, 47) };
			const FColor Tint = Colours[FMath::Clamp(Rarity, 0, 4)];
			if (Is.bIllustration)
			{
				// Average along the bristles so small cards keep strokes instead of speckles.
				const float Stroke = (Brush(U, V) + Brush(U + 0.008f, V - 0.006f) + Brush(U - 0.008f, V + 0.006f)) / 3;
				const float Paper = Wall * (0.28f + Stroke * 0.92f);
				const float Mass = FMath::Max(0.f, All - Wall);
				const float Light = (R + 2 * G + B) / (4 * FMath::Max(0.001f, Mass));
				// Vary the paint across midtones. Keep the brightest edges and deepest cuts.
				const float Pigment = Brush(0.08f + V * 0.81f, 0.14f + U * 0.81f);
				const float Grain = (Pigment - 0.52f) * 46 + (Stroke - 0.52f) * 16;
				const float Body = FMath::SmoothStep(4.f, 52.f, Light) * (1 - FMath::SmoothStep(195.f, 254.f, Light));
				const float Plane = FMath::RoundToFloat((Light + Grain) / 28) * 28;
				const float Mark = Body * (0.76f * (Plane - Light) + 0.24f * Grain + 5);
				auto Mix = [&](float Sum, float Ground)
				{
					const float Paint = Sum + Mass * Mark + (Sum - Mass * Light) * 0.1f;
					return uint8(FMath::Clamp(FMath::RoundToInt((Paint + Paper * Ground) / All), 0, 255));
				};
				return FColor(Mix(R, Tint.R), Mix(G, Tint.G), Mix(B, Tint.B), FMath::RoundToInt(255 * Covers));
			}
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
