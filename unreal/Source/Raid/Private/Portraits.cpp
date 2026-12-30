#include "PaintedHud.h"

#include "Async/ParallelFor.h"
#include "CanvasItem.h"
#include "Components/PointLightComponent.h"
#include "Components/SceneCaptureComponent2D.h"
#include "Components/SkeletalMeshComponent.h"
#include "Engine/AssetManager.h"
#include "Engine/Canvas.h"
#include "Engine/SkeletalMesh.h"
#include "Engine/StreamableManager.h"
#include "Engine/Texture2D.h"
#include "Engine/TextureRenderTarget2D.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "FightDirector.h"
#include "Fighter.h"
#include "Looks.h"
#include "ImageCore.h"
#include "ImageUtils.h"
#include "Materials/MaterialInterface.h"
#include "Misc/CommandLine.h"
#include "Misc/FileHelper.h"
#include "Misc/Parse.h"
#include "Misc/Paths.h"
#include "ReferenceSkeleton.h"
#include "Rules.h"
#include "TextureResource.h"

using namespace Paints;

namespace
{
	constexpr int32 Sharp = 1024, Kept = Sharp / 2; // pixels along a side: taken twice as big, which smooths the edges

	/** The colour around a place in the picture, over a square of this many of its pixels. Alpha is how much of that is somebody. */
	FVector4f Near(const TArray<FColor>& Shot, float X, float Y, float Step, int32 Width = Kept, int32 Height = Kept)
	{
		const float Half = FMath::Max(1.f, Step) / 2, Left = X - Half, Right = X + Half, Top = Y - Half, Bottom = Y + Half;
		FVector4f Sum(0, 0, 0, 0);
		float All = 0;
		for (int32 PY = FMath::FloorToInt(Top); PY < Bottom; PY++)
			for (int32 PX = FMath::FloorToInt(Left); PX < Right; PX++)
			{
				const float Part = (FMath::Min(Right, PX + 1.f) - FMath::Max(Left, (float)PX)) * (FMath::Min(Bottom, PY + 1.f) - FMath::Max(Top, (float)PY));
				const FColor& Is = Shot[FMath::Clamp(PY, 0, Height - 1) * Width + FMath::Clamp(PX, 0, Width - 1)];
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

	/** The bone of the head. Of a rider and their beast it is the rider's. */
	FName SkullOf(const AFighter& Who)
	{
		static const FName Head(TEXT("head")), Rider(TEXT("Goblin_head"));
		return Who.Body->GetBoneIndex(Rider) != INDEX_NONE ? Rider : Head;
	}

	constexpr int32 Seats = 4, MostTries = 10;

	/** Every picture taken since the game started, by the look. An empty one is of somebody who has no body. */
	TMap<FName, TArray<FColor>>& Shots() { static TMap<FName, TArray<FColor>> All; return All; }

	/** A picture once taken is kept on this computer, so nobody has to sit for it again. Count up when the studio or a look changes. */
	constexpr int32 Studio = 3;

	FString FileOf(FName Key) { return FPaths::ProjectSavedDir() / TEXT("Faces") / FString::Printf(TEXT("%ls %d.face"), *Key.ToString().Replace(TEXT("/"), TEXT(" ")), Studio); }

	// Optional local paintings. Match the outfit as well as the hero.
	struct FStrip { TArray<FColor> Pixels; int32 W = 0, H = 0; };
	TMap<FName, FStrip>& Strips() { static TMap<FName, FStrip> All; return All; }

	bool ReadStrip(FName Key)
	{
		struct FSheet { const TCHAR* File; TArray<FName> Parts; };
		static const FSheet Sheets[] = {
			{ TEXT("party.png"), { TEXT("Greystone/Tough"), TEXT("Fey/Plain"), TEXT("Kallari/Rogue"), TEXT("Gideon/Tough"), TEXT("Sparrow/Rogue") } },
			{ TEXT("hunters.png"), { TEXT("Countess/Plain"), TEXT("Yin/Plain"), TEXT("Khaimera/Plain"), TEXT("Revenant/RavenQuill") } },
			{ TEXT("guard.png"), { TEXT("IggyScorch/Plain"), TEXT("Terra/GryphonKnight"), TEXT("Serath/Plain"), TEXT("Kwang/Sunrise") } },
			{ TEXT("variants.png"), { TEXT("Sparrow/Zechin"), TEXT("Steel/Cobalt"), TEXT("Greystone/WhiteTiger"), TEXT("Fey/AutumnKeeper") } },
			{ TEXT("wild.png"), { TEXT("Steel/Aegis"), TEXT("Narbash/Plain"), TEXT("Aurora/Plain"), TEXT("Morigesh/Plain") } },
			{ TEXT("duelists.png"), { TEXT("Countess/RedRevo"), TEXT("Countess/Shogun"), TEXT("Countess/Gilded"), TEXT("Yin/WindGauntlet"), TEXT("Yin/CryptGoddess") } },
			{ TEXT("vanguard.png"), { TEXT("Greystone/Plain"), TEXT("Fey/Opaline"), TEXT("Kallari/Tough"), TEXT("Kallari/Plain"), TEXT("Gideon/Mephisto") } },
			{ TEXT("watch.png"), { TEXT("Gideon/Inquisitor"), TEXT("Sparrow/AutumnFire"), TEXT("Sparrow/Raven"), TEXT("Khaimera/GruxPelt"), TEXT("Revenant/Plain") } },
			{ TEXT("makers.png"), { TEXT("Revenant/Chrono"), TEXT("IggyScorch/MechaTerror"), TEXT("IggyScorch/CharDemon"), TEXT("IggyScorch/Phoenix"), TEXT("Terra/MountainForge") } },
			{ TEXT("wings.png"), { TEXT("Terra/Plain"), TEXT("Serath/Gold"), TEXT("Serath/Frost"), TEXT("Serath/Future"), TEXT("Serath/Valentine") } },
			{ TEXT("sentinels.png"), { TEXT("Kwang/Manbun"), TEXT("Kwang/Rosewood"), TEXT("Kwang/Plain"), TEXT("Steel/BlackCarbon"), TEXT("Steel/Diesel") } },
			{ TEXT("winter.png"), { TEXT("Narbash/TribalVibe"), TEXT("Aurora/GlacialEmpress"), TEXT("Aurora/MoonCrystal"), TEXT("Aurora/FrozenHearth"), TEXT("Morigesh/DarkHeart") } },
			{ TEXT("mystics.png"), { TEXT("Morigesh/NorthernMystic"), TEXT("Morigesh/Antlers") } },
		};
		static TSet<FString> Tried;
		for (const FSheet& Sheet : Sheets)
		{
			if (!Sheet.Parts.Contains(Key) || Tried.Contains(Sheet.File)) continue;
			Tried.Add(Sheet.File);
			const FString Path = FPaths::ProjectDir() / TEXT("Interface/Portraits") / Sheet.File;
			FImage Image;
			if (!FPaths::FileExists(Path) || !FImageUtils::LoadImage(*Path, Image)) return false;
			const int32 N = Sheet.Parts.Num();
			if (Image.SizeX < N * 32 || Image.SizeY < 32 || Image.SizeX > 4096 || Image.SizeY > 4096) return false;
			Image.ChangeFormat(ERawImageFormat::BGRA8, EGammaSpace::sRGB);
			const FColor* Data = Image.AsBGRA8().GetData();
			for (int32 i = 0; i < N; i++)
			{
				FStrip& Strip = Strips().Add(Sheet.Parts[i]);
				Strip.W = Image.SizeX / N - 8;
				Strip.H = Image.SizeY;
				Strip.Pixels.Reserve(Strip.W * Strip.H);
				for (int32 Row = 0; Row < Strip.H; Row++)
					Strip.Pixels.Append(Data + Row * Image.SizeX + i * Image.SizeX / N + 4, Strip.W);
			}
			return true;
		}
		return false;
	}

	bool Remember(FName Key)
	{
		static TSet<FName> Asked;
		if (Asked.Contains(Key) || FParse::Param(FCommandLine::Get(), TEXT("NewFaces"))) return false;
		Asked.Add(Key);
		if (ReadStrip(Key)) return true;
		TArray<uint8> Bytes;
		if (!FFileHelper::LoadFileToArray(Bytes, *FileOf(Key), FILEREAD_Silent) || Bytes.Num() != Kept * Kept * sizeof(FColor)) return false;
		TArray<FColor>& Shot = Shots().Add(Key);
		Shot.SetNumUninitialized(Kept * Kept);
		FMemory::Memcpy(Shot.GetData(), Bytes.GetData(), Bytes.Num());
		return true;
	}

	/** Every picture costs a few slow frames. They are for before the pull, the end, or the lounge, and until then there is a symbol. */
	bool IsFighting(UWorld* World)
	{
		const TActorIterator<AFightDirector> Director(World);
		const FRules* Rules = Director ? Director->Rules() : nullptr;
		return Rules && Rules->Engaged() && !Rules->State.Over && !Director->bHold;
	}

	/** Where the face looks. The body may well stand another way than the head. */
	FVector Gaze(const AFighter& Who)
	{
		const FVector Ahead = FRotator(0, Who.Heading(), 0).Vector();
		const FName Skull = SkullOf(Who);
		const USkeletalMesh* Mesh = Who.Body->GetSkeletalMeshAsset();
		int32 Bone = Mesh ? Mesh->GetRefSkeleton().FindBoneIndex(Skull) : INDEX_NONE;
		if (Bone == INDEX_NONE) return Ahead;
		FQuat Straight = FQuat::Identity; // how the head is turned when it looks straight ahead
		for (; Bone != INDEX_NONE; Bone = Mesh->GetRefSkeleton().GetParentIndex(Bone)) Straight = Mesh->GetRefSkeleton().GetRefBonePose()[Bone].GetRotation() * Straight;
		const FVector Way = Who.Body->GetSocketQuaternion(Skull).RotateVector(Straight.UnrotateVector(FRotator(0, -Who.Wears().Yaw, 0).Vector()));
		return Way.Size2D() > 0.3 ? Way : Ahead;
	}
}

// ---- taking them ----

const TArray<FColor>* APaintedHud::ShotOf(int32 Id) const
{
	const FName* Key = FaceOf.Find(Id);
	const TArray<FColor>* Shot = Key ? Shots().Find(*Key) : nullptr;
	return Shot && Shot->Num() ? Shot : nullptr;
}

void APaintedHud::Meet(int32 Id, const AFighter* Who, bool bBoss)
{
	if (Who) Meet(Id, Who->Wears().Part, &Who->Wears(), bBoss);
}

void APaintedHud::Meet(int32 Id, FName Part, const FFighterLook* Look, bool bBoss)
{
	if (Part.IsNone() || FaceOf.Contains(Id)) return;
	const FName Key = bBoss ? FName(*(Part.ToString() + TEXT(" boss"))) : Part;
	if (Strips().Contains(Key) || Shots().Contains(Key) || Remember(Key)) { FaceOf.Add(Id, Key); return; }
	const float Time = GetWorld()->GetTimeSeconds();
	if (GFrameCounter < NextFace || Time < 1 || IsFighting(GetWorld())) return;
	if (FSitter* Sitter = Sitters.Find(Key))
	{
		if (Time < Sitter->From) return;
		if (const AFighter* Sits = Sitter->Who.Get(); Sits && !Sitter->Tries && Time < Sitter->From + 5) // hair without its textures is a helmet
		{
			TArray<UTexture*> Worn;
			Sits->Body->GetUsedTextures(Worn, GetCurrentMaterialQualityLevelChecked());
			if (Worn.ContainsByPredicate([](UTexture* One) { UTexture2D* Is = Cast<UTexture2D>(One); return Is && Is->IsStreamable() && !Is->IsFullyStreamedIn(); })) return;
		}
		if (InFocus != Key)
		{
			if (!InFocus.IsNone() && Time < FocusUntil) return; // one after the other. But nobody waits for somebody who is not on the screen any more
			Sitter->Step = 0;
		}
		FocusUntil = Time + 1;
		NextFace = GFrameCounter + 3; // by then the graphics card is done, and reading does not have to wait for it
		const double Began = FPlatformTime::Seconds();
		const int32 Step = Sitter->Step;
		const bool bDone = Shoot(Key, *Sitter, bBoss);
		InFocus = bDone || !Sitter->Step ? FName() : Key;
		if (const double Took = (FPlatformTime::Seconds() - Began) * 1000; Took > 8) UE_LOG(LogTemp, Display, TEXT("LogRaid face %s step %d took %.1f ms"), *Key.ToString(), Step, Took);
		if (!bDone) return;
		if (AFighter* Sat = Sitter->Who.Get()) Sat->Destroy();
		Sitters.Remove(Key);
		Coming.Remove(Key);
	}
	else if (!Eye) { NextFace = GFrameCounter + 2; SetUpEye(); }
	else if (Sitters.Num() < Seats)
	{
		if (!Look)
		{
			// nobody the game has at hand: their files come in the background, or everything would stand still until then
			TSharedPtr<FStreamableHandle>& Way = Coming.FindOrAdd(Key);
			if (!Way) Way = UAssetManager::GetStreamableManager().RequestAsyncLoad(LookFiles(Part, true), FStreamableDelegate(), FStreamableManager::DefaultAsyncLoadPriority);
			if (Way && !Way->HasLoadCompleted()) return;
		}
		NextFace = GFrameCounter + 2;
		const double Began = FPlatformTime::Seconds();
		Sit(Key, Part, Look);
		if (const double Took = (FPlatformTime::Seconds() - Began) * 1000; Took > 8) UE_LOG(LogTemp, Display, TEXT("LogRaid face %s sat down in %.1f ms"), *Key.ToString(), Took);
	}
}

void APaintedHud::Sit(FName Key, FName Part, const FFighterLook* Look)
{
	FFighterLook Dress = Look ? *Look : LoadLook(Part, true);
	if (!Dress.Mesh) { Shots().Add(Key); return; }
	if (Dress.Rest) Dress.Idle = Dress.Rest;
	int32 Seat = 0;
	auto Taken = [this](int32 Which) { for (const TPair<FName, FSitter>& One : Sitters) if (One.Value.Seat == Which) return true; return false; };
	while (Taken(Seat)) Seat++;
	AFighter* Who = GetWorld()->SpawnActor<AFighter>();
	if (!Who) return;
	Who->Dress(Dress, 1);
	Who->Place(FVector2D(0, Seat * 20000), FVector2D(1, 0), false);
	Who->Snap();
	Who->SetActorLocation(FVector(0, Seat * 20000, -30000), false, nullptr, ETeleportType::ResetPhysics);
	// the light of the level does not reach them, and theirs reaches nobody else
	Who->Body->SetLightingChannels(false, true, false);
	Who->Body->SetVisibleInSceneCaptureOnly(true);
	Who->Body->VisibilityBasedAnimTickOption = EVisibilityBasedAnimTickOption::AlwaysTickPoseAndRefreshBones;
	Who->Body->bEnableUpdateRateOptimizations = false;
	Who->Body->SetForcedLOD(1);
	Who->Body->PrestreamTextures(5, true);
	FSitter& Sitter = Sitters.Add(Key);
	Sitter.Who = Who;
	Sitter.Seat = Seat;
	Sitter.From = GetWorld()->GetTimeSeconds() + 1; // the textures have to arrive first
}

void APaintedHud::SetUpEye()
{
	Eye = NewObject<USceneCaptureComponent2D>(this);
	Eye->bCaptureEveryFrame = false;
	Eye->bCaptureOnMovement = false;
	Eye->PrimitiveRenderMode = ESceneCapturePrimitiveRenderMode::PRM_UseShowOnlyList;
	Eye->FOVAngle = 16;
	Eye->ShowFlags.SetEyeAdaptation(true);
	Eye->ShowFlags.SetBloom(false); // whoever glows would be nothing but light
	// nothing of the level: its sky, its fog and the light its walls throw back
	Eye->ShowFlags.SetSkyLighting(false);
	Eye->ShowFlags.SetLightShafts(false); // they whiten whatever is empty
	Eye->ShowFlags.SetFog(false);
	Eye->ShowFlags.SetVolumetricFog(false);
	Eye->ShowFlags.SetAtmosphere(false);
	Eye->ShowFlags.SetGlobalIllumination(false);
	Eye->ShowFlags.SetLumenGlobalIllumination(false);
	Eye->ShowFlags.SetLumenReflections(false);
	Eye->ShowFlags.SetPostProcessMaterial(false);
	Eye->bAlwaysPersistRenderingState = true;
	FPostProcessSettings& Film = Eye->PostProcessSettings;
	Film.bOverride_AutoExposureMethod = Film.bOverride_AutoExposureApplyPhysicalCameraExposure = Film.bOverride_AutoExposureBias = Film.bOverride_VignetteIntensity = true;
	Film.AutoExposureMethod = AEM_Manual;
	Film.AutoExposureApplyPhysicalCameraExposure = false;
	Film.VignetteIntensity = 0;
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

bool APaintedHud::Shoot(FName Key, FSitter& Sitter, bool bBoss)
{
	AFighter* Who = Sitter.Who.Get();
	if (!Who) { Shots().Add(Key); return true; }
	const bool bLast = Sitter.Tries >= MostTries; // then it has to do
	auto Hold = [Who](bool bStill) { Who->Body->bPauseAnims = bStill; if (bStill) Who->Body->SuspendClothingSimulation(); else Who->Body->ResumeClothingSimulation(); };
	switch (Sitter.Step++)
	{
		case 0: Pose(*Who, Sitter, bBoss); Hold(true); return false;
		case 1:
			if (Judge(Sitter, bBoss) || bLast) return false;
			Hold(false); // from another side in a moment
			Sitter.Step = 0;
			Sitter.From = GetWorld()->GetTimeSeconds() + 0.3f;
			return false;
		case 2: Expose(); return false;
		default:
			if (!Develop(Key)) { if (bLast) Shots().Add(Key); Hold(false); Sitter.Step = 0; return bLast; }
			UE_LOG(LogTemp, Display, TEXT("LogRaid face %s light %.2f from %.0f after %d"), *Key.ToString(), Eye->PostProcessSettings.AutoExposureBias, Sitter.Side, Sitter.Tries);
			return true;
	}
}

void APaintedHud::Pose(AFighter& Who, FSitter& Sitter, bool bBoss)
{
	const FVector Reach = Who.Body->Bounds.BoxExtent;
	const float Large = Sitter.Large = FMath::Max<float>(Reach.Z * 2, (Reach.X + Reach.Y) * 0.8f); // how high or long the body is
	const float Far = Sitter.Far = bBoss ? FMath::Clamp(Large * 2.4f, 200.f, 4000.f) : 190; // centimetres away. A face fills the picture, and so do the head and shoulders of a boss

	// from a little beside the face. If a weapon or an arm is in front of it, from the other side, then from further around
	const float Sides[] = { 24, -24, 42, -42, 8 };
	const FName Skull = SkullOf(Who);
	const FVector Nape = Who.Body->DoesSocketExist(Skull) ? Who.Body->GetSocketLocation(Skull) : Who.GetActorLocation() + FVector(0, 0, Who.Height() * 0.9f), Way = Gaze(Who);
	const float Side = Sitter.Side = Sides[Sitter.Tries++ % UE_ARRAY_COUNT(Sides)], Round = Way.Rotation().Yaw + Side;
	const FVector At = bBoss ? FMath::Lerp(Nape, Who.Body->Bounds.Origin, 0.2) : Nape;
	const FVector From = At + FRotator(0, Round, 0).Vector() * Far + FVector(0, 0, Far * FMath::Clamp(Way.Z * 0.5 + 0.03, -0.3, 0.1)); // whoever looks down is seen from below
	Sitter.Free = FVector::Dist(From, Nape) - (bBoss ? Large * 0.25f : 35); // what is nearer than this hides the face
	Eye->SetWorldLocationAndRotation(From, (At - From).Rotation());
	Eye->ClearShowOnlyComponents();
	Eye->ShowOnlyActorComponents(&Who);

	// one warm light in front, a weaker cold one from the other side, and two behind for the edges
	TInlineComponentArray<UPointLightComponent*> Lamps(&Who);
	const float Turn = Side < 0 ? -1 : 1;
	const struct { float Yaw, Up, Lux; FLinearColor Colour; } Lanterns[] = {
		{ 38, 0.55f, 9, FLinearColor(1, 0.93f, 0.84f) }, { -48, 0.1f, 3.5f, FLinearColor(0.82f, 0.9f, 1) },
		{ 140, 0.6f, 11, FLinearColor(0.88f, 0.94f, 1) }, { -145, 0.45f, 8, FLinearColor(0.88f, 0.94f, 1) } };
	for (int32 i = 0; i < (int32)UE_ARRAY_COUNT(Lanterns); i++)
	{
		if (!Lamps.IsValidIndex(i))
		{
			UPointLightComponent* New = NewObject<UPointLightComponent>(&Who);
			New->SetIntensityUnits(ELightUnits::Candelas);
			New->SetLightingChannels(false, true, false);
			New->SetCastShadows(i == 0);
			New->RegisterComponent();
			Lamps.Add(New);
		}
		const float Away = Far * 0.9f;
		Lamps[i]->SetWorldLocation(At + FRotator(0, Round - Turn * Lanterns[i].Yaw, 0).Vector() * Away + FVector(0, 0, Away * Lanterns[i].Up));
		Lamps[i]->SetAttenuationRadius(Away * 5);
		Lamps[i]->SetSourceRadius(Away * 0.12f); // large enough to shine on armour
		Lamps[i]->SetLightColor(Lanterns[i].Colour);
		Lamps[i]->SetIntensity(Lanterns[i].Lux * FMath::Square(Away / 100));
	}

	// First how far away everything is: that tells them from the empty space around, and whether a bow or an arm is in front of the face
	Eye->CaptureSource = ESceneCaptureSource::SCS_SceneDepth;
	Eye->TextureTarget = EyeDepths;
	Eye->CaptureScene();
}

bool APaintedHud::Judge(const FSitter& Sitter, bool bBoss)
{
	TArray<FFloat16Color> Ways;
	FTextureRenderTargetResource* Read = EyeDepths->GameThread_GetRenderTargetResource();
	const bool bRead = Read && Read->ReadFloat16Pixels(Ways) && Ways.Num() == Sharp * Sharp;
	Solid.Init(0, Sharp * Sharp);
	if (bRead) ParallelFor(Sharp, [this, &Ways, End = Sitter.Far + 400 + Sitter.Large](int32 Y)
	{
		for (int32 Pixel = Y * Sharp; Pixel < (Y + 1) * Sharp; Pixel++) { const float Is = Ways[Pixel].R.GetFloat(); Solid[Pixel] = Is > 1 && Is < End; }
	});
	int32 Hidden = 0, Looked = 0;
	for (int32 Y = Sharp * 25 / 100; Y < Sharp * 55 / 100; Y += 4)
		for (int32 X = Sharp * 38 / 100; X < Sharp * 62 / 100; X += 4, Looked++) Hidden += Solid[Y * Sharp + X] && Ways[Y * Sharp + X].R.GetFloat() < Sitter.Free;
	const bool bClear = Hidden * 100 <= Looked * (bBoss ? 8 : 1);
	if (!bClear && Sitter.Tries < MostTries) return false;

	// One is dressed in black and the next in white: a first try tells how much light this face needs
	Eye->CaptureSource = ESceneCaptureSource::SCS_FinalColorLDR;
	Eye->TextureTarget = EyeColours;
	Eye->PostProcessSettings.AutoExposureBias = 0;
	Eye->CaptureScene();
	return true;
}

void APaintedHud::Expose()
{
	TArray<FColor> Pixels;
	FTextureRenderTargetResource* Read = EyeColours->GameThread_GetRenderTargetResource();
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
			Eye->PostProcessSettings.AutoExposureBias = FMath::Clamp(FMath::Min(Usual, Most) * 1.2f, -8.f, 6.f);
		}
	}
	Eye->CaptureScene();
}

bool APaintedHud::Develop(FName Key)
{
	TArray<FColor> Pixels;
	FTextureRenderTargetResource* Read = EyeColours->GameThread_GetRenderTargetResource();
	if (!Read || !Read->ReadPixels(Pixels) || Pixels.Num() != Sharp * Sharp || Solid.Num() != Sharp * Sharp) return false;
	TArray<FColor>& Shot = Shots().Add(Key);
	Shot.SetNumUninitialized(Kept * Kept);
	ParallelFor(Kept, [this, &Shot, &Pixels](int32 Y)
	{
		for (int32 X = 0; X < Kept; X++)
		{
			int32 R = 0, G = 0, B = 0, A = 0;
			for (int32 n = 0; n < 4; n++)
			{
				const int32 Pixel = (Y * 2 + n / 2) * Sharp + X * 2 + n % 2;
				const FColor& Is = Pixels[Pixel];
				const bool bSolid = Solid[Pixel] != 0;
				A += bSolid ? 255 : 0;
				if (bSolid || FMath::Max3(Is.R, Is.G, Is.B) > 12) { R += Is.R; G += Is.G; B += Is.B; } // what glows has no depth, but it shines on the wall
			}
			Shot[Y * Kept + X] = FColor(R / 4, G / 4, B / 4, A / 4);
		}
	});
	FFileHelper::SaveArrayToFile(TArrayView<const uint8>((const uint8*)Shot.GetData(), Shot.Num() * sizeof(FColor)), *FileOf(Key));
	return true;
}

// ---- showing them ----

bool APaintedHud::Illustration(int32 Id, float X, float Y, float W, float H, float Strength, bool bDiamond)
{
	const FName* Key = FaceOf.Find(Id);
	const FStrip* Strip = Key ? Strips().Find(*Key) : nullptr;
	if (!Strip)
	{
		// Keep the real skin when there is no commissioned portrait for it.
		const TArray<FColor>* Shot = ShotOf(Id);
		if (!Shot || Key->ToString().EndsWith(TEXT(" boss"))) return false;
		const FVector2D Start = Snap(X, Y), Span = Snap(X + W, Y + H) - Start;
		const int32 WidePx = FMath::Max(1, FMath::RoundToInt(Span.X)), HighPx = FMath::Max(1, FMath::RoundToInt(Span.Y));
		const float Step = (bDiamond ? 0.65f : 0.95f) / FMath::Max(WidePx, HighPx);
		const FString Cache = FString::Printf(TEXT("study %s %d %d %d"), *Key->ToString(), WidePx, HighPx, bDiamond);
		Stamp(Painted(Cache, WidePx, HighPx, [&](float PX, float PY)
		{
			const float U = PX / WidePx, V = PY / HighPx;
			if (bDiamond && FMath::Abs(U - 0.5f) + FMath::Abs(V - 0.5f) > 0.5f) return FColor::Transparent;
			const FVector4f C = Near(*Shot, (0.5f + (PX - WidePx * 0.5f) * Step) * Kept, (0.46f + (PY - HighPx * 0.5f) * Step) * Kept, Step * Kept);
			const float Stroke = Brush(U, V);
			const float Paper = (1 - C.W / 255) * (0.32f + Stroke);
			auto Paint = [&](float Channel, float Tint)
			{
				return uint8(FMath::Clamp(FMath::RoundToInt(Channel * (1.13f + Stroke * 0.18f) + Paper * Tint), 0, 255));
			};
			return FColor(Paint(C.X, 52), Paint(C.Y, 126), Paint(C.Z, 163));
		}, false, true), Start, Span, FLinearColor(Strength, Strength, Strength));
		return true;
	}
	const FVector2D From = Snap(X, Y), To = Snap(X + W, Y + H);
	const int32 PW = FMath::Max(1, FMath::RoundToInt(To.X - From.X)), PH = FMath::Max(1, FMath::RoundToInt(To.Y - From.Y));
	const float Scale = FMath::Min(float(Strip->W) / PW, float(Strip->H) / PH);
	const float Left = (Strip->W - PW * Scale) / 2;
	const float Top = FMath::Clamp(Strip->H * 0.39f - PH * Scale / 2, 0.f, FMath::Max(0.f, Strip->H - PH * Scale));
	const FString Label = FString::Printf(TEXT("strip %s %d %d %d"), *Key->ToString(), PW, PH, bDiamond);
	Stamp(Painted(Label, PW, PH, [&](float PX, float PY)
	{
		if (bDiamond && FMath::Abs(PX / PW - 0.5f) + FMath::Abs(PY / PH - 0.5f) > 0.5f) return FColor::Transparent;
		const FVector4f C = Near(Strip->Pixels, Left + PX * Scale, Top + PY * Scale, Scale, Strip->W, Strip->H);
		return FColor(C.X, C.Y, C.Z);
	}, PW * PH >= 16384, true), From, To - From, FLinearColor(Strength, Strength, Strength));
	return true;
}

void APaintedHud::Face(int32 Id, const FString& Class, float X, float Y, float R, const FLinearColor& Line, bool bLit, float Strength)
{
	if (Illustration(Id, X - R, Y - R, 2 * R, 2 * R, Strength, true))
	{
		Mount(X, Y, R, Line, bLit, Strength);
		return;
	}
	const TArray<FColor>* Shot = ShotOf(Id);
	Gem(X, Y, R, Shot ? FString() : (Class.Contains(TEXT("/")) ? Class : TEXT("class/") + Class), Line, bLit, Strength);
	if (!Shot) return;
	FString Sort, Name;
	if (!Class.Split(TEXT("/"), &Sort, &Name)) Name = Class;
	const FColor Of = ClassColour(Name).ToFColorSRGB();
	const float Out = R * Unit, Half = FMath::CeilToFloat(Out) + 1, Scale = 0.31f / Out; // only the face
	const int32 Size = FMath::RoundToInt(Half * 2);
	UTexture2D* Picture = Painted(FString::Printf(TEXT("face %d %.1f"), Id, Out), Size, Size, [&](float PX, float PY)
	{
		const float DX = PX - Half, DY = PY - Half, In = FMath::Clamp(0.5f + (Out - FMath::Abs(DX) - FMath::Abs(DY)) * UE_INV_SQRT_2, 0.f, 1.f);
		if (In <= 0) return FColor(0, 0, 0, 0);
		FColor Is = InFront(*Shot, 0.5f + DX * Scale, 0.44f + DY * Scale, Scale, Of);
		Is.A = FMath::RoundToInt(255 * In);
		return Is;
	}, false, true);
	Stamp(Picture, FVector2D(FMath::RoundToDouble(X * Unit) - Half, FMath::RoundToDouble(Y * Unit) - Half), FVector2D(Size), FLinearColor(Strength, Strength, Strength));
	Mount(X, Y, R, Line, bLit, Strength);
}

void APaintedHud::Painting(int32 Id, const FString& Class, float X, float Y, float Size, float Strength)
{
	if (Illustration(Id, X, Y, Size, Size, Strength)) return;
	const FVector2D From = Snap(X, Y), To = Snap(X + Size, Y + Size);
	Fill(X, Y, Size, Size, Faded(Plate, Strength));
	if (const TArray<FColor>* Shot = ShotOf(Id))
	{
		const FColor Of = ClassColour(Class).ToFColorSRGB();
		const int32 W = FMath::Max(1, FMath::RoundToInt(To.X - From.X)), H = FMath::Max(1, FMath::RoundToInt(To.Y - From.Y));
		Stamp(Painted(FString::Printf(TEXT("painting %d %d %d"), Id, W, H), W, H, [&](float PX, float PY) { return InFront(*Shot, PX / W, PY / H, 1.f / W, Of); }, false, true), From, To - From, FLinearColor(Strength, Strength, Strength));
		return;
	}
	Mist(X, Y, Size, Size, ClassColour(Class), Strength);
	Relic(TEXT("class/") + Class, X + Size / 2, Y + Size * 0.42f, Size * 0.6f, Strength);
}

void APaintedHud::Medal(int32 Id, const FString& Boss, float X, float Y, float R, bool bLit)
{
	const TArray<FColor>* Shot = ShotOf(Id);
	const FColor Of = ClassColour(Boss).ToFColorSRGB();
	const float Out = R * Unit, Half = FMath::CeilToFloat(Out * 1.4f), Band = Out * 0.15f, Side = Out * 2.24f; // of the picture
	const int32 Size = FMath::RoundToInt(Half * 2);
	UTexture2D* Picture = Painted(FString::Printf(TEXT("medal %d %.1f %d %d"), Id, Out, bLit, Shot != nullptr), Size, Size, [&](float PX, float PY)
	{
		const float DX = PX - Half, DY = PY - Half, Far = FMath::Sqrt(DX * DX + DY * DY), Disc = FMath::Clamp(Out - Far + 0.5f, 0.f, 1.f), Deep = Out - Far;
		FVector3f Colour(0, 0, 0);
		float Alpha = 0.8f * (1 - FMath::SmoothStep(Out * 0.92f, Out * 1.25f, FMath::Sqrt(FMath::Square(DX - Out * 0.06f) + FMath::Square(DY - Out * 0.1f)))); // the shadow
		auto Over1 = [&](const FVector3f& New, float Part)
		{
			const float All = Part + Alpha * (1 - Part);
			if (All > 0) Colour = (New * Part + Colour * (Alpha * (1 - Part))) / All;
			Alpha = All;
		};
		Over1(FVector3f(Of.R, Of.G, Of.B) * ((bLit ? 0.62f : 0.42f) * FMath::Clamp(1.1f - Far / Out * 0.8f, 0.f, 1.f)) + FVector3f(10, 10, 12), Disc);
		if (Deep < Band && Deep > -1)
		{
			// a round rim, lit from the upper left
			const float Part = FMath::Clamp(Deep / Band, 0.02f, 0.98f), Slope = FMath::Cos(Part * UE_PI), Up = Far > 0 ? (-DX * 0.5f - DY * 0.85f) / Far : 0;
			Over1((bLit ? FVector3f(214, 166, 102) : FVector3f(104, 100, 100)) * FMath::Clamp(0.62f + Up * Slope * 0.75f, 0.06f, 1.6f), Disc);
		}
		else if (Deep >= Band) Colour = Colour * FMath::Clamp((Deep - Band) / (Out * 0.08f) + 0.35f, 0.f, 1.f);
		if (!Shot) return FColor(FMath::Clamp(FMath::RoundToInt(Colour.X), 0, 255), FMath::Clamp(FMath::RoundToInt(Colour.Y), 0, 255), FMath::Clamp(FMath::RoundToInt(Colour.Z), 0, 255), FMath::RoundToInt(Alpha * 255));
		// inside the ring below, and free above it
		const float U = (DX + Side / 2) / Side, V = (DY + Side * 0.56f) / Side;
		float Free = FMath::Clamp(Out - Band - Far + 0.5f, 0.f, 1.f);
		Free *= FMath::Clamp(FMath::Min3(U, 1 - U, V) / 0.04f, 0.f, 1.f);
		if (Free > 0 && V < 1)
		{
			const FVector4f Is = Near(*Shot, U * Kept, V * Kept, Kept / Side);
			const float There = Is.W / 255;
			if (There > 0) Over1(FVector3f(Is.X, Is.Y, Is.Z) / There * ((bLit ? 1.12f : 0.95f) * (1 - 0.5f * FMath::Clamp(DY / Out, 0.f, 1.f))), There * Free);
		}
		return FColor(FMath::Clamp(FMath::RoundToInt(Colour.X), 0, 255), FMath::Clamp(FMath::RoundToInt(Colour.Y), 0, 255), FMath::Clamp(FMath::RoundToInt(Colour.Z), 0, 255), FMath::RoundToInt(Alpha * 255));
	}, false, true);
	Stamp(Picture, FVector2D(FMath::RoundToDouble(X * Unit) - Half, FMath::RoundToDouble(Y * Unit) - Half), FVector2D(Size), FLinearColor(1, 1, 1, Shown));
	if (!Shot) Relic(TEXT("boss/") + Boss, X, Y, R * 1.1f, Shown, TEXT("boss/other"));
}

void APaintedHud::Figure(int32 Id, const FString& Boss, float X, float Y, float Size)
{
	const TArray<FColor>* Shot = ShotOf(Id);
	const FLinearColor Of = ClassColour(Boss);
	Shine(X + Size / 2, Y + Size * 0.45f, Size * 0.62f, Faded(Of, 0.30f * Shown));
	if (!Shot) { Relic(TEXT("boss/") + Boss, X + Size * 0.55f, Y + Size * 0.5f, Size * 0.5f, Shown, TEXT("boss/other")); return; }
	const int32 Pixels = FMath::RoundToInt(Size * Unit);
	Stamp(Painted(FString::Printf(TEXT("figure %d %d"), Id, Pixels), Pixels, Pixels, [&](float PX, float PY)
	{
		const float U = PX / Pixels, V = PY / Pixels;
		const FVector4f Is = Near(*Shot, U * Kept, V * Kept, (float)Kept / Pixels);
		const float There = Is.W / 255, Free = FMath::SmoothStep(0.f, 0.22f, U) * FMath::SmoothStep(0.f, 0.06f, 1 - U) * FMath::SmoothStep(0.f, 0.04f, V) * FMath::SmoothStep(0.f, 0.34f, 0.92f - V);
		if (There <= 0) return FColor(0, 0, 0, 0);
		auto To = [&](float Value) { return (uint8)FMath::Clamp(FMath::RoundToInt(Value / There * 1.08f), 0, 255); };
		return FColor(To(Is.X), To(Is.Y), To(Is.Z), FMath::RoundToInt(255 * There * Free));
	}, false, true), Snap(X, Y), FVector2D(Pixels), FLinearColor(1, 1, 1, Shown));
}
