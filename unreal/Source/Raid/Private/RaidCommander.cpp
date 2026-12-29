#include "RaidCommander.h"

#include "Components/DecalComponent.h"
#include "Engine/DecalActor.h"
#include "Engine/World.h"
#include "GameFramework/WorldSettings.h"
#include "Misc/App.h"
#include "FightDirector.h"
#include "FightHud.h"
#include "FightKeys.h"
#include "Kismet/GameplayStatics.h"
#include "LoungeGame.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Options.h"
#include "RaidGame.h"
#include "Rules.h"

ARaidCommander::ARaidCommander()
{
	bShouldPerformFullTickWhenPaused = true; // orders are welcome while everything stands still
}

void ARaidCommander::BeginPlay()
{
	Super::BeginPlay();
	MarkPaint = LoadObject<UMaterialInterface>(nullptr, TEXT("/Game/Raid/M_Mark.M_Mark"));
}

void ARaidCommander::Keep()
{
	const FRules& Rules = *Director->Rules();
	Sure = FMath::Max(0.f, Sure - FMath::Min(0.1f, (float)FApp::GetDeltaTime()));
	if (Target && !Rules.Units.ContainsByPredicate([this](const RfUnit& U) { return U.Id == Target && U.Alive; })) Target = 0;
}

AFightHud* ARaidCommander::Screen() const { return Cast<AFightHud>(GetHUD()); }

void ARaidCommander::PlayerTick(float Seconds)
{
	Super::PlayerTick(Seconds);
	if (!Director || !Director->Rules()) return;
	Remember();
	Selected.RemoveAll([this](int32 Id) { const AFighter* Who = Director->Find(Id); return !Who || Who->IsDown(); });
	if (bPilot && !FOptions::Get().bPilot) bPilot = Director->bLead = false; // switched off in the settings
	Keep();
	Teach();
	SlowDown();
	if (bTaken)
	{
		bBoxing = bTurning = false;
		Carried = Placing = EButton::None;
		if (AFightHud* Hud = Screen()) Hud->LetGo(FVector2D(-1, -1));
		return;
	}
	ReadMouse();
	Buttons(Seconds);
}

void ARaidCommander::ShowOptions(bool bShow)
{
	if (bShow && !bOptions && !bArranges) bWasPaused = IsPaused();
	Super::ShowOptions(bShow);
	SetPause(bShow || bArranges || bWasPaused);
}

void ARaidCommander::Arrange(bool bOn)
{
	bArranges = bOn;
	if (!bOn) SetPause(bWasPaused);
}

namespace
{
	/** From which stage on a button is there, if they come step by step. */
	int32 StageFor(EButton What)
	{
		switch (What)
		{
			case EButton::Bloodlust: case EButton::Dispel: case EButton::Spread: case EButton::Stack: case EButton::AllSpecials: case EButton::Save: return 2;
			case EButton::Taunt: case EButton::Turn: case EButton::Drag: case EButton::Left: case EButton::Right: case EButton::In: case EButton::Out: case EButton::Behind: case EButton::Hold: case EButton::Home: return 3;
			case EButton::AllIn: case EButton::Safe: case EButton::HealUp: case EButton::Calm: case EButton::Hype: return 4;
			default: return 1;
		}
	}
}

void ARaidCommander::Remember()
{
	if (RememberedFor == Director) return;
	RememberedFor = Director;
	Reached = Stage = 100; // without a guild there is nothing to grow into
	Needed.Reset();
	if (!Director->IsGuild()) return;
	Reached = FGuild::Beaten();
	Stage = FMath::Max(1, Reached);
	for (const RfRung& One : FGuild::Ladder()) if (One.Difficulty == Director->Hardness() && FRules::Text(One.Boss) == Director->Whom()) Stage = FMath::Max(Stage, One.Stage);
	FBriefing Of;
	if (FBriefing::Read(Director->Whom(), Of)) for (const RfMove& Move : Of.Moves) if (Move.Call >= 0) Needed.Add(Move.Call);
	FOptions::Get().Settle(Reached);
}

bool ARaidCommander::IsNew(EButton What) const { return FOptions::Get().Buttons == 0 && !Director->IsLesson() && Reached < Stage && StageFor(What) > FMath::Max(1, Reached) && StageFor(What) <= Stage; }

bool ARaidCommander::Knows(EButton What) const
{
	if (What == EButton::Interrupt) return false; // the same as Kick, see Press. Only its key is left
	if (What == EButton::Lead) return FOptions::Get().bPilot;
	if (!Director || What >= EButton::Frame || What == EButton::None) return true;
	if (What >= EButton::Pull && What != EButton::AllSpecials && What != EButton::Save) return true;
	if (Director->IsLesson()) switch (What)
	{
		case EButton::Dodge: return true;
		case EButton::Kick: return Director->Part() >= 1;
		case EButton::Brace: return Director->Part() >= 2;
		default: return What >= EButton::All && What <= EButton::Ranged;
	}
	if (FOptions::Get().Buttons == 1) return What <= EButton::Ranged;
	if (FOptions::Get().Buttons != 0) return true;
	// Keep advanced orders available in the full layout and on custom bindings.
	if (What == EButton::Calm || What == EButton::Hype) return FFightKeys::Get().Of(What).IsValid();
	if (What == EButton::Kick && Director->Rules()->CanStop()) return true;
	if (What >= EButton::Dodge && What <= EButton::Gather) return Stage > 2 || Needed.Contains((int32)What - (int32)EButton::Dodge); // the calls this boss asks for
	return StageFor(What) <= Stage;
}

void ARaidCommander::Teach()
{
	static TSet<FName> Learned; // once an evening is enough
	const FRules& Rules = *Director->Rules();
	static const bool bMute = FParse::Param(FCommandLine::Get(), TEXT("FightMute")); // for pictures
	const bool bTeaches = !bMute && Director->IsLesson() && Rules.State.Teaches && // only the very first boss stops to explain
		 !Director->bLead && !Rules.State.Over;
	if (!bTeaches) Card.Reset();
	else if (!Card)
	{
		auto Show = [&](FName Id, const FString& Title, const FString& Text, EButton Answer, TOptional<EPart> Shows = {})
		{
			if (Card || Learned.Contains(Id)) return;
			Learned.Add(Id);
			Card = FLessonCard{ Id, Title, Text, Answer, Shows };
		};
		auto bSaid = [this](const FComing& Next) { const AFightHud* Hud = Screen(); return Hud && Hud->IsCalled(Next); }; // no need to teach what they just did
		if (!Rules.Engaged() && Rules.State.PullAt < 0 && Director->Arrived()) // one after the other
		{
			Show(TEXT("welcome"), TEXT("You are the raid leader"), TEXT("Your five know how to fight, so let them. You see what the boss does next, and warn them in time. This first fight stops whenever there is something new."), EButton::Continue);
			Show(TEXT("raid"), TEXT("Your raid"), TEXT("Everybody's health. The healer looks after it, but can only do so much at once. With somebody down, the others have to do their work."), EButton::Continue, EPart::Raid);
			Show(TEXT("pull"), TEXT("Ready?"), TEXT("Nothing happens until you say so. After the pull it counts down from three."), EButton::Pull);
		}
		if (Rules.Engaged() && Rules.Coming.Num()) // the list is empty before the pull
			Show(TEXT("coming"), TEXT("What comes next"), TEXT("Every attack of the boss, and the seconds until it comes. A warning helps most while its line is lit. Too early and they forget it, too late and they can't react."), EButton::Continue, EPart::Coming);
		const RfUnit* Boss = Rules.Units.FindByPredicate([](const RfUnit& U) { return U.Role == RoleBoss; });
		if (Boss && Boss->Casting && Boss->CanStop && Rules.State.Time - Boss->CastStart > 0.15f)
			Show(TEXT("interrupt"), TEXT("He is chanting"), TEXT("Kick now to stop War Chant. A tank, melee or ranged raider can interrupt a blue cast. Healers cannot. A call before the blue bar only warns them."), EButton::Kick, EPart::Boss);
		if (Boss && Boss->Casting && FRules::Text(Boss->Casting) == TEXT("great_roar"))
			Show(TEXT("brace"), TEXT("Great Roar"), TEXT("Everybody will be hit. Brace before the cast finishes to soften the blow."), EButton::Brace, EPart::Boss);
		if (Rules.Zones.ContainsByPredicate([&](const RfZone& Z) { return !Z.Impacted && Z.ImpactAt - Rules.State.Time > 1.8f && Rules.State.Time - Z.SpawnedAt > 0.4f; }))
			Show(TEXT("ring"), TEXT("The ring on the ground"), TEXT("This is where the rock lands. It hurts everybody who still stands inside. Your raiders run by themselves, and those who were warned start sooner."), EButton::Continue);
		float Soonest = 100;
		for (const FComing& Next : Rules.Coming)
		{
			const float In = Next.At - Rules.State.Time;
			if (In > 0) Soonest = FMath::Min(Soonest, In);
			if (In < Rules.Late || In > Rules.Best || !Rules.Engaged() || bSaid(Next)) continue;
			if (Next.Call == ECall::Dodge) Show(TEXT("dodge"), TEXT("Boulder Toss"), TEXT("He throws a rock at the spot where one of your raiders stands. It lands 3 seconds later and hurts everybody within 4 metres."), EButton::Dodge, EPart::Coming);
			if (Next.Call == ECall::Brace) Show(TEXT("brace"), TEXT("Great Roar"), TEXT("Nobody can dodge it and nobody can stop it. It hits the whole raid, but whoever is braced takes much less."), EButton::Brace, EPart::Coming);
		}
		// in a quiet moment, once they have shouted a little
		if (Rules.Engaged() && Rules.State.Rage > 0.15f && Rules.Zones.IsEmpty() && Boss && !Boss->Casting && Soonest > 5)
			Show(TEXT("rage"), TEXT("Your voice"), TEXT("Every call fills this bar, and it empties by itself. Above the mark the raid minds your shouting. When it is full, nobody hears you for a while."), EButton::Continue, EPart::Calls);
	}
	Director->bHold = Card.IsSet();
}

void ARaidCommander::SlowDown()
{
	constexpr float Think = 10; // seconds on the player's own clock
	constexpr float Slow = 0.4f; // the fight goes on while they think. The rules wait 4 of its seconds for an answer, so both run out together
	const float Real = FMath::Min(0.1f, (float)FApp::GetDeltaTime());
	const bool bAsked = Director->Rules()->Choice.Options.Num() > 0;
	if (!bAsked) Thinking = 0;
	else if (Thinking <= 0) Thinking = 1;
	else if (!IsPaused() && (Thinking -= Real / Think) <= 0)
	{
		Thinking = 0;
		Director->Choose(-1);
		if (AFightHud* Hud = Screen()) Hud->Hint(TEXT("You said nothing. They carry on."));
	}
	const float Normal = FOptions::Get().Pace / 100.f, Want = Card ? 0.001f : bAsked ? FMath::Min(Slow, Normal) : Normal;
	Speed = FMath::FInterpTo(Speed, Want, Real, Want < Normal ? 9 : 5);
	if (FMath::IsNearlyEqual(Speed, Normal, 0.01f)) Speed = Normal;
	if (AWorldSettings* World = GetWorldSettings(); World && World->TimeDilation != Speed) World->SetTimeDilation(Speed);
}

void ARaidCommander::ReadMouse()
{
	const EButton Under = Screen() ? Screen()->Under(Mouse) : EButton::None;
	if ((int32)Under >= (int32)EButton::Frame)
	{
		const int32 Index = ((int32)Under - (int32)EButton::Frame) % 100; // frames and specials alike
		Hovered = Director->Rules()->Units.IsValidIndex(Index) ? Director->Rules()->Units[Index].Id : 0;
	}
	else Hovered = Under == EButton::None && !bTurning ? UnitAt(Mouse) : 0;
}

void ARaidCommander::Buttons(float Seconds)
{
	const bool bAdd = IsInputKeyDown(EKeys::LeftShift) || IsInputKeyDown(EKeys::RightShift), bControl = IsInputKeyDown(EKeys::LeftControl) || IsInputKeyDown(EKeys::RightControl), bAlt = IsInputKeyDown(EKeys::LeftAlt) || IsInputKeyDown(EKeys::RightAlt);
	const EButton Under = Screen() ? Screen()->Under(Mouse) : EButton::None;
	if (bArranges)
	{
		AFightHud* Hud = Screen();
		if (!Hud || Director->Rules()->State.Over || WasInputKeyJustPressed(EKeys::Escape)) { Arrange(false); return; }
		if (WasInputKeyJustPressed(EKeys::LeftMouseButton) && Under != EButton::None) { Press(Under); return; }
		Hud->MoveParts(WasInputKeyJustPressed(EKeys::LeftMouseButton), IsInputKeyDown(EKeys::LeftMouseButton), WasInputKeyJustPressed(EKeys::RightMouseButton));
		return;
	}
	constexpr double Shake = 6; // pixels a hand moves during a click
	if (Card && Card->Answer == EButton::Continue && WasInputKeyJustPressed(EKeys::Enter)) { Press(EButton::Continue); return; }

	if (AFightHud* Hud = Screen(); Hud && Director->Rules()->State.Over && WasInputKeyJustReleased(EKeys::LeftMouseButton)) Hud->LetGo(Mouse);
	if (WasInputKeyJustPressed(EKeys::LeftMouseButton))
	{
		if (AFightHud* Hud = Screen(); Hud && Director->Rules()->State.Over) // handing out the loot
		{
			Hud->Grab(Mouse);
			if (Hud->Click(Mouse)) return;
		}
		const bool bSpot = Under == EButton::None || ((int32)Under >= (int32)EButton::Frame && (int32)Under < (int32)EButton::Special); // the ground, or whoever this frame belongs to
		if (Placing != EButton::None && !bSpot && Under != Placing) Placing = EButton::None; // something else came up
		if (bAlt && FFightKeys::CanMove(Under)) Carried = Under;
		else if (Placing != EButton::None && bSpot) Place();
		else if (Under == EButton::None) { bBoxing = true; BoxStart = Mouse; }
		else if ((int32)Under >= (int32)EButton::Special) { if (AFightHud* Hud = Screen()) Hud->Flash(Under); OrderSpecial((int32)Under - (int32)EButton::Special); }
		else if ((int32)Under >= (int32)EButton::Frame)
		{
			const RfUnit* Who = Director->Rules()->Units.FindByPredicate([this](const RfUnit& U) { return U.Id == Hovered; });
			if (Who && !Who->Alive) OrderRaise(Hovered); else Select(Hovered, bAdd);
		}
		else Press(Under);
	}
	if (Carried != EButton::None && !IsInputKeyDown(EKeys::LeftMouseButton))
	{
		FFightKeys::Get().Drop(Carried, Under);
		Carried = EButton::None;
	}
	if (bBoxing && !IsInputKeyDown(EKeys::LeftMouseButton))
	{
		bBoxing = false;
		if (FVector2D::Distance(BoxStart, Mouse) > Shake) SelectBox(bAdd);
		else Select(Hovered, bAdd);
	}

	if (WasInputKeyJustPressed(EKeys::MiddleMouseButton)) DragFrom = Mouse;
	if (IsInputKeyDown(EKeys::MiddleMouseButton))
	{
		int32 W = 0, H = 0;
		GetViewportSize(W, H);
		if (AFightCamera* Eye = Cast<AFightCamera>(GetPawn())) Eye->Drag(Mouse - DragFrom, H);
		DragFrom = Mouse;
	}
	if (WasInputKeyJustPressed(EKeys::RightMouseButton)) { TurnFrom = TurnStart = Mouse; bTurning = false; }
	if (IsInputKeyDown(EKeys::RightMouseButton))
	{
		if (FVector2D::Distance(TurnStart, Mouse) > Shake) bTurning = true;
		if (AFightCamera* Eye = Cast<AFightCamera>(GetPawn()); Eye && bTurning) Eye->Turn((Mouse - TurnFrom) * 0.18);
		TurnFrom = Mouse;
	}
	if (WasInputKeyJustReleased(EKeys::RightMouseButton))
	{
		if (!bTurning && Placing != EButton::None) Placing = EButton::None;
		else if (!bTurning && (Under == EButton::None || Hovered)) { if (const int32 Foe = UnitAt(Mouse, true); Foe && Under == EButton::None) Hovered = Foe; SendThem(); }
		bTurning = false;
	}

	const int32 Options = Director->Rules()->Choice.Options.Num();
	const FKey Numbers[] = { EKeys::One, EKeys::Two, EKeys::Three, EKeys::Four, EKeys::Five };
	if (Director->Rules()->State.Over)
	{
		Placing = EButton::None;
		if (AFightHud* Hud = Screen(); Hud && Hud->bHanding)
		{
			if (WasInputKeyJustPressed(EKeys::Escape) || WasInputKeyJustPressed(EKeys::BackSpace) || WasInputKeyJustPressed(EKeys::Enter)) Hud->bHanding = false;
			Hud->Loot.Turn((WasInputKeyJustPressed(EKeys::MouseScrollDown) ? 1 : 0) - (WasInputKeyJustPressed(EKeys::MouseScrollUp) ? 1 : 0));
			return;
		}
		if (AFightHud* Hud = Screen(); Hud && Hud->bLog)
		{
			const FKey Tabs[] = { EKeys::One, EKeys::Two, EKeys::Three, EKeys::Four, EKeys::Five, EKeys::Six };
			for (int32 i = 0; i < UE_ARRAY_COUNT(Tabs); i++) if (WasInputKeyJustPressed(Tabs[i])) Hud->TurnLog(i);
			if (WasInputKeyJustPressed(EKeys::Tab)) Hud->SwapLog();
			if (WasInputKeyJustPressed(EKeys::Up)) Hud->StepLog(-1);
			if (WasInputKeyJustPressed(EKeys::Down)) Hud->StepLog(1);
			if (WasInputKeyJustPressed(EKeys::Escape) || WasInputKeyJustPressed(EKeys::BackSpace) || WasInputKeyJustPressed(EKeys::Enter) || WasInputKeyJustPressed(EKeys::L)) Hud->bLog = false;
			return;
		}
		if (WasInputKeyJustPressed(EKeys::L)) { if (AFightHud* Hud = Screen()) Hud->bLog = true; return; }
		if (WasInputKeyJustPressed(EKeys::Enter)) Press(EButton::Again);
		else if (WasInputKeyJustPressed(EKeys::N)) Press(EButton::Next);
		else if (WasInputKeyJustPressed(EKeys::BackSpace)) Press(EButton::Leave);
		else if (WasInputKeyJustPressed(EKeys::Escape)) ShowOptions(true);
		return;
	}
	if (bAdd || bControl)
	{
		for (int32 i = 0; i < 5; i++)
		{
			if (!WasInputKeyJustPressed(Numbers[i])) continue;
			if (bControl) Press((EButton)((int32)EButton::All + i));
			else if (i < Director->RaidSize() && Director->Rules()->Units.IsValidIndex(i)) Select(Director->Rules()->Units[i].Id, false);
			return;
		}
	}
	if (bControl || bAlt) return; // belongs to Windows
	for (int32 i = 0; i < Options; i++) if (WasInputKeyJustPressed(Numbers[i])) { Press((EButton)((int32)EButton::Option + i)); return; }
	for (const FFightKeys::FBind& Bind : FFightKeys::Get().All()) if (Bind.Now.IsValid() && WasInputKeyJustPressed(Bind.Now)) Press(Bind.What);
	if (!WasInputKeyJustPressed(EKeys::Escape)) return;
	if (Placing != EButton::None) Placing = EButton::None;
	else ShowOptions(true); // a click on the ground lets go of everybody
}

void ARaidCommander::Press(EButton What)
{
	if (What == EButton::Options) { ShowOptions(true); return; }
	if (What == EButton::Covered || (What >= EButton::Extra && What <= EButton::LastExtra)) return;
	if (What == EButton::Arranged) { Arrange(false); return; }
	if (What == EButton::Unmoved) { FFightPlaces::Get().Reset(); FFightPlaces::Get().Save(); return; }
	if (What >= EButton::Meter && What <= EButton::LastMeter) { if (AFightHud* Hud = Screen()) Hud->ShowMeter((int32)What - (int32)EButton::Meter); return; }
	if (What == EButton::Abandon && !Director->Rules()->State.Over)
	{
		if (Sure <= 0) { Sure = 3; return; } // it costs the fight, so ask once
		What = EButton::Leave;
	}
	if (Director->IsGuild() && (What == EButton::Again || What == EButton::Next || What == EButton::Leave)) FGuild::Settle(); // what was handed out stays that way
	if (What == EButton::Again) { SetPause(false); ConsoleCommand(TEXT("RestartLevel")); return; }
	if (What == EButton::Next)
	{
		const int32 Then = Director->IsGuild() && Director->Rules()->State.Won ? ALoungeGame::NextOf(Director->Whom(), Director->Hardness()) : INDEX_NONE;
		if (Then != INDEX_NONE) { SetPause(false); ALoungeGame::GoTo(this, Then, Director->Hardness()); }
		return;
	}
	if (What == EButton::Leave) { SetPause(false); ALoungeGame::GoHome(this); return; }
	if (What == EButton::Interrupt) What = EButton::Kick;
	if (!Knows(What))
	{
		const TCHAR* Why = What == EButton::Lead ? TEXT("Hire a co-leader at the war table") : Director->IsLesson() ? TEXT("You will not need that here") : FOptions::Get().Buttons ? TEXT("Hidden. Press Esc to bring all buttons back") : TEXT("That comes with a later stage. Press Esc for all buttons");
		if (AFightHud* Hud = Screen()) Hud->Hint(Why);
		return;
	}
	if (Card)
	{
		if (What != Card->Answer) return;
		Card.Reset();
		Director->bHold = false;
	}
	if (What == EButton::Continue) return;
	const bool bSpeaks = (What >= EButton::Dodge && What <= EButton::Dispel) || (What >= EButton::Turn && What <= EButton::Hype) || (What >= EButton::AllSpecials && What <= EButton::Raise);
	if (bSpeaks && IsMute()) return;
	if (AFightHud* Hud = Screen()) Hud->Flash(FFightKeys::ButtonFor(What));
	What = Means(What);
	if (What >= EButton::Option && What <= EButton::LastOption)
	{
		const int32 Which = (int32)What - (int32)EButton::Option;
		const TArray<TPair<FString, FString>>& Options = Director->Rules()->Choice.Options;
		if (!Options.IsValidIndex(Which)) return;
		if (AFightHud* Hud = Screen()) Hud->Decided(Options[Which].Key);
		Director->Choose(Which);
		return;
	}
	switch (What)
	{
		case EButton::Kick:
			if (Director->Rules()->CanStop()) OrderInterrupt(); else MakeCall(ECall::Kick);
			break;
		case EButton::Dodge: case EButton::Brace: case EButton::Adds: case EButton::Gather:
			MakeCall((ECall)((int32)What - (int32)EButton::Dodge)); break;
		case EButton::Bloodlust: Director->Order(EOrder::Burst, {}); break; // before the pull that sets it, or takes it back
		case EButton::Defensive: Director->Order(EOrder::Defensive, Selected); break;
		case EButton::Taunt: OrderTaunt(); break;
		case EButton::Dispel: OrderDispel(); break;
		case EButton::Spread: Director->Order(EOrder::Spread, Selected); break;
		case EButton::Stack: Placing = EButton::Gather; break; // where they are to gather
		case EButton::Focus:
		{
			// the target, or else the enemy under the mouse, or else the first helper, or else the boss
			const TArray<RfUnit>& Units = Director->Rules()->Units;
			const RfUnit* Enemy = Units.FindByPredicate([this](const RfUnit& U) { return Target && U.Id == Target && U.Alive; });
			if (!Enemy) Enemy = Units.FindByPredicate([this](const RfUnit& U) { return U.Role >= RoleBoss && U.Alive && U.Id == Hovered; });
			if (!Enemy) Enemy = Units.FindByPredicate([](const RfUnit& U) { return U.Role == RoleAdd && U.Alive; });
			if (!Enemy) Enemy = Units.FindByPredicate([](const RfUnit& U) { return U.Role == RoleBoss && U.Alive; });
			if (!Enemy) break;
			Director->Order(EOrder::Focus, Selected, FVector::ZeroVector, Enemy->Id);
			if (const AFighter* Body = Director->Find(Enemy->Id)) Spots.Add({ Body->GetActorLocation(), 0, FLinearColor(1, 0.12f, 0.05f) });
			break;
		}
		case EButton::Turn: Placing = EButton::None; Command(EOrder::TurnBoss); break;
		case EButton::Drag:
			if (Director->Rules()->OrderAt[(int32)EOrder::DragBoss] > Director->Rules()->State.Time) Command(EOrder::DragBoss); // says how long it takes
			else Placing = What;
			break;
		case EButton::Left: Command(EOrder::Shift, -Sideways()); break;
		case EButton::Right: Command(EOrder::Shift, Sideways()); break;
		case EButton::In: Placing = EButton::None; Command(EOrder::GetIn); break;
		case EButton::Out: Command(EOrder::GetOut); break;
		case EButton::Behind: Command(EOrder::Behind); break;
		case EButton::Hold: Command(EOrder::Hold); break;
		case EButton::Home: Command(EOrder::Home); break;
		case EButton::AllIn: Command(EOrder::Burn); break;
		case EButton::Safe: Command(EOrder::PlaySafe); break;
		case EButton::HealUp: Command(EOrder::HealUp); break;
		case EButton::Calm: Command(EOrder::Calm); break;
		case EButton::Hype: Command(EOrder::Hype); break;
		case EButton::Pull: if (!Director->Rules()->State.Over) Director->Pull(); break;
		case EButton::AllSpecials: Command(EOrder::Special); break;
		case EButton::Save:
		{
			// the other way round from what most of them do now
			int32 Saving = 0, Asked = 0;
			for (const RfUnit& U : Director->Rules()->Units)
				if (U.Role < RoleBoss && U.Alive && (Selected.IsEmpty() || Selected.Contains(U.Id))) { Asked++; Saving += U.Saves; }
			const bool bSave = Saving * 2 < Asked;
			Command(EOrder::Save, FVector(bSave ? 100 : 0, 0, 0));
			if (AFightHud* Hud = Screen()) Hud->Decided(bSave ? TEXT("Save your specials!") : TEXT("Use them as you like!"));
			break;
		}
		case EButton::Raise:
		{
			const RfUnit* On = Director->Rules()->Units.FindByPredicate([this](const RfUnit& U) { return Hovered && U.Id == Hovered && U.Role < RoleBoss && !U.Alive; });
			OrderRaise(On ? On->Id : 0);
			break;
		}
		case EButton::All: SelectRole(-1); break;
		case EButton::Tanks: SelectRole(0); break;
		case EButton::Healers: SelectRole(1); break;
		case EButton::Melee: SelectRole(2); break;
		case EButton::Ranged: SelectRole(3); break;
		case EButton::Pause: SetPause(!IsPaused()); break;
		case EButton::Lead: bPilot = Director->bLead = !Director->bLead; break;
		default: break;
	}
}

EButton ARaidCommander::Means(EButton What) const
{
	const FRules& Rules = *Director->Rules();
	switch (What)
	{
		case EButton::Gather:
			if (Card && Card->Answer == What) return What;
			if (Placing == What) return EButton::In; // the second time: at the boss
			for (const FComing& Next : Rules.Coming)
				if (const float In = Next.At - Rules.State.Time; Next.Call == ECall::Gather && In > 0 && In < 12 && Screen() && !Screen()->IsCalled(Next)) return What; // a warning, as long as there is something to warn of
			return EButton::Stack;
		case EButton::Drag: return Placing == What ? EButton::Turn : What;
		case EButton::Calm:
		{
			float Stress = 0;
			int32 Asked = 0;
			for (const RfUnit& U : Rules.Units) if (U.Role < RoleBoss && U.Alive && (Selected.IsEmpty() || Selected.Contains(U.Id))) { Stress += U.Stress; Asked++; }
			return Stress > 0.3f * Asked ? What : EButton::Hype;
		}
		default: return What;
	}
}

bool ARaidCommander::IsMute() const
{
	if (!Director->Rules()->IsSilent()) return false;
	if (AFightHud* Hud = Screen()) Hud->Muted();
	return true;
}

void ARaidCommander::MakeCall(ECall Kind)
{
	if (Director->Call(Kind)) if (AFightHud* Hud = Screen()) Hud->Called(Kind);
}

FVector ARaidCommander::Sideways() const { return GetPawn() ? FRotationMatrix(FRotator(0, GetPawn()->GetActorRotation().Yaw, 0)).GetScaledAxis(EAxis::Y) * 100 : FVector(100, 0, 0); }

void ARaidCommander::Command(EOrder Kind, const FVector& Point)
{
	const FRules& Rules = *Director->Rules();
	const float Wait = Rules.OrderAt[(int32)Kind] - Rules.State.Time;
	AFightHud* Hud = Screen();
	if (Wait > 0) { if (Hud) Hud->Hint(FString::Printf(TEXT("Not for another %.0f seconds"), FMath::CeilToFloat(Wait))); return; }
	const bool bTank = Kind == EOrder::TurnBoss || Kind == EOrder::DragBoss; // for whoever holds him, no matter who is selected
	Director->Order(Kind, bTank ? TArray<int32>() : Selected, Point);
	if (Kind == EOrder::DragBoss) Spots.Add({ Point, 0, FLinearColor(1, 0.12f, 0.05f) });
	if (Hud) Hud->Commanded(Kind);
}

void ARaidCommander::OrderInterrupt()
{
	const FRules& Rules = *Director->Rules();
	if (Selected.IsEmpty()) { Director->Order(EOrder::Interrupt, {}); return; }
	const RfUnit* Who = nullptr;
	for (const RfUnit& U : Rules.Units)
		if (U.Role < RoleBoss && U.Role != RoleHealer && Selected.Contains(U.Id) && (!Who || (Who->InterruptAt > Rules.State.Time && U.InterruptAt < Who->InterruptAt))) Who = &U;
	Director->Order(EOrder::Interrupt, { Who ? Who->Id : Selected[0] });
}

void ARaidCommander::OrderTaunt()
{
	// of the tanks in question, the one the boss is not looking at
	const FRules& Rules = *Director->Rules();
	const RfUnit* Boss = Rules.Units.FindByPredicate([](const RfUnit& U) { return U.Role == RoleBoss; });
	const RfUnit* Who = nullptr;
	float Least = 2;
	for (const RfUnit& U : Rules.Units)
	{
		if (!Boss || U.Role != RoleTank || !U.Alive || (Selected.Num() && !Selected.Contains(U.Id))) continue;
		const FVector2f Way = FVector2f(U.X - Boss->X, U.Y - Boss->Y).GetSafeNormal();
		if (const float Looks = Way.X * Boss->FaceX + Way.Y * Boss->FaceY; Looks < Least) { Least = Looks; Who = &U; }
	}
	if (Who) Director->Order(EOrder::Taunt, { Who->Id });
	else if (Selected.Num()) Director->Order(EOrder::Taunt, { Selected[0] }); // and they will say what they think of that
}

void ARaidCommander::OrderDispel()
{
	// the raider under the mouse or the only one selected, if there is something to take off. Otherwise the healer decides
	const FRules& Rules = *Director->Rules();
	auto Suffers = [&](int32 Id) { return Id && Rules.Auras.ContainsByPredicate([Id](const RfAura& A) { return A.Unit == Id && A.Cleansable; }); };
	Director->Order(EOrder::Dispel, {}, FVector::ZeroVector, Suffers(Hovered) ? Hovered : Selected.Num() == 1 && Suffers(Selected[0]) ? Selected[0] : 0);
}

void ARaidCommander::OrderSpecial(int32 Index)
{
	const FRules& Rules = *Director->Rules();
	if (!Rules.Units.IsValidIndex(Index) || !Rules.Units[Index].Alive || IsMute()) return;
	const RfUnit& Who = Rules.Units[Index];
	AFightHud* Hud = Screen();
	const float Wait = Who.SpecialAt - Rules.State.Time;
	if (Wait > 8) { if (Hud) Hud->Hint(FString::Printf(TEXT("%ls needs %.0f more seconds"), *FRules::Text(Who.Name), Wait)); return; }
	// somebody else selected: it is meant for them
	const int32 On = Selected.Num() == 1 && Selected[0] != Who.Id ? Selected[0] : 0;
	Director->Order(EOrder::Special, { Who.Id }, FVector::ZeroVector, On);
	if (Hud) Hud->Decided(FRules::Text(Who.Name) + TEXT(", ") + FRules::Text(Who.Special) + (On ? TEXT(" on ") + FRules::Text(Rules.Units.FindByPredicate([On](const RfUnit& U) { return U.Id == On; })->Name) : FString()) + TEXT("!"));
}

void ARaidCommander::OrderRaise(int32 Id)
{
	if (IsMute()) return;
	const FRules& Rules = *Director->Rules();
	AFightHud* Hud = Screen();
	const RfUnit* Fallen = nullptr;
	for (const RfUnit& U : Rules.Units)
		if (U.Role < RoleBoss && !U.Alive && (Id ? U.Id == Id : !Fallen || U.Role < Fallen->Role)) Fallen = &U;
	if (!Fallen) { if (Hud) Hud->Hint(TEXT("Nobody needs to be raised")); return; }
	if (Rules.State.Raises <= 0) { if (Hud) Hud->Hint(FString::Printf(TEXT("No raise left for another %.0f seconds"), Rules.State.RaiseAt - Rules.State.Time)); return; }
	Director->Order(EOrder::Raise, Selected, FVector::ZeroVector, Fallen->Id);
	if (Hud) Hud->Decided(TEXT("Get ") + FRules::Text(Fallen->Name) + TEXT(" up!"));
}

const RfUnit* ARaidCommander::RaiderUnder() const { return Director->Rules()->Units.FindByPredicate([this](const RfUnit& U) { return Hovered && U.Id == Hovered && U.Role < RoleBoss && U.Alive; }); }

void ARaidCommander::Place()
{
	const EButton What = Placing;
	const RfUnit* Raider = What == EButton::Gather ? RaiderUnder() : nullptr;
	if (!Raider && Screen() && Screen()->Under(Mouse) != EButton::None) return; // a frame that is of no use here
	Placing = EButton::None;
	if (IsMute()) return;
	if (What == EButton::Drag) { Command(EOrder::DragBoss, Ground(Mouse)); return; }
	const AFighter* On = Raider ? Director->Find(Raider->Id) : nullptr;
	const FVector Where = On ? On->GetActorLocation() : Ground(Mouse);
	Director->Order(EOrder::Stack, Selected, Where, On ? Raider->Id : 0);
	Spots.Add({ Where, 0, FLinearColor(0.3f, 0.8f, 1) });
}

void ARaidCommander::SendThem()
{
	const RfUnit* On = Director->Rules()->Units.FindByPredicate([this](const RfUnit& U) { return Hovered && U.Id == Hovered; });
	if (On && On->Role >= RoleBoss)
	{
		Target = On->Id;
		if (IsMute()) return;
		Director->Order(EOrder::Focus, Selected, FVector::ZeroVector, On->Id);
		if (const AFighter* Enemy = Director->Find(On->Id)) Spots.Add({ Enemy->GetActorLocation(), 0, FLinearColor(1, 0.12f, 0.05f) });
		return;
	}
	if (Selected.IsEmpty()) { if (AFightHud* Hud = Screen()) Hud->Hint(TEXT("Select somebody first")); return; }
	if (IsMute()) return;
	const FVector Where = Ground(Mouse);
	Director->Order(EOrder::Move, Selected, Where);
	Spots.Add({ Where, 0, FLinearColor(0.25f, 1, 0.35f) });
}

// ---- selecting ----

void ARaidCommander::Select(int32 Id, bool bAdd)
{
	const RfUnit* Who = Director->Rules()->Units.FindByPredicate([Id](const RfUnit& U) { return Id && U.Id == Id; });
	if (Who && Who->Role >= RoleBoss) { Target = Who->Alive ? Id : 0; return; }
	if (!bAdd) Selected.Reset();
	if (!Who || !Who->Alive) return;
	if (Selected.Contains(Id)) Selected.Remove(Id); else Selected.Add(Id);
}

void ARaidCommander::SelectRole(int32 Which)
{
	Selected.Reset();
	for (const RfUnit& U : Director->Rules()->Units) if (U.Role < RoleBoss && U.Alive && (Which < 0 || U.Role == Which)) Selected.Add(U.Id);
}

void ARaidCommander::SelectBox(bool bAdd)
{
	if (!bAdd) Selected.Reset();
	const FBox2D Box(FVector2D::Min(BoxStart, Mouse), FVector2D::Max(BoxStart, Mouse));
	for (const RfUnit& U : Director->Rules()->Units)
	{
		const AFighter* Who = U.Role < RoleBoss && U.Alive ? Director->Find(U.Id) : nullptr;
		if (FVector2D At; Who && ProjectWorldLocationToScreen(Who->Chest(), At) && Box.IsInside(At)) Selected.AddUnique(U.Id);
	}
}

int32 ARaidCommander::UnitAt(const FVector2D& Pixel, bool bFoes) const
{
	// Distance to the line from feet to head on the screen. Raiders win against the big boss behind them.
	int32 Best = 0;
	double Nearest = 1;
	for (const RfUnit& U : Director->Rules()->Units)
	{
		const AFighter* Who = U.Alive && (!bFoes || U.Role > RoleBoss) ? Director->Find(U.Id) : nullptr;
		FVector2D Feet, Head;
		if (!Who || !ProjectWorldLocationToScreen(Who->GetActorLocation(), Feet) || !ProjectWorldLocationToScreen(Who->GetActorLocation() + FVector(0, 0, Who->Height()), Head)) continue;
		const double Tall = FMath::Max(20.0, FVector2D::Distance(Feet, Head));
		// small helpers are hard to hit, so around them there is more room than there is of them
		const double Room = U.Role > RoleBoss ? FMath::Max(Tall * 0.55, 48.0) : Tall * 0.32;
		const double Away = FVector2D::Distance(FMath::ClosestPointOnSegment2D(Pixel, Feet, Head), Pixel) / Room * (U.Role < RoleBoss ? 0.6 : 1);
		if (Away < Nearest) { Nearest = Away; Best = U.Id; }
	}
	return Best;
}

FVector ARaidCommander::Ground(const FVector2D& Pixel) const
{
	FVector From, Way;
	if (!DeprojectScreenPositionToWorld(Pixel.X, Pixel.Y, From, Way) || Way.Z > -0.01) return FVector(0, 800, 0);
	return FVector(FVector2D(From - Way * (From.Z / Way.Z)), 0);
}

// ---- rings on the ground ----

void ARaidCommander::ShowMark(const FVector& Where, float Size, const FLinearColor& Colour, float Strength)
{
	if (!MarkPaint) return;
	if (!Marks.IsValidIndex(MarksUsed))
	{
		FGroundMark& Mark = Marks.AddDefaulted_GetRef();
		Mark.Decal = GetWorld()->SpawnActor<ADecalActor>();
		Mark.Paint = UMaterialInstanceDynamic::Create(MarkPaint, this);
		Mark.Decal->GetDecal()->SetDecalMaterial(Mark.Paint);
		Mark.Decal->GetDecal()->DecalSize = FVector(60, 100, 100);
		Mark.Decal->GetDecal()->SetSortOrder(5);
	}
	FGroundMark& Mark = Marks[MarksUsed++];
	Mark.Decal->SetActorHiddenInGame(false);
	Mark.Decal->SetActorLocationAndRotation(FVector(Where.X, Where.Y, 0), FRotator(-90, 0, 0));
	Mark.Decal->SetActorScale3D(FVector(1, Size / 100, Size / 100));
	Mark.Paint->SetVectorParameterValue(TEXT("Colour"), Colour);
	Mark.Paint->SetScalarParameterValue(TEXT("Strength"), Strength);
}

void ARaidCommander::ShowMarks(float Seconds)
{
	MarksUsed = 0;
	for (const RfUnit& U : Director->Rules()->Units)
	{
		const bool bSelected = Selected.Contains(U.Id) || (Target && U.Id == Target && U.Alive), bHovered = U.Id == Hovered && U.Alive;
		if (!bSelected && !bHovered) continue;
		const FLinearColor Colour = U.Role >= RoleBoss ? FLinearColor(1, 0.1f, 0.04f) : FMath::Lerp(AFightHud::ClassColour(FRules::Text(U.Kind)), FLinearColor::White, 0.15f);
		if (const AFighter* Who = Director->Find(U.Id)) ShowMark(Who->GetActorLocation(), U.Role == RoleBoss ? 260 : 75, Colour, bSelected ? 1 : 0.45f);
	}
	if (Placing != EButton::None)
	{
		const RfUnit* Raider = Placing == EButton::Gather ? RaiderUnder() : nullptr;
		const AFighter* On = Raider ? Director->Find(Raider->Id) : nullptr;
		ShowMark(On ? On->GetActorLocation() : Ground(Mouse), 230 + 14 * FMath::Sin(GetWorld()->GetRealTimeSeconds() * 6), Placing == EButton::Gather ? FLinearColor(0.3f, 0.8f, 1) : FLinearColor(1, 0.12f, 0.05f), 1.4f);
	}
	for (int32 i = Spots.Num() - 1; i >= 0; i--)
	{
		FSpot& Spot = Spots[i];
		Spot.Age += Seconds;
		if (Spot.Age > 0.9f) { Spots.RemoveAt(i); continue; }
		ShowMark(Spot.Where, FMath::Lerp(150.f, 45.f, FMath::Min(1.f, Spot.Age * 2.5f)), Spot.Colour, 1.5f * (1 - Spot.Age / 0.9f));
	}
	for (int32 i = MarksUsed; i < Marks.Num(); i++) Marks[i].Decal->SetActorHiddenInGame(true);
}
