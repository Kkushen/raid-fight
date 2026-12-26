#include "LookGame.h"

#include "FighterAnim.h"
#include "Components/DecalComponent.h"
#include "Engine/DecalActor.h"
#include "Ground.h"
#include "SpellFx.h"
#include "Animation/AnimSequence.h"
#include "Animation/SkeletalMeshActor.h"
#include "AssetRegistry/AssetRegistryModule.h"
#include "Camera/CameraComponent.h"
#include "CanvasItem.h"
#include "CascadeFunctionLibrary.h"
#include "Components/SkeletalMeshComponent.h"
#include "Engine/Canvas.h"
#include "Engine/Font.h"
#include "Engine/StaticMesh.h"
#include "Engine/StaticMeshActor.h"
#include "Engine/World.h"
#include "GameFramework/PlayerController.h"
#include "Components/StaticMeshComponent.h"
#include "Kismet/GameplayStatics.h"
#include "Looks.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Misc/CommandLine.h"
#include "Misc/Parse.h"
#include "NiagaraFunctionLibrary.h"
#include "NiagaraSystem.h"
#include "Particles/ParticleSystem.h"
#include "SpellArt.h"
#include "Styling/CoreStyle.h"
#include "TimerManager.h"
#include "UnrealClient.h"

namespace
{
	/** -LookSet=WingAlpha=1 : a number in the materials, such as the wings of Serath, which are light and off at first. */
	void SetNumber(USkeletalMeshComponent* Body)
	{
		FString Set, Name, Value;
		if (FParse::Value(FCommandLine::Get(), TEXT("-LookSet="), Set) && Set.Split(TEXT("="), &Name, &Value)) Body->SetScalarParameterValueOnMaterials(*Name, FCString::Atof(*Value));
	}

	constexpr float RowHeight = 25, ListTop = 74, LeftWidth = 250, RightWidth = 330;
}

ALookGame::ALookGame()
{
	DefaultPawnClass = ALookCamera::StaticClass();
	HUDClass = ALookHud::StaticClass();
	PlayerControllerClass = ALookPlayer::StaticClass();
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
	// -LookSheet=Hero/Skin,Animation,Animation... lays out each one as a row of poses
	if (FString Sheet; FParse::Value(FCommandLine::Get(), TEXT("-LookSheet="), Sheet, false)) LayOut(Sheet);
	// -LookLine=Hero/Skin,Hero/Skin... stands them side by side
	if (FString Line; FParse::Value(FCommandLine::Get(), TEXT("-LookLine="), Line, false)) LineUp(Line);
	// -LookRuns=Fey/Plain,Yin/Plain... runs ahead, to the right, backwards and to the left, and halfway between
	if (FString Line; FParse::Value(FCommandLine::Get(), TEXT("-LookRuns="), Line, false)) RunAround(Line);
	// -LookFx=/Game/Some/Effect,/Game/Other/Effect... sets effects off next to each other, again and again
	if (FString Line; FParse::Value(FCommandLine::Get(), TEXT("-LookFx="), Line, false)) SetOff(Line);
	// -LookSpells=fireball,soul_bolt... shows what they throw, in their colour and four times as big
	if (FString Line; FParse::Value(FCommandLine::Get(), TEXT("-LookSpells="), Line, false)) Show(Line);
	// -LookGround=heal_ground shows that kind of area with nobody in it
	if (FString Id; FParse::Value(FCommandLine::Get(), TEXT("-LookGround="), Id)) Mark(Id);
	if (FString Shot; FParse::Value(FCommandLine::Get(), TEXT("-LookShot="), Shot))
	{
		FTimerHandle Take, Quit;
		GetWorldTimerManager().SetTimer(Take, FTimerDelegate::CreateLambda([Shot] { FScreenshotRequest::RequestScreenshot(Shot, true, false); }), 8, false);
		GetWorldTimerManager().SetTimer(Quit, FTimerDelegate::CreateLambda([] { FPlatformMisc::RequestExit(false); }), 25, false);
	}
	if (APlayerController* Player = GetWorld()->GetFirstPlayerController()) Player->bShowMouseCursor = true;
}

void ALookGame::Mark(const FString& Id)
{
	const FGroundSign* Sign = GroundSigns().FindByPredicate([&](const FGroundSign& S) { return Id == S.Id; });
	if (!Sign) return;
	Model->SetActorHiddenInGame(true);
	bSheet = true;
	SheetPitch = -50;
	float Radius = 4;
	const FName Spell = Sign->Kind == EGround::Heals ? FName(TEXT("repair_kit")) : Sign->Kind == EGround::Marked ? FName(TEXT("mothers_fury")) : FName();
	if (!Spell.IsNone())
	{
		const FSpellArt* Art = ArtOf(Spell);
		Radius = Art ? Art->Rune : 4;
		AFighter* Nobody = GetWorld()->SpawnActor<AFighter>(FVector::ZeroVector, FRotator::ZeroRotator);
		Nobody->SetActorHiddenInGame(true);
		if (USpellFx* Fx = GetWorld()->GetSubsystem<USpellFx>()) Fx->Begin(Spell, Nobody, 60);
	}
	else
	{
		auto Paint = [&](float Metres, const FLinearColor& Colour, int32 Shape, float Fill, int32 Order)
		{
			ADecalActor* Decal = GetWorld()->SpawnActor<ADecalActor>();
			Decal->SetActorRotation(FRotator(-90, 0, 0)); // it comes turned already
			UMaterialInstanceDynamic* Look = UMaterialInstanceDynamic::Create(LoadObject<UMaterialInterface>(nullptr, TEXT("/Game/Raid/M_Zone.M_Zone")), Decal);
			Look->SetVectorParameterValue(TEXT("Colour"), Colour);
			Look->SetScalarParameterValue(TEXT("Shape"), Shape);
			Look->SetScalarParameterValue(TEXT("Metres"), Metres);
			Look->SetScalarParameterValue(TEXT("HalfWidth"), 0.4f);
			Look->SetScalarParameterValue(TEXT("Fill"), Fill);
			Look->SetScalarParameterValue(TEXT("Kind"), Shape == 3 || Order == 0 ? Sign->Pattern : 0);
			Look->SetScalarParameterValue(TEXT("Burning"), Sign->Kind == EGround::Stays ? 1 : 0);
			Decal->GetDecal()->SetDecalMaterial(Look);
			Decal->GetDecal()->DecalSize = FVector(120, Metres * 100, Metres * 100);
			Decal->GetDecal()->SetSortOrder(Order);
		};
		const bool bShelter = Sign->Kind == EGround::Shelter;
		if (bShelter) Paint(14, SignOf(EGround::GetOut).Colour, 0, 0.7f, -1);
		Paint(Radius, Sign->Colour, bShelter ? 3 : 0, Sign->Kind == EGround::Pull ? -1 : 0.7f, 0);
	}
	SheetFrom = FRotator(SheetPitch, 0, 0).Vector() * -Radius * (Sign->Kind == EGround::Heals ? 330 : 430); // flowers have to be seen in a small picture
}

void ALookGame::LayOut(const FString& Sheet)
{
	constexpr int32 Poses = 10;
	TArray<FString> Parts;
	Sheet.ParseIntoArray(Parts, TEXT(","));
	const FFighterLook Look = LoadLook(*Parts[0]);
	int32 End = 0;
	while (End < Parts[0].Len() && FChar::IsAlnum(Parts[0][End])) End++;
	const FString Hero = Parts[0].Left(End);
	Model->SetActorHiddenInGame(true);
	bSheet = true;
	for (int32 Row = 1; Row < Parts.Num(); Row++)
	{
		UAnimSequence* Moves = LoadObject<UAnimSequence>(nullptr, *FString::Printf(TEXT("/Game/Paragon%ls/Characters/Heroes/%ls/%ls%ls.%ls"), *Hero, *Hero, Parts[Row].Contains(TEXT("/")) ? TEXT("") : TEXT("Animations/"), *Parts[Row], *FPaths::GetBaseFilename(Parts[Row])));
		if (!Moves) { UE_LOGF(LogTemp, Warning, "LogLooks: no %ls", *Parts[Row]); continue; }
		for (int32 i = 0; i < Poses; i++)
		{
			ASkeletalMeshActor* One = GetWorld()->SpawnActor<ASkeletalMeshActor>(FVector(0, (i - (Poses - 1) / 2.f) * 330, 3000 + (Parts.Num() / 2.f - Row) * 270), FRotator(0, 40, 0));
			USkeletalMeshComponent* Body = One->GetSkeletalMeshComponent();
			Body->SetMobility(EComponentMobility::Movable);
			Body->bDisableMorphTarget = true;
			Body->SetSkeletalMesh(Look.Mesh);
			SetNumber(Body);
			Body->PlayAnimation(Moves, false);
			Body->SetPosition(Moves->GetPlayLength() * i / Poses, false);
			Body->SetPlayRate(0);
		}
	}
}

void ALookGame::LineUp(const FString& Line)
{
	TArray<FString> Parts;
	Line.ParseIntoArray(Parts, TEXT(","));
	Model->SetActorHiddenInGame(true);
	bSheet = true;
	constexpr float Room = 170;
	SheetFrom = FVector(-FMath::Max(3.f, Parts.Num() + 0.4f) * Room * 1.2f, 0, 105);
	for (int32 i = 0; i < Parts.Num(); i++)
	{
		const FFighterLook Look = LoadLook(*Parts[i]);
		ASkeletalMeshActor* One = GetWorld()->SpawnActor<ASkeletalMeshActor>(FVector(0, (i - (Parts.Num() - 1) / 2.f) * Room, 0), FRotator(0, 75, 0));
		USkeletalMeshComponent* Body = One->GetSkeletalMeshComponent();
		Body->SetMobility(EComponentMobility::Movable);
		Body->bDisableMorphTarget = true;
		Body->SetSkeletalMesh(Look.Mesh);
		SetNumber(Body);
		if (Look.Mesh && Look.Idle) Body->PlayAnimation(Look.Rest ? Look.Rest : Look.Idle, true);
	}
}

void ALookGame::RunAround(const FString& Line)
{
	TArray<FString> Parts;
	Line.ParseIntoArray(Parts, TEXT(","));
	Model->SetActorHiddenInGame(true);
	bSheet = true;
	for (int32 Row = 0; Row < Parts.Num(); Row++)
		for (int32 i = 0; i < 8; i++)
		{
			AFighter* One = GetWorld()->SpawnActor<AFighter>(FVector(0, (i - 3.5f) * 400, 3000 + (Parts.Num() / 2.f - Row - 1) * 270), FRotator(0, 40, 0));
			One->Dress(LoadLook(*Parts[Row]), 1);
			if (UFighterAnim* Moves = Cast<UFighterAnim>(One->Body->GetAnimInstance())) { Moves->SetWay(FMath::UnwindDegrees(i * 45.f)); Moves->SetPace(1, 1); }
		}
}

void ALookGame::Show(const FString& Line)
{
	TArray<FString> Parts;
	Line.ParseIntoArray(Parts, TEXT(","));
	Model->SetActorHiddenInGame(true);
	bSheet = true;
	SheetFrom = FVector(-2500, 0, 2200);
	SheetPitch = -40;
	UMaterialInterface* Paint = LoadObject<UMaterialInterface>(nullptr, TEXT("/Game/Raid/M_Missile.M_Missile"));
	for (int32 i = 0; i < Parts.Num(); i++)
	{
		const FSpellArt* Art = ArtOf(*Parts[i]);
		if (!Art || !Art->Shape || !Paint) { UE_LOGF(LogTemp, Warning, "LogLooks: %ls throws nothing", *Parts[i]); continue; }
		AStaticMeshActor* One = GetWorld()->SpawnActor<AStaticMeshActor>(FVector(500 - i / 4 * 480, (i % 4 - 1.5f) * 560, 300), Art->Missile == EMissile::Disc ? FRotator(-35, 0, 0) : FRotator(-15, 125, 0));
		UStaticMeshComponent* Body = One->GetStaticMeshComponent();
		Body->SetMobility(EComponentMobility::Movable);
		Body->SetStaticMesh(LoadObject<UStaticMesh>(nullptr, *FString::Printf(TEXT("%ls.%ls"), Art->Shape->Mesh, *FPaths::GetBaseFilename(Art->Shape->Mesh))));
		Body->SetWorldScale3D(FVector(4));
		UMaterialInstanceDynamic* Mine = UMaterialInstanceDynamic::Create(Paint, this);
		Mine->SetVectorParameterValue(TEXT("Colour"), Art->Colour);
		Mine->SetScalarParameterValue(TEXT("Wave"), Art->Shape->Wave);
		Mine->SetScalarParameterValue(TEXT("Solid"), Art->Shape->bSolid ? 1 : 0);
		Body->SetMaterial(0, Mine);
	}
}

void ALookGame::SetOff(const FString& Line)
{
	TArray<FString> Parts;
	Line.ParseIntoArray(Parts, TEXT(","));
	Model->SetActorHiddenInGame(true);
	bSheet = true;
	SheetFrom = FVector(-2500, 0, 2200);
	SheetPitch = -40;
	float Age = 0.35f;
	FParse::Value(FCommandLine::Get(), TEXT("-LookAge="), Age);
	float Size = 1;
	FParse::Value(FCommandLine::Get(), TEXT("-LookSize="), Size);
	constexpr int32 Row = 5;
	for (int32 i = 0; i < Parts.Num(); i++)
	{
		UObject* What = LoadObject<UObject>(nullptr, *FString::Printf(TEXT("%ls.%ls"), *Parts[i], *FPaths::GetBaseFilename(Parts[i])));
		if (!What) { UE_LOGF(LogTemp, Warning, "LogLooks: no %ls", *Parts[i]); continue; }
		const FVector Where(900 - i / Row * 620, (i % Row - (Row - 1) / 2.f) * 540, 40);
		FTimerHandle Again;
		// the picture is taken after 8 seconds
		GetWorldTimerManager().SetTimer(Again, FTimerDelegate::CreateWeakLambda(this, [this, What, Where, Size]
		{
			if (UNiagaraSystem* New = Cast<UNiagaraSystem>(What)) UNiagaraFunctionLibrary::SpawnSystemAtLocation(GetWorld(), New, Where, FRotator::ZeroRotator, FVector(Size));
			else UCascadeFunctionLibrary::SpawnEmitterAtLocation(GetWorld(), Cast<UParticleSystem>(What), Where, FRotator::ZeroRotator, FVector(Size));
		}), 2, true, 8 - Age - 6);
		if (const UNiagaraSystem* New = Cast<UNiagaraSystem>(What))
		{
			TArray<FNiagaraVariable> Knobs;
			New->GetExposedParameters().GetParameters(Knobs);
			for (const FNiagaraVariable& Knob : Knobs) UE_LOGF(LogTemp, Display, "LogLooks: %ls has %ls (%ls)", *New->GetName(), *Knob.GetName().ToString(), *Knob.GetType().GetName());
		}
	}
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

void ALookGame::Open(const UObject* From) { UGameplayStatics::OpenLevel(From, TEXT("/Game/Raid/Arena"), true, TEXT("game=/Script/Raid.LookGame")); }

void ALookHud::DrawHUD()
{
	Super::DrawHUD();
	ALookGame* Game = GetWorld()->GetAuthGameMode<ALookGame>();
	APlayerController* Player = GetOwningPlayerController();
	if (!Game || !Player || !Canvas) return;
	Unit = Canvas->SizeY / 1080.f;
	if (Game->bSheet) return;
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
	if (Row(TEXT("Backspace: back to the training yard"), LeftWidth + 10, 1040, 300, false) || Player->WasInputKeyJustPressed(EKeys::BackSpace)) UGameplayStatics::OpenLevel(this, TEXT("/Game/Raid/Arena"), true, TEXT("game=/Script/Raid.PracticeGame"));
	Row(TEXT("Hold the right mouse button to turn, wheel to zoom, wheel over the list to scroll"), LeftWidth + 320, 1040, 800, false);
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
	if (Game->bSheet) { SetActorLocationAndRotation(Game->SheetFrom, FRotator(Game->SheetPitch, 0, 0)); return; }
	const FRotator Look(Pitch, Yaw, 0);
	SetActorLocationAndRotation(FVector(0, 0, FMath::GetMappedRangeValueClamped(FVector2D(90, 500), FVector2D(160, 105), Distance)) - Look.Vector() * Distance, Look);
}
