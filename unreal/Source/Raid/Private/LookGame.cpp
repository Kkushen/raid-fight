#include "LookGame.h"

#include "Animation/AnimSequence.h"
#include "Animation/SkeletalMeshActor.h"
#include "AssetRegistry/AssetRegistryModule.h"
#include "Camera/CameraComponent.h"
#include "CanvasItem.h"
#include "Components/SkeletalMeshComponent.h"
#include "Engine/Canvas.h"
#include "Engine/Font.h"
#include "Engine/World.h"
#include "GameFramework/PlayerController.h"
#include "Looks.h"
#include "Misc/CommandLine.h"
#include "Misc/Parse.h"
#include "Styling/CoreStyle.h"
#include "TimerManager.h"
#include "UnrealClient.h"

namespace
{
	constexpr float RowHeight = 25, ListTop = 74, LeftWidth = 250, RightWidth = 330;
}

ALookGame::ALookGame()
{
	DefaultPawnClass = ALookCamera::StaticClass();
	HUDClass = ALookHud::StaticClass();
}

void ALookGame::BeginPlay()
{
	Super::BeginPlay();
	Outfits = EveryLook();
	Model = GetWorld()->SpawnActor<ASkeletalMeshActor>(FVector::ZeroVector, FRotator(0, 90, 0));
	Model->GetSkeletalMeshComponent()->SetMobility(EComponentMobility::Movable);
	Model->GetSkeletalMeshComponent()->bDisableMorphTarget = true;
	Model->GetSkeletalMeshComponent()->SetReceivesDecals(false);
	Wear(0);
	// -LookAt=Hero/Skin,Animation opens on that, -LookShot=file.png takes a picture and quits
	FString At, Which;
	if (FParse::Value(FCommandLine::Get(), TEXT("-LookAt="), At, false) && At.Split(TEXT(","), &At, &Which))
	{
		Wear(Outfits.IndexOfByKey(FName(*At)));
		Play(Clips.IndexOfByPredicate([&](const FString& Path) { return FPaths::GetBaseFilename(Path) == Which; }));
	}
	if (FString Shot; FParse::Value(FCommandLine::Get(), TEXT("-LookShot="), Shot))
	{
		FTimerHandle Take, Quit;
		GetWorldTimerManager().SetTimer(Take, FTimerDelegate::CreateLambda([Shot] { FScreenshotRequest::RequestScreenshot(Shot, true, false); }), 8, false);
		GetWorldTimerManager().SetTimer(Quit, FTimerDelegate::CreateLambda([] { FPlatformMisc::RequestExit(false); }), 25, false);
	}
	if (APlayerController* Player = GetWorld()->GetFirstPlayerController()) Player->bShowMouseCursor = true;
}

void ALookGame::Wear(int32 Index)
{
	if (!Outfits.IsValidIndex(Index) || Index == Outfit) return;
	const FString Hero = Outfits[Index].ToString().LeftChop(Outfits[Index].ToString().Len() - Outfits[Index].ToString().Find(TEXT("/")));
	const bool bSameHero = Outfit >= 0 && Outfits[Outfit].ToString().StartsWith(Hero + TEXT("/"));
	const FFighterLook Look = LoadLook(Outfits[Index]);
	if (!Look.Mesh) return;
	Outfit = Index;
	Model->GetSkeletalMeshComponent()->SetSkeletalMesh(Look.Mesh);
	if (!bSameHero)
	{
		Clips.Reset();
		Clip = 0;
		TArray<FAssetData> Found;
		IAssetRegistry& Registry = FModuleManager::LoadModuleChecked<FAssetRegistryModule>("AssetRegistry").Get();
		const FName Folder(*FString::Printf(TEXT("/Game/Paragon%ls/Characters/Heroes/%ls/Animations"), *Hero, *Hero));
		Registry.ScanPathsSynchronous({ Folder.ToString() });
		Registry.GetAssetsByPath(Folder, Found);
		for (const FAssetData& One : Found)
		{
			// additive clips only hold differences, they look broken on their own
			FString Additive;
			One.GetTagValue(TEXT("AdditiveAnimType"), Additive);
			if (One.AssetClassPath != UAnimSequence::StaticClass()->GetClassPathName() || (!Additive.IsEmpty() && Additive != TEXT("AAT_None"))) continue;
			Clips.Add(One.GetObjectPathString());
		}
		Clips.Sort();
		Clip = FMath::Max(0, Clips.IndexOfByPredicate([](const FString& Path) { return Path.EndsWith(TEXT(".Idle")); }));
	}
	Play(Clip);
}

void ALookGame::Play(int32 Index)
{
	if (!Clips.IsValidIndex(Index)) return;
	Clip = Index;
	UE_LOGF(LogTemp, Display, "LogLooks: playing %ls", *Clips[Index]);
	if (UAnimSequence* Moves = LoadObject<UAnimSequence>(nullptr, *Clips[Index])) Model->GetSkeletalMeshComponent()->PlayAnimation(Moves, true);
}

bool ALookHud::Row(const FString& Text, float X, float Y, float W, bool bChosen, bool bHead)
{
	const bool bOver = !bHead && Mouse.X >= X && Mouse.X < X + W && Mouse.Y >= Y && Mouse.Y < Y + RowHeight;
	if (bChosen || bOver)
	{
		FCanvasTileItem Tile(FVector2D(X, Y) * Unit, FVector2D(W, RowHeight - 1) * Unit, bChosen ? FLinearColor(0.35f, 0.16f, 0.03f, 0.9f) : FLinearColor(1, 1, 1, 0.08f));
		Tile.BlendMode = SE_BLEND_Translucent;
		Canvas->DrawItem(Tile);
	}
	FCanvasTextItem Item(FVector2D(X + 10, Y + 3) * Unit, FText::FromString(Text), FCoreStyle::GetDefaultFontStyle(bHead ? "Bold" : "Regular", FMath::Max(6, FMath::RoundToInt((bHead ? 13 : 11) * Unit))), bHead ? FLinearColor(1, 0.72f, 0.35f) : FLinearColor(0.92f, 0.89f, 0.82f));
	Item.Font = LoadObject<UFont>(nullptr, TEXT("/Engine/EngineFonts/Roboto.Roboto"));
	Canvas->DrawItem(Item);
	return bOver && bClick;
}

void ALookHud::DrawHUD()
{
	Super::DrawHUD();
	ALookGame* Game = GetWorld()->GetAuthGameMode<ALookGame>();
	APlayerController* Player = GetOwningPlayerController();
	if (!Game || !Player || !Canvas) return;
	Unit = Canvas->SizeY / 1080.f;
	const float Wide = Canvas->SizeX / Unit;
	float X = -1, Y = -1;
	Player->GetMousePosition(X, Y);
	Mouse = FVector2D(X, Y) / Unit;
	bClick = Player->WasInputKeyJustPressed(EKeys::LeftMouseButton);

	auto Panel = [&](float Left, float W)
	{
		FCanvasTileItem Tile(FVector2D(Left, 0) * Unit, FVector2D(W, 1080) * Unit, FLinearColor(0.008f, 0.007f, 0.010f, 0.8f));
		Tile.BlendMode = SE_BLEND_Translucent;
		Canvas->DrawItem(Tile);
	};
	Panel(0, LeftWidth);
	Panel(Wide - RightWidth, RightWidth);

	float At = 30;
	FString Before;
	for (int32 i = 0; i < Game->Outfits.Num(); i++)
	{
		FString Hero, Skin;
		Game->Outfits[i].ToString().Split(TEXT("/"), &Hero, &Skin);
		if (Hero != Before) { At += Before.IsEmpty() ? 0 : 18; Row(Hero, 10, At, LeftWidth - 20, false, true); At += RowHeight + 4; Before = Hero; }
		if (Row(Skin, 10, At, LeftWidth - 20, i == Game->Outfit)) { Game->Wear(i); Scroll = 0; }
		At += RowHeight;
	}

	const float Left = Wide - RightWidth + 10;
	const int32 Fit = FMath::FloorToInt((1080 - ListTop - 20) / RowHeight);
	if (Mouse.X > Wide - RightWidth)
	{
		if (Player->WasInputKeyJustPressed(EKeys::MouseScrollDown)) Scroll += 4;
		if (Player->WasInputKeyJustPressed(EKeys::MouseScrollUp)) Scroll -= 4;
	}
	Scroll = FMath::Clamp(Scroll, 0.f, (float)FMath::Max(0, Game->Clips.Num() - Fit));
	Row(FString::Printf(TEXT("Animations (%d)"), Game->Clips.Num()), Left, 30, RightWidth - 20, false, true);
	for (int32 i = 0; i < Fit && Game->Clips.IsValidIndex(i + int32(Scroll)); i++)
	{
		const int32 Clip = i + int32(Scroll);
		if (Row(FPaths::GetBaseFilename(Game->Clips[Clip]).Replace(TEXT("_"), TEXT(" ")), Left, ListTop + i * RowHeight, RightWidth - 20, Clip == Game->Clip)) Game->Play(Clip);
	}
	Row(TEXT("Hold the right mouse button to turn, wheel to zoom, wheel over the list to scroll"), LeftWidth + 10, 1040, 800, false);
}

ALookCamera::ALookCamera()
{
	PrimaryActorTick.bCanEverTick = true;
	Camera = CreateDefaultSubobject<UCameraComponent>(TEXT("Camera"));
	RootComponent = Camera;
	Camera->FieldOfView = 45;
}

void ALookCamera::Tick(float Seconds)
{
	Super::Tick(Seconds);
	const APlayerController* Player = Cast<APlayerController>(GetController());
	const ALookGame* Game = GetWorld()->GetAuthGameMode<ALookGame>();
	if (!Player || !Game || !Game->Model) return;
	if (Player->IsInputKeyDown(EKeys::RightMouseButton))
	{
		float X = 0, Y = 0;
		Player->GetInputMouseDelta(X, Y);
		Yaw += X * 3;
		Pitch = FMath::Clamp(Pitch + Y * 3, -70.f, 10.f);
	}
	float X = 0, Y = 0;
	int32 Wide = 0, High = 0;
	Player->GetMousePosition(X, Y);
	Player->GetViewportSize(Wide, High);
	if (X < Wide - RightWidth * High / 1080.f)
	{
		if (Player->WasInputKeyJustPressed(EKeys::MouseScrollUp)) Distance *= 0.88f;
		if (Player->WasInputKeyJustPressed(EKeys::MouseScrollDown)) Distance *= 1.14f;
		Distance = FMath::Clamp(Distance, 90.f, 1500.f);
	}
	const FRotator Look(Pitch, Yaw, 0);
	SetActorLocationAndRotation(FVector(0, 0, FMath::GetMappedRangeValueClamped(FVector2D(90, 500), FVector2D(160, 105), Distance)) - Look.Vector() * Distance, Look);
}
