#include "LoungeGame.h"

#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "Engine/StaticMeshActor.h"
#include "EngineUtils.h"
#include "Engine/Canvas.h"
#include "Engine/GameViewportClient.h"
#include "Engine/World.h"
#include "Misc/CommandLine.h"
#include "RHICommandList.h"
#include "UnrealClient.h"
#include "Engine/TextureRenderTarget2D.h"
#include "Kismet/KismetRenderingLibrary.h"
#include "Looks.h"
#include "LoungeParts.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Misc/FileHelper.h"
#include "Misc/Paths.h"
#include "ProceduralMeshComponent.h"

using namespace Paints;
using namespace Lounge;

// The packed room supplies the mounting point, metals and fallback model.
static void Mount(FThing& Station, const TCHAR* File, const TArray<FName>& Replace, FVector Location = FVector::ZeroVector, float Yaw = 0)
{
	TArray<FString> Lines;
	if (Station.Parts.IsEmpty() || !Station.Parts[0].IsValid() || !FFileHelper::LoadFileToStringArray(Lines, *(FPaths::ProjectDir() / TEXT("Interface/Hall") / File))) return;
	struct FMetal
	{
		TArray<FVector> Points, Normals;
		TArray<FVector2D> UV;
		TArray<int32> Indices;
	};
	const TCHAR* Names[] = { TEXT("black"), TEXT("graph"), TEXT("gold"), TEXT("steel"), TEXT("seam"), TEXT("walnut"), TEXT("warm") };
	FMetal Sections[UE_ARRAY_COUNT(Names)];
	auto Triple = [](const FString& Line, auto& A, auto& B, auto& C)
	{
		const TCHAR* Cursor = *Line;
		return LexTryParseString(A, *FParse::Token(Cursor, false)) && LexTryParseString(B, *FParse::Token(Cursor, false)) && LexTryParseString(C, *FParse::Token(Cursor, false));
	};
	for (int32 Row = 0; Row < Lines.Num();)
	{
		int32 Index, N, Faces;
		if (!Triple(Lines[Row++], Index, N, Faces) ||
			Index < 0 || Index >= UE_ARRAY_COUNT(Names) || N <= 0 || Faces <= 0 || int64(N) + Faces > Lines.Num() - Row) return;
		FMetal& Section = Sections[Index];
		TArray<FVector> Points;
		Points.Reserve(N);
		for (int32 j = 0; j < N; j++)
		{
			float X, Y, Z;
			if (!Triple(Lines[Row++], X, Y, Z)) return;
			Points.Emplace(X, Y, Z);
		}
		for (int32 j = 0; j < Faces; j++)
		{
			int32 A, B, C;
			if (!Triple(Lines[Row++], A, B, C) ||
				!Points.IsValidIndex(A) || !Points.IsValidIndex(B) || !Points.IsValidIndex(C)) return;
			const FVector Normal = FVector::CrossProduct(Points[C] - Points[A], Points[B] - Points[A]).GetSafeNormal();
			for (int32 V : { A, B, C })
			{
				Section.Indices.Add(Section.Points.Add(Points[V]));
				Section.Normals.Add(Normal);
				const FVector& P = Points[V];
				Section.UV.Emplace((FMath::Abs(Normal.X) > .7 ? P.Y : P.X) * .01, (FMath::Abs(Normal.Z) > .7 ? P.Y : P.Z) * .01);
			}
		}
	}
	UProceduralMeshComponent* Model = NewObject<UProceduralMeshComponent>(Station.Parts[0]->GetOwner());
	Model->SetCollisionEnabled(ECollisionEnabled::NoCollision);
	Model->SetCastShadow(!Replace.Contains(TEXT("SM_Hub_Banner")));
	for (int32 i = 0; i < UE_ARRAY_COUNT(Names); i++)
	{
		FMetal& M = Sections[i];
		if (M.Points.IsEmpty()) continue;
		UMaterialInterface* Material = LoadObject<UMaterialInterface>(nullptr, *FString::Printf(TEXT("/Game/Raid/Hub/MI_Hub_%ls.MI_Hub_%ls"), Names[i], Names[i]));
		if (!Material) return;
		TArray<FColor> Wear;
		Wear.Init(FColor(16, 200, 0), M.Points.Num());
		Model->CreateMeshSection(i, M.Points, M.Indices, M.Normals, M.UV, Wear, {}, false);
		Model->SetMaterial(i, Material);
	}
	Model->SetWorldLocationAndRotation(Location, FRotator(0, Yaw, 0));
	Model->RegisterComponent();
	// Leave the map and live glass in place, including their hover outlines.
	Station.Parts.RemoveAll([&Replace](const auto& Part)
	{
		UStaticMeshComponent* Old = Cast<UStaticMeshComponent>(Part.Get());
		if (!Old || !Old->GetStaticMesh() || !Replace.Contains(Old->GetStaticMesh()->GetFName())) return false;
		Old->SetVisibility(false);
		return true;
	});
	Station.Parts.Add(Model);
	Station.Room = Model->Bounds.GetBox();
	for (const auto& Part : Station.Parts) if (Part.IsValid()) Station.Room += Part->Bounds.GetBox();
}

void ALoungeGame::Furnish()
{
	Mount(Things[(int32)EPlace::Guild], TEXT("falcon.mesh"), { TEXT("SM_Hub_Banner") }, FVector(0, -522, 332));
	Mount(Things[(int32)EPlace::Loot], TEXT("strongbox.mesh"), { TEXT("SM_Hub_Chest") }, FVector(675, -415, 0), 16);
	Mount(Things[(int32)EPlace::War], TEXT("compass.mesh"), { TEXT("SM_Hub_Table") });
	Mount(Things[(int32)EPlace::Merchant], TEXT("counter.mesh"), { TEXT("SM_vintage_wooden_drawer_01") });
	Mount(Things[(int32)EPlace::Roster], TEXT("lectern.mesh"), {});

	FThing Hearth{};
	const TArray<FName> Replaced = { TEXT("SM_Hub_Lamps"), TEXT("SM_Hub_Lounge") };
	for (TActorIterator<AStaticMeshActor> It(GetWorld()); It; ++It)
	{
		UStaticMeshComponent* Part = It->GetStaticMeshComponent();
		if (!Part || !Part->GetStaticMesh()) continue;
		const FName Name = Part->GetStaticMesh()->GetFName();
		if (Replaced.Contains(Name)) Hearth.Parts.Add(Part);
	}
	Mount(Hearth, TEXT("fireside.mesh"), Replaced);
}

// Paint directly into the glass once per guild change, using the same brushes as the pages.
void ALoungeHud::HallScreens()
{
	if (!Game->bScreensDirty) return;
	Game->bScreensDirty = false;
	// Only the light in the latch and lid changes when the chest is emptied.
	for (auto& Part : Game->Things[(int32)EPlace::Loot].Parts)
		if (UProceduralMeshComponent* Chest = Cast<UProceduralMeshComponent>(Part.Get()))
		{
			constexpr int32 Seam = 4;
			if (UMaterialInstanceDynamic* Light = Chest->CreateDynamicMaterialInstance(Seam))
				Light->SetScalarParameterValue(TEXT("Power"), Game->Loot.Chest.IsEmpty() ? .16f : 5.f);
		}
	TArray<const RfMember*> Party;
	for (const RfMember& Who : Game->Members)
		if (Who.InParty && Party.Num() < 5)
		{
			Party.Add(&Who);
			Meet(Who.Id, CastFor(ClassOf(Who), Who.Role, Who.Outfit));
		}

	Party.StableSort([](const RfMember& A, const RfMember& B) { return A.Role < B.Role; });

	auto Glass = [&](EPlace Place, const TCHAR* Name, int32 W, int32 H, TFunctionRef<void()> Draw)
	{
		for (auto& Weak : Game->Things[(int32)Place].Parts)
		if (UPrimitiveComponent* Part = Weak.Get())
		for (int32 Slot = 0; Slot < Part->GetNumMaterials(); Slot++)
		{
			UMaterialInterface* Mat = Part->GetMaterial(Slot);
			UMaterialInstanceDynamic* Ink = Cast<UMaterialInstanceDynamic>(Mat);
			UMaterialInterface* Original = Ink ? Ink->Parent.Get() : Mat;
			if (!Original || Original->GetFName() != Name) continue;
			if (!Ink) Ink = Part->CreateDynamicMaterialInstance(Slot);
			if (!Ink) continue;
			UTextureRenderTarget2D* Target = Cast<UTextureRenderTarget2D>(Ink->K2_GetTextureParameterValue(TEXT("Picture")));
			if (!Target)
			{
				Target = UKismetRenderingLibrary::CreateRenderTarget2D(this, W, H, RTF_RGBA8);
				if (!Target) continue;
				Ink->SetTextureParameterValue(TEXT("Picture"), Target);
			}
			FDrawToRenderTargetContext Context;
			FVector2D Size;
			UCanvas* Surface = nullptr;
			UKismetRenderingLibrary::BeginDrawCanvasToRenderTarget(this, Target, Surface, Size, Context);
			if (!Surface) continue;
			{
				TGuardValue<TObjectPtr<UCanvas>> PageCanvas(Canvas, Surface);
				TGuardValue<float> Pixel(Unit, 1.f);
				Fill(0, 0, W, H, Hex(TEXT("091517")));
				Draw();
			}
			UKismetRenderingLibrary::EndDrawCanvasToRenderTarget(this, Context);
		}
	};

	Glass(EPlace::Merchant, TEXT("MI_Hub_ledger"), 384, 256, [&]
	{
		Head(TEXT("Stores"), 24, 16, 29, Glint);
		Fill(20, 56, 344, 2, Brass);
		for (int32 i = 0; i < FMath::Min(3, Game->Shelf.Num()); i++)
		{
			const RfItem& Item = Game->Shelf[i];
			const float X = 16 + 120 * i;
			Picture(TEXT("Items/") + Filed(FRules::Text(Item.Name)), X, 74, 112, 112, 1, false, Item.Quality);
			Coins(Item.Price, X + 56, 196, 20, Glint, .5f);
		}
		if (Game->Shelf.IsEmpty()) Say(TEXT("Sold out"), 192, 130, 25, Grey, .5f);
	});
	Glass(EPlace::Quests, TEXT("MI_Hub_quests"), 768, 512, [&]
	{
		Head(TEXT("Quests"), 56, 38, 42, Glint);
		Fill(40, 100, 688, 3, Brass);
		for (int32 i = 0; i < FMath::Min(3, Game->Quests.Num()); i++)
		{
			const RfQuest& Q = Game->Quests[i];
			const float X = 36 + i * 236;
			QuestArt(FRules::Text(Q.Name), X, 130, 222, 234);
			Coins(Q.Gold, X + 111, 394, 30, Glint, .5f);
		}
	});
	Glass(EPlace::Roster, TEXT("MI_Hub_cards"), 800, 304, [&]
	{
		for (int32 i = 0; i < Party.Num(); i++)
		{
			const RfMember& Who = *Party[i];
			const float X = i * 160;
			if (!Illustration(Who.Id, X, 0, 160, 304, 1))
			{
				Crest(TEXT("class/") + ClassOf(Who), X + 80, 145, 66, false, 1);
				if (GetWorld()->GetTimeSeconds() < 6) Game->bScreensDirty = true;
			}
			Fade(X, 184, 160, 120, Night);
			Symbol(FString::Printf(TEXT("role/%d"), Who.Role), X + 80, 252, 50, Glint);
		}
	});
	Glass(EPlace::Roster, TEXT("MI_Hub_roster"), 768, 384, [&]
	{
		Head(TEXT("Roster"), 55, 30, 39, Glint);
		Head(TEXT("Mood"), 347, 39, 27, Grey);
		Fill(40, 87, 688, 3, Brass);
		for (int32 i = 0; i < Party.Num(); i++)
		{
			const RfMember& Who = *Party[i];
			const float Y = 104 + i * 48;
			const FLinearColor Tint = ClassColour(ClassOf(Who));
			Diamond(62, Y + 19, 13, Tint);
			Say(Cut(FRules::Text(Who.Name), 22, 240), 92, Y, 22, White);
			Thin(346, Y + 13, 253, Who.Mood, Tint, 0, 13);
			Say(FString::Printf(TEXT("Lv %d"), Who.Level), 695, Y, 22, Glint, 1);
		}
	});
}


// Keep only the room on the GPU. The HUD, tooltips and input stay live.
struct FHallFrame
{
	FTextureRHIRef Image;
	FIntPoint Size;
	TAtomic<bool> Ready{false};
};

bool ALoungeHud::HasRoomFrame(const FIntPoint& Size) const
{
	return Still && Still->Ready.Load() && Still->Size == Size;
}

void ALoungeHud::HoldRoom()
{
	UGameViewportClient* View = GetWorld()->GetGameViewport();
	if (Player->Opened != EPlace::Nothing || Player->bOptions || Player->IdleTime < 3 || Game->bScreensDirty ||
		!View || !View->Viewport || FParse::Param(FCommandLine::Get(), TEXT("HallLive")))
	{
		Still.Reset();
		return;
	}
	FViewport* Port = View->Viewport;
	const FIntPoint Size = Port->GetSizeXY();
	const bool bShow = Player->bResting;
	if (!bShow)
	{
		if (View->bDisableWorldRendering || (Still && Still->Size == Size)) return;
		Still = MakeShared<FHallFrame, ESPMode::ThreadSafe>();
		Still->Size = Size;
	}
	if (!Still) return;
	ENQUEUE_RENDER_COMMAND(KeepHall)([Frame = Still, Port, bShow](FRHICommandListImmediate& Cmd)
	{
		FRHITexture* Screen = Port->GetRenderTargetTexture();
		if (!Screen || Screen->GetSizeXY() != Frame->Size || Screen->GetNumSamples() != 1)
		{
			Frame->Ready.Store(false);
			return;
		}
		if (!bShow)
		{
			Frame->Image = Cmd.CreateTexture(FRHITextureCreateDesc::Create2D(TEXT("HallStill"), Frame->Size, Screen->GetFormat())
				.SetFlags(ETextureCreateFlags::ShaderResource).SetInitialState(ERHIAccess::CopyDest));
		}
		if (!Frame->Image || Frame->Image->GetFormat() != Screen->GetFormat()) { Frame->Ready.Store(false); return; }
		const ERHIAccess Access = bShow ? ERHIAccess::CopyDest : ERHIAccess::CopySrc;
		Cmd.Transition(FRHITransitionInfo(Screen, ERHIAccess::Unknown, Access));
		if (bShow) Cmd.CopyTexture(Frame->Image, Screen, {});
		else
		{
			Cmd.CopyTexture(Screen, Frame->Image, {});
			Cmd.Transition(FRHITransitionInfo(Frame->Image, ERHIAccess::CopyDest, ERHIAccess::CopySrc));
		}
		Cmd.Transition(FRHITransitionInfo(Screen, Access, ERHIAccess::RTV));
		Frame->Ready.Store(true);
	});
}
