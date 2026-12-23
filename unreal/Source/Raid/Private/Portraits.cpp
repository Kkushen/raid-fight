#include "PaintedHud.h"

#include "CanvasItem.h"
#include "Components/SceneCaptureComponent2D.h"
#include "Components/SkeletalMeshComponent.h"
#include "Engine/Canvas.h"
#include "Engine/Texture2D.h"
#include "Engine/TextureRenderTarget2D.h"
#include "Engine/World.h"
#include "Fighter.h"
#include "TextureResource.h"

using namespace Paints;

namespace
{
	constexpr int32 Sharp = 1024, Kept = Sharp / 2; // pixels along a side: taken twice as big, which smooths the edges

	/** The colour around a place in the picture, over a square of this many of its pixels. Alpha is how much of that is somebody. */
	FVector4f Near(const TArray<FColor>& Shot, float X, float Y, float Step)
	{
		const float Half = FMath::Max(1.f, Step) / 2, Left = X - Half, Right = X + Half, Top = Y - Half, Bottom = Y + Half;
		FVector4f Sum(0, 0, 0, 0);
		float All = 0;
		for (int32 PY = FMath::FloorToInt(Top); PY < Bottom; PY++)
			for (int32 PX = FMath::FloorToInt(Left); PX < Right; PX++)
			{
				const float Part = (FMath::Min(Right, PX + 1.f) - FMath::Max(Left, (float)PX)) * (FMath::Min(Bottom, PY + 1.f) - FMath::Max(Top, (float)PY));
				const FColor& Is = Shot[FMath::Clamp(PY, 0, Kept - 1) * Kept + FMath::Clamp(PX, 0, Kept - 1)];
				Sum += FVector4f(Is.R, Is.G, Is.B, Is.A) * Part;
				All += Part;
			}
		return Sum / FMath::Max(0.0001f, All);
	}

	/** The picture in front of a dark wall with some light in the colour of the class. X and Y from 0 to 1. */
	FColor InFront(const TArray<FColor>& Shot, float X, float Y, float Step, const FColor& Class)
	{
		const FVector4f Is = Near(Shot, X * Kept, Y * Kept, Step * Kept);
		const float Light = 0.5f * FMath::Square(FMath::Max(0.f, 1 - FMath::Sqrt(FMath::Square(X - 0.5f) + FMath::Square(Y - 0.42f)) / 0.72f)), Free = 1 - Is.W / 255;
		auto Mix = [&](float Has, float Wall, float Of) { return (uint8)FMath::Clamp(FMath::RoundToInt(Has + Free * (Wall + Of * Light)), 0, 255); };
		return FColor(Mix(Is.X, 14, Class.R), Mix(Is.Y, 15, Class.G), Mix(Is.Z, 18, Class.B));
	}
}

// ---- taking them ----

void APaintedHud::Meet(int32 Id, AFighter* Who, bool bBoss)
{
	constexpr float Side = 24; // degrees from straight ahead
	if (!Who || !Who->Body || FaceShots.Contains(Id) || GFrameCounter < NextFace || GetWorld()->GetTimeSeconds() < 1.5) return;
	const FVector Reach = Who->Body->Bounds.BoxExtent;
	const float Large = FMath::Max<float>(Reach.Z * 2, (Reach.X + Reach.Y) * 0.8f); // how high or long the body is
	const float Far = bBoss ? FMath::Clamp(Large * 3.4f, 200.f, 4000.f) : 190; // centimetres away. A face fills the picture, and so do the head and shoulders of a boss
	TPair<int32, uint64>& Try = FaceTries.FindOrAdd(Id); // how often, and when again
	if (GFrameCounter < Try.Value) return;
	const bool bLast = Try.Key >= 12; // then it has to do
	Try.Key++;
	Try.Value = GFrameCounter + 15;
	if (!bLast && (Who->IsCasting() || Who->IsDown())) return;
	if (!Eye)
	{
		Eye = NewObject<USceneCaptureComponent2D>(this);
		Eye->bCaptureEveryFrame = false;
		Eye->bCaptureOnMovement = false;
		Eye->PrimitiveRenderMode = ESceneCapturePrimitiveRenderMode::PRM_UseShowOnlyList;
		Eye->FOVAngle = 16;
		Eye->ShowFlags.SetEyeAdaptation(true);
		Eye->ShowFlags.SetBloom(false); // whoever glows would be nothing but light
		Eye->bAlwaysPersistRenderingState = true;
		FPostProcessSettings& Film = Eye->PostProcessSettings;
		Film.bOverride_AutoExposureMethod = Film.bOverride_AutoExposureApplyPhysicalCameraExposure = Film.bOverride_AutoExposureBias = true;
		Film.AutoExposureMethod = AEM_Manual;
		Film.AutoExposureApplyPhysicalCameraExposure = false;
		Eye->RegisterComponent();
		auto Film1 = [this](EPixelFormat Format, bool bLinear)
		{
			UTextureRenderTarget2D* Is = NewObject<UTextureRenderTarget2D>(this);
			Is->ClearColor = FLinearColor::Black;
			Is->InitCustomFormat(Sharp, Sharp, Format, bLinear);
			Is->UpdateResourceImmediate(true);
			return Is;
		};
		EyeColours = Film1(PF_B8G8R8A8, false);
		EyeDepths = Film1(PF_FloatRGBA, true);
	}

	static const FName Skull(TEXT("head"));
	FVector At = Who->Body->DoesSocketExist(Skull) ? Who->Body->GetSocketLocation(Skull) : Who->GetActorLocation() + FVector(0, 0, Who->Height() * 0.9f);
	if (bBoss) At = FMath::Lerp(At, Who->Body->Bounds.Origin, 0.35);
	const FVector From = At + FRotator(0, Who->Heading() + Side, 0).Vector() * Far + FVector(0, 0, Far * 0.03f);
	Eye->SetWorldLocationAndRotation(From, (At - From).Rotation());
	Eye->ClearShowOnlyComponents();
	Eye->ShowOnlyActorComponents(Who);

	// First how far away everything is: that tells them from the empty space around, and whether a bow or an arm is in front of the face
	Eye->CaptureSource = ESceneCaptureSource::SCS_SceneDepth;
	Eye->TextureTarget = EyeDepths;
	Eye->CaptureScene();
	TArray<FFloat16Color> Ways;
	FTextureRenderTargetResource* Read = EyeDepths->GameThread_GetRenderTargetResource();
	if (!Read || !Read->ReadFloat16Pixels(Ways) || Ways.Num() != Sharp * Sharp) Ways.Reset();
	auto Way = [&Ways](int32 Pixel) { return Ways.IsEmpty() ? 0.f : Ways[Pixel].R.GetFloat(); };
	auto Solid = [&Way, Far, Large, bBoss](int32 Pixel) { const float Is = Way(Pixel); return Is > 1 && Is < Far + 400 + (bBoss ? Large : 0); };
	int32 Hidden = 0, Looked = 0;
	for (int32 Y = Sharp * 25 / 100; Y < Sharp * 55 / 100; Y += 4)
		for (int32 X = Sharp * 38 / 100; X < Sharp * 62 / 100; X += 4, Looked++) Hidden += Solid(Y * Sharp + X) && Way(Y * Sharp + X) < Far - 35;
	if (!bLast && !bBoss && Hidden * 100 > Looked) return;

	// One sits by the fire and the next in a dark corner: a first try tells how much light this face needs
	Eye->CaptureSource = ESceneCaptureSource::SCS_FinalColorLDR;
	Eye->TextureTarget = EyeColours;
	Eye->PostProcessSettings.AutoExposureBias = 0;
	Eye->CaptureScene();
	TArray<FColor> Pixels;
	Read = EyeColours->GameThread_GetRenderTargetResource();
	if (Read && Read->ReadPixels(Pixels) && Pixels.Num() == Sharp * Sharp)
	{
		TArray<float> Lights;
		double Sum = 0;
		for (int32 Y = Sharp * 25 / 100; Y < Sharp * 58 / 100; Y += 8)
			for (int32 X = Sharp * 32 / 100; X < Sharp * 68 / 100; X += 8)
				if (const float L = FLinearColor(Pixels[Y * Sharp + X]).GetLuminance(); L > 0.004f) { Lights.Add(L); Sum += FMath::Loge(L); }
		if (Lights.Num())
		{
			Lights.Sort();
			// as bright as a face should be, but the brightest part of it not white
			const float Usual = FMath::Log2(0.13f / FMath::Exp(Sum / Lights.Num())), Most = FMath::Log2(0.45f / Lights[Lights.Num() * 9 / 10]);
			Eye->PostProcessSettings.AutoExposureBias = FMath::Clamp(FMath::Min(Usual, Most) * 1.2f, -5.f, 4.f);
		}
	}
	Eye->CaptureScene();
	NextFace = GFrameCounter + 3;
	if (!Read || !Read->ReadPixels(Pixels) || Pixels.Num() != Sharp * Sharp) return;
	UE_LOG(LogTemp, Display, TEXT("LogRaid face %d light %.2f after %d"), Id, Eye->PostProcessSettings.AutoExposureBias, Try.Key);

	TArray<FColor>& Shot = FaceShots.Add(Id);
	Shot.SetNumUninitialized(Kept * Kept);
	for (int32 Y = 0; Y < Kept; Y++)
		for (int32 X = 0; X < Kept; X++)
		{
			int32 R = 0, G = 0, B = 0, A = 0;
			for (int32 n = 0; n < 4; n++)
			{
				const int32 Pixel = (Y * 2 + n / 2) * Sharp + X * 2 + n % 2;
				const FColor& Is = Pixels[Pixel];
				const bool bSolid = Solid(Pixel);
				A += bSolid ? 255 : 0;
				if (bSolid || FMath::Max3(Is.R, Is.G, Is.B) > 12) { R += Is.R; G += Is.G; B += Is.B; } // what glows has no depth, but it shines on the wall
			}
			Shot[Y * Kept + X] = FColor(R / 4, G / 4, B / 4, A / 4);
		}
}

// ---- showing them ----

void APaintedHud::Face(int32 Id, const FString& Class, float X, float Y, float R, const FLinearColor& Line, bool bLit, float Strength)
{
	const TArray<FColor>* Shot = FaceShots.Find(Id);
	Gem(X, Y, R, Shot ? FString() : (Class.Contains(TEXT("/")) ? Class : TEXT("class/") + Class), Line, bLit, Strength);
	if (!Shot) return;
	FString Sort, Name;
	if (!Class.Split(TEXT("/"), &Sort, &Name)) Name = Class;
	const FColor Of = ClassColour(Name).ToFColorSRGB();
	const float Out = R * Unit, Half = FMath::CeilToFloat(Out) + 1, Scale = 0.36f / Out; // only the face
	const int32 Size = FMath::RoundToInt(Half * 2);
	UTexture2D* Picture = Painted(FString::Printf(TEXT("face %d %.1f"), Id, Out), Size, Size, [&](float PX, float PY)
	{
		const float DX = PX - Half, DY = PY - Half, In = FMath::Clamp(0.5f + (Out - FMath::Abs(DX) - FMath::Abs(DY)) * UE_INV_SQRT_2, 0.f, 1.f);
		if (In <= 0) return FColor(0, 0, 0, 0);
		FColor Is = InFront(*Shot, 0.5f + DX * Scale, 0.43f + DY * Scale, Scale, Of);
		Is.A = FMath::RoundToInt(255 * In);
		return Is;
	});
	Stamp(Picture, FVector2D(FMath::RoundToDouble(X * Unit) - Half, FMath::RoundToDouble(Y * Unit) - Half), FVector2D(Size), FLinearColor(Strength, Strength, Strength));
	Diamond(X, Y, R, Faded(bLit ? Glint : Line, Strength), bLit ? 2.5f : 2);
}

void APaintedHud::Painting(int32 Id, const FString& Class, float X, float Y, float Size, float Strength)
{
	const FVector2D From = Snap(X, Y), To = Snap(X + Size, Y + Size);
	Fill(X, Y, Size, Size, Faded(Plate, Strength));
	if (const TArray<FColor>* Shot = FaceShots.Find(Id))
	{
		const FColor Of = ClassColour(Class).ToFColorSRGB();
		const int32 W = FMath::Max(1, FMath::RoundToInt(To.X - From.X)), H = FMath::Max(1, FMath::RoundToInt(To.Y - From.Y));
		Stamp(Painted(FString::Printf(TEXT("painting %d %d %d"), Id, W, H), W, H, [&](float PX, float PY) { return InFront(*Shot, PX / W, PY / H, 1.f / W, Of); }), From, To - From, FLinearColor(Strength, Strength, Strength));
		return;
	}
	Mist(X, Y, Size, Size, ClassColour(Class), Strength);
	Relic(TEXT("class/") + Class, X + Size / 2, Y + Size * 0.42f, Size * 0.6f, Strength);
}
