#include "FightKeys.h"

#include "Misc/ConfigCacheIni.h"
#include "RaidCommander.h"

namespace
{
	const TCHAR* KeyPart = TEXT("RaidFight.Keys");
	const TCHAR* PlacePart = TEXT("RaidFight.Places");
	const TCHAR* ScreenPart = TEXT("RaidFight.Screen");
	const struct { const TCHAR* Id; const TCHAR* Name; } Parts[] = {
		{ TEXT("Boss"), TEXT("Boss") }, { TEXT("Shout"), TEXT("Shouts") }, { TEXT("Pull"), TEXT("Pull") }, { TEXT("Raid"), TEXT("Raid") }, { TEXT("Target"), TEXT("Targets") }, { TEXT("Coming"), TEXT("Coming up") },
		{ TEXT("Lust"), TEXT("Bloodlust") }, { TEXT("Specials"), TEXT("Cooldowns") }, { TEXT("Meter"), TEXT("Meter") }, { TEXT("Calls"), TEXT("Calls") }, { TEXT("Orders"), TEXT("Orders") }, { TEXT("Mood"), TEXT("Mood and rage") },
		{ TEXT("Moves"), TEXT("Moves") }, { TEXT("Decision"), TEXT("Decisions") }, { TEXT("News"), TEXT("News") }, { TEXT("Menu"), TEXT("Menu") },
	};
	static_assert(UE_ARRAY_COUNT(Parts) == (int32)EPart::Count);
}

FFightPlaces& FFightPlaces::Get()
{
	static FFightPlaces The;
	static bool bLoaded = false;
	if (bLoaded) return The;
	bLoaded = true;
	The.Reset();
	for (int32 i = 0; i < (int32)EPart::Count; i++)
		if (FString Kept, X, Y; GConfig->GetString(ScreenPart, Parts[i].Id, Kept, GGameUserSettingsIni) && Kept.Split(TEXT("/"), &X, &Y)) The.By[i] = FVector2D(FCString::Atof(*X), FCString::Atof(*Y));
	return The;
}

const TCHAR* FFightPlaces::Name(EPart Part) { return Parts[(int32)Part].Name; }
void FFightPlaces::Reset() { for (FVector2D& One : By) One = FVector2D::ZeroVector; }

void FFightPlaces::Save() const
{
	for (int32 i = 0; i < (int32)EPart::Count; i++) GConfig->SetString(ScreenPart, Parts[i].Id, *FString::Printf(TEXT("%.0f/%.0f"), By[i].X, By[i].Y), GGameUserSettingsIni);
	GConfig->Flush(false, GGameUserSettingsIni);
}

FFightKeys& FFightKeys::Get()
{
	static FFightKeys The;
	if (The.Binds.Num()) return The;
	const struct { EButton What; const TCHAR* Id; const TCHAR* Name; FKey Usual; } Known[] = {
		{ EButton::Dodge, TEXT("Dodge"), TEXT("Dodge"), EKeys::One }, { EButton::Brace, TEXT("Brace"), TEXT("Brace"), EKeys::Two }, { EButton::Kick, TEXT("Kick"), TEXT("Kick"), EKeys::Three },
		{ EButton::Adds, TEXT("Adds"), TEXT("Adds"), EKeys::Four }, { EButton::Gather, TEXT("Gather"), TEXT("Gather"), EKeys::Five },
		{ EButton::Interrupt, TEXT("Interrupt"), TEXT("Interrupt"), EKeys::Q }, { EButton::Defensive, TEXT("Defensive"), TEXT("Defensive"), EKeys::W }, { EButton::Dispel, TEXT("Dispel"), TEXT("Dispel"), EKeys::E }, { EButton::Focus, TEXT("Focus"), TEXT("Focus target"), EKeys::F },
		{ EButton::Taunt, TEXT("Taunt"), TEXT("Taunt"), EKeys::R }, { EButton::Spread, TEXT("Spread"), TEXT("Spread"), EKeys::A }, { EButton::Stack, TEXT("Stack"), TEXT("Stack"), EKeys::S },
		{ EButton::Bloodlust, TEXT("Bloodlust"), TEXT("Bloodlust"), EKeys::Z },
		{ EButton::AllIn, TEXT("AllIn"), TEXT("All in"), EKeys::Six }, { EButton::Safe, TEXT("Safe"), TEXT("Play safe"), EKeys::Seven }, { EButton::HealUp, TEXT("HealUp"), TEXT("Heal up"), EKeys::Eight },
		{ EButton::Calm, TEXT("Calm"), TEXT("Calm down"), EKeys::Nine }, { EButton::Hype, TEXT("Hype"), TEXT("Hype"), EKeys::Zero },
		{ EButton::RageDown, TEXT("RageDown"), TEXT("Less rage"), EKeys::Hyphen }, { EButton::RageUp, TEXT("RageUp"), TEXT("More rage"), EKeys::Equals },
		{ EButton::Left, TEXT("Left"), TEXT("Go left"), EKeys::X }, { EButton::Right, TEXT("Right"), TEXT("Go right"), EKeys::C }, { EButton::In, TEXT("In"), TEXT("Get in"), EKeys::V },
		{ EButton::Out, TEXT("Out"), TEXT("Get out"), EKeys::B }, { EButton::Behind, TEXT("Behind"), TEXT("Behind"), EKeys::D }, { EButton::Turn, TEXT("Turn"), TEXT("Turn boss"), EKeys::T },
		{ EButton::Drag, TEXT("Drag"), TEXT("Drag boss"), EKeys::M }, { EButton::Hold, TEXT("Hold"), TEXT("Hold"), EKeys::G }, { EButton::Home, TEXT("Home"), TEXT("Your spots"), EKeys::H },
		{ EButton::AllSpecials, TEXT("AllSpecials"), TEXT("All cooldowns now"), EKeys::J }, { EButton::Save, TEXT("Save"), TEXT("Save cooldowns"), EKeys::K }, { EButton::Raise, TEXT("Raise"), TEXT("Raise"), EKeys::U },
		{ EButton::All, TEXT("All"), TEXT("Select all"), EKeys::F1 }, { EButton::Tanks, TEXT("Tanks"), TEXT("Select tanks"), EKeys::F2 }, { EButton::Healers, TEXT("Healers"), TEXT("Select healers"), EKeys::F3 },
		{ EButton::Melee, TEXT("Melee"), TEXT("Select melee"), EKeys::F4 }, { EButton::Ranged, TEXT("Ranged"), TEXT("Select ranged"), EKeys::F5 },
		{ EButton::Pull, TEXT("Pull"), TEXT("Pull"), EKeys::Enter }, { EButton::Pause, TEXT("Pause"), TEXT("Pause"), EKeys::SpaceBar }, { EButton::Lead, TEXT("Lead"), TEXT("Autopilot"), EKeys::L },
	};
	for (const auto& One : Known)
	{
		FString Kept;
		FKey Now = One.Usual;
		if (GConfig->GetString(KeyPart, One.Id, Kept, GGameUserSettingsIni) && FKey(*Kept).IsValid()) Now = FKey(*Kept);
		The.Binds.Add({ One.What, One.Id, One.Name, One.Usual, Now });
	}
	// a list somebody has touched by hand may miss one or have it twice. Then everything is back where it was
	TSet<int32> Seen;
	bool bWhole = true;
	for (const FBind& Place : The.Binds)
	{
		if (!CanMove(Place.What)) continue;
		FString Kept = Place.Id;
		GConfig->GetString(PlacePart, Place.Id, Kept, GGameUserSettingsIni);
		const FBind* Who = The.Binds.FindByPredicate([&](const FBind& B) { return Kept == B.Id; });
		if (!Who || !CanMove(Who->What) || Seen.Contains((int32)Who->What)) { bWhole = false; break; }
		Seen.Add((int32)Who->What);
		The.Moved.Add((int32)Place.What, (int32)Who->What);
	}
	if (!bWhole) The.Moved.Reset();
	return The;
}

FFightKeys::FBind* FFightKeys::Find(EButton What) { return Binds.FindByPredicate([What](const FBind& B) { return B.What == What; }); }

FKey FFightKeys::Of(EButton What) const
{
	const FBind* Bind = Binds.FindByPredicate([What](const FBind& B) { return B.What == What; });
	return Bind ? Bind->Now : FKey();
}

FString FFightKeys::Label(EButton What) const
{
	const FKey Key = Of(What);
	if (!Key.IsValid()) return FString();
	if (What == EButton::RageUp && Key == EKeys::Equals) return TEXT("+"); // see ARaidCommander::Typed
	static const TPair<FKey, const TCHAR*> Short[] = {
		{ EKeys::Zero, TEXT("0") }, { EKeys::One, TEXT("1") }, { EKeys::Two, TEXT("2") }, { EKeys::Three, TEXT("3") }, { EKeys::Four, TEXT("4") }, { EKeys::Five, TEXT("5") }, { EKeys::Six, TEXT("6") }, { EKeys::Seven, TEXT("7") },
		{ EKeys::Eight, TEXT("8") }, { EKeys::Nine, TEXT("9") }, { EKeys::Hyphen, TEXT("-") }, { EKeys::Equals, TEXT("=") }, { EKeys::SpaceBar, TEXT("Space") }, { EKeys::BackSpace, TEXT("Back") }, { EKeys::CapsLock, TEXT("Caps") },
		{ EKeys::Comma, TEXT(",") }, { EKeys::Period, TEXT(".") }, { EKeys::Slash, TEXT("/") }, { EKeys::Semicolon, TEXT(";") }, { EKeys::Apostrophe, TEXT("'") }, { EKeys::LeftBracket, TEXT("[") }, { EKeys::RightBracket, TEXT("]") },
		{ EKeys::Backslash, TEXT("\\") }, { EKeys::Tilde, TEXT("~") }, { EKeys::Add, TEXT("Num +") }, { EKeys::Subtract, TEXT("Num -") }, { EKeys::ThumbMouseButton, TEXT("M4") }, { EKeys::ThumbMouseButton2, TEXT("M5") },
	};
	for (const auto& One : Short) if (One.Key == Key) return One.Value;
	return Key.GetDisplayName(false).ToString();
}

bool FFightKeys::Set(EButton What, const FKey& Key)
{
	static const FKey Taken[] = { EKeys::Escape, EKeys::O, EKeys::LeftMouseButton, EKeys::RightMouseButton, EKeys::MiddleMouseButton, EKeys::LeftShift, EKeys::RightShift, EKeys::LeftControl, EKeys::RightControl, EKeys::LeftAlt, EKeys::RightAlt, EKeys::LeftCommand, EKeys::RightCommand };
	FBind* Bind = Find(What);
	if (!Bind || !Key.IsValid() || !Key.IsDigital() || Key.IsGamepadKey() || Key == EKeys::AnyKey || Key == EKeys::MouseScrollUp || Key == EKeys::MouseScrollDown) return false;
	for (const FKey& One : Taken) if (One == Key) return false;
	if (FBind* Other = Binds.FindByPredicate([&](const FBind& B) { return B.Now == Key; })) Other->Now = Bind->Now;
	Bind->Now = Key;
	Save();
	return true;
}

EButton FFightKeys::At(EButton Place) const
{
	const int32* Who = Moved.Find((int32)Place);
	return Who ? (EButton)*Who : Place;
}

bool FFightKeys::CanMove(EButton What) { return (What >= EButton::Dodge && What <= EButton::Gather) || (What >= EButton::Interrupt && What <= EButton::Dispel) || (What >= EButton::Turn && What <= EButton::Hype); }

void FFightKeys::Swap(EButton One, EButton Other)
{
	if (One == Other || !CanMove(One) || !CanMove(Other)) return;
	EButton First = One, Second = Other;
	for (const FBind& Place : Binds) { if (At(Place.What) == One) First = Place.What; if (At(Place.What) == Other) Second = Place.What; }
	Moved.Add((int32)First, (int32)Other);
	Moved.Add((int32)Second, (int32)One);
	::Swap(Find(One)->Now, Find(Other)->Now);
	Save();
}

void FFightKeys::Reset()
{
	for (FBind& Bind : Binds) Bind.Now = Bind.Usual;
	Moved.Reset();
	Save();
}

void FFightKeys::Save() const
{
	for (const FBind& Bind : Binds)
	{
		GConfig->SetString(KeyPart, Bind.Id, *Bind.Now.ToString(), GGameUserSettingsIni);
		if (!CanMove(Bind.What)) continue;
		const EButton Who = At(Bind.What);
		GConfig->SetString(PlacePart, Bind.Id, Binds.FindByPredicate([Who](const FBind& B) { return B.What == Who; })->Id, GGameUserSettingsIni);
	}
	GConfig->Flush(false, GGameUserSettingsIni);
}
