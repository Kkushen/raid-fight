#include "LoungeGame.h"

#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "Materials/MaterialInterface.h"
#include "ProceduralMeshComponent.h"
#include "Misc/CommandLine.h"

namespace
{
	// Metres in make_arena.py. Leave space behind the platform for the submerged gate.
	constexpr double Edge = 28, Gate = -41, Centre = 6, Water = -.55;
	constexpr double ChartScale = 2.26;
	const FColor Lake(1, 5, 11), Stone(5, 39, 62), Cyan(26, 113, 155), Gold(146, 87, 30);

	struct FChart
	{
		TArray<FVector> P;
		TArray<FColor> Ink;
		TArray<int32> Faces;

		void Quad(FVector A, FVector B, FVector C, FVector D, FColor Colour)
		{
			const int32 N = P.Num();
			P.Append({A, B, C, D});
			Colour.A = Colour == Gold ? 158 : 111;
			Ink.Append({Colour, Colour, Colour, Colour});
			Faces.Append({N,N+1,N+2, N,N+2,N+3});
		}

		void Ring(FVector Origin, double Inner, double Outer, FColor Colour, bool bUpright = false)
		{
			auto Along = [bUpright](double A) { return bUpright ? FVector(cos(A),0,sin(A)) : FVector(cos(A),sin(A),0); };
			FVector A = Along(0);
			for (int32 i = 1; i <= 96; i++)
			{
				const FVector B = Along(i * UE_DOUBLE_TWO_PI / 96);
				Quad(Origin + A*Inner, Origin + A*Outer, Origin + B*Outer, Origin + B*Inner, Colour);
				A = B;
			}
		}

		void Line(FVector A, FVector B, double Width, FColor Colour)
		{
			const FVector Side = FVector::CrossProduct(B - A, FVector::UpVector).GetSafeNormal() * (Width * .5);
			Quad(A - Side, A + Side, B + Side, B - Side, Colour);
		}

		void Draw()
		{
			const FVector Sea(0,-Centre,Water), Floor(0,0,0);
			Ring(Sea, 0, 50, Lake);
			Ring(Sea, 49.45, 50, Cyan);
			// The arena floor has six courses of limestone with staggered joints.
			Ring(Floor, 0, Edge, Stone);
			const double Radii[] = {3.2, 7, 11.2, 15.8, 20.6, Edge};
			const int32 Counts[] = {1, 8, 12, 18, 24, 30};
			for (int32 i = 0; i < UE_ARRAY_COUNT(Radii); i++)
			{
				Ring(Floor, Radii[i] - .24, Radii[i], i == 5 ? Cyan : FColor(15,86,103));
				if (!i) continue;
				for (int32 j = 0; j < Counts[i]; j++)
				{
					const double Angle = (j - FMath::Frac(i * .37)) * UE_DOUBLE_TWO_PI / Counts[i] - UE_DOUBLE_PI;
					const FVector V(cos(Angle), sin(Angle), 0);
					Line(V * Radii[i-1], V * Radii[i], .19, FColor(7,40,58));
				}
			}
			Ring(Floor, 28.5, 29, Gold);
			Ring(Floor, 29.5, 29.8, Cyan);
			for (int32 i = 0; i < 12; i++)
			{
				const double Angle = i * UE_DOUBLE_TWO_PI / 12;
				const FVector V(cos(Angle), sin(Angle), 0);
				Line(V*27, V*30.4, i%3 ? .55 : 1.25, Gold);
			}

			// Broken banks framing the approach, with the sight line to the portal left clear.
			for (int32 Side : {-1,1})
			{
				FVector LastFoot = Sea, LastPeak = Sea, LastBack = Sea;
				for (int32 i = 0; i <= 50; i++)
				{
					const double A = -.17 + .031 * i;
					const double R = 35 + 2.4*sin(i*.36 + Side) + 1.5*cos(i*1.7);
					const double H = 1.4 + 2.1*FMath::Square(sin(i*.29 + Side)) + (i > 28 ? 2 : 0);
					const FVector V(Side*cos(A),-sin(A),0);
					const FVector Foot = V*(R-2.5) + FVector(0,0,Water);
					const FVector Peak = Foot + V*2.5 + FVector(0,0,H);
					const FVector Back = Foot + V*6;
					if (i)
					{
						Quad(LastFoot, Foot, Peak, LastPeak, FColor(6,32,49));
						Quad(LastPeak, Peak, Back, LastBack, FColor(5,19,32));
						Line(LastPeak, Peak, .55, Cyan);
						Line(LastFoot, Foot, .38, FColor(12,65,86));
					}
					LastFoot = Foot;
					LastPeak = Peak;
					LastBack = Back;
				}
			}
			for (const FVector Pillar : {FVector(-16,-37,14), FVector(-19,-36,10), FVector(-23,-35,7),
				FVector(15,-38,8), FVector(18,-36,6), FVector(26,-29,9), FVector(30,-26,5)})
			{
				const FVector Foot(Pillar.X,Pillar.Y,Water), W(1,0,0);
				Quad(Foot-W,Foot+W,Pillar+W,Pillar-W,FColor(7,44,63));
				Quad(Foot-W,Foot-W*.7,Pillar-W*.7,Pillar-W,Cyan);
				Line(Pillar-W*1.2,Pillar+W*1.2,1.8,Cyan);
			}
			const FVector Halo(0,Gate,5.5);
			Ring(Halo,9.25,10.3,Gold,true);
			Ring(Halo,10.8,11.1,Cyan,true);
		}
	};
}

void ALoungeGame::ProjectArena()
{
	if (FParse::Param(FCommandLine::Get(), TEXT("HallOldMap"))) return;
	FThing& Table = Things[(int32)EPlace::War];
	for (auto& Part : Table.Parts)
	{
		UStaticMeshComponent* Old = Cast<UStaticMeshComponent>(Part.Get());
		if (!Old || !Old->GetStaticMesh() || Old->GetStaticMesh()->GetFName() != TEXT("SM_Hub_Map")) continue;
		UMaterialInterface* Lines = LoadObject<UMaterialInterface>(nullptr, TEXT("/Game/Raid/M_Blade.M_Blade"));
		UMaterialInterface* Portal = LoadObject<UMaterialInterface>(nullptr, TEXT("/Game/Raid/M_Portal.M_Portal"));
		if (!Lines || !Portal) return;
		FChart Chart;
		Chart.Draw();
		UProceduralMeshComponent* Map = NewObject<UProceduralMeshComponent>(Old->GetOwner());
		Map->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		Map->SetCastShadow(false);
		Map->CreateMeshSection(0, Chart.P, Chart.Faces, {}, {}, Chart.Ink, {}, false);
		Map->SetMaterial(0, Lines);
		const TArray<FVector> Door = {{-9.2,Gate,-3.7},{9.2,Gate,-3.7},{9.2,Gate,14.7},{-9.2,Gate,14.7}};
		Map->CreateMeshSection(1, Door, {0,1,2,0,2,3}, {}, {{0,1},{1,1},{1,0},{0,0}}, {}, {}, false);
		Map->SetMaterial(1, Portal);
		Map->SetWorldLocation(FVector(0,75 + Centre * ChartScale,96));
		Map->SetWorldScale3D(FVector(ChartScale));
		Map->RegisterComponent();
		ChartGate = Map->GetComponentTransform().TransformPosition(FVector(0, Gate, 5.5));
		Old->SetVisibility(false);
		Part = Map;
		Table.Room += Map->Bounds.GetBox();
		return;
	}
}
