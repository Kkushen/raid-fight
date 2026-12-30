#include "FightKeys.h"

#include "Misc/ConfigCacheIni.h"
#include "RaidCommander.h"

namespace
{
	const TCHAR* KeyPart = TEXT("RaidFight.Keys");
	const TCHAR* PlacePart = TEXT("RaidFight.CompactPlaces");
	const TCHAR* ScreenPart = TEXT("RaidFight.Layout"); // distances from where things belong, so it gets another name when that changes
	const struct { const TCHAR* Id; const TCHAR* Name; } Parts[] = {
		{ TEXT("Boss"), TEXT("Boss") }, { TEXT("Shout"), TEXT("Shouts") }, { TEXT("Pull"), TEXT("Pull") }, { TEXT("Raid"), TEXT("Raid") }, { TEXT("Target"), TEXT("Targets") }, { TEXT("Coming"), TEXT("Coming up") },
		{ TEXT("Lust"), TEXT("War drums") }, { TEXT("Specials"), TEXT("Cooldowns") }, { TEXT("Meter"), TEXT("Meter") }, { TEXT("Calls"), TEXT("Calls and rage") }, { TEXT("Orders"), TEXT("Orders") }, { TEXT("Mood"), TEXT("Mood") },
		{ TEXT("Moves"), TEXT("Moves") }, { TEXT("Decision"), TEXT("Decisions") }, { TEXT("News"), TEXT("News") }, { TEXT("Menu"), TEXT("Menu") },
	};
	static_assert(UE_ARRAY_COUNT(Parts) == (int32)EPart::Count);
	FString ExtraId(int32 Which) { return FString::Printf(TEXT("Main%d"), FFightKeys::Least + 1 + Which); }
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
		{ EButton::Adds, TEXT("Adds"), TEXT("Adds"), EKeys::Four }, { EButton::Gather, TEXT("Gather"), TEXT("Gather"), EKeys::E },
		{ EButton::Interrupt, TEXT("Interrupt"), TEXT("Kick, second key"), FKey() }, { EButton::Dispel, TEXT("Dispel"), TEXT("Dispel"), EKeys::Six },
		{ EButton::Taunt, TEXT("Taunt"), TEXT("Taunt"), EKeys::R }, { EButton::Spread, TEXT("Spread"), TEXT("Spread"), EKeys::Q }, { EButton::Stack, TEXT("Stack"), TEXT("Gather at a spot"), EKeys::S },
		{ EButton::Bloodlust, TEXT("Bloodlust"), TEXT("War drums"), EKeys::Z },
		{ EButton::AllIn, TEXT("AllIn"), TEXT("All in"), EKeys::Seven }, { EButton::Safe, TEXT("Safe"), TEXT("Play safe"), EKeys::Eight }, { EButton::HealUp, TEXT("HealUp"), TEXT("Heal up"), EKeys::Five },
		{ EButton::Hype, TEXT("Hype"), TEXT("Hype"), FKey() },
		{ EButton::Left, TEXT("Left"), TEXT("Go left"), EKeys::X }, { EButton::Right, TEXT("Right"), TEXT("Go right"), EKeys::C }, { EButton::In, TEXT("In"), TEXT("Gather at the boss"), EKeys::V },
		{ EButton::Out, TEXT("Out"), TEXT("Get out"), EKeys::B }, { EButton::Behind, TEXT("Behind"), TEXT("Behind"), EKeys::D }, { EButton::Turn, TEXT("Turn"), TEXT("Turn boss"), EKeys::T },
		{ EButton::Drag, TEXT("Drag"), TEXT("Move boss"), EKeys::M }, { EButton::Hold, TEXT("Hold"), TEXT("Hold"), EKeys::G }, { EButton::Home, TEXT("Home"), TEXT("Your spots"), EKeys::H },
		{ EButton::AllSpecials, TEXT("AllSpecials"), TEXT("All cooldowns now"), EKeys::J }, { EButton::Save, TEXT("Save"), TEXT("Save cooldowns"), EKeys::K }, { EButton::Raise, TEXT("Raise"), TEXT("Raise"), EKeys::U },
		{ EButton::All, TEXT("All"), TEXT("Select all"), EKeys::F1 }, { EButton::Tanks, TEXT("Tanks"), TEXT("Select tanks"), EKeys::F2 }, { EButton::Healers, TEXT("Healers"), TEXT("Select healers"), EKeys::F3 },
		{ EButton::Melee, TEXT("Melee"), TEXT("Select melee"), EKeys::F4 }, { EButton::Ranged, TEXT("Ranged"), TEXT("Select ranged"), EKeys::F5 },
		{ EButton::Pull, TEXT("Pull"), TEXT("Pull"), EKeys::Enter }, { EButton::Pause, TEXT("Pause"), TEXT("Pause"), EKeys::SpaceBar }, { EButton::Lead, TEXT("Lead"), TEXT("Autopilot"), EKeys::L },
	};
	for (const auto& One : Known)
	{
		FString Kept;
		FKey Now = One.Usual;
		if (GConfig->GetString(KeyPart, One.Id, Kept, GGameUserSettingsIni) && (Kept == TEXT("None") || FKey(*Kept).IsValid())) Now = FKey(*Kept);
		The.Binds.Add({ One.What, One.Id, One.Name, One.Usual, Now });
	}
	// Older profiles kept the original shortcuts even after moving to the compact bar.
	const bool bOldKeys = The.Of(EButton::Gather) == EKeys::Five && The.Of(EButton::Spread) == EKeys::A && The.Of(EButton::HealUp) == EKeys::Eight;
	if (bOldKeys)
	{
		for (FBind& Bind : The.Binds)
		{
			if (Bind.What == EButton::Gather || Bind.What == EButton::Spread || Bind.What == EButton::HealUp
				|| (Bind.What == EButton::AllIn && Bind.Now == EKeys::Six)
				|| (Bind.What == EButton::Safe && Bind.Now == EKeys::Seven))
				Bind.Now = Bind.Usual;
		}
	}
	// Prefer a command on its own key when a newly added shortcut collides.
	TSet<FKey> Used;
	for (const FBind& Bind : The.Binds) if (Bind.Now == Bind.Usual && Bind.Now.IsValid()) Used.Add(Bind.Now);
	bool bChanged = bOldKeys;
	for (FBind& Bind : The.Binds)
	{
		if (!Bind.Now.IsValid() || Bind.Now == Bind.Usual) continue;
		if (Used.Contains(Bind.Now))
		{
			Bind.Now = Used.Contains(Bind.Usual) ? FKey() : Bind.Usual;
			bChanged = true;
		}
		if (Bind.Now.IsValid()) Used.Add(Bind.Now);
	}
	if (!GConfig->GetInt(PlacePart, TEXT("Main"), The.Long, GGameUserSettingsIni))
	{
		// Migrate the original Q/E pair once while retaining other bindings.
		if (The.Of(EButton::Gather) == EKeys::Q && The.Of(EButton::Spread) == EKeys::E)
		{
			The.Find(EButton::Gather)->Now = EKeys::E;
			The.Find(EButton::Spread)->Now = EKeys::Q;
		}
		The.DefaultBar();
		The.Save();
		return The;
	}
	The.Long = FMath::Clamp(The.Long, Least, Most);
	// a list from an older version, or one somebody has touched by hand, may miss one or have it twice
	TSet<int32> Seen;
	auto Fill = [&](EButton Place, const TCHAR* Id, EButton Usual)
	{
		FString Kept;
		EButton Who = Usual;
		if (GConfig->GetString(PlacePart, Id, Kept, GGameUserSettingsIni))
		{
			const FBind* Named = The.Binds.FindByPredicate([&](const FBind& B) { return Kept == B.Id; });
			Who = Named && CanMove(Named->What) ? Named->What : EButton::None;
		}
		if (Seen.Contains((int32)Who)) Who = EButton::None;
		if (Who != EButton::None) Seen.Add((int32)Who);
		The.Standing.Add((int32)Place, (int32)Who);
	};
	for (int32 i = 0; i < The.Long - Least; i++) Fill((EButton)((int32)EButton::Extra + i), *ExtraId(i), EButton::None);
	for (const FBind& Place : The.Binds) if (CanMove(Place.What)) Fill(Place.What, Place.Id, Place.What);
	for (const FBind& One : The.Binds) if (CanMove(One.What) && !Seen.Contains((int32)One.What)) The.SendHome(One.What);
	if (bChanged) The.Save();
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
	const int32* Who = Standing.Find((int32)Place);
	return Who ? (EButton)*Who : EButton::None;
}

EButton FFightKeys::ButtonFor(EButton What)
{
	switch (What)
	{
		case EButton::Interrupt: return EButton::Kick;                      // a warning before the cast, an order during it
		case EButton::Stack: case EButton::In: return EButton::Gather;      // a warning, then where to: a spot, a raider or the boss
		case EButton::Turn: return EButton::Drag;                           // to a spot, or on the spot
		case EButton::Hype: return EButton::Calm;                           // whatever they need more
		default: return What;
	}
}

bool FFightKeys::IsExtra(EButton What) { return What >= EButton::Extra && What <= EButton::LastExtra; }
bool FFightKeys::CanMove(EButton What)
{
	if (What == EButton::Defensive || What == EButton::Focus || What == EButton::Calm) return false;
	return ((What >= EButton::Dodge && What <= EButton::Gather) || (What >= EButton::Interrupt && What <= EButton::Dispel) || (What >= EButton::Turn && What <= EButton::Hype)) && ButtonFor(What) == What;
}

EButton FFightKeys::PlaceOf(EButton What) const
{
	for (int32 i = 0; i < Most - Least; i++) if (const EButton Place = (EButton)((int32)EButton::Extra + i); At(Place) == What) return Place;
	for (const FBind& Place : Binds) if (CanMove(Place.What) && At(Place.What) == What) return Place.What;
	return EButton::None;
}

void FFightKeys::SendHome(EButton What)
{
	EButton To = What;
	if (At(To) != EButton::None)
	{
		const FBind* Free = Binds.FindByPredicate([this](const FBind& B) { return CanMove(B.What) && At(B.What) == EButton::None; });
		if (!Free) return;
		To = Free->What;
	}
	Standing.Add((int32)To, (int32)What);
}

void FFightKeys::Drop(EButton What, EButton On)
{
	const EButton From = PlaceOf(What);
	if (What == On || From == EButton::None) return;
	if (CanMove(On))
	{
		Standing.Add((int32)PlaceOf(On), (int32)What);
		Standing.Add((int32)From, (int32)On);
		::Swap(Find(What)->Now, Find(On)->Now);
	}
	else if (IsExtra(On) && At(On) == EButton::None)
	{
		Standing.Add((int32)On, (int32)What);
		Standing.Add((int32)From, (int32)EButton::None);
	}
	else if (From != What && At(What) == EButton::None)
	{
		Standing.Add((int32)From, (int32)EButton::None);
		Standing.Add((int32)What, (int32)What);
	}
	else return;
	Save();
}

void FFightKeys::SetMain(int32 Count)
{
	static const FKey Numbers[] = { EKeys::Six, EKeys::Seven, EKeys::Eight };
	Count = FMath::Clamp(Count, Least, Most);
	for (; Long > Count; Long--)
	{
		const EButton Last = (EButton)((int32)EButton::Extra + Long - Least - 1), Who = At(Last);
		Standing.Remove((int32)Last);
		if (Who != EButton::None) SendHome(Who);
	}
	for (; Long < Count; Long++)
	{
		const EButton Next = (EButton)((int32)EButton::Extra + Long - Least);
		Standing.Add((int32)Next, (int32)EButton::None);
		const FBind* Fits = Binds.FindByPredicate([&](const FBind& B) { return CanMove(B.What) && B.Now == Numbers[Long - Least]; });
		const EButton From = Fits ? PlaceOf(Fits->What) : EButton::None;
		if (From == EButton::None || From <= EButton::Gather || From == EButton::HealUp || From == EButton::Spread || IsExtra(From)) continue; // it stands on the main bar already
		Standing.Add((int32)Next, (int32)Fits->What);
		Standing.Add((int32)From, (int32)EButton::None);
	}
	Save();
}

void FFightKeys::Reset()
{
	for (FBind& Bind : Binds) Bind.Now = Bind.Usual;
	DefaultBar();
	Save();
}

void FFightKeys::DefaultBar()
{
	Standing.Reset();
	Long = Least;
	for (FBind& Bind : Binds)
	{
		if (CanMove(Bind.What)) Standing.Add((int32)Bind.What, (int32)Bind.What);
	}
}

void FFightKeys::Save() const
{
	auto Keep = [this](EButton Place, const TCHAR* Id)
	{
		const EButton Who = At(Place);
		const FBind* Bind = Binds.FindByPredicate([Who](const FBind& B) { return B.What == Who; });
		GConfig->SetString(PlacePart, Id, Bind ? Bind->Id : TEXT("-"), GGameUserSettingsIni);
	};
	for (const FBind& Bind : Binds)
	{
		GConfig->SetString(KeyPart, Bind.Id, *Bind.Now.ToString(), GGameUserSettingsIni);
		if (CanMove(Bind.What)) Keep(Bind.What, Bind.Id);
	}
	GConfig->SetInt(PlacePart, TEXT("Main"), Long, GGameUserSettingsIni);
	for (int32 i = 0; i < Long - Least; i++) Keep((EButton)((int32)EButton::Extra + i), *ExtraId(i));
	GConfig->Flush(false, GGameUserSettingsIni);
}
