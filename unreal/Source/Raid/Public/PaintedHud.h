#pragma once

#include "CoreMinimal.h"
#include "GameFramework/HUD.h"
#include "GuildRules.h"
#include "InputCoreTypes.h"
#include "PaintedHud.generated.h"

class AFighter;
class USceneCaptureComponent2D;
struct FStreamableHandle;
class UTexture2D;
class UTextureRenderTarget2D;
struct FFighterLook;
struct FHandout;
struct RfGain;
struct RfItem;

namespace Paints
{
	// the style of the screens: dark grey, gold for what is chosen, painted pictures. See docs/interface.md. As on the web, so what a design shows is what comes out.
	inline FLinearColor Hex(const TCHAR* Colour, float Alpha = 1) { FLinearColor Is(FColor::FromHex(Colour)); Is.A = Alpha; return Is; }
	inline const FLinearColor Night = Hex(TEXT("141517")), Plate = Hex(TEXT("27282b")), White = Hex(TEXT("e9e6df")), Grey = Hex(TEXT("b0aeaa")), Hair = Hex(TEXT("ffffff"), 0.2f), Brass = Hex(TEXT("d0ad70")), Bronze = Hex(TEXT("8f7850")),
		Glint = Hex(TEXT("f2ddb0")), Better = Hex(TEXT("79c98a")), Worse = Hex(TEXT("ec7c62")), Hurt = Hex(TEXT("d8542c")), OnGold = Hex(TEXT("211d15")); // the last is for what stands on a gold button
	// in a fight: what hits or kills now, the health of whoever is against the raid, and what can be interrupted
	inline const FLinearColor Danger = Hex(TEXT("e8442a")), Foe = Hex(TEXT("b5301d")), Stops = Hex(TEXT("5aa9ff"));
	/** The colour of a class or a school as the ground of a bar, dark enough for white letters and for many beside each other. */
	inline FLinearColor Dulled(const FLinearColor& Of, float Alpha = 0.95f) { const float Grey1 = Of.GetLuminance(); return FLinearColor(FMath::Lerp(Of.R, Grey1, 0.18f) * 0.24f, FMath::Lerp(Of.G, Grey1, 0.18f) * 0.24f, FMath::Lerp(Of.B, Grey1, 0.18f) * 0.24f, Alpha); }
	/** Mana, energy, focus and rage, as RfUnit has them. */
	inline FLinearColor FuelColour(int32 Resource) { static const FLinearColor Is[] = { Grey, Stops, Hex(TEXT("e8c95a")), Hex(TEXT("e0914a")), Hex(TEXT("c9523c")) }; return Is[FMath::Clamp(Resource, 0, 4)]; }
	inline FLinearColor Faded(FLinearColor Colour, float Part) { Colour.A *= FMath::Clamp(Part, 0.f, 1.f); return Colour; }
	/** "bone_armor" as "Bone armor". */
	FString Pretty(const FString& Id);
	/** The name of a drawing as the file has it: "Twin Stab" is twin_stab. */
	inline FString Filed(const FString& Text) { return Text.ToLower().Replace(TEXT(" "), TEXT("_")).Replace(TEXT("\u2019"), TEXT("'")); }
	/** The file with the painting of a spell, or of a sign such as stat/crit. */
	inline FString PaintingFor(const FString& Name) { return TEXT("Spells/") + Filed(Name).Replace(TEXT("/"), TEXT("_")); }
	/** The corners of a drawing in unreal/Interface/symbols.txt on a field of 512, and what the thing is made of. Null if there is none. */
	const TArray<TArray<FVector2f>>* Drawing(const FString& Name, FString* Of = nullptr);
	/** How much of each pixel lies inside, for a picture of Size by Size. */
	TArray<float> Covered(const TArray<TArray<FVector2f>>& Rounds, int32 Size);
}

/** What a plate is for: a row or a card, the same when chosen, a button, the one button that matters, a page of its own, the strip on top, a small note, a place for a picture, or only the light around something chosen. */
enum class ESlab : uint8 { Dull, Chosen, Button, Main, Page, Beam, Key, Hollow, Rim };

/** What every screen of the game is drawn with. Places and sizes are for a screen 1080 lines high. */
UCLASS(Abstract, Transient)
class RAID_API APaintedHud : public AHUD
{
	GENERATED_BODY()

public:
	/** Of a class, or of a boss. */
	static FLinearColor ClassColour(const FString& Class);
	/** Green, blue, purple: how good an item is. */
	static FLinearColor QualityColour(int32 Quality);
	/** Changes the setting at this pixel, or closes the settings. False when they are to stay open. */
	bool ClickOptions(const FVector2D& Pixel);
	/** The settings wait for a key. */
	bool Listens() const { return Listening != 0; }
	void HearKey(const FKey& Key);
	/** Does what was clicked on a screen, if anything. */
	bool Click(const FVector2D& Pixel);
	/** Everything goes black in this many seconds, because another level is next. That one comes out of the black by itself. */
	void Leave(float Seconds) { Leaving = Seconds; }
	virtual void PostRender() override;
	/** The button went down, or up again: what lies there is taken along and dropped. */
	void Grab(const FVector2D& Pixel);
	void LetGo(const FVector2D& Pixel);

protected:
	/** Whether this screen can be taken apart in the settings, and what begins it. */
	virtual bool CanArrange() const { return false; }
	virtual void StartArranging() {}
	/** Whether the player can go to another of their games from here, and what shows it once it is open. */
	virtual bool CanSwitch() const { return false; }
	virtual void Switched() {}
	/** Call first in DrawHUD. A page that needs more room across than a narrow window has gets smaller as a whole. */
	void Measure(float Least = 0);
	/** Align 0 starts at X, 0.5 is centred on it, 1 ends there. */
	void Say(const FString& Text, float X, float Y, int32 Size, const FLinearColor& Colour, float Align = 0, bool bBold = true);
	float Wide(const FString& Text, int32 Size) const;
	/** The size, or a smaller one if the text would not fit into the room. */
	int32 Fit(const FString& Text, int32 Size, float Room) const;
	/** Text on as many lines as it needs. Answers where the next one would be. */
	/** The lines a text falls into, and one that is too long with dots at its end. */
	TArray<FString> Broken(const FString& Text, int32 Size, float Room) const;
	FString Cut(const FString& Text, int32 Size, float Room) const;
	float Tell(const FString& Text, float X, float Y, float Room, int32 Size, const FLinearColor& Colour, float Align = 0);

	// ---- the style ----

	/** One colour, exactly as given. */
	void Fill(float X, float Y, float W, float H, const FLinearColor& Colour);
	void Frame(float X, float Y, float W, float H, float Thick, const FLinearColor& Colour);
	/** A shape without dents, its corners clockwise. Thick draws only its edge, Glow a light around it. Its edges are smooth, so do not let it grow: it is worked out anew for every size. */
	void Shape(TConstArrayView<FVector2D> Corners, const FLinearColor& Colour, float Thick = 0, float Glow = 0);
	/** Around X and Y, and R to every corner. */
	void Diamond(float X, float Y, float R, const FLinearColor& Colour, float Thick = 0, float Glow = 0);
	/** A plate with cut corners. Rim gives its line another colour. In Slabs.cpp. */
	void Slab(float X, float Y, float W, float H, float Cut, ESlab Kind, const FLinearColor& Rim = FLinearColor::Transparent, float Strength = 1);
	/** The edge of a diamond, heavier above and below. bLit is for what is chosen. */
	void Mount(float X, float Y, float R, const FLinearColor& Line, bool bLit, float Strength = 1);
	/** Light from below in the colour of an item's quality, over its picture. */
	void Quality(float X, float Y, float W, float H, const FLinearColor& Colour, float Strength = 1);
	/** A bar made of small pieces, for how well somebody does something. */
	void Pieces(float X, float Y, float W, float Part, const FLinearColor& Colour, float H = 7, int32 Count = 20);
	/** A boss in a round frame, and the head stands out over its top. Meet them first. */
	void Medal(int32 Id, const FString& Boss, float X, float Y, float R, bool bLit);
	/** The same one large, without a frame and fading out below and on the left. */
	void Figure(int32 Id, const FString& Boss, float X, float Y, float Size);
	/** The ground behind a page, all over the screen. */
	void Wall(bool bLoot = false);
	void Swash(float X, float Y, float W, float H, const FLinearColor& Colour);
	/** Black, with a gold or coloured edge and something white inside. Classes and bosses get their Crest. */
	void Gem(float X, float Y, float R, const FString& Name, const FLinearColor& Line, bool bLit = false, float Strength = 1);
	/** Gets the picture of whoever wears this, once for every look and for as long as the game runs. Call it in every frame until everybody has one.
	    They stand in a studio of their own far below the ground, so the light is always the same. Of a boss it is more than the face, or nobody would know what it is. In Portraits.cpp. */
	void Meet(int32 Id, FName Part, const FFighterLook* Look = nullptr, bool bBoss = false);
	void Meet(int32 Id, const AFighter* Who, bool bBoss = false);
	bool HasMet(int32 Id) const { return FaceOf.Contains(Id); }
	/** A Gem with the face of whoever this is, or the symbol of their class as long as there is no picture. */
	void Face(int32 Id, const FString& Class, float X, float Y, float R, const FLinearColor& Line, bool bLit = false, float Strength = 1);
	/** The picture in a square. */
	bool Illustration(int32 Id, float X, float Y, float W, float H, float Strength, bool bDiamond = false);
	void Painting(int32 Id, const FString& Class, float X, float Y, float Size, float Strength = 1);
	/** A box without its lower right corner. */
	void Card(float X, float Y, float W, float H, float Cut, const FLinearColor& Colour, float Thick = 0);
	/** A bar or plate over a fight: a box whose lower right corner is cut. Any length is cheap, so it can grow. */
	void Slant(float X, float Y, float W, float H, const FLinearColor& Colour);
	/** A round light that fades out. */
	void VisitDot(float X, float Y);
	void Shine(float X, float Y, float R, const FLinearColor& Colour);
	/** Fades out upwards, or downwards. */
	void Fade(float X, float Y, float W, float H, const FLinearColor& Colour, bool bDown = false);
	/** Whether there is a painting of this spell or sign. */
	static bool IsPainted(const FString& Name);
	/** The painting of a spell, stat, habit, call or order in a small square around X and Y, or its drawing if there is none. */
	void Tile(const FString& Name, float X, float Y, float Size, const FLinearColor& Line, float Strength = 1, const FString& Else = FString());
	/** A drawing from unreal/Interface/symbols.txt around X and Y, else the other one. "Twin Stab" finds twin_stab. */
	void Symbol(const FString& Name, float X, float Y, float Size, const FLinearColor& Colour, const FString& Else = FString());
	/** A drawing as a thing of metal, wood or bone, lit from the upper left. For gear and classes. In Relics.cpp. */
	void Relic(const FString& Name, float X, float Y, float Size, float Strength = 1, const FString& Else = FString(), const FString& Of = FString());
	/** Glowing mist in this colour behind a thing. */
	void Mist(float X, float Y, float W, float H, const FLinearColor& Colour, float Strength = 1);
	/** A bar as if of glowing metal, always whole: cover what is missing. */
	void Molten(float X, float Y, float W, float H, const FLinearColor& Colour);
	/** An item in its mist, without a frame. */
	void Treasure(const RfItem& Item, float X, float Y, float W, float H, float Size);
	/** One talent of a tree. With more than one of Ranks it shows how many it has, and bPicked is for the one the player is about to take. */
	struct FTwig { FString Name, Text; int32 Row = 0; bool bOn = false, bOpen = true; int32 OpensAt = 0; TFunction<void()> Do; int32 Rank = 0, Ranks = 1; bool bPicked = false; FString Next; };
	/** Talents row by row from the top, with lines from each row to the next. What they say appears left of TipX. */
	void Tree(const TArray<FTwig>& Twigs, float X, float Y, float W, float H, float TipX);
	/** A painting such as "Items/brannoch_shield", cut to this shape or to a diamond in it. False if there is none. */
	static float Brush(float U, float V);
	bool Picture(const FString& File, float X, float Y, float W, float H, float Strength = 1, bool bDiamond = false, int32 Rarity = 0, const FString& SymbolName = FString());
	/** The sign of "class/ranger" or "boss/ashka": enamel in their colour, with back/ranger pressed into it, and what they stand for on top. */
	void Crest(const FString& Name, float X, float Y, float R, bool bLit = false, float Strength = 1);
	/** Capitals, for headings, buttons and big numbers. Y is where the letters begin, Size how high a line is in units. */
	void Head(const FString& Text, float X, float Y, float Size, const FLinearColor& Colour, float Align = 0, bool bWide = true);
	float HeadWide(const FString& Text, float Size, bool bWide = true) const;
	/** "Somebody, the Something" in two. */
	static void Halves(const FString& Name, FString& First, FString& Second);
	/** A thin bar, and what would come on top. Changes below zero eat into it. */
	void Thin(float X, float Y, float W, float Part, const FLinearColor& Colour, float More = 0, float H = 4);
	/** A key in a small frame. Answers how wide it is. */
	/** How high the card of an item has to be, so that its whole picture is on it. */
	static float CardHigh(float W) { return (W - 6) * 373 / 448 + 91; }
	float KeyBox(float X, float Y, const FString& Key, const FLinearColor& Colour, float H = 24);
	/** A heading with a line below. */
	void DrawReview(const TArray<RfReview>& Events, float X, float Y, float W, int32& PageIndex);
	void Section(const FString& Text, float X, float Y, float W);
	/** The look of a button. bMain is for the one that goes on, at most one on a page. */
	void Press(float X, float Y, float W, float H, const FString& Text, bool bOver, bool bCan = true, bool bMain = false);
	/** Gold coins and how many. Answers how wide that is. Align as for Say. */
	float Coins(int32 Count, float X, float Y, int32 Size, const FLinearColor& Colour, float Align = 0);
	/** A button that costs something, or with Price 0 just a button. */
	void Priced(float X, float Y, float W, float H, const FString& Text, int32 Price, bool bOver, bool bCan = true, bool bMain = false);
	/** A page of its own in a gold frame. */
	void Sheet(float X, float Y, float W, float H);
	/** An item as a card. */
	void ItemCard(const RfItem& Item, float X, float Y, float W, float H, bool bLit);
	/** An item in the hand. */
	void DrawPiece(const RfItem& Item, float X, float Y);
	/** An item and what it would mean for everybody who can use it. Do gets who was clicked, Get who something of this Kind was dropped on. In Handout.cpp. */
	void DrawStatChanges(const RfMember& Who, const RfGain& Gain, float Right, float Mid, float Room, float Height);
	void DrawGains(const RfItem& Item, const FHandout& Of, const TArray<RfGain>& Gains, int32 Chosen, float X, float Y, float W, float H, TFunction<void(int32)> Do, FName Kind = FName(), TFunction<void(int32 To, int32 Which)> Get = nullptr);
	/** A page for handing things out: what there is on the left, who could get it on the sheet. */
	void DrawHandout(FHandout& Of, float X, float W, float SheetX, float SheetW, bool bDrag, TFunction<void()> Back = nullptr);
	/** The symbols and numbers of what an item gives, around X. */
	static FLinearColor StatColour(const FString& Key);
	void StatTile(const FString& Key, float X, float Y, float Size);
	void ItemStats(const RfItem& Item, float X, float Y, float Width);
	/** The strip along the top of a screen, then its tabs from left to right. Each answers where the next one begins, or with bRight, where the one before it ends. */
	void Strip();
	float NavTab(float X, const FString& Key, const FString& Text, bool bOn, TFunction<void()> Do, bool bRight = false);
	/** A note next to what the mouse is on. Drawn on top by DrawTip, which comes last. */
	void Tip(const FString& Title, const FString& Text, float X, float Y) { TipRows.Reset(); TipTitle = Title; TipText = Text; TipAt = FVector2D(X, Y); }
	/** The same about an item: what it gives, and what that means. */
	void TipRow(const FString& Icon, const FString& Title, const FString& Detail = {}) { TipRows.Add({ Icon, Title, Detail }); }
	void ItemTip(const RfItem& Item, float X, float Y);
	/** Who somebody is and everything they wear, on top like a Tip. Slot is marked. In Handout.cpp. */
	void Inspect(const RfMember& Who, const TArray<RfItem>& Has, int32 Slot, float X, float Y, TFunction<void(int32)> Drop = nullptr) { InspectDrop = MoveTemp(Drop); Inspected = Who; InspectedHas = Has; InspectedSlot = Slot; InspectedAt = FVector2D(X, Y); }
	/** The Tip of this frame goes above this line instead. */
	void TipAbove(float Y) { TipFoot = Y; }
	static constexpr float InspectW = 940; // on a line of its own: together the compiler takes the second one for an export
	static constexpr float InspectH = 264;
	void DrawTip();
	bool Over(float X, float Y, float W, float H) const;
	/** Something to click on that draws itself. True while the mouse is on it. Empty Spots first in every frame. */
	bool Spot(float X, float Y, float W, float H, TFunction<void()> Do);

	/** Something that can be dragged from here. Draw shows it around the mouse. */
	void Lift(float X, float Y, float W, float H, FName Kind, int32 Which, TFunction<void(float X, float Y)> Draw);
	/** Where things of a kind can be dropped. The last one drawn is on top. */
	void Land(float X, float Y, float W, float H, FName Kind, TFunction<void(int32 Which)> Do);
	bool Carries(FName Kind) const { return Load.bMoves && Load.Kind == Kind; }
	/** What is being dragged. Before DrawTip. */
	void DrawLoad();
	/** The settings, on top of everything. Call last. */
	void DrawOptions(const FVector2D& Mouse);
	/** To whole pixels, or edges and letters blur. */
	FVector2D Snap(float X, float Y) const { return FVector2D(FMath::RoundToDouble(X * Unit), FMath::RoundToDouble(Y * Unit)); }

	float Unit = 1;    // one pixel on a 1080 line screen
	float Across = 1920;
	float Lowest = 1080; // more than that only where Measure made things smaller
	float Shown = 1;   // of a page that is still coming in
	struct FSpot { FBox2D Where; TFunction<void()> Do; };
	TArray<FSpot> Spots; // everything pressable, in pixels, as last drawn
	struct FLoad { FBox2D Where = FBox2D(ForceInit); FName Kind; int32 Which = 0; TFunction<void(float, float)> Draw; FVector2D From = FVector2D::ZeroVector; bool bMoves = false; };
	struct FLanding { FBox2D Where; FName Kind; TFunction<void(int32)> Do; };
	TArray<FLoad> Loads;       // empty these two with Spots
	TArray<FLanding> Landings;
	FLoad Load;                // in the hand, Kind is none if there is nothing

private:
	float Leaving = 0;          // how long that takes, or 0 while everybody stays
	float Veil = 1;             // how much of it lies over the screen
	int32 Fresh = 0;            // frames so far, up to the first smooth one
	FString TipTitle, TipText;
	float TipFoot = 0;          // where it ends, for one that stands above something
	struct FTipRow { FString Drawn, Gives, Means; };
	TArray<FTipRow> TipRows;    // below its text
	RfMember Inspected{};          // see Inspect. Without an Id nobody is
	TArray<RfItem> InspectedHas;
	TFunction<void(int32)> InspectDrop;
	int32 InspectedSlot = INDEX_NONE;
	FVector2D InspectedAt = FVector2D::ZeroVector;
	void DrawInspect();
	FVector2D TipAt = FVector2D::ZeroVector;

	/** A white picture of this many pixels, worked out once: How gives how much of a pixel is covered. */
	UTexture2D* Made(const FString& Name, int32 W, int32 H, TFunctionRef<float(float X, float Y)> How);
	/** The same with colours. */
	UTexture2D* Painted(const FString& Name, int32 W, int32 H, TFunctionRef<FColor(float X, float Y)> How, bool bMany = false, bool bCrisp = false); // bMany: on all cores, so How only reads. bCrisp: for what was large before, because getting smaller makes it soft
	void Stamp(UTexture2D* Picture, const FVector2D& At, const FVector2D& Size, const FLinearColor& Colour);
	UPROPERTY(Transient) TMap<FString, TObjectPtr<UTexture2D>> Pictures;

	UPROPERTY(Transient) TObjectPtr<USceneCaptureComponent2D> Eye;
	UPROPERTY(Transient) TObjectPtr<UTextureRenderTarget2D> EyeColours;
	UPROPERTY(Transient) TObjectPtr<UTextureRenderTarget2D> EyeDepths; // how far away everything is
	TMap<int32, FName> FaceOf;  // which picture is whose
	struct FSitter { TWeakObjectPtr<AFighter> Who; int32 Seat = 0, Tries = 0, Step = 0; float From = 0, Far = 0, Large = 0, Free = 0, Side = 0; };
	TMap<FName, FSitter> Sitters; // in the studio, waiting for their picture
	TMap<FName, TSharedPtr<FStreamableHandle>> Coming; // the files of whoever sits down there next
	/** The picture itself, or null. Alpha is where somebody is. */
	const TArray<FColor>* ShotOf(int32 Id) const;
	void Sit(FName Key, FName Part, const FFighterLook* Look);
	/** One step of a picture, a few of them in one frame would be felt. True once it is taken. */
	bool Shoot(FName Key, FSitter& Sitter, bool bBoss);
	void Pose(AFighter& Who, FSitter& Sitter, bool bBoss);  // light, camera, and how far away everything is
	bool Judge(const FSitter& Sitter, bool bBoss);        // false if something hides the face, otherwise takes a first picture
	void Expose();                                          // takes the real one, as bright as it should be
	bool Develop(FName Key);                                // keeps it
	void SetUpEye();
	FName InFocus;              // whose picture is half taken
	float FocusUntil = 0;
	TArray<uint8> Solid;        // where that one is, for every pixel
	uint64 NextFace = 0; // the frame in which the next one may be taken

	struct FSetting { FBox2D Where; TFunction<bool()> Do; }; // Do answers whether that closes the settings
	void DrawMechanics(float X, float Y, float W);
	void DrawKeys(float X, float Y, float W, const FVector2D& Mouse);
	void DrawSaves(float X, float Y, float W, float H, const FVector2D& Mouse);
	int32 SavesPage = 0;
	int32 DeleteGame = 0;
	FString SaveNotice;
	int32 OptionsTab = 0;
	int32 Listening = 0;        // the button that gets the next key, see FFightKeys
	TArray<FSetting> Settings;  // as last drawn, in pixels
	FBox2D OptionsPage = FBox2D(ForceInit);
	int32 Curves = 1;           // FOptions::bCurve as a number
	int32 Pilots = 0;           // and bPilot
	float Smooth = 16;          // milliseconds a frame
};
