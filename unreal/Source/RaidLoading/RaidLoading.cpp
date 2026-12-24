#include "RaidLoading.h"

#include "Brushes/SlateDynamicImageBrush.h"
#include "Engine/GameEngine.h"
#include "Fonts/CompositeFont.h"
#include "Fonts/FontMeasure.h"
#include "Framework/Application/SlateApplication.h"
#include "ImageCore.h"
#include "ImageUtils.h"
#include "Misc/Paths.h"
#include "Modules/ModuleManager.h"
#include "MoviePlayer.h"
#include "Styling/CoreStyle.h"
#include "UnrealEngine.h"
#include "UObject/UObjectGlobals.h"
#include "Widgets/SLeafWidget.h"
#include "Widgets/SWindow.h"

namespace
{
	using FPainted = TSharedPtr<FSlateDynamicImageBrush>;

	FString File(const TCHAR* Name) { return FPaths::ConvertRelativePathToFull(FPaths::ProjectDir() / TEXT("Interface") / Name); }

	/** Everything the screen needs, made on the game thread before it comes up. */
	struct FLook
	{
		FString Title = TEXT("Raid Fight"), Second;
		FPainted Wall, Sign, Glow;
		bool bAtOnce = false;
		TSharedPtr<const FCompositeFont> Letters;
	};
	FLook Next;

	FPainted Paint(const TCHAR* Name, int32 W, int32 H, const TArray<uint8>& Pixels)
	{
		if (!FSlateApplicationBase::IsInitialized() || !FSlateApplicationBase::Get().GetRenderer()) return nullptr;
		static int32 Count = 0; // a name is a picture for as long as the game runs
		return FSlateDynamicImageBrush::CreateWithImageData(FName(*FString::Printf(TEXT("Loading%s%d"), Name, Count++)), FVector2D(W, H), Pixels);
	}

	/** A sign on black in a gold diamond. Size is that of the sign, the diamond is twice as wide. */
	FPainted Gem(const TArray<float>& Sign, int32 Size)
	{
		const int32 Wide = Size * 2;
		TArray<uint8> Pixels;
		Pixels.SetNumZeroed(Wide * Wide * 4);
		const float Middle = Wide / 2.f, Out = Middle - 2, Line = Size * 0.02f;
		for (int32 Y = 0; Y < Wide; Y++)
			for (int32 X = 0; X < Wide; X++)
			{
				const float Deep = (Out - FMath::Abs(X + 0.5f - Middle) - FMath::Abs(Y + 0.5f - Middle)) * UE_INV_SQRT_2; // inside the edge
				const float In = FMath::Clamp(Deep + 0.5f, 0.f, 1.f);
				if (In <= 0) continue;
				const float Rim = 1 - FMath::Clamp(Deep - Line + 0.5f, 0.f, 1.f);
				const float Hair = FMath::Clamp(1.2f - FMath::Abs(Deep - 4 * Line), 0.f, 1.f) * 0.45f; // a thin second line
				const int32 SX = X - Size / 2, SY = Y - Size / 2;
				const float Drawn = SX >= 0 && SY >= 0 && SX < Size && SY < Size && Sign.IsValidIndex(SY * Size + SX) ? Sign[SY * Size + SX] : 0;
				const float Gold = FMath::Max(Rim, Hair), Lit = 1.12f - 0.3f * Y / Wide; // from above
				const float Night[] = { 13, 11, 10 }, Brass[] = { 124, 178, 217 }, Glint[] = { 180, 226, 255 }; // blue first
				uint8* Is = &Pixels[(Y * Wide + X) * 4];
				for (int32 i = 0; i < 3; i++) Is[i] = (uint8)FMath::Clamp(FMath::Lerp(FMath::Lerp(Night[i], Brass[i] * Lit, Gold), Glint[i] * Lit, Drawn), 0.f, 255.f);
				Is[3] = (uint8)(255 * In);
			}
		return Paint(TEXT("Sign"), Wide, Wide, Pixels);
	}

	/** What is the same every time. */
	void Prepare()
	{
		if (Next.Glow) return;
		constexpr int32 Wide = 64;
		TArray<uint8> Pixels;
		Pixels.Init(255, Wide * Wide * 4);
		for (int32 Y = 0; Y < Wide; Y++)
			for (int32 X = 0; X < Wide; X++)
			{
				const float Far = FVector2f(X + 0.5f - Wide / 2, Y + 0.5f - Wide / 2).Size() / (Wide / 2);
				Pixels[(Y * Wide + X) * 4 + 3] = (uint8)(255 * FMath::Square(FMath::Max(0.f, 1 - Far)));
			}
		Next.Glow = Paint(TEXT("Glow"), Wide, Wide, Pixels);

		FImage Image;
		if (FPaths::FileExists(File(TEXT("loading.jpg"))) && FImageUtils::LoadImage(*File(TEXT("loading.jpg")), Image))
		{
			Image.ChangeFormat(ERawImageFormat::BGRA8, EGammaSpace::sRGB);
			TArray<uint8> Colours;
			Colours.Append((const uint8*)Image.AsBGRA8().GetData(), Image.SizeX * Image.SizeY * 4);
			Next.Wall = Paint(TEXT("Wall"), Image.SizeX, Image.SizeY, Colours);
		}
		if (FImage Sign; !Next.Sign && FPaths::FileExists(File(TEXT("loading_sign.png"))) && FImageUtils::LoadImage(*File(TEXT("loading_sign.png")), Sign)) // until something is announced
		{
			Sign.ChangeFormat(ERawImageFormat::BGRA8, EGammaSpace::sRGB);
			TArray<float> Covers;
			for (const FColor& Pixel : Sign.AsBGRA8()) Covers.Add(Pixel.G / 255.f);
			if (Sign.SizeX == Sign.SizeY) Next.Sign = Gem(Covers, Sign.SizeX);
		}
		if (FPaths::FileExists(File(TEXT("Fonts/Almendra-Bold.ttf"))))
		{
			TSharedRef<FStandaloneCompositeFont> Made = MakeShared<FStandaloneCompositeFont>();
			Made->DefaultTypeface.AppendFont(TEXT("Old"), File(TEXT("Fonts/Almendra-Bold.ttf")), EFontHinting::Default, EFontLoadingPolicy::LazyLoad);
			Next.Letters = Made;
		}
	}

	/** A wall of iron, a sign, where it goes, and a light that runs along a groove. Everything scales with the height of the window. */
	class SLoading : public SLeafWidget
	{
	public:
		SLATE_BEGIN_ARGS(SLoading) {}
		SLATE_END_ARGS()

		void Construct(const FArguments&, const FLook& InLook) { Look = InLook; Began = FPlatformTime::Seconds(); }
		virtual FVector2D ComputeDesiredSize(float) const override { return FVector2D(1920, 1080); }

		virtual int32 OnPaint(const FPaintArgs& Args, const FGeometry& Room, const FSlateRect&, FSlateWindowElementList& Out, int32 Layer, const FWidgetStyle&, bool) const override
		{
			const FVector2f Size = Room.GetLocalSize();
			const float Unit = Size.Y / 1080.f, Middle = Size.X / 2;
			// most levels are there in half a second. A sign that flashes by would only be in the way, so everything stays black until it takes longer
			const float Here = Look.bAtOnce ? 1.f : (float)FMath::SmoothStep(0.0, 0.35, FPlatformTime::Seconds() - Began - 0.8);
			const FSlateBrush* White = FCoreStyle::Get().GetBrush("GenericWhiteBox");
			auto Seen = [Here](FLinearColor Colour) { Colour.A *= Here; return Colour; };
			auto Box = [&](int32 On, float X, float Y, float W, float H, const FLinearColor& Colour, const FSlateBrush* With = nullptr)
			{
				FSlateDrawElement::MakeBox(Out, On, Room.ToPaintGeometry(FVector2f(W, H), FSlateLayoutTransform(FVector2f(X, Y))), With ? With : White, ESlateDrawEffect::None, Seen(Colour));
			};
			auto Write = [&](const FString& Text, float Y, float High, const FLinearColor& Colour)
			{
				const int32 Points = FMath::Max(8, FMath::RoundToInt(High * 0.75f * Unit)); // letters are measured in 72 to an inch, pixels in 96
				const FSlateFontInfo Font = Look.Letters ? FSlateFontInfo(Look.Letters, Points, TEXT("Old")) : FCoreStyle::GetDefaultFontStyle("Bold", Points);
				const FVector2f Wide(FSlateApplicationBase::Get().GetRenderer()->GetFontMeasureService()->Measure(Text, Font));
				const FVector2f At(FMath::RoundToFloat(Middle - Wide.X / 2), FMath::RoundToFloat(Y * Unit)), Drop(0, FMath::RoundToFloat(3 * Unit));
				FSlateDrawElement::MakeText(Out, Layer + 3, Room.ToPaintGeometry(Wide, FSlateLayoutTransform(At + Drop)), Text, Font, ESlateDrawEffect::None, Seen(FLinearColor(0, 0, 0, 0.8f)));
				FSlateDrawElement::MakeText(Out, Layer + 4, Room.ToPaintGeometry(Wide, FSlateLayoutTransform(At)), Text, Font, ESlateDrawEffect::None, Seen(Colour));
			};
			const FLinearColor Ember(1, 0.32f, 0.07f), Brass(FColor(0xd9, 0xb2, 0x7c));

			FSlateDrawElement::MakeBox(Out, Layer, Room.ToPaintGeometry(Size, FSlateLayoutTransform(FVector2f(0, 0))), White, ESlateDrawEffect::None, FLinearColor::Black);
			if (Here <= 0) return Layer;
			if (Look.Wall) // as large as it takes to fill the window
			{
				const float Scale = FMath::Max(Size.X / Look.Wall->ImageSize.X, Size.Y / Look.Wall->ImageSize.Y), W = Look.Wall->ImageSize.X * Scale, H = Look.Wall->ImageSize.Y * Scale;
				Box(Layer + 1, (Size.X - W) / 2, (Size.Y - H) / 2, W, H, FLinearColor::White, Look.Wall.Get());
			}
			const float Beat = FMath::Frac(FPlatformTime::Seconds() * 0.55);
			if (Look.Sign)
			{
				const float R = 150 * Unit;
				if (Look.Glow) Box(Layer + 2, Middle - 2.4f * R, 400 * Unit - 2.4f * R, 4.8f * R, 4.8f * R, FLinearColor(Ember.R, Ember.G, Ember.B, 0.10f), Look.Glow.Get());
				Box(Layer + 3, Middle - R, 400 * Unit - R, 2 * R, 2 * R, FLinearColor::White, Look.Sign.Get());
			}
			const float Top = Look.Sign ? 590 : 450;
			Write(Look.Title, Top, 76, FLinearColor(FColor(0xe8, 0xe9, 0xea)));
			if (!Look.Second.IsEmpty()) Write(Look.Second, Top + 88, 34, Brass);

			// a groove, and what glows in it
			const float Long = 460 * Unit, Thick = FMath::Max(2.f, FMath::RoundToFloat(3 * Unit)), From = Middle - Long / 2, Y = FMath::RoundToFloat((Top + 170) * Unit);
			Box(Layer + 2, From, Y, Long, Thick, FLinearColor(0, 0, 0, 0.8f));
			Box(Layer + 2, From, Y + Thick, Long, 1, FLinearColor(1, 1, 1, 0.13f));
			if (Look.Glow)
			{
				const float Light = 200 * Unit, At = From + Beat * Long, Bright = FMath::Min(1.f, 5 * FMath::Min(Beat, 1 - Beat)); // comes up at one end and fades at the other
				Box(Layer + 3, At - Light / 2, Y + Thick / 2 - 26 * Unit, Light, 52 * Unit, FLinearColor(Ember.R, Ember.G, Ember.B, 0.30f * Bright), Look.Glow.Get());
				const float Left = FMath::Max(From, At - Light * 0.4f), Right = FMath::Min(From + Long, At + Light * 0.4f);
				Box(Layer + 4, Left, Y - Thick, Right - Left, 3 * Thick, FLinearColor(1, 0.75f, 0.42f, Bright), Look.Glow.Get());
			}
			return Layer + 4;
		}

	private:
		FLook Look;
		double Began = 0;
	};
}

void RaidLoading::Announce(const FString& Title, const FString& Second, const TArray<float>& Sign, int32 Size)
{
	Next.Title = Title;
	Next.Second = Second;
	Next.Sign = Sign.Num() == Size * Size && Size > 0 ? Gem(Sign, Size) : nullptr;
}

class FRaidLoading : public IModuleInterface
{
public:
	virtual void StartupModule() override
	{
		if (IsRunningCommandlet() || IsRunningDedicatedServer() || !IsMoviePlayerEnabled()) return;
		Ready(true); // the game itself takes its time
		FCoreUObjectDelegates::PreLoadMapWithContext.AddRaw(this, &FRaidLoading::Before);
	}
	virtual void ShutdownModule() override { FCoreUObjectDelegates::PreLoadMapWithContext.RemoveAll(this); Next = FLook(); }

private:
	void Before(const FWorldContext&, const FString&)
	{
		KeepWindow();
		if (!GetMoviePlayer()->IsMovieCurrentlyPlaying()) Ready(false);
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

	void Ready(bool bAtOnce)
	{
		Prepare();
		Next.bAtOnce = bAtOnce;
		FLoadingScreenAttributes Look;
		Look.bAutoCompleteWhenLoadingCompletes = true;
		Look.bMoviesAreSkippable = false;
		Look.MinimumLoadingScreenDisplayTime = 0;
		Look.WidgetLoadingScreen = SNew(SLoading, Next);
		GetMoviePlayer()->SetupLoadingScreen(Look);
		UE_LOG(LogTemp, Display, TEXT("LogRaid loading screen: %s%s%s"), *Next.Title, Next.Wall ? TEXT(", wall") : TEXT(""), Next.Sign ? TEXT(", sign") : TEXT(""));
	}
};

IMPLEMENT_MODULE(FRaidLoading, RaidLoading);
