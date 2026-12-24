#include "Engine/GameEngine.h"
#include "Fonts/FontMeasure.h"
#include "Framework/Application/SlateApplication.h"
#include "Modules/ModuleManager.h"
#include "MoviePlayer.h"
#include "Styling/CoreStyle.h"
#include "UnrealEngine.h"
#include "UObject/UObjectGlobals.h"
#include "Widgets/SLeafWidget.h"
#include "Widgets/SWindow.h"

namespace
{
	/** The name of the game and a light that runs along a line. Everything scales with the height of the window. */
	class SLoading : public SLeafWidget
	{
	public:
		SLATE_BEGIN_ARGS(SLoading) {}
		SLATE_END_ARGS()

		void Construct(const FArguments&) {}
		virtual FVector2D ComputeDesiredSize(float) const override { return FVector2D(1920, 1080); }

		virtual int32 OnPaint(const FPaintArgs& Args, const FGeometry& Room, const FSlateRect&, FSlateWindowElementList& Out, int32 Layer, const FWidgetStyle&, bool) const override
		{
			const FVector2f Size = Room.GetLocalSize();
			const float Unit = Size.Y / 1080.f, Middle = Size.X / 2;
			const FSlateBrush* White = FCoreStyle::Get().GetBrush("GenericWhiteBox");
			auto Box = [&](int32 On, float X, float Y, float W, float H, const FLinearColor& Colour)
			{
				FSlateDrawElement::MakeBox(Out, On, Room.ToPaintGeometry(FVector2f(W, H), FSlateLayoutTransform(FVector2f(X, Y))), White, ESlateDrawEffect::None, Colour);
			};
			Box(Layer, 0, 0, Size.X, Size.Y, FLinearColor(0.004f, 0.006f, 0.010f));

			FSlateFontInfo Font = FCoreStyle::GetDefaultFontStyle("Bold", FMath::Max(8, FMath::RoundToInt(46 * Unit)));
			Font.LetterSpacing = 420;
			const FString Name = TEXT("RAID FIGHT");
			const FVector2f Wide(FSlateApplicationBase::Get().GetRenderer()->GetFontMeasureService()->Measure(Name, Font));
			FSlateDrawElement::MakeText(Out, Layer + 1, Room.ToPaintGeometry(Wide, FSlateLayoutTransform(FVector2f(Middle - Wide.X / 2 + 9 * Unit, 470 * Unit))), Name, Font, ESlateDrawEffect::None, FLinearColor(0.93f, 0.66f, 0.24f));

			const float Long = 420 * Unit, High = FMath::Max(2.f, 3 * Unit), From = Middle - Long / 2, Y = 580 * Unit;
			Box(Layer + 1, From, Y, Long, High, FLinearColor(0.05f, 0.06f, 0.08f));
			const float Light = 130 * Unit, At = FMath::Frac(FPlatformTime::Seconds() * 0.7) * (Long + Light) - Light;
			const float Left = FMath::Max(0.f, At), Right = FMath::Min(Long, At + Light);
			if (Right > Left) Box(Layer + 2, From + Left, Y, Right - Left, High, FLinearColor(0.10f, 0.80f, 0.86f));
			return Layer + 2;
		}
	};
}

class FRaidLoading : public IModuleInterface
{
public:
	virtual void StartupModule() override
	{
		if (IsRunningCommandlet() || IsRunningDedicatedServer() || !IsMoviePlayerEnabled()) return;
		Ready();
		FCoreUObjectDelegates::PreLoadMapWithContext.AddRaw(this, &FRaidLoading::Before);
	}
	virtual void ShutdownModule() override { FCoreUObjectDelegates::PreLoadMapWithContext.RemoveAll(this); }

private:
	void Before(const FWorldContext&, const FString&)
	{
		KeepWindow();
		if (!GetMoviePlayer()->IsMovieCurrentlyPlaying()) Ready();
	}

	/** After every loading screen the engine gives the window the size it once started with, in the middle of the main monitor. So this tells it the size it has now. */
	static void KeepWindow()
	{
		const UGameEngine* Game = Cast<UGameEngine>(GEngine);
		const TSharedPtr<SWindow> Window = Game ? Game->GameViewportWindow.Pin() : nullptr;
		if (!Window || !Game->GameViewport || Window->GetWindowMode() == EWindowMode::Fullscreen) return;
		const FVector2D Size = Window->GetClientSizeInScreen();
		if (Size.X < 100 || Size.Y < 100) return; // minimised
		GSystemResolution.ResX = FMath::RoundToInt(Size.X); // first, so that the line below does not resize anything itself
		GSystemResolution.ResY = FMath::RoundToInt(Size.Y);
		GSystemResolution.WindowMode = Window->GetWindowMode();
		GSystemResolution.MonitorIndex = INDEX_NONE; // whichever it is on, not the one in the saved settings
		FSystemResolution::SetMonitorIndex(INDEX_NONE);
		FSystemResolution::RequestResolutionChange(GSystemResolution.ResX, GSystemResolution.ResY, GSystemResolution.WindowMode);
	}

	void Ready()
	{
		FLoadingScreenAttributes Look;
		Look.bAutoCompleteWhenLoadingCompletes = true;
		Look.bMoviesAreSkippable = false;
		Look.MinimumLoadingScreenDisplayTime = 0;
		Look.WidgetLoadingScreen = SNew(SLoading);
		GetMoviePlayer()->SetupLoadingScreen(Look);
	}
};

IMPLEMENT_MODULE(FRaidLoading, RaidLoading);
