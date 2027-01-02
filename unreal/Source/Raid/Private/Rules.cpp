#include "Rules.h"

#include "HAL/FileManager.h"
#include "HAL/PlatformProcess.h"
#include "Misc/AutomationTest.h"
#include "Misc/CommandLine.h"
#include "Misc/ConfigCacheIni.h"
#include "Misc/Parse.h"
#include "Misc/Paths.h"

DEFINE_LOG_CATEGORY_STATIC(LogRules, Log, All);

namespace
{
	struct FLibrary
	{
		rf_start_t Start = nullptr;
		rf_step_t Step = nullptr;
		rf_state_t State = nullptr;
		rf_units_t Units = nullptr;
		rf_zones_t Zones = nullptr;
		rf_events_t Events = nullptr;
		rf_auras_t Auras = nullptr;
		rf_order_t Order = nullptr;
		rf_call_t Call = nullptr;
		rf_calls_t Calls = nullptr;
		rf_curve_t Curve = nullptr;
		rf_timers_t Timers = nullptr;
		rf_boss_t Boss = nullptr;
		rf_boss_moves_t BossMoves = nullptr;
		rf_meters_t Meters = nullptr;
		rf_recap_t Recap = nullptr;
		rf_sums_t Sums = nullptr;
		rf_flow_t Flow = nullptr;
		rf_place_t Place = nullptr;
		rf_pull_t Pull = nullptr;
		rf_prices_t Prices = nullptr;
		rf_ready_t Ready = nullptr;
		rf_people_t People = nullptr;
		rf_choice_t Choice = nullptr;
		rf_choose_t Choose = nullptr;
		rf_text_t Text = nullptr;
		rf_error_t Error = nullptr;
		rf_end_t End = nullptr;
		rf_guild_open_t GuildOpen = nullptr;
		rf_guild_peek_t GuildPeek = nullptr;
		rf_guild_fight_t GuildFight = nullptr;
		rf_guild_finish_t GuildFinish = nullptr;
		rf_guild_members_t GuildMembers = nullptr;
		rf_guild_chest_t GuildChest = nullptr;
		rf_guild_worn_t GuildWorn = nullptr;
		rf_guild_path_t GuildPath = nullptr;
		rf_guild_gains_t GuildGains = nullptr;
		rf_guild_give_t GuildGive = nullptr;
		rf_guild_share_t GuildShare = nullptr;
		rf_guild_undo_t GuildUndo = nullptr;
		rf_guild_undo_item_t GuildUndoItem = nullptr;
		rf_guild_settle_t GuildSettle = nullptr;
		rf_guild_own_skills_t GuildOwnSkills = nullptr;
		rf_guild_own_talents_t GuildOwnTalents = nullptr;
		rf_guild_draft_t GuildDraft = nullptr;
		rf_guild_town_t GuildTown = nullptr;
		rf_guild_report_t GuildReport = nullptr;
		rf_guild_stats_t GuildStats = nullptr;
		rf_guild_skills_t GuildSkills = nullptr;
		rf_guild_talents_t GuildTalents = nullptr;
		rf_guild_learn_t GuildLearn = nullptr;
		rf_guild_train_t GuildTrain = nullptr;
		rf_guild_unlearn_t GuildUnlearn = nullptr;
		rf_guild_drill_t GuildDrill = nullptr;
		rf_guild_shop_t GuildShop = nullptr;
		rf_guild_shelf_t GuildShelf = nullptr;
		rf_guild_buy_t GuildBuy = nullptr;
		rf_guild_buy_for_t GuildBuyFor = nullptr;
		rf_guild_sell_t GuildSell = nullptr;
		rf_guild_quests_t GuildQuests = nullptr;
		rf_guild_swap_t GuildSwap = nullptr;
		rf_guild_pick_t GuildPick = nullptr;
		rf_guild_recruits_t GuildRecruits = nullptr;
		rf_guild_hire_t GuildHire = nullptr;
		rf_guild_dismiss_t GuildDismiss = nullptr;
		rf_guild_own_traits_t GuildOwnTraits = nullptr;
		rf_guild_own_stats_t GuildOwnStats = nullptr;
		rf_guild_own_problem_t GuildOwnProblem = nullptr;
		rf_guild_own_make_t GuildOwnMake = nullptr;
		rf_guild_leaders_t GuildLeaders = nullptr;
		rf_guild_visit_t GuildVisit = nullptr;
		rf_guild_leader_book_t GuildLeaderBook = nullptr;
		rf_guild_leader_hire_t GuildLeaderHire = nullptr;
		rf_guild_leader_stats_t GuildLeaderStats = nullptr;
		rf_guild_leader_talents_t GuildLeaderTalents = nullptr;
		rf_guild_leader_lead_t GuildLeaderLead = nullptr;
		rf_guild_leader_train_t GuildLeaderTrain = nullptr;
		rf_guild_leader_teach_t GuildLeaderTeach = nullptr;
		rf_guild_leader_dismiss_t GuildLeaderDismiss = nullptr;
		rf_guild_groups_t GuildGroups = nullptr;
		rf_guild_assign_t GuildAssign = nullptr;
		rf_guild_fill_t GuildFill = nullptr;
		rf_guild_group_boss_t GuildGroupBoss = nullptr;
		rf_guild_others_t GuildOthers = nullptr;
		rf_guild_rename_t GuildRename = nullptr;
		rf_guild_grow_t GuildGrow = nullptr;
		rf_guild_raid_pick_t GuildRaidPick = nullptr;
		rf_guild_raid_fill_t GuildRaidFill = nullptr;
		rf_guild_pool_t GuildPool = nullptr;
		rf_guild_seek_t GuildSeek = nullptr;
		rf_guild_rival_t GuildRival = nullptr;
		rf_guild_rival_members_t GuildRivalMembers = nullptr;
		rf_guild_ladder_t GuildLadder = nullptr;
		rf_guild_rounds_t GuildRounds = nullptr;
		rf_review_t Review = nullptr;
		rf_guild_history_t GuildHistory = nullptr;
		rf_guild_news_t GuildNews = nullptr;
		rf_guild_ending_t GuildEnding = nullptr;
		rf_guild_end_read_t GuildEndRead = nullptr;
		rf_guild_manager_t GuildManager = nullptr;
		rf_guild_manager_talents_t GuildManagerTalents = nullptr;
		rf_guild_manager_learn_t GuildManagerLearn = nullptr;
		rf_classes_t ClassList = nullptr;
		rf_talents_t TalentList = nullptr;
		rf_practice_t Practice = nullptr;
		rf_actions_t Actions = nullptr;
		rf_perform_t Perform = nullptr;
		rf_rotate_t Rotate = nullptr;
		rf_measure_t Measure = nullptr;
		bool bReady = false;

		FLibrary()
		{
			const FString Path = FPaths::ConvertRelativePathToFull(FPaths::ProjectDir() / TEXT("ThirdParty/RaidRules/RaidRules.dll"));
			// never unloaded: the .NET runtime inside cannot be started twice
			void* Dll = FPlatformProcess::GetDllHandle(*Path);
			if (!Dll) { UE_LOGF(LogRules, Error, "The rules are missing: %ls. Run tools/rules.cmd.", *Path); return; }
			bReady = true;
			auto Find = [&](auto& Into, const TCHAR* Name)
			{
				Into = reinterpret_cast<std::remove_reference_t<decltype(Into)>>(FPlatformProcess::GetDllExport(Dll, Name));
				if (!Into) { bReady = false; UE_LOGF(LogRules, Error, "The rules have no %ls. Run tools/rules.cmd.", Name); }
			};
			Find(Start, TEXT("rf_start")); Find(Step, TEXT("rf_step")); Find(State, TEXT("rf_state"));
			Find(Units, TEXT("rf_units")); Find(Zones, TEXT("rf_zones")); Find(Events, TEXT("rf_events")); Find(Auras, TEXT("rf_auras"));
			Find(Call, TEXT("rf_call")); Find(Calls, TEXT("rf_calls")); Find(Curve, TEXT("rf_curve")); Find(Timers, TEXT("rf_timers"));
			Find(Boss, TEXT("rf_boss")); Find(BossMoves, TEXT("rf_boss_moves")); Find(Meters, TEXT("rf_meters")); Find(Recap, TEXT("rf_recap")); Find(Sums, TEXT("rf_sums")); Find(Flow, TEXT("rf_flow"));
			Find(Place, TEXT("rf_place")); Find(Pull, TEXT("rf_pull")); Find(Prices, TEXT("rf_prices")); Find(Ready, TEXT("rf_ready"));
			Find(People, TEXT("rf_people")); Find(Choice, TEXT("rf_choice")); Find(Choose, TEXT("rf_choose"));
			Find(Order, TEXT("rf_order")); Find(Text, TEXT("rf_text")); Find(Error, TEXT("rf_error")); Find(End, TEXT("rf_end"));
			Find(GuildOpen, TEXT("rf_guild_open")); Find(GuildPeek, TEXT("rf_guild_peek")); Find(GuildFight, TEXT("rf_guild_fight")); Find(GuildFinish, TEXT("rf_guild_finish")); Find(GuildMembers, TEXT("rf_guild_members"));
			Find(GuildChest, TEXT("rf_guild_chest")); Find(GuildWorn, TEXT("rf_guild_worn")); Find(GuildPath, TEXT("rf_guild_path")); Find(GuildGains, TEXT("rf_guild_gains")); Find(GuildGive, TEXT("rf_guild_give"));
			Find(GuildShare, TEXT("rf_guild_share")); Find(GuildUndo, TEXT("rf_guild_undo")); Find(GuildUndoItem, TEXT("rf_guild_undo_item")); Find(GuildSettle, TEXT("rf_guild_settle")); Find(GuildBuyFor, TEXT("rf_guild_buy_for"));
			Find(GuildOwnSkills, TEXT("rf_guild_own_skills"));
			Find(GuildOwnTalents, TEXT("rf_guild_own_talents"));
			Find(GuildDraft, TEXT("rf_guild_draft")); Find(GuildTown, TEXT("rf_guild_town")); Find(GuildReport, TEXT("rf_guild_report")); Find(GuildStats, TEXT("rf_guild_stats")); Find(GuildSkills, TEXT("rf_guild_skills")); Find(GuildTalents, TEXT("rf_guild_talents"));
			Find(GuildLearn, TEXT("rf_guild_learn")); Find(GuildTrain, TEXT("rf_guild_train")); Find(GuildUnlearn, TEXT("rf_guild_unlearn")); Find(GuildDrill, TEXT("rf_guild_drill")); Find(GuildShop, TEXT("rf_guild_shop"));
			Find(GuildShelf, TEXT("rf_guild_shelf")); Find(GuildBuy, TEXT("rf_guild_buy")); Find(GuildSell, TEXT("rf_guild_sell")); Find(GuildQuests, TEXT("rf_guild_quests")); Find(GuildSwap, TEXT("rf_guild_swap"));
			Find(GuildPick, TEXT("rf_guild_pick")); Find(GuildRecruits, TEXT("rf_guild_recruits")); Find(GuildHire, TEXT("rf_guild_hire")); Find(GuildDismiss, TEXT("rf_guild_dismiss"));
			Find(GuildOwnTraits, TEXT("rf_guild_own_traits")); Find(GuildOwnStats, TEXT("rf_guild_own_stats")); Find(GuildOwnProblem, TEXT("rf_guild_own_problem")); Find(GuildOwnMake, TEXT("rf_guild_own_make"));
			Find(GuildLeaders, TEXT("rf_guild_leaders")); Find(GuildVisit, TEXT("rf_guild_visit")); Find(GuildLeaderBook, TEXT("rf_guild_leader_book")); Find(GuildLeaderHire, TEXT("rf_guild_leader_hire")); Find(GuildLeaderLead, TEXT("rf_guild_leader_lead")); Find(GuildLeaderDismiss, TEXT("rf_guild_leader_dismiss"));
			Find(GuildLeaderStats, TEXT("rf_guild_leader_stats")); Find(GuildLeaderTalents, TEXT("rf_guild_leader_talents")); Find(GuildLeaderTrain, TEXT("rf_guild_leader_train")); Find(GuildLeaderTeach, TEXT("rf_guild_leader_teach"));
			Find(GuildGroups, TEXT("rf_guild_groups")); Find(GuildAssign, TEXT("rf_guild_assign")); Find(GuildFill, TEXT("rf_guild_fill")); Find(GuildGroupBoss, TEXT("rf_guild_group_boss")); Find(GuildOthers, TEXT("rf_guild_others"));
			Find(GuildRename, TEXT("rf_guild_rename"));
			Find(GuildGrow, TEXT("rf_guild_grow")); Find(GuildRaidPick, TEXT("rf_guild_raid_pick")); Find(GuildRaidFill, TEXT("rf_guild_raid_fill")); Find(GuildPool, TEXT("rf_guild_pool")); Find(GuildSeek, TEXT("rf_guild_seek"));
			Find(Review, TEXT("rf_review"));
			Find(GuildHistory, TEXT("rf_guild_history"));
			Find(GuildRival, TEXT("rf_guild_rival")); Find(GuildRivalMembers, TEXT("rf_guild_rival_members")); Find(GuildLadder, TEXT("rf_guild_ladder")); Find(GuildRounds, TEXT("rf_guild_rounds")); Find(GuildNews, TEXT("rf_guild_news"));
			Find(GuildEnding, TEXT("rf_guild_ending")); Find(GuildEndRead, TEXT("rf_guild_end_read"));
			Find(GuildManager, TEXT("rf_guild_manager")); Find(GuildManagerTalents, TEXT("rf_guild_manager_talents")); Find(GuildManagerLearn, TEXT("rf_guild_manager_learn"));
			Find(ClassList, TEXT("rf_classes")); Find(TalentList, TEXT("rf_talents")); Find(Practice, TEXT("rf_practice")); Find(Actions, TEXT("rf_actions"));
			Find(Perform, TEXT("rf_perform")); Find(Rotate, TEXT("rf_rotate")); Find(Measure, TEXT("rf_measure"));
		}

		FString Why() const
		{
			char Room[512] = {};
			Error(Room, sizeof(Room));
			return UTF8_TO_TCHAR(Room);
		}
	};

	const FLibrary& Library() { static FLibrary L; return L; }
}

TUniquePtr<FRules> FRules::Start(const FString& Boss, int32 Difficulty, int32 Size, int32 Seed, bool bWaits)
{
	const FLibrary& L = Library();
	if (!L.bReady) return nullptr;
	const int32 Handle = L.Start(TCHAR_TO_UTF8(*Boss), Difficulty, Size, Seed, bWaits ? 1 : 0);
	if (Handle < 0) { UE_LOGF(LogRules, Error, "The fight could not start: %ls", *L.Why()); return nullptr; }
	TUniquePtr<FRules> Rules(new FRules(Handle));
	Rules->Read();
	return Rules;
}

TUniquePtr<FRules> FRules::StartGuild(const FString& Boss, int32 Difficulty, int32 Seed, bool bWaits)
{
	if (!FGuild::Open()) return nullptr;
	const int32 Handle = Library().GuildFight(TCHAR_TO_UTF8(*Boss), Difficulty, Seed, bWaits ? 1 : 0);
	if (Handle < 0) { UE_LOGF(LogRules, Error, "The guild's fight could not start: %ls", *Library().Why()); return nullptr; }
	TUniquePtr<FRules> Rules(new FRules(Handle));
	Rules->bGuild = true;
	Rules->Read();
	return Rules;
}

// ---- practice ----

TUniquePtr<FRules> FRules::StartPractice(const FString& Class, const FString& Talents, int32 Targets, int32 Seed)
{
	const FLibrary& L = Library();
	if (!L.bReady) return nullptr;
	const int32 Handle = L.Practice(TCHAR_TO_UTF8(*Class), TCHAR_TO_UTF8(*Talents), Targets, Seed);
	if (Handle < 0) { UE_LOGF(LogRules, Error, "Nobody to practise with: %ls", *L.Why()); return nullptr; }
	TUniquePtr<FRules> Rules(new FRules(Handle));
	Rules->Read();
	return Rules;
}

TArray<RfAction> FRules::Actions() const
{
	TArray<RfAction> All;
	All.SetNumZeroed(32);
	All.SetNum(FMath::Max(0, Library().Actions(Handle, All.GetData(), All.Num())));
	return All;
}

void FRules::Perform(int32 Action, bool bAgain) { if (Library().Perform(Handle, Action, bAgain ? 1 : 0) < 0) UE_LOGF(LogRules, Warning, "Not performed: %ls", *Library().Why()); }
void FRules::Rotate(bool bOn) { Library().Rotate(Handle, bOn ? 1 : 0); }

TArray<RfClass> FPractice::Classes()
{
	TArray<RfClass> All;
	if (!Library().bReady) return All;
	All.SetNumZeroed(64);
	All.SetNum(FMath::Max(0, Library().ClassList(All.GetData(), All.Num())));
	return All;
}

TArray<RfTalent> FPractice::Talents(const FString& Class)
{
	TArray<RfTalent> All;
	All.SetNumZeroed(32);
	All.SetNum(FMath::Max(0, Library().TalentList(TCHAR_TO_UTF8(*Class), All.GetData(), All.Num())));
	return All;
}

bool FPractice::Measure(const FString& Class, const FString& Talents, int32 Targets, RfMeasured& Into)
{
	return Library().Measure(TCHAR_TO_UTF8(*Class), TCHAR_TO_UTF8(*Talents), Targets, &Into) == 0;
}

// ---- after the fight ----

TArray<RfItem> FRules::Finish()
{
	TArray<RfItem> Items;
	if (!bGuild || !Engaged()) return Items; // nobody pulled, so nothing happened
	bGuild = false;
	Items.SetNumZeroed(16);
	const int32 Count = Library().GuildFinish(Handle, Items.GetData(), Items.Num());
	if (Count < 0) UE_LOGF(LogRules, Error, "The guild could not book the fight: %ls", *Library().Why());
	Items.SetNum(FMath::Max(0, Count));
	return Items;
}

FRules::~FRules() { Finish(); Library().End(Handle); }

// ---- the guild ----

namespace
{
	// The first game is Guild.json, and every further one has a file of its own beside it: "Guild 2.json". Nothing is ever written over another one.
	int32 Playing = 0; // which of them is open, or 0
	const TCHAR* const SavesPart = TEXT("Raid.Saves");

	FString FirstFile()
	{
		FString Path = FPaths::ConvertRelativePathToFull(FPaths::ProjectSavedDir() / TEXT("Guild.json"));
		FParse::Value(FCommandLine::Get(), TEXT("-Guild="), Path);
		return Path;
	}

	FString FileOf(int32 Number) { return Number < 2 ? FirstFile() : FString::Printf(TEXT("%ls %d.json"), *FPaths::Combine(FPaths::GetPath(FirstFile()), FPaths::GetBaseFilename(FirstFile())), Number); }

	bool OpenFile(int32 Number)
	{
		const int32 Answer = Library().GuildOpen(TCHAR_TO_UTF8(*FileOf(Number)));
		if (Answer < 0) UE_LOGF(LogRules, Error, "The guild could not be opened: %ls", *Library().Why());
		if (Answer == 2) UE_LOGF(LogRules, Warning, "The guild's file was damaged and is kept as .broken. A new guild begins.");
		if (Answer < 0) return false;
		if (Answer != 1 && !FGuild::Draft(0)) return false;
		Playing = Number;
		return true;
	}

	/** Which one the game opens the next time. */
	void Keep(int32 Number)
	{
		GConfig->SetInt(SavesPart, *FPaths::GetBaseFilename(FirstFile()), Number, GGameUserSettingsIni);
		GConfig->Flush(false, GGameUserSettingsIni);
	}
}

bool FGuild::Open()
{
	if (Playing || !Library().bReady) return Playing != 0;
	int32 Number = 1;
	GConfig->GetInt(SavesPart, *FPaths::GetBaseFilename(FirstFile()), Number, GGameUserSettingsIni);
	return OpenFile(Number > 1 && FPaths::FileExists(FileOf(Number)) ? Number : 1);
}

TArray<FSave> FGuild::Saves()
{
	TArray<FSave> All;
	if (!Open()) return All;
	const FString First = FirstFile(), Before = FPaths::GetBaseFilename(First) + TEXT(" ");
	TArray<FString> Names;
	IFileManager::Get().FindFiles(Names, *(FPaths::GetPath(First) / Before.TrimEnd() + TEXT("*.json")), true, false);
	const FTimespan Zone = FDateTime::Now() - FDateTime::UtcNow();
	for (const FString& Name : Names)
	{
		const FString Rest = FPaths::GetBaseFilename(Name).RightChop(Before.Len()); // a copy with another name is none of ours
		const int32 Number = Name == FPaths::GetCleanFilename(First) ? 1 : FCString::Atoi(*Rest);
		if (Number < 1 || Name != FPaths::GetCleanFilename(FileOf(Number))) continue;
		FSave& One = All.AddDefaulted_GetRef();
		One.Number = Number;
		One.bPlaying = Number == Playing;
		One.Played = IFileManager::Get().GetTimeStamp(*FileOf(Number)) + Zone;
		One.bDamaged = Library().GuildPeek(TCHAR_TO_UTF8(*FileOf(Number)), &One.Has) != 1;
	}
	All.Sort([](const FSave& A, const FSave& B) { return A.bPlaying != B.bPlaying ? A.bPlaying : A.Played > B.Played; });
	return All;
}

bool FGuild::Archive(int32 Number, int32 Next)
{
	if (Number < 1 || !Playing || Next == Number) return false;
	const FString Source = FileOf(Number);
	const FString Folder = FPaths::GetPath(Source) / TEXT("Deleted Saves");
	const FString Backup = Folder / (FPaths::GetBaseFilename(Source) + TEXT("-") + FGuid::NewGuid().ToString() + TEXT(".json"));
	IFileManager& Files = IFileManager::Get();
	if (!Files.FileExists(*Source) || !Files.MakeDirectory(*Folder, true)) return false;
	if (!Files.Move(*Backup, *Source, false)) return false;
	if (Number != Playing) return true;

	// Leave the old guild only after its recovery copy is safe.
	if (Next > 0 ? Load(Next) : Begin()) return true;
	Files.Move(*Source, *Backup, false);
	return false;
}

bool FGuild::Load(int32 Number)
{
	if (Number == Playing || !FPaths::FileExists(FileOf(Number)) || !OpenFile(Number)) return false;
	Keep(Number);
	return true;
}

bool FGuild::Begin()
{
	if (!Open()) return false;
	int32 Number = 2;
	while (FPaths::FileExists(FileOf(Number)) || FPaths::FileExists(FileOf(Number) + TEXT(".broken"))) Number++;
	if (!OpenFile(Number)) return false;
	Keep(Number);
	return true;
}

namespace
{
	template <typename T, typename F> TArray<T> List(F Fill)
	{
		TArray<T> All;
		if (!FGuild::Open()) return All;
		All.SetNumZeroed(256);
		const int32 Count = Fill(All.GetData(), All.Num());
		if (Count < 0) UE_LOGF(LogRules, Error, "The guild does not answer: %ls", *Library().Why());
		All.SetNum(FMath::Max(0, Count));
		return All;
	}
}

TArray<RfMember> FGuild::Members() { return List<RfMember>([](RfMember* Into, int32 Room) { return Library().GuildMembers(Into, Room); }); }
TArray<RfItem> FGuild::Chest() { return List<RfItem>([](RfItem* Into, int32 Room) { return Library().GuildChest(Into, Room); }); }
TArray<RfItem> FGuild::Path(const FString& Member) { return List<RfItem>([&](RfItem* Into, int32 Room) { return Library().GuildPath(TCHAR_TO_UTF8(*Member), Into, Room); }); }
TArray<RfItem> FGuild::Worn(const FString& Member) { return List<RfItem>([&](RfItem* Into, int32 Room) { return Library().GuildWorn(TCHAR_TO_UTF8(*Member), Into, Room); }); }
TArray<RfGain> FGuild::Gains(const FString& Item) { return List<RfGain>([&](RfGain* Into, int32 Room) { return Library().GuildGains(TCHAR_TO_UTF8(*Item), Into, Room); }); }

bool FGuild::Give(const FString& Item, const FString& Member)
{
	const int32 Answer = Library().GuildGive(TCHAR_TO_UTF8(*Item), TCHAR_TO_UTF8(*Member));
	if (Answer < 0) UE_LOGF(LogRules, Error, "The item could not be given: %ls", *Library().Why());
	return Answer == 1;
}

int32 FGuild::Share() { return FMath::Max(0, Library().GuildShare()); }
bool FGuild::Undo(int32 Item) { return (Item ? Library().GuildUndoItem(TCHAR_TO_UTF8(*FRules::Text(Item)), 1) : Library().GuildUndo(1)) == 1; }
int32 FGuild::AwardedTo(int32 Item) { return FMath::Max(0, Library().GuildUndoItem(TCHAR_TO_UTF8(*FRules::Text(Item)), 0)); }
bool FGuild::CanUndo() { return Library().GuildUndo(0) == 1; }
void FGuild::Settle() { Library().GuildSettle(); }

// ---- the town ----

namespace
{
	/** Whether something was done. What is not possible is no mistake, so only those are written down. */
	bool Done(int32 Answer)
	{
		if (Answer < 0) UE_LOGF(LogRules, Error, "The guild could not do that: %ls", *Library().Why());
		return Answer > 0;
	}
}

bool FGuild::Draft(int32 Picks) { return Done(Library().GuildDraft(Picks)); }

TArray<RfSkill> FGuild::OwnSkills(const FString& Class, const FString& Trait)
{
	return List<RfSkill>([&](RfSkill* Into, int32 Room) { return Library().GuildOwnSkills(TCHAR_TO_UTF8(*Class), TCHAR_TO_UTF8(*Trait), Into, Room); });
}

TArray<RfPick> FGuild::OwnTalents(const FString& Class, const FString& Trait)
{
	return List<RfPick>([&](RfPick* Into, int32 Room) { return Library().GuildOwnTalents(TCHAR_TO_UTF8(*Class), TCHAR_TO_UTF8(*Trait), Into, Room); });
}

RfTown FGuild::Town()
{
	RfTown Is{};
	if (Open()) Done(Library().GuildTown(&Is));
	return Is;
}

bool FGuild::Report(RfReport& Into, TArray<RfQuest>& Quests)
{
	Quests.SetNumZeroed(8);
	const bool bIs = Open() && Done(Library().GuildReport(&Into, Quests.GetData(), Quests.Num()));
	Quests.SetNum(bIs ? FMath::Clamp(Into.Quests, 0, 8) : 0);
	return bIs;
}

TArray<RfStat> FGuild::Stats(const FString& Member) { return List<RfStat>([&](RfStat* Into, int32 Room) { return Library().GuildStats(TCHAR_TO_UTF8(*Member), Into, Room); }); }
TArray<RfSkill> FGuild::Skills(const FString& Member) { return List<RfSkill>([&](RfSkill* Into, int32 Room) { return Library().GuildSkills(TCHAR_TO_UTF8(*Member), Into, Room); }); }
TArray<RfPick> FGuild::Talents(const FString& Member) { return List<RfPick>([&](RfPick* Into, int32 Room) { return Library().GuildTalents(TCHAR_TO_UTF8(*Member), Into, Room); }); }
TArray<RfOffer> FGuild::Offers() { return List<RfOffer>([](RfOffer* Into, int32 Room) { return Library().GuildShop(Into, Room); }); }
TArray<RfItem> FGuild::Shelf() { return List<RfItem>([](RfItem* Into, int32 Room) { return Library().GuildShelf(Into, Room); }); }
TArray<RfQuest> FGuild::Quests() { return List<RfQuest>([](RfQuest* Into, int32 Room) { return Library().GuildQuests(Into, Room); }); }
TArray<RfMember> FGuild::Recruits() { return List<RfMember>([](RfMember* Into, int32 Room) { return Library().GuildRecruits(Into, Room); }); }
bool FGuild::Learn(const FString& Member, const FString& Talent) { return Done(Library().GuildLearn(TCHAR_TO_UTF8(*Member), TCHAR_TO_UTF8(*Talent))); }
bool FGuild::Train(const FString& Member, const FString& Spell) { return Done(Library().GuildTrain(TCHAR_TO_UTF8(*Member), TCHAR_TO_UTF8(*Spell))); }
bool FGuild::Unlearn(const FString& Member) { return Done(Library().GuildUnlearn(TCHAR_TO_UTF8(*Member))); }
bool FGuild::Drill(const FString& Member, const FString& Habit) { return Done(Library().GuildDrill(TCHAR_TO_UTF8(*Member), TCHAR_TO_UTF8(*Habit))); }
bool FGuild::BuyFor(const FString& Item, const FString& Member) { return Done(Library().GuildBuyFor(TCHAR_TO_UTF8(*Item), TCHAR_TO_UTF8(*Member))); }
bool FGuild::Buy(const FString& What) { return Done(Library().GuildBuy(TCHAR_TO_UTF8(*What))); }
int32 FGuild::Sell(const FString& Item)
{
	const int32 Paid = Library().GuildSell(TCHAR_TO_UTF8(*Item));
	return Done(Paid) ? Paid : 0;
}
bool FGuild::Swap(const FString& Quest) { return Done(Library().GuildSwap(TCHAR_TO_UTF8(*Quest))); }
bool FGuild::Pick(const FString& Member, bool bComes) { return Done(Library().GuildPick(TCHAR_TO_UTF8(*Member), bComes ? 1 : 0)); }
bool FGuild::PickForRaid(const FString& Member, bool bComes) { return Done(Library().GuildRaidPick(TCHAR_TO_UTF8(*Member), bComes ? 1 : 0)); }
bool FGuild::FillRaid() { return Done(Library().GuildRaidFill()); }
bool FGuild::Rename(const FString& Name) { return Done(Library().GuildRename(TCHAR_TO_UTF8(*Name))); }
bool FGuild::Grow() { return Done(Library().GuildGrow()); }
bool FGuild::Seek(int32 Role) { return Done(Library().GuildSeek(Role)); }
RfPool FGuild::Pool()
{
	RfPool Is{};
	if (Open()) Done(Library().GuildPool(&Is));
	return Is;
}
RfRival FGuild::Rival()
{
	RfRival Is{};
	if (Open()) Done(Library().GuildRival(&Is));
	return Is;
}
TArray<RfMember> FGuild::RivalMembers() { return List<RfMember>([](RfMember* Into, int32 Room) { return Library().GuildRivalMembers(Into, Room); }); }
TArray<RfRung> FGuild::Ladder() { return List<RfRung>([](RfRung* Into, int32 Room) { return Library().GuildLadder(Into, Room); }); }
int32 FGuild::Beaten()
{
	int32 Most = 0;
	for (const RfRung& One : Ladder()) if (One.OurWins) Most = FMath::Max(Most, One.Stage);
	return Most;
}
TArray<RfRound> FGuild::Rounds() { return List<RfRound>([](RfRound* Into, int32 Room) { return Library().GuildRounds(Into, Room); }); }
TArray<RfReview> FRules::Review() const { return ReadReview(Handle, -1); }

TArray<RfReview> FRules::ReadReview(int32 Fight, int32 Pull)
{
	TArray<RfReview> Rows;
	const int32 Count = Library().Review(Fight, Pull, nullptr, 0);
	if (Count > 0)
	{
		Rows.SetNumUninitialized(Count);
		Rows.SetNum(FMath::Clamp(Library().Review(Fight, Pull, Rows.GetData(), Count), 0, Count));
	}
	return Rows;
}

TArray<RfPast> FGuild::History(int32 Pull, int32 Kind, int32 Who) { return List<RfPast>([=](RfPast* Into, int32 Room) { return Library().GuildHistory(Pull, Kind, Who, Into, Room); }); }
TArray<RfNews> FGuild::News() { return List<RfNews>([](RfNews* Into, int32 Room) { return Library().GuildNews(Into, Room); }); }
TArray<RfNews> FGuild::Ending()
{
	static bool bAnyway = FParse::Param(FCommandLine::Get(), TEXT("ShowEnding")); // to look at it without winning everything first
	const int32 Anyway = bAnyway ? 1 : 0;
	bAnyway = false;
	return List<RfNews>([Anyway](RfNews* Into, int32 Room) { return Library().GuildEnding(Into, Room, Anyway); });
}
void FGuild::EndRead() { Done(Library().GuildEndRead()); }
bool FGuild::Hire(const FString& Recruit) { return Done(Library().GuildHire(TCHAR_TO_UTF8(*Recruit))); }
TArray<RfLeader> FGuild::Leaders() { return List<RfLeader>([](RfLeader* Into, int32 Room) { return Library().GuildLeaders(Into, Room); }); }
bool FGuild::Visit(int32 Station) { return Done(Library().GuildVisit(Station)); }
bool FGuild::BookLeader(const FString& Leader) { return Done(Library().GuildLeaderBook(TCHAR_TO_UTF8(*Leader))); }
bool FGuild::HireLeader(const FString& Leader) { return Done(Library().GuildLeaderHire(TCHAR_TO_UTF8(*Leader))); }
TArray<RfStat> FGuild::LeaderStats(const FString& Leader) { return List<RfStat>([&](RfStat* Into, int32 Room) { return Library().GuildLeaderStats(TCHAR_TO_UTF8(*Leader), Into, Room); }); }
TArray<RfPick> FGuild::LeaderTalents(const FString& Leader) { return List<RfPick>([&](RfPick* Into, int32 Room) { return Library().GuildLeaderTalents(TCHAR_TO_UTF8(*Leader), Into, Room); }); }
bool FGuild::DrillLeader(const FString& Leader, const FString& Habit) { return Done(Library().GuildLeaderTrain(TCHAR_TO_UTF8(*Leader), TCHAR_TO_UTF8(*Habit))); }
bool FGuild::TeachLeader(const FString& Leader, const FString& Talent) { return Done(Library().GuildLeaderTeach(TCHAR_TO_UTF8(*Leader), TCHAR_TO_UTF8(*Talent))); }
bool FGuild::LeadGroup(const FString& Leader, int32 Group) { return Done(Library().GuildLeaderLead(TCHAR_TO_UTF8(*Leader), Group)); }
bool FGuild::DismissLeader(const FString& Leader) { return Done(Library().GuildLeaderDismiss(TCHAR_TO_UTF8(*Leader))); }
RfManager FGuild::Manager()
{
	RfManager Is{};
	if (Open()) Done(Library().GuildManager(&Is));
	return Is;
}
TArray<RfManagerTalent> FGuild::ManagerTalents() { return List<RfManagerTalent>([](RfManagerTalent* Into, int32 Room) { return Library().GuildManagerTalents(Into, Room); }); }
bool FGuild::LearnAsManager(const FString& Talent) { return Done(Library().GuildManagerLearn(TCHAR_TO_UTF8(*Talent))); }
TArray<RfGroup> FGuild::Groups() { return List<RfGroup>([](RfGroup* Into, int32 Room) { return Library().GuildGroups(Into, Room); }); }
bool FGuild::Assign(const FString& Member, int32 Group) { return Done(Library().GuildAssign(TCHAR_TO_UTF8(*Member), Group)); }
bool FGuild::Fill(int32 Group) { return Done(Library().GuildFill(Group)); }
bool FGuild::Send(int32 Group, const FString& Boss) { return Done(Library().GuildGroupBoss(Group, TCHAR_TO_UTF8(*Boss))); }
TArray<RfOther> FGuild::Others() { return List<RfOther>([](RfOther* Into, int32 Room) { return Library().GuildOthers(Into, Room); }); }
bool FGuild::Dismiss(const FString& Member) { return Done(Library().GuildDismiss(TCHAR_TO_UTF8(*Member))); }
TArray<RfTalent> FGuild::OwnTraits(const FString& Class) { return List<RfTalent>([&](RfTalent* Into, int32 Room) { return Library().GuildOwnTraits(TCHAR_TO_UTF8(*Class), Into, Room); }); }
TArray<RfStat> FGuild::OwnStats(const FString& Class, const TArray<int32>& Points) { return List<RfStat>([&](RfStat* Into, int32 Room) { return Library().GuildOwnStats(TCHAR_TO_UTF8(*Class), Points.GetData(), Into, Room); }); }
FString FGuild::OwnProblem(const FString& Name, const FString& Class, int32 Outfit)
{
	const int32 Why = Open() ? Library().GuildOwnProblem(TCHAR_TO_UTF8(*Name), TCHAR_TO_UTF8(*Class), Outfit) : 0;
	return Why > 0 ? FRules::Text(Why) : FString();
}
bool FGuild::MakeOwn(const FString& Name, const FString& Class, const FString& Trait, int32 Outfit, const TArray<int32>& Points)
{
	return Done(Library().GuildOwnMake(TCHAR_TO_UTF8(*Name), TCHAR_TO_UTF8(*Class), TCHAR_TO_UTF8(*Trait), Outfit, Points.GetData()));
}

FString FGuild::Says(const RfItem& Item)
{
	static const TCHAR* Mains[] = { TEXT("main stat"), TEXT("Strength"), TEXT("Agility"), TEXT("Intellect") };
	TArray<FString> Parts;
	if (Item.Power) Parts.Add(FString::Printf(TEXT("+%d %ls"), Item.Power, Mains[FMath::Clamp(Item.Main, 0, 3)]));
	if (Item.Crit) Parts.Add(FString::Printf(TEXT("+%d%% crit"), Item.Crit));
	if (Item.Armour) Parts.Add(FString::Printf(TEXT("+%d%% base health"), Item.Armour));
	if (Item.Stamina) Parts.Add(FString::Printf(TEXT("+%d stamina"), Item.Stamina));
	if (Item.Spirit) Parts.Add(FString::Printf(TEXT("+%d spirit"), Item.Spirit));
	if (Item.Haste) Parts.Add(FString::Printf(TEXT("+%d%% haste"), Item.Haste));
	return FString::Join(Parts, TEXT(", "));
}

const TCHAR* FGuild::Slot(int32 Slot)
{
	static const TCHAR* Names[] = { TEXT("Weapon"), TEXT("Upper armour"), TEXT("Lower armour"), TEXT("Ring"), TEXT("Trinket") };
	return Names[FMath::Clamp(Slot, 0, 4)];
}

bool FRules::Step(bool bLead)
{
	const int32 Answer = Library().Step(Handle, bLead ? 1 : 0);
	if (Answer < 0) UE_LOGF(LogRules, Error, "The fight stopped: %ls", *Library().Why());
	Read();
	return Answer == 1 && !State.Over;
}

void FRules::Read()
{
	const FLibrary& L = Library();
	if (L.State(Handle, &State) < 0) return;
	Units.SetNumUninitialized(State.Units, EAllowShrinking::No);
	Zones.SetNumUninitialized(State.Zones, EAllowShrinking::No);
	Events.SetNumUninitialized(State.Events, EAllowShrinking::No);
	Units.SetNum(FMath::Max(0, L.Units(Handle, Units.GetData(), Units.Num())), EAllowShrinking::No);
	Zones.SetNum(FMath::Max(0, L.Zones(Handle, Zones.GetData(), Zones.Num())), EAllowShrinking::No);
	Events.SetNum(FMath::Max(0, L.Events(Handle, Events.GetData(), Events.Num())), EAllowShrinking::No);
	L.Calls(Handle, CallAt, UE_ARRAY_COUNT(CallAt));
	L.Ready(Handle, OrderAt, UE_ARRAY_COUNT(OrderAt));
	Auras.SetNumUninitialized(256, EAllowShrinking::No);
	Auras.SetNum(FMath::Max(0, L.Auras(Handle, Auras.GetData(), Auras.Num())), EAllowShrinking::No);
	ReadComing();
	ReadCurve();
	RfChoice Raw;
	const int32 Options = L.Choice(Handle, &Raw);
	if (Options <= 0) Choice.Options.Reset();
	else if (Choice.Options.IsEmpty() || Choice.Title != Text(Raw.Title))
	{
		Choice = { Text(Raw.Title), Text(Raw.Text) };
		for (int32 i = 0; i < Options; i++) Choice.Options.Add({ Text(Raw.Names[i]), Text(Raw.Texts[i]) });
	}
}

bool FBriefing::Read(const FString& Id, FBriefing& Into, int32 Difficulty)
{
	const FLibrary& L = Library();
	Into = FBriefing();
	if (!L.bReady || L.Boss(TCHAR_TO_UTF8(*Id), &Into.Boss) < 0) return false;
	Into.Moves.SetNumZeroed(Into.Boss.Moves + 4); // harder ones do more
	Into.Moves.SetNum(FMath::Max(0, L.BossMoves(TCHAR_TO_UTF8(*Id), Difficulty, Into.Moves.GetData(), Into.Moves.Num())));
	return true;
}

TArray<RfMeter> FRules::Meters() const
{
	TArray<RfMeter> All;
	All.SetNumZeroed(Units.Num());
	All.SetNum(FMath::Max(0, Library().Meters(Handle, All.GetData(), All.Num())));
	return All;
}

TArray<RfSum> FRules::Sums(ELog Kind, ESplit By, const FString& Who, float From, float To) const
{
	TArray<RfSum> All;
	All.SetNumZeroed(128);
	All.SetNum(FMath::Max(0, Library().Sums(Handle, (int32)Kind, TCHAR_TO_UTF8(*Who), (int32)By, From, To, All.GetData(), All.Num())));
	return All;
}

TArray<float> FRules::Flow(ELog Kind, const FString& Who) const
{
	TArray<float> All;
	All.SetNumZeroed(FMath::Max(1, FMath::CeilToInt(Clock()) + 1));
	All.SetNum(FMath::Max(0, Library().Flow(Handle, (int32)Kind, TCHAR_TO_UTF8(*Who), All.GetData(), All.Num())));
	return All;
}

TArray<RfHit> FRules::Recap(const FString& Who) const
{
	TArray<RfHit> All;
	All.SetNumZeroed(8);
	All.SetNum(FMath::Max(0, Library().Recap(Handle, TCHAR_TO_UTF8(*Who), All.GetData(), All.Num())));
	return All;
}

TArray<RfPerson> FRules::People() const
{
	TArray<RfPerson> All;
	All.SetNumZeroed(Units.Num());
	All.SetNum(FMath::Max(0, Library().People(Handle, All.GetData(), All.Num())));
	return All;
}

void FRules::Choose(int32 Option) { Library().Choose(Handle, Option); Choice.Options.Reset(); Library().State(Handle, &State); }
bool FRules::Place(const FString& Who, FVector2f At)
{
	const bool bDone = Library().Place(Handle, TCHAR_TO_UTF8(*Who), At.X, At.Y) == 1;
	Read();
	return bDone;
}

void FRules::Pull() { Library().Pull(Handle); Library().State(Handle, &State); }

float FRules::PriceAt(int32 Which) const
{
	float All[(int32)ECall::Count + OrderKinds] = {};
	Library().Prices(Handle, All, UE_ARRAY_COUNT(All));
	return All[Which];
}

void FRules::ReadCurve()
{
	if (CurveAge-- > 0) return;
	CurveAge = 10; // it moves slowly
	Curve.SetNumZeroed(49);
	if (Library().Curve(Handle, Curve.GetData(), Curve.Num()) < 0) { Curve.Reset(); return; }
	int32 Top = 0;
	for (int32 i = 0; i < Curve.Num(); i++) if (Curve[i] > Curve[Top]) Top = i;
	Peak = Curve[Top];
	int32 First = Top, Last = Top;
	while (First > 0 && Curve[First - 1] >= Peak * GoodCall) First--;
	while (Last + 1 < Curve.Num() && Curve[Last + 1] >= Peak * GoodCall) Last++;
	Late = First / 4.f;
	Best = Top / 4.f;
	Early = Last / 4.f;
}

float FRules::Fits(float Ahead) const
{
	const float At = Ahead * 4;
	const int32 Low = FMath::FloorToInt(At);
	if (Ahead < 0 || Peak <= 0 || Low + 1 >= Curve.Num()) return 0;
	return FMath::Lerp(Curve[Low], Curve[Low + 1], At - Low) / Peak;
}

void FRules::ReadComing()
{
	RfTimer Raw[16];
	const int32 Count = Library().Timers(Handle, Raw, UE_ARRAY_COUNT(Raw));
	Coming.Reset();
	for (int32 i = 0; i < Count; i++) Coming.Add({ Text(Raw[i].Name), Raw[i].School, (ECall)Raw[i].Call, Raw[i].At, *Text(Raw[i].Spell) });
	// The boss changes at a share of his health, so the time is a guess from how fast it has gone so far.
	const RfUnit* Boss = Units.FindByPredicate([](const RfUnit& U) { return U.Role == RoleBoss; });
	if (!Boss || State.NextPhaseCall < 0 || State.NextPhase <= 0 || Clock() < 8) return;
	const float Left = Boss->Hp / Boss->MaxHp, Rate = (1 - Left) / Clock();
	const float In = Rate > 0 ? (Left - State.NextPhase) / Rate : 1000;
	if (In < 0 || In > 25) return;
	Coming.Add({ FString::Printf(TEXT("Helpers at %.0f%%"), State.NextPhase * 100), 5, (ECall)State.NextPhaseCall, State.Time + In });
	Coming.StableSort([](const FComing& A, const FComing& B) { return A.At < B.At; });
}

bool FRules::Call(ECall Kind)
{
	const bool bHeard = Library().Call(Handle, (int32)Kind) == 1;
	if (!bHeard) return false;
	Library().Calls(Handle, CallAt, UE_ARRAY_COUNT(CallAt));
	ReadAnswer();
	return true;
}

void FRules::ReadAnswer()
{
	const FLibrary& L = Library();
	L.State(Handle, &State);
	Events.SetNumUninitialized(State.Events, EAllowShrinking::No);
	Events.SetNum(FMath::Max(0, L.Events(Handle, Events.GetData(), Events.Num())), EAllowShrinking::No);
}

void FRules::Order(const FString& Who, int32 Kind, FVector2f Point, const FString& Target)
{
	const FTCHARToUTF8 TargetText(*Target);
	if (Library().Order(Handle, TCHAR_TO_UTF8(*Who), Kind, Point.X, Point.Y, Target.IsEmpty() ? nullptr : TargetText.Get()) < 0)
		UE_LOGF(LogRules, Warning, "Order refused: %ls", *Library().Why());
	ReadAnswer();
}

const FString& FRules::Text(int32 Number)
{
	static TMap<int32, FString> Known;
	if (const FString* Found = Known.Find(Number)) return *Found;
	char Room[512] = {};
	Library().Text(Number, Room, sizeof(Room));
	return Known.Add(Number, UTF8_TO_TCHAR(Room));
}

#if WITH_DEV_AUTOMATION_TESTS
IMPLEMENT_SIMPLE_AUTOMATION_TEST(FRulesTest, "Raid.Rules.FightsRunToTheEnd", EAutomationTestFlags::EditorContext | EAutomationTestFlags::EngineFilter)

bool FRulesTest::RunTest(const FString&)
{
	const TCHAR* Bosses[] = { TEXT("morvane"), TEXT("ysolde"), TEXT("gravemaw"), TEXT("voltharax") };
	const int32 Sizes[] = { 5, 10, 20, 40 };
	for (int32 i = 0; i < 4; i++)
	{
		TUniquePtr<FRules> Rules = FRules::Start(Bosses[i], 0, Sizes[i], 7);
		if (!TestTrue(TEXT("the fight starts"), Rules.IsValid())) return false;
		TestEqual(TEXT("everybody is there"), Rules->Units.Num(), Sizes[i] + 1);
		TestEqual(TEXT("the boss is who we asked for"), FRules::Text(Rules->Units[Sizes[i]].Kind), FString(Bosses[i]));
		const double Began = FPlatformTime::Seconds();
		int32 Steps = 0;
		while (Rules->Step(true) && Steps < 20000) Steps++;
		TestTrue(TEXT("it ends"), Rules->State.Over != 0);
		AddInfo(FString::Printf(TEXT("%s, %d raiders: %s after %.0f s, %.4f ms a step"), Bosses[i], Sizes[i], Rules->State.Won ? TEXT("won") : TEXT("lost"), Rules->State.Time, (FPlatformTime::Seconds() - Began) * 1000 / Steps));
	}
	for (const RfClass& Class : FPractice::Classes())
	{
		TUniquePtr<FRules> Yard = FRules::StartPractice(FRules::Text(Class.Id), FString(), 3, 1);
		if (!TestTrue(TEXT("somebody practises"), Yard.IsValid())) return false;
		TestTrue(TEXT("and can do something"), Yard->Actions().Num() > 3);
	}
	AddExpectedError(TEXT("There is no boss"), EAutomationExpectedErrorFlags::Contains, 1);
	TestFalse(TEXT("nonsense is refused"), FRules::Start(TEXT("nobody"), 0, 5, 1).IsValid());
	return true;
}
#endif
