#include "HandPlayer.h"

#include "InputKeyEventArgs.h"
#include "Misc/App.h"
#include "HAL/FileManager.h"
#include "Misc/CommandLine.h"
#include "Misc/FileHelper.h"
#include "Misc/Parse.h"
#include "Options.h"
#include "PaintedHud.h"
#include "UnrealClient.h"

AHandPlayer::AHandPlayer() { bShowMouseCursor = true; }

void AHandPlayer::BeginPlay()
{
	Super::BeginPlay();
	FOptions::Get();
	FInputModeGameAndUI Mode;
	Mode.SetHideCursorDuringCapture(false);
	Mode.SetLockMouseToViewportBehavior(EMouseLockMode::DoNotLock);
	SetInputMode(Mode);
	if (FString Script; FParse::Value(FCommandLine::Get(), TEXT("-FightTry="), Script, false)) Plan(Script);
	FParse::Value(FCommandLine::Get(), TEXT("-FightAsk="), Asks, false);
}

void AHandPlayer::Plan(const FString& Script)
{
	TArray<FString> Parts;
	Script.ParseIntoArray(Parts, TEXT(";"));
	for (const FString& Part : Parts)
		if (FString When, What; Part.Split(TEXT(":"), &When, &What)) Tries.Add({ Lived + FCString::Atof(*When), What.TrimStartAndEnd() });
}

void AHandPlayer::RunTry(float Seconds)
{
	Lived += FMath::Min(0.4, FApp::GetDeltaTime()); // on the clock of the player, who does not slow down
	if (!Asks.IsEmpty() && Lived > 1 && Tries.IsEmpty() && FMath::Fmod(Lived, 0.25f) < FApp::GetDeltaTime())
		if (FString Script; IFileManager::Get().FileExists(*Asks) && FFileHelper::LoadFileToString(Script, *Asks)) { IFileManager::Get().Delete(*Asks); Plan(Script); }
	auto Send = [this](const FKey& Key, EInputEvent Event) { InputKey(FInputKeyEventArgs(nullptr, FInputDeviceId::CreateFromInternalId(0), Key, Event, FPlatformTime::Cycles64())); };
	for (const FKey& Key : Held) Send(Key, IE_Released);
	Held.Reset();
	while (Tries.Num() && Lived >= Tries[0].At)
	{
		FString What = Tries[0].What, X, Y;
		static const bool bClock = FParse::Param(FCommandLine::Get(), TEXT("RaidClock"));
		if (bClock) UE_LOG(LogTemp, Display, TEXT("LogRaid CLOCK key %s"), *What);
		Tries.RemoveAt(0);
		if (What.RemoveFromStart(TEXT("To@")))
		{
			if (What.Split(TEXT("/"), &X, &Y)) Mouse = FVector2D(FCString::Atof(*X), FCString::Atof(*Y));
			bTestMouse = true;
		}
		else if (What.RemoveFromStart(TEXT("Shot@"))) FScreenshotRequest::RequestScreenshot(What, true, false);
		else if (What == TEXT("Quit")) ConsoleCommand(TEXT("quit"));
		else if (What.RemoveFromStart(TEXT("+"))) Send(FKey(*What), IE_Pressed);
		else if (What.RemoveFromStart(TEXT("-"))) Send(FKey(*What), IE_Released);
		else
		{
			const FKey Key = What.Len() == 1 && What[0] > 127 ? FInputKeyManager::Get().GetKeyFromCodes(0, What[0]) : FKey(*What); // as the engine does for letters it has no name for
			Send(Key, IE_Pressed);
			Held.Add(Key);
		}
		break; // one a frame, as fingers would
	}
}

void AHandPlayer::PlayerTick(float Seconds)
{
	RunTry(Seconds);
	Super::PlayerTick(Seconds);
	if (!bTestMouse) { double X, Y; if (GetMousePosition(X, Y)) Mouse = FVector2D(X, Y); }
	bTaken = bOptions;
	APaintedHud* Hud = Cast<APaintedHud>(GetHUD());
	if (bOptions && Hud && Hud->Listens())
	{
		TArray<FKey> Every;
		EKeys::GetAllKeys(Every);
		for (const FKey& Key : Every) if (Key.IsDigital() && Key != EKeys::AnyKey && WasInputKeyJustPressed(Key)) { Hud->HearKey(Key); break; }
	}
	else if (((bOptions || !Types()) && WasInputKeyJustPressed(EKeys::O)) || (bOptions && WasInputKeyJustPressed(EKeys::Escape))) ShowOptions(!bOptions);
	else if (bOptions && Hud && WasInputKeyJustPressed(EKeys::LeftMouseButton) && Hud->ClickOptions(Mouse)) ShowOptions(false);
	bTaken |= bOptions;
}
