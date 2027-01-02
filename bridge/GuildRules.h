// The guild between fights as C functions: raiders, gear, the chest, levels, quests and the merchant. See RaidRules.h for how names and errors work.
// There is one guild at a time. Everything that changes it also saves it. Use the game thread.
#pragma once
#include <stdint.h>

#ifdef __cplusplus
extern "C" {
#endif

// Main: 0 any, 1 strength, 2 agility, 3 intellect. A class uses exactly one of them.
// Power is how much of its main stat: "+1 Strength". One point is 1% more base damage and healing. For a raider it includes 1 point per 5 XP, rounded. On an item for any class
// it counts as the main stat of whoever wears it. Crit and Haste are in percent, one Stamina is 1.5% more health,
// and one spirit is one more mana a minute.
// Xp counts from the last level, out of XpNeeded, which is 0 at the highest. Points are free skill points. Undecided is how many things
// wait for the player: skill points to spend and open talent rows without a choice. InParty 0 is the bench. Fee is what hiring them costs.
// Mood runs from 0 to 1: below 0.4 unhappy, above 0.7 happy. Role as in RfUnit. Class is the id, as in RfUnit.Kind.
// Trait is the name of the one thing that sets them apart from others of their class, and TraitText what it does.
// InRaid 1: comes along to raids. That is separate from the party, which fights the bosses made for five.
// Group is the party they are in: 1 the player's (the same as InParty), 2 or more another one, 0 none. See RfGroup.
// Tier is how good a player they are, whatever they wear: 0 weak, 1 solid, 2 a star. TierName is the word for it. Rotation is how well they play their
// class and Footwork how well they move, both 0 to 100, and 60 is usual. The lines "rotation" and "footwork" of rf_guild_stats say what that means.
// Stays, for recruits: they are gone from the board after so many wins.
// Own 1: the raider the player made, see "their own raider" below. Nobody can let them go, so do not offer it.
// Outfit is which look of the class they wear, for good: 0 is the usual one, and no two of a class have the same number.
typedef struct RfMember { int32_t Id, Name, Class, Role, Main, Power, Crit, Stamina, Spirit, Kills, Deaths; float Mood; int32_t Level, Xp, XpNeeded, Points, Undecided, InParty, Fee, Temper, Outfit, Trait, TraitText, InRaid, Group, Haste, Tier, TierName, Rotation, Footwork, Stays, Own, TrinketText, GearTenths, GearGuide; } RfMember;

// Slot: 0 weapon, 1 upper armour, 2 lower armour, 3 ring, 4 trinket.
// Power and the four secondary stats share a budget set by level and quality. Zero means absent.
// Kind, for weapons: 1 shield (with sword or mace), 2 two-hander, 3 blades (a pair), 4 bow, 5 staff; otherwise 0. Armour is plate for strength,
// leather for agility, cloth for intellect. Look names the picture: the boss, then what it is, such as "brannoch_shield", "ashka_leather_upper",
// "osric_ring_2", "brannoch_trinket_1". Without a picture of its own, take the general one for what comes after the boss.
// Price is what the merchant asks for it on his shelf, and what he pays for it anywhere else.
// Quality is the colour: 1 green (main stat only), 2 blue (with a bonus), 3 purple (trinket). Armour is percent base health. Text describes trinkets and matching effects.
typedef struct RfItem { int32_t Id, Name, Slot, Quality, Main, Power, Crit, Stamina, Spirit, Haste, Text, From, Kind, Look, Price, Level, Armour; } RfItem;

// What an item from the chest or the shelf would mean for one raider. CanWear 0 or 1. Gain compares it with what they wear, above 0 is better.
// Show signed stat changes (Power uses the wearer's main stat) and Armour. GearGuide explains the class tradeoff.
// Damage, Healing and Survival are estimates for analysis. Gain is for automatic distribution.
// Trade names the effects gained and lost. TrinketText describes the equipped trinket. GearTenths includes empty slots.
typedef struct RfGain { int32_t Member, CanWear, Gain, Power, Crit, Stamina, Spirit, Haste, Trade, Armour; float Damage, Healing, Survival; } RfGain;

// Loads the guild from this file (UTF-8 path), or founds one. Answers 1 loaded, 0 new, 2 new because the file was damaged (it is kept as .broken).
typedef int32_t (*rf_guild_open_t)(const char* Path);
// What is in such a file, for choosing between several. It changes neither the file nor the guild that is open. Answers 1, or 0 if the file is damaged.
// Own is the name of the raider the player made, or 0. Level is the highest of any raider, Bosses how many are beaten, each difficulty counts.
typedef struct RfSave { int32_t Name, Own, Raiders, Level, Gold, Bosses, Hall; } RfSave;
typedef int32_t (*rf_guild_peek_t)(const char* Path, RfSave* Into);
// Like rf_start, but with the guild's party, or its raid if the boss is one for raids. Fails if the boss is still locked, see RfRung.
// They have their gear, training and what was bought for the fight. Answers a fight for all the functions in RaidRules.h.
typedef int32_t (*rf_guild_fight_t)(const char* Boss, int32_t Difficulty, int32_t Seed, int32_t Waits);
// Books a fight from rf_guild_fight: loot, moods, kills. Call it before rf_end, also when the player walks out, which counts as a wipe.
// Writes the new items and answers how many there are. A second call changes nothing and answers 0.
typedef int32_t (*rf_guild_finish_t)(int32_t Fight, RfItem* Into, int32_t Room);
typedef int32_t (*rf_guild_members_t)(RfMember* Into, int32_t Room);
// What lies in the chest, best first.
typedef int32_t (*rf_guild_chest_t)(RfItem* Into, int32_t Room);
// What a raider wears, by slot. Also for those of the rival guild.
typedef int32_t (*rf_guild_worn_t)(const char* Member, RfItem* Into, int32_t Room);
// Weapons this raider could win along the way, from the first boss to the last raid. Only to show how gear gets better: nobody has them.
typedef int32_t (*rf_guild_path_t)(const char* Member, RfItem* Into, int32_t Room);
// Everybody in the order of rf_guild_members, for one item from the chest or the shelf.
typedef int32_t (*rf_guild_gains_t)(const char* Item, RfGain* Into, int32_t Room);
// Hands an item over, for good. What they wore turns into gold. Answers 1, or 0 if they cannot wear it.
typedef int32_t (*rf_guild_give_t)(const char* Item, const char* Member);

// Everything in the chest at once, each to whoever has the lowest item level of all in the guild who gain by it. Answers how many found somebody.
typedef int32_t (*rf_guild_share_t)(void);
// Really 0 returns the recipient id while reversible. Really 1 undoes only this item.
typedef int32_t (*rf_guild_undo_item_t)(const char* Item, int32_t Really);
// Takes back one award, even after auto-assign. Really 0 only asks whether
// there is something to take back. Answers 1, or 0 if not.
typedef int32_t (*rf_guild_undo_t)(int32_t Really);
// The player leaves the screen where things are handed out: nothing can be taken back any more. A new fight, buying, selling and letting go do that too.
typedef int32_t (*rf_guild_settle_t)(void);

// ---- the town ----
// Everything that can be refused answers 1 if it was done and 0 if not (too little gold, no points, no room). -1 is a mistake in the call.

// CanSwap: a quest can still be sent back before the next fight. Warning is what to say before leaving, such as "Nobody can heal.", or 0.
// BestCall: how many seconds before a mechanic a call helps this party most.
// The guild lives in a hall, 0 to 2. MostRaiders is how many fit in, and it grows with the hall. RaidSize is how many go on a raid: 0 (no raids yet), 10
// or 20. InRaid, RaidWarning and RaidBestCall are for the raid what InParty, Warning and BestCall are for the party.
// NextHall is the name of the next one, or 0 in the last. It costs NextPrice and has room for NextRoom raiders and raids of NextRaid. NextNeeds says
// what has to happen first, such as "Beat 4 bosses first.", or is 0.
// Groups: how many parties of five can go out at once, with the player's, and NextGroups how many in the next hall. Leaders of MostLeaders co-leaders are
// hired. Reached is the highest stage of a boss they have beaten.
// CanMakeOwn 1: the player has not made a raider of their own yet. MostRaiders and NextRoom count one more once they have.
typedef struct RfTown { int32_t Name, Gold, Raiders, MostRaiders, InParty, PartySize, CanSwap, Warning; float BestCall; int32_t InRaid, RaidSize, RaidWarning; float RaidBestCall; int32_t Hall, HallName, NextHall, NextPrice, NextNeeds, NextRoom, NextRaid, NextGroups, Groups, Leaders, MostLeaders, Reached, CanMakeOwn, Drafting, HallTour; } RfTown;
// The last fight. Gold is for the win, QuestGold for the Quests finished with it, Sold for old things nobody had a use for. Xp is for each
// who fought, the bench gets half. LevelUps are member ids with commas between, or 0. BossLeft is its share of health.
// Shared is what the co-leader took, already taken off Gold.
// Bounty is the part of Gold for being the first guild to beat this boss, or 0. Others: how many other parties fought, see rf_guild_others.
// ManagerLevel is the level the player reached as a manager with this fight, or 0. See "the manager" below.
typedef struct RfReport { int32_t Won, First, Gold, QuestGold, Sold, Xp, Quests, LevelUps; float Seconds, BossLeft; int32_t Shared, Bounty, Others, ManagerLevel; } RfReport;
// A line on somebody's sheet. Value is text, such as "+3" or "4%". Means explains the stat, Now says what it does for this raider in real
// numbers. Habit 1: how they play. Those with a DrillPrice above 0 can be improved for gold, and AfterDrill is what Now would become.
typedef struct RfStat { int32_t Id, Name, Value, Means, Now, Habit, DrillPrice, AfterDrill; } RfStat;
// Text has the numbers with gear and training in them, Next is the same one rank higher, or 0. MostRanks 0: cannot be trained at all.
typedef struct RfSkill { int32_t Id, Name, School, Rank, MostRanks, CanTrain, Text, Next; } RfSkill;
// A talent. Rows have one, two or three. One of each row can be Chosen once the row is Open, which happens at level OpensAt. The talent of a row with
// only one is Chosen by itself when the row opens, and stays.
typedef struct RfPick { int32_t Id, Name, Text, Row, Chosen, Open, OpensAt; } RfPick;
// Counts 1: show Done of Goal.
typedef struct RfQuest { int32_t Id, Name, Text, Gold, Counts, Done, Goal; } RfQuest;
// What the merchant always has. Bought: it is packed for the next fight and cannot be bought twice.
typedef struct RfOffer { int32_t Id, Name, Text, Price, Bought; } RfOffer;

// Somebody who leads the raid for the player: calls, orders and positions. Fee is paid once, Share is percent of the gold for each win, and
// neither grows when they learn something. Text describes them in a few sentences. Best and Blind are calls, as in RfTimer: what they have an eye
// for and what they miss. Blind is the same as Best when they miss nothing in particular, so do not show it then. Attention: 0 to 1, the share of
// things they react to. Late: seconds they are slower. Off: seconds their calls miss the best moment. Cool: how much rage their calls cost, 1 is
// normal and less is better. All of them with drills and talents. Comes 0: hired, but stays home. Xp of XpNext to the next Level, and XpNext is 0
// at the highest. Undecided: open rows of talents without a choice.
// Group is the party they lead: 1 the player's and the raid (the same as Comes), 2 or more another one, 0 none.
typedef struct RfLeader { int32_t Id, Name, Temper, Text, Fee, Share, Hired, Comes, Best, Blind; float Attention, Late, Off, Cool; int32_t Level, Xp, XpNext, Undecided, Group, Booking, FightsLeft, Guest; } RfLeader;

typedef int32_t (*rf_guild_town_t)(RfTown* Into);
// Answers 1, or 0 if there was no fight since the game started.
typedef int32_t (*rf_guild_report_t)(RfReport* Into, RfQuest* Quests, int32_t Room);
// The next three also work for recruits and for the raiders of the rival guild.
typedef int32_t (*rf_guild_stats_t)(const char* Member, RfStat* Into, int32_t Room);
typedef int32_t (*rf_guild_skills_t)(const char* Member, RfSkill* Into, int32_t Room);
typedef int32_t (*rf_guild_talents_t)(const char* Member, RfPick* Into, int32_t Room);
// Chooses a talent instead of the other one in its row, or drops it if it was chosen. Free.
typedef int32_t (*rf_guild_learn_t)(const char* Member, const char* Talent);
// Spends a skill point on a spell. rf_guild_unlearn gives all of them back, free.
typedef int32_t (*rf_guild_train_t)(const char* Member, const char* Spell);
typedef int32_t (*rf_guild_unlearn_t)(const char* Member);
// Pays for a drill. Habit is an RfStat.Id with a DrillPrice.
typedef int32_t (*rf_guild_drill_t)(const char* Member, const char* Habit);
typedef int32_t (*rf_guild_shop_t)(RfOffer* Into, int32_t Room);
// Items the merchant has just now. New ones after every win.
typedef int32_t (*rf_guild_shelf_t)(RfItem* Into, int32_t Room);
// An RfOffer.Id, or an RfItem.Id from the shelf. The item then lies in the chest.
typedef int32_t (*rf_guild_buy_t)(const char* What);
// Buys an RfItem.Id from the shelf straight for a raider, for good. Answers 0 if there is too little gold or they cannot wear it.
typedef int32_t (*rf_guild_buy_for_t)(const char* Item, const char* Member);
// Something from the chest. Answers the gold.
typedef int32_t (*rf_guild_sell_t)(const char* Item);
typedef int32_t (*rf_guild_quests_t)(RfQuest* Into, int32_t Room);
typedef int32_t (*rf_guild_swap_t)(const char* Quest);
// Comes 1: into the party. 0: onto the bench. Answers 0 if the party is full.
typedef int32_t (*rf_guild_pick_t)(const char* Member, int32_t Comes);
typedef int32_t (*rf_guild_rename_t)(const char* Name);
// Moves into the next hall. Answers 0 if there is too little gold or something else is missing.
typedef int32_t (*rf_guild_grow_t)(void);
// Like rf_guild_pick, for the raid. Somebody can be in both.
typedef int32_t (*rf_guild_raid_pick_t)(const char* Member, int32_t Comes);
// Picks the best raid there is, with enough tanks and healers. Also happens by itself after moving, and new raiders join while there is room.
typedef int32_t (*rf_guild_raid_fill_t)(void);
// Who would like to join, five of the many in the pool. New faces after every win.
typedef int32_t (*rf_guild_recruits_t)(RfMember* Into, int32_t Room);
typedef int32_t (*rf_guild_hire_t)(const char* Recruit);
// They go back into the pool, where the rival guild may find them. They take their gear along. Answers 0 if only five are left.
typedef int32_t (*rf_guild_dismiss_t)(const char* Member);
// The hired ones first, whoever leads for the player at the top, then a cheap one and a good one for hire. A new cheap one after every win, a new good
// one after every third. Guests leave after one fight. Expired contracts stay for renewal.
typedef int32_t (*rf_guild_leaders_t)(RfLeader* Into, int32_t Room);
// Answers 0 if there is too little gold or MostLeaders are hired already. They lead the first other party that has people and no leader, or else the
// player's, and whoever led that one is free.
// Visit 0..5 clears that station's red marker, 6 dismisses the welcome.
typedef int32_t (*rf_guild_visit_t)(int32_t Station);
// Book the next fight, or hire/renew for ten fights.
typedef int32_t (*rf_guild_leader_book_t)(const char* Leader);
typedef int32_t (*rf_guild_leader_hire_t)(const char* Leader);
// Like rf_guild_stats and rf_guild_talents, for an RfLeader.Id. They work for those for hire too, but only hired ones can learn.
typedef int32_t (*rf_guild_leader_stats_t)(const char* Leader, RfStat* Into, int32_t Room);
typedef int32_t (*rf_guild_leader_talents_t)(const char* Leader, RfPick* Into, int32_t Room);

// ---- the pool and the rival guild ----

// The raiders without a guild, by role. Whoever is on a board just now is not counted. Seeks: the role the guild asks for, as in RfUnit, or -1.
typedef struct RfPool { int32_t Free, Tanks, Healers, Melee, Ranged, Seeks; } RfPool;
// The other guild. It has a fight of its own whenever a fight is booked, recruits from the same pool, and plays by the same rules. Leader is the name
// of its raid leader. Bosses is how many there are with all difficulties, and OurBosses and TheirBosses how many each has beaten. Firsts: how many of
// those each beat before the other. Power (as in RfMember) and Level are averages of the party. Hall
// is the name of theirs, and RaidSize how many of them go on a raid.
typedef struct RfRival { int32_t Name, Motto, Leader, LeaderLevel, Raiders, Bosses, OurBosses, TheirBosses, OurFirsts, TheirFirsts, OurPower, TheirPower; float OurLevel, TheirLevel; int32_t Hall, RaidSize; } RfRival;
// One boss in one difficulty (0 normal, 1 heroic, 2 mythic), in the order of the ladder. Best is the smallest share of health it was left with: 0 beaten,
// 1 never tried. First: 1 we beat it first, 2 they did, 0 nobody has. IsRaid 1: the raid fights it, not the party. Locked says why it cannot be fought
// yet, such as "Raids need a Longhouse." or "A raid takes 10 people, and you have 8.", or is 0.
// Stage is the level a party should have for it, with most of the gear from the stage before, and also the Power of its items. Pays: how many percent of
// the gold a win still brings: 100, 50 one stage below what the guild has Reached or after six wins, and 0 below that or after twelve.
// Without gold, quests that are not about one boss do not count either. Experience goes by the level of each raider: all of it at their level or above, half
// one stage below, then none. Gold is what a win brings now, without quests and before a co-leader's share, and Bounty what comes on top for the first of the two guilds, or
// 0 once one has beaten it. Place names the dungeon the boss belongs to, such as "Quarry and Mire", and Size is how many raiders it is made for. Power is what
// everybody should have in RfMember.Power, which is that level and four of five items from the stage before.
typedef struct RfRung { int32_t Boss, Name, Difficulty, OurWins, TheirWins; float OurBest, TheirBest; int32_t First, IsRaid, Locked, Stage, Pays, Gold, Bounty, Place, Size, Power; } RfRung;
// One round of fights: how many bosses each had beaten after it, and the fight the rival had in it. Left is what was left of the boss.
typedef struct RfRound { int32_t Ours, Theirs, Boss, Name, Difficulty, Won; float Left; int32_t Round, OurBoss, OurWin; float OurLeft; } RfRound;
// Kind: 0 news, 1 good, 2 bad, 3 loot, 4 about the rival.
typedef struct RfReview { int32_t Target, Effect, Healer, Result; float At, Delay; } RfReview;
typedef int32_t (*rf_review_t)(int32_t Fight, int32_t Pull, RfReview* Into, int32_t Room);
typedef struct RfPast { int32_t Name, Class, Index, Won, Hits, Crits, Casts; float Seconds, Amount, Wasted, Largest; } RfPast;
// Negative pull lists fights. Negative who lists raiders. Otherwise returns ability totals for that raider.
typedef int32_t (*rf_guild_history_t)(int32_t Pull, int32_t Kind, int32_t Who, RfPast* Into, int32_t Room);
typedef struct RfNews { int32_t Kind, Text; } RfNews;

typedef int32_t (*rf_guild_pool_t)(RfPool* Into);
// Asks for a role, or -1 for anybody. Counts from the next new faces on: three of the five then have it. Answers 0 if nothing changed.
typedef int32_t (*rf_guild_seek_t)(int32_t Role);
typedef int32_t (*rf_guild_rival_t)(RfRival* Into);
// The party comes first. InParty says who.
typedef int32_t (*rf_guild_rival_members_t)(RfMember* Into, int32_t Room);
typedef int32_t (*rf_guild_ladder_t)(RfRung* Into, int32_t Room);
// The latest rounds, oldest first. The last one is the round of the fight that was just booked.
typedef int32_t (*rf_guild_rounds_t)(RfRound* Into, int32_t Room);
// What happened, newest first.
typedef int32_t (*rf_guild_news_t)(RfNews* Into, int32_t Room);
// The end of the story for a page of its own, from top to bottom, all of Kind 0. Answers 0 lines unless it was told and nobody has read it yet. Anyway 1: always
// gives the lines, to look at the page.
typedef int32_t (*rf_guild_ending_t)(RfNews* Into, int32_t Room, int32_t Anyway);
// The player has read it, and it does not come back. Answers 0 if there was nothing to read.
typedef int32_t (*rf_guild_end_read_t)(void);

// ---- several parties at once ----

// One party of five. Number 1 is the player's. The others fight at the same time as the player, unseen, when the fight is booked. Boss is where they go,
// with its Name and Stage: Chosen 1 by the player, 0 by themselves (something the guild has beaten before that fits their level). Boss is 0 for the
// player's party. Leader is the id of their co-leader, or 0. Warning says why they stay at home, such as "2 more, or they stay at home.", or is 0. If one
// of them fights in the player's raid, the whole party stays at home too. Power and Level are averages.
typedef struct RfGroup { int32_t Number, Members, Boss, Name, Stage, Chosen, Leader, LeaderName, Warning, Power; float Level; } RfGroup;
// How another party did while the player fought. The same as in RfReport. Items is how many things they brought to the chest.
typedef struct RfOther { int32_t Group, Boss, Name, Won; float Left; int32_t Gold, Shared, Xp, Items, LevelUps, Leader; } RfOther;

typedef int32_t (*rf_guild_groups_t)(RfGroup* Into, int32_t Room);
// Puts a raider into a party, out of the one they were in. 0: into none. Answers 0 if it is full or there is no such party yet.
typedef int32_t (*rf_guild_assign_t)(const char* Member, int32_t Group);
// The best five for a party. The player's takes them from everybody, others from those who are in none. 0: all parties and the raid. Answers 0 without a
// tank or a healer.
typedef int32_t (*rf_guild_fill_t)(int32_t Group);
// Sends party 2 or higher to a boss for five, or with "" lets them choose.
typedef int32_t (*rf_guild_group_boss_t)(int32_t Group, const char* Boss);
// The other parties in the last fight.
typedef int32_t (*rf_guild_others_t)(RfOther* Into, int32_t Room);
// Gives a hired co-leader a party to lead, 1 is the player's and the raid, 0 none. Whoever led it before is free.
typedef int32_t (*rf_guild_leader_lead_t)(const char* Leader, int32_t Group);
// Pays for a drill of a hired co-leader. Habit is an RfStat.Id with a DrillPrice. And chooses a talent for them instead of the other one in its row, or drops
// it if it was chosen, which is free.
typedef int32_t (*rf_guild_leader_train_t)(const char* Leader, const char* Habit);
typedef int32_t (*rf_guild_leader_teach_t)(const char* Leader, const char* Talent);
// For good, without the fee.
typedef int32_t (*rf_guild_leader_dismiss_t)(const char* Leader);

// Zero draws volunteers for a new guild. Otherwise a bit per member selects the five.
typedef int32_t (*rf_guild_draft_t)(int32_t Picks);

// ---- their own raider ----
typedef int32_t (*rf_guild_own_talents_t)(const char* Class, const char* Trait, RfPick* Into, int32_t Room);
typedef int32_t (*rf_guild_own_skills_t)(const char* Class, const char* Trait, RfSkill* Into, int32_t Room);
// The player makes one raider per guild, whenever RfTown.CanMakeOwn is 1: a name, a class from rf_classes, a look of that class, a trait, and 8 points on
// five habits, at most 4 on one. Points is always five numbers, in this order: rotation, footwork, awareness, discipline, composure. They start weak and get
// better at all five in every fight they are in, faster where the points went. On the bench they do not. They never leave.

// The traits this class can have. Row is always 0.
typedef int32_t (*rf_guild_own_traits_t)(const char* Class, struct RfTalent* Into, int32_t Room);
// The five habits with these points, also when not all of them are spent yet: Value, what it Means, and what it means Now. The same order as Points.
typedef int32_t (*rf_guild_own_stats_t)(const char* Class, const int32_t* Points, RfStat* Into, int32_t Room);
// Why there cannot be somebody of this name and look, such as "There is a Cruella already.", or 0. The name is UTF-8, 2 to 12 letters.
typedef int32_t (*rf_guild_own_problem_t)(const char* Name, const char* Class, int32_t Outfit);
// They join, on the bench if the party is full. Answers 1, or 0 if there is a problem. Outfit is the number of the look, as in RfMember.
typedef int32_t (*rf_guild_own_make_t)(const char* Name, const char* Class, const char* Trait, int32_t Outfit, const int32_t* Points);

// ---- the manager ----
// The player has a level too, and learns from every fight they lead like a raider who is in it. Each level gives a point for the talents, 9 in all. What is
// learned stays: there is no way to get a point back, so ask before spending one.

// Xp counts from the last level, out of XpNeeded, which is 0 at the highest. Points are free. CanSpend 0: nothing is left that a point could go into.
typedef struct RfManager { int32_t Level, Xp, XpNeeded, Points, Spent, CanSpend; } RfManager;
// One talent. Branch: 0 the fight, 1 the purse, 2 the roster, and Spent is how many points are in it. Row is 0 to 3, open once Needs points are in the branch.
// Two in one row exclude each other: RuledOut 1 if the other one was chosen. Rank of MostRanks. Text says what it does now, or at rank 1 if it is not learned yet,
// and Next what one more rank would make of it, or is 0. CanLearn 1: a point can go into it now.
typedef struct RfManagerTalent { int32_t Id, Name, Text, Next, Branch, Row, Rank, MostRanks, Needs, Spent, RuledOut, CanLearn; } RfManagerTalent;
typedef int32_t (*rf_guild_manager_t)(RfManager* Into);
// Branch by branch, each from its first row to the last.
typedef int32_t (*rf_guild_manager_talents_t)(RfManagerTalent* Into, int32_t Room);
// Spends a point, for good. Answers 1, or 0 if that is not possible.
typedef int32_t (*rf_guild_manager_learn_t)(const char* Talent);

#ifdef __cplusplus
}
#endif
