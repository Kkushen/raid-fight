#include "PaintedHud.h"

#include "CanvasItem.h"
#include "Components/SceneCaptureComponent2D.h"
#include "Components/SkeletalMeshComponent.h"
#include "Engine/Canvas.h"
#include "Engine/TextureRenderTarget2D.h"
#include "Engine/World.h"
#include "Fighter.h"
#include "TextureResource.h"

using namespace Paints;

void APaintedHud::Meet(int32 Id, AFighter* Who)
{
	constexpr int32 Size = 512;
	constexpr float Far = 190, Side = 24; // centimetres from the face, and degrees from straight ahead
	if (!Who || !Who->Body || Faces.Contains(Id) || GFrameCounter < NextFace || GetWorld()->GetTimeSeconds() < 1.5) return;
	if (!Eye)
	{
		Eye = NewObject<USceneCaptureComponent2D>(this);
		Eye->bCaptureEveryFrame = false;
		Eye->bCaptureOnMovement = false;
		Eye->PrimitiveRenderMode = ESceneCapturePrimitiveRenderMode::PRM_UseShowOnlyList;
		Eye->CaptureSource = ESceneCaptureSource::SCS_FinalColorLDR;
		Eye->FOVAngle = 20;
		Eye->RegisterComponent();
	}
	UTextureRenderTarget2D* Into = NewObject<UTextureRenderTarget2D>(this);
	Into->ClearColor = FLinearColor(0.004f, 0.005f, 0.006f);
	Into->InitCustomFormat(Size, Size, PF_B8G8R8A8, false);
	Into->UpdateResourceImmediate(true);

	static const FName Skull(TEXT("head"));
	const FVector At = Who->Body->DoesSocketExist(Skull) ? Who->Body->GetSocketLocation(Skull) : Who->GetActorLocation() + FVector(0, 0, Who->Height() * 0.9f);
	const FVector From = At + FRotator(0, Who->Heading() + Side, 0).Vector() * Far + FVector(0, 0, 6);
	Eye->SetWorldLocationAndRotation(From, (At - From).Rotation());
	Eye->ClearShowOnlyComponents();
	Eye->ShowOnlyActorComponents(Who);
	Eye->TextureTarget = Into;
	Eye->CaptureSceneDeferred();
	Faces.Add(Id, Into);
	NextFace = GFrameCounter + 3;
}

UTextureRenderTarget2D* APaintedHud::Taken(int32 Id) const
{
	const TObjectPtr<UTextureRenderTarget2D>* Found = Faces.Find(Id);
	return Found && Found->Get() != (Eye && GFrameCounter < NextFace ? Eye->TextureTarget.Get() : nullptr) ? Found->Get() : nullptr;
}

void APaintedHud::Face(int32 Id, const FString& Class, float X, float Y, float R, const FLinearColor& Line, bool bLit, float Strength)
{
	const UTextureRenderTarget2D* Is = Taken(Id);
	Gem(X, Y, R, Is ? FString() : TEXT("class/") + Class, Line, bLit, Strength);
	if (!Is || !Is->GetResource()) return;
	const FVector2D Middle(FMath::RoundToDouble(X * Unit), FMath::RoundToDouble(Y * Unit));
	const double Out = R * Unit;
	const FVector2D Up = Middle - FVector2D(0, Out), Right = Middle + FVector2D(Out, 0), Down = Middle + FVector2D(0, Out), Left = Middle - FVector2D(Out, 0);
	auto Half = [&](const FVector2D& Tip, const FVector2D& TipOn)
	{
		FCanvasTriangleItem Item(Left, Tip, Right, FVector2D(0, 0.5), TipOn, FVector2D(1, 0.5), Is->GetResource());
		Item.BlendMode = SE_BLEND_Opaque; // the picture's own alpha says something else
		Item.SetColor(FLinearColor(Strength, Strength, Strength));
		Canvas->DrawItem(Item);
	};
	Half(Up, FVector2D(0.5, 0));
	Half(Down, FVector2D(0.5, 1));
	Diamond(X, Y, R, Faded(bLit ? Glint : Line, Strength), bLit ? 2.5f : 2); // over the rough edges
}

void APaintedHud::Painting(int32 Id, const FString& Class, float X, float Y, float Size, float Strength)
{
	const FVector2D From = Snap(X, Y), To = Snap(X + Size, Y + Size);
	Fill(X, Y, Size, Size, Faded(Plate, Strength));
	if (const UTextureRenderTarget2D* Is = Taken(Id); Is && Is->GetResource())
	{
		FCanvasTileItem Item(From, Is->GetResource(), To - From, FLinearColor(Strength, Strength, Strength));
		Item.BlendMode = SE_BLEND_Opaque;
		Canvas->DrawItem(Item);
		return;
	}
	Shine(X + Size / 2, Y + Size * 0.44f, Size * 0.5f, Faded(ClassColour(Class), 0.4f * Strength));
	Symbol(TEXT("class/") + Class, X + Size / 2, Y + Size * 0.42f, Size * 0.46f, Faded(White, Strength));
}
