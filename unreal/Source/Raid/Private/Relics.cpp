#include "PaintedHud.h"

#include "Rules.h"

using namespace Paints;

namespace
{
	/** What a thing is made of: its colours from shadow to light, how it shines and how rough it is. */
	struct FStuff { const TCHAR* Name; FColor Dark, Middle, Light; float Gloss, Rough, Grain; FColor Glows; };

	const FStuff Stuffs[] = {
		{ TEXT("steel"), FColor(28, 34, 44), FColor(118, 130, 146), FColor(238, 244, 250), 0.9f, 0.10f, 0, FColor(0, 0, 0) },
		{ TEXT("iron"), FColor(20, 21, 25), FColor(78, 80, 88), FColor(186, 188, 196), 0.5f, 0.30f, 0, FColor(0, 0, 0) },
		{ TEXT("gold"), FColor(66, 34, 10), FColor(198, 138, 48), FColor(255, 238, 168), 0.9f, 0.08f, 0, FColor(0, 0, 0) },
		{ TEXT("bronze"), FColor(44, 24, 14), FColor(146, 92, 52), FColor(246, 206, 154), 0.6f, 0.18f, 0, FColor(0, 0, 0) },
		{ TEXT("leather"), FColor(32, 17, 11), FColor(116, 70, 42), FColor(206, 154, 108), 0.12f, 0.35f, 0, FColor(0, 0, 0) },
		{ TEXT("hide"), FColor(28, 24, 22), FColor(110, 98, 88), FColor(214, 204, 190), 0.05f, 0.65f, 1, FColor(0, 0, 0) },
		{ TEXT("cloth"), FColor(38, 14, 26), FColor(134, 50, 66), FColor(230, 150, 150), 0.05f, 0.12f, 0, FColor(0, 0, 0) },
		{ TEXT("silk"), FColor(22, 22, 52), FColor(82, 84, 158), FColor(204, 206, 250), 0.3f, 0.06f, 0, FColor(0, 0, 0) },
		{ TEXT("wood"), FColor(30, 17, 10), FColor(110, 72, 42), FColor(202, 156, 106), 0.08f, 0.28f, 1, FColor(0, 0, 0) },
		{ TEXT("leaf"), FColor(24, 58, 18), FColor(104, 186, 58), FColor(236, 255, 168), 0.25f, 0.15f, 0, FColor(0, 0, 0) },
		{ TEXT("moss"), FColor(16, 26, 14), FColor(76, 104, 50), FColor(184, 204, 122), 0.08f, 0.55f, 0, FColor(0, 0, 0) },
		{ TEXT("bone"), FColor(56, 44, 34), FColor(184, 166, 136), FColor(252, 244, 222), 0.2f, 0.22f, 0, FColor(0, 0, 0) },
		{ TEXT("stone"), FColor(30, 30, 33), FColor(114, 112, 112), FColor(210, 206, 200), 0.06f, 0.70f, 0, FColor(0, 0, 0) },
		{ TEXT("ember"), FColor(26, 12, 12), FColor(108, 40, 24), FColor(255, 178, 88), 0.35f, 0.50f, 0, FColor(255, 96, 20) },
		{ TEXT("ice"), FColor(14, 42, 78), FColor(88, 160, 210), FColor(240, 252, 255), 1, 0.14f, 0, FColor(40, 110, 160) },
		{ TEXT("storm"), FColor(16, 24, 66), FColor(72, 104, 200), FColor(230, 240, 255), 0.8f, 0.12f, 0, FColor(60, 90, 220) },
		{ TEXT("soul"), FColor(14, 40, 42), FColor(64, 158, 142), FColor(222, 255, 238), 0.4f, 0.20f, 0, FColor(20, 120, 96) },
		{ TEXT("ruby"), FColor(54, 4, 12), FColor(192, 26, 42), FColor(255, 186, 176), 1, 0.05f, 0, FColor(90, 0, 10) },
		{ TEXT("pearl"), FColor(70, 62, 84), FColor(198, 190, 208), FColor(255, 252, 255), 0.7f, 0.03f, 0, FColor(0, 0, 0) },
	};

	const FStuff& StuffOf(const FString& Name)
	{
		for (const FStuff& One : Stuffs) if (Name == One.Name) return One;
		return Stuffs[0];
	}

	float Hash(int32 X, int32 Y)
	{
		uint32 Is = (uint32)X * 374761393u + (uint32)Y * 668265263u;
		Is = (Is ^ (Is >> 13)) * 1274126177u;
		return ((Is ^ (Is >> 16)) & 0xffff) / 65535.f;
	}

	/** Soft spots from 0 to 1, about one to a unit. */
	float Specks(float X, float Y)
	{
		const int32 IX = FMath::FloorToInt(X), IY = FMath::FloorToInt(Y);
		const float U = FMath::SmoothStep(0.f, 1.f, X - IX), V = FMath::SmoothStep(0.f, 1.f, Y - IY);
		return FMath::Lerp(FMath::Lerp(Hash(IX, IY), Hash(IX + 1, IY), U), FMath::Lerp(Hash(IX, IY + 1), Hash(IX + 1, IY + 1), U), V);
	}

	float Clouds(float X, float Y) { return Specks(X, Y) * 0.5f + Specks(X * 2.1f + 7, Y * 2.1f + 3) * 0.3f + Specks(X * 4.3f + 1, Y * 4.3f + 9) * 0.2f; }

	/** Blurs a picture of Size by Size, twice over a box, which is close to round. */
	TArray<float> Soft(const TArray<float>& Is, int32 Size, int32 Reach)
	{
		TArray<float> From = Is, To;
		To.SetNumZeroed(Size * Size);
		for (int32 Pass = 0; Pass < 4; Pass++)
		{
			const int32 Along = Pass % 2 ? Size : 1, Next = Pass % 2 ? 1 : Size;
			for (int32 Row = 0; Row < Size; Row++)
			{
				float Sum = 0;
				for (int32 i = -Reach; i < Size + Reach; i++)
				{
					if (i + Reach < Size) Sum += From[Row * Next + (i + Reach) * Along];
					if (i - Reach - 1 >= 0) Sum -= From[Row * Next + (i - Reach - 1) * Along];
					if (i >= 0 && i < Size) To[Row * Next + i * Along] = Sum / (2 * Reach + 1);
				}
			}
			Swap(From, To);
		}
		return From;
	}

	float AreaOf(const TArray<FVector2f>& Round)
	{
		float Sum = 0;
		for (int32 i = 0; i < Round.Num(); i++) { const FVector2f A = Round[i], B = Round[(i + 1) % Round.Num()]; Sum += A.X * B.Y - B.X * A.Y; }
		return FMath::Abs(Sum) / 2;
	}

	bool IsIn(const FVector2f& At, const TArray<FVector2f>& Round)
	{
		bool bIn = false;
		for (int32 i = 0; i < Round.Num(); i++)
		{
			const FVector2f A = Round[i], B = Round[(i + 1) % Round.Num()];
			if ((A.Y <= At.Y) != (B.Y <= At.Y) && At.X < A.X + (B.X - A.X) * (At.Y - A.Y) / (B.Y - A.Y)) bIn = !bIn;
		}
		return bIn;
	}

	/** The parts of a drawing that are much smaller than the largest: studs, grips, gems. With all their holes. */
	TArray<TArray<FVector2f>> Trimmings(const TArray<TArray<FVector2f>>& Rounds)
	{
		TArray<int32> Whose; // the outermost shape around each
		float Most = 0;
		for (int32 i = 0; i < Rounds.Num(); i++)
		{
			int32 Is = i;
			for (int32 n = 0; n < Rounds.Num(); n++) if (n != i && AreaOf(Rounds[n]) > AreaOf(Rounds[Is]) && IsIn(Rounds[i][0], Rounds[n])) Is = n;
			Whose.Add(Is);
			Most = FMath::Max(Most, AreaOf(Rounds[Is]));
		}
		TArray<TArray<FVector2f>> Small;
		for (int32 i = 0; i < Rounds.Num(); i++) if (AreaOf(Rounds[Whose[i]]) < Most * 0.3f) Small.Add(Rounds[i]);
		return Small;
	}

	/** The colour of one spot: Up is how much it faces the light, and Shine how much it throws it at us. */
	FVector3f Lit(const FStuff& Is, float Up, float Shine, float Glow)
	{
		auto Of = [](const FColor& C) { return FVector3f(C.R, C.G, C.B); };
		const FVector3f Base = Up < 0.5f ? FMath::Lerp(Of(Is.Dark), Of(Is.Middle), Up * 2) : FMath::Lerp(Of(Is.Middle), Of(Is.Light), Up * 2 - 1);
		return Base + FVector3f(255, 250, 235) * (Shine * Is.Gloss) + Of(Is.Glows) * Glow;
	}
}

void APaintedHud::Relic(const FString& Name, float X, float Y, float Size, float Strength, const FString& Else, const FString& Of)
{
	const int32 Pixels = FMath::Max(12, FMath::RoundToInt(Size * Unit));
	const FString Known = TEXT("relic ") + Name + Of + FString::Printf(TEXT(" %d"), Pixels);
	const FVector2D At(FMath::RoundToDouble(X * Unit - Pixels / 2.f), FMath::RoundToDouble(Y * Unit - Pixels / 2.f));
	const FLinearColor Shade(Strength, Strength, Strength, Strength);
	if (const TObjectPtr<UTexture2D>* Is = Pictures.Find(Known)) { Stamp(*Is, At, FVector2D(Pixels), Shade); return; }

	FString Made1;
	const TArray<TArray<FVector2f>>* Rounds = Drawing(Filed(Name), &Made1);
	if (!Rounds) Rounds = Drawing(Filed(Else), &Made1);
	if (!Rounds) return;
	if (!Of.IsEmpty()) Made1 = Of;
	// "steel+leather@35": small parts are of leather, and so is everything in the first 35 percent from the lower left, where grips are
	FString First = Made1, Second, Grip;
	Made1.Split(TEXT("+"), &First, &Second);
	Second.Split(TEXT("@"), &Second, &Grip);
	const FStuff& Main = StuffOf(First);
	const FStuff& Trim = Second.IsEmpty() ? Main : StuffOf(Second);
	const float Held = Grip.IsEmpty() ? 0 : FCString::Atof(*Grip) / 100;

	const TArray<float> Whole = Covered(*Rounds, Pixels), Small = Covered(Trimmings(*Rounds), Pixels);
	// it is highest where the most of it is around
	const float Scale = Pixels / 100.f;
	const TArray<float> Rim = Soft(Whole, Pixels, FMath::Max(1, FMath::RoundToInt(Scale * 1.2f))), Round = Soft(Whole, Pixels, FMath::Max(1, FMath::RoundToInt(Scale * 4.5f)));
	TArray<float> High;
	High.SetNumZeroed(Pixels * Pixels);
	for (int32 PY = 0; PY < Pixels; PY++)
		for (int32 PX = 0; PX < Pixels; PX++)
		{
			const int32 i = PY * Pixels + PX;
			const FStuff& Is = Small[i] > 0.5f ? Trim : Main;
			const float SX = PX / Scale, SY = PY / Scale;
			const float Bumps = Is.Grain > 0 ? Clouds((SX + SY) * 0.05f, (SX - SY) * 0.45f) : Clouds(SX * 0.13f, SY * 0.13f);
			High[i] = (Rim[i] * 2.6f + Round[i] * 9 + Bumps * Is.Rough * 5) * Scale;
		}
	const int32 Down = FMath::Max(1, FMath::RoundToInt(Scale * 2.5f));
	UTexture2D* Picture = Painted(Known, Pixels, Pixels, [&](float FX, float FY)
	{
		const int32 PX = (int32)FX, PY = (int32)FY, i = PY * Pixels + PX;
		auto In = [&](const TArray<float>& Has, int32 AX, int32 AY) { return Has[FMath::Clamp(AY, 0, Pixels - 1) * Pixels + FMath::Clamp(AX, 0, Pixels - 1)]; };
		// a dark line around it and its shadow below
		const float Around = FMath::Max(FMath::Min(1.f, Rim[i] * 2.2f) * 0.85f, PX >= Down && PY >= Down ? Round[(PY - Down) * Pixels + PX - Down] * 0.8f : 0.f), Has = Whole[i];
		if (Around <= 0 && Has <= 0) return FColor(0, 0, 0, 0);
		const FVector3f Faces = FVector3f(In(High, PX - 1, PY) - In(High, PX + 1, PY), In(High, PX, PY - 1) - In(High, PX, PY + 1), 1.5f).GetSafeNormal();
		const bool bHeld = Held > 0 && (FX + Pixels - FY) / (2 * Pixels) < Held;
		const FStuff& Is = Small[i] > 0.5f || bHeld ? Trim : Main;
		const float SX = FX / Scale, SY = FY / Scale;
		const float Ahead = FVector3f::DotProduct(Faces, FVector3f(-0.46f, -0.62f, 0.64f)), Back = FMath::Max(0.f, FVector3f::DotProduct(Faces, FVector3f(0.62f, 0.55f, 0.35f)));
		// what shines mirrors a bright sky and a dark ground
		const float Mirror = FMath::Sin((Faces.X * 0.7f + Faces.Y) * 5 + SY * 0.035f) * 0.16f * Is.Gloss;
		const float Up = FMath::Clamp(0.12f + 0.62f * FMath::Max(0.f, Ahead) + Mirror + (Clouds(SX * 0.09f + 5, SY * 0.09f) - 0.5f) * (0.25f + Is.Rough * 0.5f) + (0.5f - FY / Pixels) * 0.22f + Back * 0.12f, 0.f, 1.f);
		const float Shine = FMath::Pow(FMath::Clamp(FVector3f::DotProduct(Faces, FVector3f(-0.26f, -0.38f, 0.89f)), 0.f, 1.f), 26) * 0.42f;
		const float Glow = FMath::Square(FMath::Max(0.f, Clouds(SX * 0.11f + 3, SY * 0.11f + 8) - 0.38f) * 3.2f);
		const FVector3f Colour = Lit(Is, Up, Shine, FMath::Min(1.f, Glow));
		const float A = Has + (1 - Has) * Around, Part = Has / FMath::Max(0.001f, A);
		const float Stroke = Brush(FX / Pixels, FY / Pixels) - 0.5f;
		auto Byte = [Part, Stroke](float Value)
		{
			const float Tone = FMath::RoundToFloat((Value + Stroke * 38) / 28) * 28;
			return uint8(FMath::Clamp(FMath::RoundToInt(FMath::Lerp(Value, Tone, 0.65f) * Part), 0, 255));
		};
		return FColor(Byte(Colour.X), Byte(Colour.Y), Byte(Colour.Z), (uint8)FMath::Clamp(FMath::RoundToInt(A * 255), 0, 255));
	});
	Stamp(Picture, At, FVector2D(Pixels), Shade);
}

void APaintedHud::Mist(float X, float Y, float W, float H, const FLinearColor& Colour, float Strength)
{
	const FVector2D From = Snap(X, Y), Size = Snap(X + W, Y + H) - From;
	const int32 PW = FMath::RoundToInt(Size.X), PH = FMath::RoundToInt(Size.Y);
	if (PW < 2 || PH < 2) return;
	const FColor Of = Colour.ToFColorSRGB();
	Stamp(Painted(FString::Printf(TEXT("mist %d %d %d %d %d"), PW, PH, Of.R, Of.G, Of.B), PW, PH, [&](float PX, float PY)
	{
		const float DX = (PX - PW * 0.5f) / FMath::Min(PW, PH), DY = (PY - PH * 0.46f) / FMath::Min(PW, PH), Far = FMath::Sqrt(DX * DX + DY * DY);
		const float Fog = Clouds(DX * 4 + 20, DY * 5 + 20), Light = FMath::Square(FMath::Max(0.f, 1 - Far / 0.86f));
		const float Rays = 0.75f + 0.5f * Specks(FMath::Atan2(DY, DX) * 3.2f + 40, 3); // from behind the thing
		const float Much = Light * (0.35f + 0.75f * Fog) * Rays, Hot = FMath::Square(Light) * 0.22f;
		auto Mix = [&](float Wall, float Is) { return (uint8)FMath::Clamp(FMath::RoundToInt(Wall * (0.6f + 0.8f * Fog) + Is * Much * 0.8f + 255 * Hot * Fog), 0, 255); };
		return FColor(Mix(15, Of.R), Mix(16, Of.G), Mix(20, Of.B));
	}), From, Size, FLinearColor(Strength, Strength, Strength, Strength));
}

void APaintedHud::Molten(float X, float Y, float W, float H, const FLinearColor& Colour)
{
	const FVector2D From = Snap(X, Y), Size = Snap(X + W, Y + H) - From;
	const int32 PW = FMath::RoundToInt(Size.X), PH = FMath::RoundToInt(Size.Y);
	if (PW < 2 || PH < 2) return;
	const FColor Of = Colour.ToFColorSRGB();
	Stamp(Painted(FString::Printf(TEXT("molten %d %d %d %d %d"), PW, PH, Of.R, Of.G, Of.B), PW, PH, [&](float PX, float PY)
	{
		const float SX = PX / PH, SY = PY / PH, Fog = Clouds(SX * 1.1f + SY * 0.6f, SY * 2.2f), Vein = FMath::Square(FMath::Max(0.f, Clouds(SX * 0.9f - SY + 31, SY * 1.6f + 7) - 0.52f) * 3);
		const float Light = (0.5f + 0.75f * Fog) * (1.12f - 0.55f * FMath::Square(SY * 2 - 0.8f) * 0.6f);
		auto Mix = [&](float Is, float Hot) { return (uint8)FMath::Clamp(FMath::RoundToInt(Is * Light + Hot * Vein), 0, 255); };
		return FColor(Mix(Of.R, 120), Mix(Of.G, 84), Mix(Of.B, 40));
	}), From, Size, FLinearColor::White);
}

void APaintedHud::Treasure(const RfItem& Item, float X, float Y, float W, float H, float Size)
{
	const FString File = TEXT("Items/") + Filed(FRules::Text(Item.Name));
	const FLinearColor Of = QualityColour(Item.Quality);
	if (Picture(File, X, Y, W, H, Shown, false, Item.Quality) || Picture(File + TEXT("_") + FRules::Text(Item.Look), X, Y, W, H, Shown, false, Item.Quality)) { Quality(X, Y, W, H, Of, Shown); return; } // some names stand for a different thing in each class
	Mist(X, Y, W, H, Of, Shown);
	// what nobody has drawn yet at least looks like something its class would carry
	FString Boss, Kind;
	const bool bWeapon = Item.Slot == 0 && Item.Kind && FRules::Text(Item.Look).Split(TEXT("_"), &Boss, &Kind); // "brannoch_shield"
	const FString Else = bWeapon ? TEXT("look/") + Kind : Item.Slot < 3 ? FString::Printf(TEXT("slot/%d/%d"), Item.Slot, Item.Main) : FString::Printf(TEXT("slot/%d"), Item.Slot);
	Relic(FRules::Text(Item.Name), X + W / 2, Y + H / 2, Size, Shown, Else);
}

void APaintedHud::Crest(const FString& Name, float X, float Y, float R, bool bLit, float Strength)
{
	FString Sort, Who;
	if (!Name.Split(TEXT("/"), &Sort, &Who)) Who = Name;
	const FLinearColor Of = ClassColour(Who);
	const FColor Is = Of.ToFColorSRGB();
	const float Out = R * Unit, Half = FMath::CeilToFloat(Out) + 1;
	const int32 Size = FMath::RoundToInt(Half * 2);
	if (bLit) Diamond(X, Y, R, Faded(Glint, 0.55f * Strength), 0, R * 0.45f);
	// enamel in the colour of the class, lighter from above, in a bevelled frame
	const FString Known = FString::Printf(TEXT("crest %.1f %d "), Out, bLit) + Who;
	const TArray<TArray<FVector2f>>* Pattern = Drawing(TEXT("back/") + Who);
	TArray<float> Pressed;
	if (Pattern && !Pictures.Contains(Known)) Pressed = Covered(*Pattern, FMath::RoundToInt(Size * 0.72f));
	const int32 Wide1 = FMath::RoundToInt(Size * 0.72f), Aside = (Size - Wide1) / 2;
	Stamp(Painted(Known, Size, Size, [&](float PX, float PY)
	{
		const float DX = PX - Half, DY = PY - Half, Deep = (Out - FMath::Abs(DX) - FMath::Abs(DY)) * UE_INV_SQRT_2, In = FMath::Clamp(0.5f + Deep, 0.f, 1.f);
		if (In <= 0) return FColor(0, 0, 0, 0);
		const float Line = FMath::Max(1.5f, Out * 0.055f), Up = (-DX * 0.4f - DY) / Out; // -1 to 1
		float Red, Green, Blue;
		if (Deep < Line)
		{
			// two slopes, and the light comes from above
			const float Turn = (Deep < Line * 0.5f ? 1 : -1) * (DY < 0 ? 1 : -1), Light = 0.62f + 0.34f * Turn + 0.12f * Up;
			const FColor Metal = bLit ? FColor(255, 226, 180) : FColor((Is.R + 217) / 2, (Is.G + 178) / 2, (Is.B + 124) / 2);
			Red = Metal.R * Light; Green = Metal.G * Light; Blue = Metal.B * Light;
		}
		else
		{
			const float Far = FMath::Sqrt(DX * DX + DY * DY) / Out, Fog = Clouds(DX / Out * 3 + 11, DY / Out * 3 + 17);
			float Light = (0.17f + 0.42f * FMath::Square(FMath::Max(0.f, 1 - Far)) + 0.10f * Up) * (0.65f + 0.7f * Fog) * FMath::Clamp((Deep - Line) / (Line * 2) + 0.3f, 0.f, 1.f);
			const int32 AX = (int32)PX - Aside, AY = (int32)PY - Aside;
			if (Pressed.Num() && AX >= 0 && AY >= 0 && AX < Wide1 && AY < Wide1) Light += Pressed[AY * Wide1 + AX] * 0.13f * FMath::Clamp((Deep - Line * 2) / (Out * 0.15f), 0.f, 1.f);
			Light += Brush(PX / Size, PY / Size) * 0.32f;
			Red = 8 + Is.R * Light; Green = 9 + Is.G * Light; Blue = 12 + Is.B * Light;
		}
		return FColor(FMath::Clamp(FMath::RoundToInt(Red), 0, 255), FMath::Clamp(FMath::RoundToInt(Green), 0, 255), FMath::Clamp(FMath::RoundToInt(Blue), 0, 255), FMath::RoundToInt(In * 255));
	}), FVector2D(FMath::RoundToDouble(X * Unit) - Half, FMath::RoundToDouble(Y * Unit) - Half), FVector2D(Size), FLinearColor(Strength, Strength, Strength, Strength));
	Relic(Name, X, Y, R * (R > 34 ? 1.02f : 1.12f), Strength, Sort == TEXT("boss") ? TEXT("boss/other") : TEXT("key/talent"));
}
