using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Underworld.Scenarios;

/// <summary>
/// Runs gameplay scenarios inside the real game, one game per process:
///
///   Godot --headless --fixed-fps 60 --path . res://tests/godot/scenarios/scenario_runner.tscn \
///     -- --game uw1|uw2 --scenarios a,b|--all --temp-home TMP [--uw1-dir D] [--uw2-dir D]
///        [--order reverse|shuffle:SEED]
///
/// Run it through tests/scenarios.sh, which gives Godot a temporary HOME and passes it as
/// --temp-home. The runner refuses to run unless Godot's user data folder is inside --temp-home,
/// so it cannot touch the player's own settings.json, and it runs the game from a temporary game
/// folder it builds there (TempGameFolder), so a save cannot land in the real game folder.
///
/// Per scenario: point the game at the data the way LaunchMenu.OnLaunchInput does (without
/// its Save), install a seeded BorlandRandSource, instantiate Underworld.tscn, stop the intro
/// cutscene that main.StartGame queues, start a new game the way main.LaunchUWDemo does
/// (playerdat.InitEmptyPlayer, the demo's stand-in stats, uimanager.JourneyOnwards("DATA")),
/// then Setup, Act, Assert.
///
/// Before each scenario StaticStateGuard puts the game's static fields back to the values this
/// process had before its first scenario, so a scenario cannot depend on what an earlier one
/// left (see StaticStateGuard and the README). Environment: SCENARIO_STATE_REPORT=1 prints
/// "STATE" lines naming the statics each scenario left changed and those that differ at the
/// start of a scenario from the first one's start; SCENARIO_STATE_GUARD=0 turns the restore off,
/// to see which of those the guard is covering. --order runs the scenarios in reverse, or
/// shuffled by a seed, to show they do not depend on their order.
/// Prints "SCENARIO game/name PASS|FAIL reason|SKIP reason" per scenario and a final
/// "GODOT-TEST-VERDICT PASS|FAIL|SKIP". Godot's exit status is not to be trusted; the lines are
/// the result.
/// </summary>
public partial class ScenarioRunner : Node
{
    /// <summary>Every scenario. InAll false: run only when named (the harness's negative control).</summary>
    static readonly (Func<Scenario> Make, bool InAll)[] Registry =
    {
        (() => new ClockRuns(), true),
        (() => new SkillCheckSeeded(), true),
        (() => new NewGameStart(), true),
        (() => new NewGameRecord(), true),
        (() => new NewGameAfterGameView(), true),
        (() => new ExperienceLoss(), true),
        (() => new ExperienceGain(), true),
        (() => new SleepPassesTime(), true),
        (() => new GaramonBurial(), true),
        (() => new GaramonDeathClearsTalismans(), true),
        // batch A: combat and critters
        (() => new SwingChargeResets(), true),
        (() => new CritterMeleeChoice(), true),
        (() => new NpcCastNeedsSlot(), true),
        (() => new NpcShotFrameFour(), true),
        (() => new NpcMeleeFrameFour(), true),
        (() => new FleeingCritterSteers(), true),
        (() => new CritterFlees(), true),
        (() => new CritterAttackFrames(), true),
        (() => new AttackFindTarget(), true),
        (() => new AlliesJoinFight(), true),
        (() => new AlliesWearOff(), true),
        (() => new WanderingMonsters(), true),
        (() => new SpecialDeathsUW2(), true),
        (() => new PoisonWeaponDamage(), true),
        (() => new CombatEquipmentWear(), true),
        (() => new CritterLineOfSight(), true),
        (() => new PathsFreedOnLevelChange(), true),
        (() => new Uw1NpcSequences(), true),
        (() => new CritterFollow(), true),
        // batch B: player and magic rules
        (() => new SmiteUndeadRule(), true),
        (() => new SmiteFloatSkull(), true),
        (() => new KillExperience(), true),
        (() => new SkillPointGain(), true),
        (() => new LoreSkillRecord(), true),
        (() => new QuestFlagOperations(), true),
        (() => new NaturalHealing(), true),
        (() => new PlayerArmour(), true),
        (() => new ItemProtection(), true),
        (() => new SleepNight(), true),
        (() => new SleepKillornCrash(), true),
        (() => new SleepInVoid(), true),
        (() => new Uw1SleepMessages(), true),
        (() => new DreamChoice(), true),
        (() => new MapAreaRadius(), true),
        (() => new BritanniaSpellCircle(), true),
        (() => new AcademyManaLevel(), true),
        (() => new SlowTickInterval(), true),
        (() => new TargetedSpellMana(), true),
        (() => new TargetedSpellWaived(), true),
        (() => new Uw1CastingCheck(), true),
        (() => new SummonMonsterLevel(), true),
        (() => new CarryCapacity(), true),
        (() => new CollisionMapEdge(), true),
        (() => new VisionMapEdge(), true),
        (() => new PlayerComputeMana(), true),
        (() => new LightBurnRates(), true),
        (() => new LightOnQuality(), true),
        (() => new LightStackInSlot(), true),
        (() => new RepairCriticalFailure(), true),
        (() => new Uw1CreateObjectTrap(), true),
        (() => new Uw1SoundsDatLength(), true),
        (() => new Uw1AreaSpells(), true),
        (() => new AreaSpellArea(), true),
        (() => new Uw1Class7Ahead(), true),
        (() => new SpellRefusedNoMagic(), true),
        (() => new MindSpells(), true),
        (() => new CreatedObjectFineY(), true),
        // end batch B
        // batch C
        (() => new TimeOfDayHourlyStep(), true),
        (() => new NewGameTimeOfDay(), true),
        (() => new RepairTime(), true),
        (() => new RepairFate(), true),
        (() => new ObjectGarbageCollect(), true),
        (() => new PickupSplitFull(), true),
        (() => new PickupSplitCopy(), true),
        (() => new PickupWeight(), true),
        (() => new TheftOwnerMask(), true),
        (() => new MoveHowMany(), true),
        (() => new ScrollEscapes(), true),
        (() => new JailTerm(), true),
        (() => new AltarasWand(), true),
        (() => new ScdSetQuestBit(), true),
        (() => new ScdBlockWriteBack(), true),
        (() => new ScdHourlyStepWriteBack(), true),
        (() => new QbertGate(), true),
        (() => new CastleSchedule(), true),
        (() => new HackSetAllClocks(), true),
        (() => new EnchantWeaponTier(), true),
        (() => new EnchantRechargeWand(), true),
        (() => new GivePtrNpc(), true),
        (() => new GiveMergeCoins(), true),
        (() => new GiveToNpcAllOrNone(), true),
        (() => new EndBarter(), true),
        (() => new BarterNearPut(), true),
        (() => new BarterAcceptDeal(), true),
        (() => new BarterAssessValue(), true),
        (() => new BarterInit(), true),
        (() => new BarterSlotsAndValuation(), true),
        (() => new BarterSetupAndDemand(), true),
        (() => new TakeFromNpcNear(), true),
        (() => new TrapChainFlow(), true),
        (() => new TeleportOccupied(), true),
        (() => new TeleportCritter(), true),
        (() => new SleepAmbush(), true),
        (() => new CritterGoesHome(), true),
        (() => new MissImpactSound(), true),
        (() => new NewPlayerPos(), true),
        (() => new WallHitSound(), true),
        (() => new CanPlace(), true),
        (() => new WeaponEachSwing(), true),
        (() => new MissileBodyLocation(), true),
        (() => new SilverTreeResurrection(), true),
        (() => new GemResurrection(), true),
        (() => new VoidAutomap(), true),
        (() => new PlayerLost(), true),
        (() => new TybalTalkTrap(), true),
        (() => new XTrapsValueRange(), true),
        (() => new NumberedVariableRanges(), true),
        (() => new MenuMusicRepeat(), true),
        (() => new Uw1EndgameEffects(), true),
        (() => new RingSlotRule(), true),
        (() => new CastleScheduleWhoami8F(), true),
        (() => new CreateObjectTrapPutAt(), true),
        (() => new Uw1SetVariableQuestBit(), true),
        (() => new MessagesAndSounds(), true),
        (() => new DragonChoice(), true),
        (() => new AltarasWandCutLine(), true),
        (() => new RepelUndeadSquare(), true),
        (() => new RepairDebrisAndCastMessages(), true),
        // batch D: guards
        (() => new GuardEat(), true),
        (() => new GuardLight(), true),
        (() => new GuardPickupDrop(), true),
        (() => new GuardDoor(), true),
        (() => new GuardSwitch(), true),
        (() => new GuardTalk(), true),
        (() => new GuardWalk(), true),
        (() => new GuardLevelChange(), true),
        (() => new GuardSaveLoad(), true),
        (() => new GuardMelee(), true),
        // issue #69
        (() => new Uw2AutomapSaved(), true),
        // issue #120
        (() => new ObjectCastCooldown(), true),
        // issue #117
        (() => new DoCollisionEntry(), true),
        // issue #207
        (() => new CulledContainerContents(), true),
        (() => new MusicThemeChoice(), true),
        (() => new DoCollisionMomentumRestore(), true),
        // fix/mana-and-food
        (() => new SkillAdvanceMana(), true),
        (() => new MushroomMana(), true),
        (() => new FoodHeal(), true),
        (() => new FoodClearsCastWait(), true),
        // edge cases
        (() => new RaceAttitudeRange(), true),
        (() => new CollisionScanLimit(), true),
        (() => new DemoFallbackRecompute(), true),
        // death, remains and the Pits arena
        (() => new DeathDropsCursorObject(), true),
        (() => new CritterRemainsPutAt(), true),
        (() => new BoulderBreaks(), true),
        (() => new TombFloatSkulls(), true),
        (() => new PitsArenaCoward(), true),
        (() => new JailCatchUp(), true),
        // missing routines: doors
        (() => new DoorTurnsRound(), true),
        (() => new DoorObstructed(), true),
        (() => new GruesomeDoorHack(), true),
        // missing routines: stopping sounds and cutscene speech
        (() => new WaterSoundStops(), true),
        (() => new EffectsStopSoundOff(), true),
        (() => new MapStopsEffects(), true),
        (() => new CutsceneSpeechStops(), true),
        (() => new CutsceneLoop(), true),
        // missing routines
        (() => new StepMoves(), true),
        // missing routines: reach
        (() => new ReachBlockingTerrain(), true),
        (() => new MoonstoneInContainer(), true),
        (() => new LightSphereInContainer(), true),
        (() => new BonesLookScenario(), true),
        (() => new TalismanLookScenario(), true),
        (() => new BonesBurial(), true),
        (() => new LastTalismanKeepsHp(), true),
        (() => new CritterLockedDoor(), true),
        // visual effects
        (() => new WeaponSway(), true),
        (() => new MenuPaletteCycle(), true),
        (() => new StartupIntro(), true),
        (() => new MainMenuKeys(), true),
        (() => new OptionsKeys(), true),
        (() => new OptionShortcuts(), true),
        (() => new OptionsMouseRelease(), true),
        // facts Underworld Revisited observed in DOS
        (() => new ReachEighths(), true),
        (() => new FishingWaterHeight(), true),
        (() => new StackMerge(), true),
        (() => new LitLightPlaces(), true),
        (() => new ContainerWeightFirst(), true),
        (() => new BagOrderAndMoveOut(), true),
        (() => new VoidNoExploreExperience(), true),
        (() => new ExploreExperienceLevelZero(), true),
        (() => new VoidUnlit(), true),
        (() => new ShadeFallback(), true),
        (() => new PaletteCycles(), true),
        (() => new VoidNoCeiling(), true),
        (() => new LockpickRules(), true),
        (() => new KeyRules(), true),
        (() => new AutomapViewOrigin(), true),
        (() => new NightDoorsClose(), true),
        (() => new TremorHarmless(), true),
        (() => new CastSlotsFull(), true),
        (() => new NoAmmoMessage(), true),
        (() => new SpellDurations(), true),
        (() => new BowDrawTiming(), true),
        (() => new FlutterNeverDies(), true),
        // UW1 using UW2's rules, and valuable loot
        (() => new ReachSwimming(), true),
        (() => new ChangeTerrainRules(), true),
        (() => new Uw1HostileNoTalk(), true),
        (() => new ValuableLoot(), true),
        // enhancements (docs/enhancements.md)
        (() => new SmoothCamera(), true),
        (() => new CritterModels(), true),
        (() => new CritterModelsLife(), true),
        (() => new DorstagModels(), false),
        (() => new JospurModels(), false),
        (() => new GeoffreyModels(), false),
        (() => new GoblinModels(), false),
        (() => new TaloridModels(), false),
        (() => new VoidModels(), false),
        (() => new WormModels(), false),
        (() => new RatModels(), false),
        (() => new BatModels(), false),
        (() => new ImpModels(), false),
        (() => new FelineModels(), false),
        (() => new SharedFighterModels(), false),
        (() => new RelkModels(), false),
        (() => new NamedNpcModels("LordBritish", 142, 122, 0, 1, "CR25"), false),
        (() => new NamedNpcModels("LordThibris", 50, 122, 0, 17, "CR25"), false),
        (() => new NamedNpcModels("LordUmbria", 31, 105, 1, 52, "CR25"), false),
        (() => new NamedNpcModels("Zogith", 97, 117, 1, 57, "CR26"), false),
        (() => new NamedNpcModels("Merzan", 105, 117, 1, 17, "CR26"), false),
        (() => new NamedNpcModels("Silanus", 34, 85, 0, 51, "CR16"), false),
        (() => new NamedNpcModels("Trystero", 26, 85, 0, 50, "CR16"), false),
        (() => new NamedNpcModels("Sentinel", 74, 97, 1, 25, "CR22"), false),
        (() => new NamedNpcModels("Rawstag", 86, 92, 0, 69, "CR20"), false),
        (() => new NamedNpcModels("Blog", 101, 92, 0, 59, "CR20"), false),
        (() => new NamedNpcModels("VoidBlog", 85, 92, 0, 65, "CR20"), false),
        (() => new NamedNpcModels("Garg", 4, 92, 0, 14, "CR20"), false),
        (() => new NamedNpcModels("Lethe", 29, 107, 0, 52, "CR36"), false),
        (() => new NamedNpcModels("Morphius", 30, 106, 1, 52, "CR05"), false),
        (() => new NamedNpcModels("Beatrice", 73, 98, 1, 26, "CR16"), false),
        (() => new NamedNpcModels("Reef", 28, 98, 1, 50, "CR16"), false),
        (() => new NamedNpcModels("Helena", 25, 98, 1, 50, "CR16"), false),
        (() => new NamedNpcModels("Molloy", 24, 85, 0, 50, "CR16"), false),
        (() => new NamedNpcModels("PraecorLoth", 32, 93, 2, 52, "CR26"), false),
        (() => new NamedNpcModels("Elster", 88, 117, 1, 41, "CR26"), false),
        (() => new NamedNpcModels("Prinx", 81, 117, 1, 65, "CR26"), false),
        (() => new NamedNpcModels("Nystul", 130, 117, 1, 1, "CR26"), false),
        (() => new NamedNpcModels("Nelson", 139, 115, 0, 1, "CR26"), false),
        (() => new NamedNpcModels("Zoranthus", 96, 117, 1, 58, "CR26"), false),
        (() => new NamedNpcModels("Altara", 45, 119, 2, 17, "CR27"), false),
        (() => new NamedNpcModels("LadyTory", 141, 119, 2, 1, "CR27"), false),
        (() => new NamedNpcModels("Miranda", 136, 116, 1, 1, "CR27"), false),
        (() => new NamedNpcModels("Zaria", 98, 118, 0, 57, "CR27"), false),
        (() => new NamedNpcModels("MorsGotha", 47, 123, 1, 1, "CR31"), false),
        (() => new NamedNpcModels("MorsGothaKeep", 47, 123, 1, 17, "CR31"), false),
        (() => new NamedNpcModels("Warrior", 102, 120, 0, 57, "CR31"), false),
        (() => new NamedNpcModels("CastleGuard", 149, 120, 0, 1, "CR31"), false),
        (() => new NamedNpcModels("Syria", 168, 123, 1, 1, "CR31"), false),
        (() => new NamedNpcModels("Mystell", 44, 113, 0, 17, "CR33"), false),
        (() => new NamedNpcModels("MystellVoid", 82, 113, 0, 68, "CR33"), false),
        (() => new NamedNpcModels("Kintara", 42, 113, 0, 17, "CR33"), false),
        (() => new NamedNpcModels("Nanna", 137, 126, 1, 1, "CR33"), false),
        (() => new NamedNpcModels("Nell", 138, 113, 0, 1, "CR33"), false),
        (() => new NamedNpcModels("Mokpo", 72, 114, 1, 26, "CR32"), false),
        (() => new NamedNpcModels("MokpoVoid", 80, 91, 2, 69, "CR32"), false),
        (() => new NamedNpcModels("Ochre", 102, 112, 0, 57, "CR32"), false),
        (() => new NamedNpcModels("OchreVoid", 0, 112, 0, 69, "CR32"), false),
        (() => new NamedNpcModels("Krilner", 100, 112, 0, 57, "CR32"), false),
        (() => new NamedNpcModels("Ogri", 43, 112, 0, 17, "CR32"), false),
        (() => new NamedNpcModels("Chirl", 52, 112, 0, 17, "CR32"), false),
        (() => new NamedNpcModels("Aron", 56, 112, 0, 17, "CR32"), false),
        (() => new NamedNpcModels("Bishay", 57, 112, 0, 17, "CR32"), false),
        (() => new NamedNpcModels("Marcus", 7, 112, 0, 12, "CR32"), false),
        (() => new NamedNpcModels("Felix", 8, 112, 0, 12, "CR32"), false),
        (() => new NamedNpcModels("Bishop", 6, 112, 0, 16, "CR32"), false),
        (() => new NamedNpcModels("Fissif", 128, 112, 0, 3, "CR32"), false),
        (() => new NamedNpcModels("Feridwyn", 143, 112, 0, 1, "CR32"), false),
        (() => new NamedNpcModels("Charles", 131, 112, 0, 1, "CR32"), false),
        (() => new NamedNpcModels("Patterson", 140, 112, 0, 1, "CR32"), false),
        (() => new JuliaModels(), false),
        (() => new LobarModels(), false),
        (() => new LanternModels(), false),
        (() => new ChestModels(), false),
        (() => new ItemModels(), true),
        (() => new ItemModelsLife(), true),
        (() => new SettingsEnhancements(), true),
        (() => new HarnessFails(), false),
    };

    const string GameScene = "res://scenes/Underworld.tscn";

    /// <summary>Wall-clock limit for the intro cutscene to stop. Its splash waits are real time (Task.Delay).</summary>
    const ulong CutsceneStopMs = 20000;

    int _pass, _fail, _skip;
    string _game;

    public override void _Ready() => Callable.From(Run).CallDeferred();

    void Line(string game, string name, string verdict)
    {
        if (verdict.StartsWith("PASS")) _pass++;
        else if (verdict.StartsWith("SKIP")) _skip++;
        else _fail++;
        GD.Print($"SCENARIO {game}/{name} {verdict}");
    }

    async void Run()
    {
        try
        {
            await RunAll();
        }
        catch (Exception ex)
        {
            // Its own line, so a failure outside any scenario cannot hide behind a scenario
            // that KNOWN_FAILURES lists. "(runner)" is not a scenario name and cannot be listed.
            GD.PrintErr("runner failed: " + ex);
            Line(_game ?? "?", "(runner)", "FAIL " + (ex.GetType().Name + ": " + ex.Message).Split('\n')[0]);
        }
        string overall = _fail > 0 ? "FAIL" : _pass > 0 ? "PASS" : "SKIP";
        GD.Print($"GODOT-TEST-VERDICT {overall}");
        GetTree().Quit(_fail > 0 ? 1 : 0);
    }

    async Task RunAll()
    {
        var args = ParseArgs(OS.GetCmdlineUserArgs());
        string game = args.GetValueOrDefault("--game", "");
        _game = game;
        if (game != "uw1" && game != "uw2")
        {
            _fail++;
            GD.PrintErr("usage: -- --game uw1|uw2 --scenarios a,b|--all --temp-home DIR [--uw1-dir DIR] [--uw2-dir DIR]");
            return;
        }

        // Which scenarios. An unknown name is a failure, not silence.
        var chosen = new List<Scenario>();
        if (args.ContainsKey("--all"))
        {
            chosen.AddRange(Registry.Where(r => r.InAll).Select(r => r.Make()));
        }
        foreach (string n in args.GetValueOrDefault("--scenarios", "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var found = Registry.Select(r => r.Make()).FirstOrDefault(s => s.Name == n);
            if (found == null) Line(game, n, "FAIL no such scenario");
            else if (!chosen.Any(s => s.Name == n)) chosen.Add(found);
        }

        // What this run will report on. tests/scenarios.sh checks that every one of these
        // gets a SCENARIO line, so a scenario that silently never ran fails the run.
        GD.Print("SCENARIO-PLAN " + string.Join(",", chosen.Select(s => s.Name)));

        var applicable = new List<Scenario>();
        foreach (var s in chosen)
        {
            if (s.Games.Contains(game)) applicable.Add(s);
            else Line(game, s.Name, $"SKIP not a {game} scenario ({string.Join(", ", s.Games)} only)");
        }
        if (applicable.Count == 0) return;

        // Run only inside the temporary home: Godot's user data folder (settings.json, logs,
        // screenshots) must be in it. A positive test, so a platform where Godot puts that folder
        // somewhere the script did not redirect is refused rather than trusted.
        string tempHome = args.GetValueOrDefault("--temp-home", "");
        string userDir = OS.GetUserDataDir();
        if (string.IsNullOrEmpty(tempHome) || !IsUnder(userDir, tempHome))
        {
            foreach (var s in applicable)
                Line(game, s.Name, $"FAIL not isolated: Godot's user data folder is not inside --temp-home ({(string.IsNullOrEmpty(tempHome) ? "none given" : tempHome)}); run through tests/scenarios.sh");
            return;
        }

        string realDir = args.GetValueOrDefault($"--{game}-dir", "");
        if (string.IsNullOrEmpty(realDir))
        {
            foreach (var s in applicable)
                Line(game, s.Name, $"SKIP no game folder: pass --{game}-dir, set {game.ToUpperInvariant()}_DIR, or set path{game} in the game's settings");
            return;
        }
        if (!Directory.Exists(Path.Combine(realDir, "DATA")))
        {
            foreach (var s in applicable)
                Line(game, s.Name, $"SKIP no game data: {realDir} has no DATA folder");
            return;
        }
        string gameDir;
        try
        {
            gameDir = TempGameFolder(realDir, Path.Combine(tempHome, "game-" + game));
        }
        catch (Exception ex)
        {
            foreach (var s in applicable)
                Line(game, s.Name, $"FAIL could not build the temporary game folder: {ex.GetType().Name}: {ex.Message.Split('\n')[0]}");
            return;
        }

        // As LaunchMenu.OnLaunchInput does, minus Save(): the settings stay in memory. Touch
        // uwsettings first so its static constructor (LoadSettings, which sets _RES and
        // BasePath from the file) has run and cannot overwrite these afterwards.
        _ = uwsettings.instance;
        if (game == "uw1")
        {
            uwsettings.instance.pathuw1 = gameDir;
            uwsettings.instance.gametoload = "UW1";
            UWClass._RES = UWClass.GAME_UW1;
        }
        else
        {
            uwsettings.instance.pathuw2 = gameDir;
            uwsettings.instance.gametoload = "UW2";
            UWClass._RES = UWClass.GAME_UW2;
        }
        UWClass.BasePath = gameDir;

        var packed = GD.Load<PackedScene>(GameScene);
        if (packed == null)
        {
            foreach (var s in applicable) Line(game, s.Name, $"FAIL {GameScene} did not load");
            return;
        }

        string order = args.GetValueOrDefault("--order", "");
        if (order == "reverse") applicable.Reverse();
        else if (order.StartsWith("shuffle:") && int.TryParse(order["shuffle:".Length..], out int orderSeed))
        {
            var r = new Random(orderSeed);   // Fisher-Yates; System.Random with a seed repeats
            for (int i = applicable.Count - 1; i > 0; i--)
            {
                int j = r.Next(i + 1);
                (applicable[i], applicable[j]) = (applicable[j], applicable[i]);
            }
        }
        else if (order != "")
        {
            foreach (var s in applicable) Line(game, s.Name, $"FAIL unknown --order '{order}' (reverse or shuffle:SEED)");
            return;
        }
        if (order != "") GD.Print($"SCENARIO-ORDER {order} " + string.Join(",", applicable.Select(s => s.Name)));

        StaticStateGuard.DeepFingerprints = ReportOn;
        // The fresh values, taken now: BasePath and _RES are set and the game scene does not exist yet.
        GD.Print("STATE-GUARD " + StaticStateGuard.Snapshot(typeof(UWClass).Assembly)
            + (GuardOn ? "" : "; restore off (SCENARIO_STATE_GUARD=0)"));

        foreach (var s in applicable)
        {
            Line(game, s.Name, await RunOne(s, game, packed));
        }
        if (ReportOn) PrintStateSummary(game);
    }

    static bool GuardOn => OS.GetEnvironment("SCENARIO_STATE_GUARD") != "0";
    static bool ReportOn => OS.GetEnvironment("SCENARIO_STATE_REPORT") == "1";

    /// <summary>The first scenario's state just after its new game started, for SCENARIO_STATE_REPORT.</summary>
    StaticStateGuard.State _firstStart;
    string _firstName;

    /// <summary>Per field, for the summary: its cover, and the scenarios that left it changed or found it changed at their start.</summary>
    readonly SortedDictionary<string, (string Cover, List<string> Left, List<string> AtStart)> _seen = new(StringComparer.Ordinal);

    void Seen(string field, string cover, string scenario, bool atStart)
    {
        if (!_seen.TryGetValue(field, out var e)) _seen[field] = e = (cover, new List<string>(), new List<string>());
        (atStart ? e.AtStart : e.Left).Add(scenario);
    }

    void ReportStart(string game, Scenario s)
    {
        var now = StaticStateGuard.Capture();
        if (_firstStart == null) { _firstStart = now; _firstName = s.Name; return; }
        foreach (var (field, cover, what) in StaticStateGuard.Differences(_firstStart, now))
        {
            GD.Print($"STATE {game}/{s.Name} start-differs {cover} {field}: {what} (against {_firstName})");
            Seen(field, cover, s.Name, atStart: true);
        }
    }

    void ReportLeft(string game, Scenario s)
    {
        foreach (var (field, cover, what) in StaticStateGuard.Differences(StaticStateGuard.Fresh(), StaticStateGuard.Capture()))
        {
            GD.Print($"STATE {game}/{s.Name} left {cover} {field}: {what}");
            Seen(field, cover, s.Name, atStart: false);
        }
    }

    void PrintStateSummary(string game)
    {
        foreach (var (field, e) in _seen)
        {
            string first(List<string> l) => l.Count == 0 ? "" : $" (first {l[0]})";
            GD.Print($"STATE-SUMMARY {game} {field} {e.Cover}: left changed by {e.Left.Count}{first(e.Left)}, differs at the start of {e.AtStart.Count}{first(e.AtStart)}");
        }
    }

    async Task<string> RunOne(Scenario s, string game, PackedScene packed)
    {
        GD.Print($"  {game}/{s.Name}: {s.Cites}");
        var previousSource = Rng.Source;
        Node root = null;
        try
        {
            Rng.Source = new BorlandRandSource(s.Seed);
            if (GuardOn)
            {
                StaticStateGuard.Restore();
                EmptySaveSlots(UWClass.BasePath);
            }

            root = packed.Instantiate();
            root.Name = "Underworld";   // the game looks itself up at /root/Underworld
            GetTree().Root.AddChild(root);   // uimanager._Ready runs main.StartGame here

            if (root is not UnderworldRoot uwRoot)
                return "FAIL Underworld.tscn's root is not an UnderworldRoot";
            if (!uwRoot.FontsReady)
                return $"FAIL the game did not start: fonts not loaded ({uwRoot.FontError ?? "no reason"})";

            string notStarted = await StartNewGame();
            if (notStarted != null) return "FAIL " + notStarted;

            // A "more" prompt left open keeps uimanager.blockinput true, and with it the player's
            // update (PlayerTimedLoop) does nothing. The flag is static (MessageDisplay.cs:46) and a
            // new game does not clear it. StaticStateGuard restores it before the game starts, but
            // that is not enough: a conversation an earlier scenario started keeps running across
            // the scene change (its async task is not a static the guard can reset), and its
            // pause() (conversation_functions/pause.cs:10) can set the flag again while this new
            // game starts. So it is cleared again here, after the new game has started.
            MessageDisplay.WaitingForMore = false;

            // Seeded again, so Setup starts from exactly Seed: the seeding above makes the new
            // game's own draws repeatable, and they have moved the generator on since.
            Rng.Source = new BorlandRandSource(s.Seed);
            if (ReportOn) ReportStart(game, s);

            var c = new ScenarioContext(this, game, root);
            await s.Setup(c);
            await s.Act(c);
            string reason = s.Assert(c);
            return reason == null ? "PASS" : "FAIL " + reason;
        }
        catch (Exception ex)
        {
            string first = (ex.GetType().Name + ": " + ex.Message).Split('\n')[0];
            GD.PrintErr($"{game}/{s.Name} threw: {ex}");
            return "FAIL " + first;
        }
        finally
        {
            Rng.Source = previousSource;
            Guards.ReleaseHeldKeys();
            if (root != null && IsInstanceValid(root))
            {
                await DrainAudio();
                root.QueueFree();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            if (ReportOn) ReportLeft(game, s);
        }
    }

    /// <summary>The cutscenes the game played at start-up, in order, before the new game.</summary>
    public static readonly System.Collections.Generic.List<int> StartupCutscenes = new();

    /// <summary>
    /// Whether the temporary game folder held a saved game at start-up. It starts empty, but a
    /// scenario that saves leaves its slot for the later ones.
    /// </summary>
    public static bool StartupHadSaves;

    /// <summary>
    /// From the scene just added to "in game on level 1": stop the title cutscene that
    /// main.StartGame queued and the introduction its callback (uimanager.TitleFinished) plays
    /// when there is no saved game, wait for the main menu, then make the calls
    /// main.LaunchUWDemo makes. Returns null or why it failed.
    /// </summary>
    async Task<string> StartNewGame()
    {
        // The title (cutscene 9) and, with no saved game in the temporary game folder, the
        // introduction after it (uimanager.TitleFinished): each is stopped as it starts, and its
        // number recorded for startup-intro.
        StartupCutscenes.Clear();
        StartupHadSaves = uimanager.AnySavedGames();
        ulong deadline = Time.GetTicksMsec() + CutsceneStopMs;
        while (cutsplayer.IsPlaying || uimanager.CurrentGameMode != uimanager.GameModes.MAIN)
        {
            if (Time.GetTicksMsec() > deadline)
                return $"the intro cutscene did not stop (mode {uimanager.CurrentGameMode}, playing {cutsplayer.IsPlaying}, stopped {string.Join(", ", StartupCutscenes)}, last {cutsplayer.CurrentCutsceneNo})";
            if (cutsplayer.IsPlaying
                && (StartupCutscenes.Count == 0 || StartupCutscenes[^1] != cutsplayer.CurrentCutsceneNo))
            {
                StartupCutscenes.Add(cutsplayer.CurrentCutsceneNo);
                cutsplayer.StopCutscene();
            }
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        uimanager.EnableDisable(uimanager.instance.PanelMainMenu, false);
        playerdat.InitEmptyPlayer();
        // InitEmptyPlayer leaves max_hp and play_hp at 0 and the attributes unset, and with
        // those alone the Avatar dies on the first PlayerTimedLoop. These are the values
        // main.LaunchUWDemo itself gives a demo with no DPLAYER file (main.cs:216-222), the
        // game's own stand-in for chargen, followed by its player_compute(1) recompute of the
        // maxima, the mana and the carrying limit. The chargen screens would roll real ones.
        playerdat.CharName = "DEMO";
        playerdat.play_hp = 30;
        playerdat.STR = 20;
        playerdat.INT = 20;
        playerdat.DEX = 20;
        // The carrying limit comes from player_compute (RecalculateHPManaMaxWeight), which the
        // stand-in never runs: computed only inside InitEmptyPlayer, at Strength 0, it is 0 in UW1
        // (Strength * 20, uw1 SKILLS.C:112). Run it for the stand-in Strength, keeping the
        // stand-in's hit points and mana.
        int standInMaxMana = playerdat.max_mana;
        playerdat.RecalculateHPManaMaxWeight(false);
        playerdat.max_hp = 30;
        playerdat.max_mana = standInMaxMana;
        uimanager.instance.JourneyOnwards("DATA");
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);

        if (!uimanager.InGame) return $"the new game is not in game (mode {uimanager.CurrentGameMode})";
        if (playerdat.dungeon_level != 1) return $"the new game is on level {playerdat.dungeon_level}, not 1";
        if (playerdat.play_hp <= 0) return $"the new game's Avatar has {playerdat.play_hp} hit points";
        return null;
    }

    /// <summary>
    /// Lets the AudioServer let go of the game's music and sound playbacks before the scene is
    /// freed, as UnderworldRoot.DrainAudioThenQuit does on the game's own quit path. Freeing the
    /// scene without this leaves a playback the server still owns, and Godot 4.3 then hangs on
    /// shutdown (issue #78): measured here, the process never exited after its verdict.
    /// The wait is real time (Task.Delay), not a scene timer, because under --fixed-fps a
    /// timer counts game time and frames run faster than real time.
    /// </summary>
    async Task DrainAudio()
    {
        var music = MusicStreamPlayer.Instance;
        var sfx = Sfx.SfxStreamPlayer.Instance;
        bool stopped = false;
        for (int attempt = 0; !stopped && attempt < 4; attempt++)
        {
            if (attempt > 0) await Task.Delay(100);
            int join = attempt == 0 ? 500 : 50;
            bool m = music == null || !IsInstanceValid(music) || music.BeginGodotAudioShutdown(join);
            bool f = sfx == null || !IsInstanceValid(sfx) || sfx.BeginGodotAudioShutdown(join);
            stopped = m && f;
        }
        await Task.Delay(250);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (!stopped)
        {
            GD.PushError("Audio producers did not stop; leaving their objects alone.");
            return;
        }
        if (music != null && IsInstanceValid(music)) music.ReleaseGodotAudioBindings();
        if (sfx != null && IsInstanceValid(sfx)) sfx.ReleaseGodotAudioBindings();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    /// <summary>
    /// Builds the folder the game runs from: a real directory holding a symbolic link to each
    /// entry of the real game folder, except the save slots (SAVE0 to SAVE9, and anything else
    /// whose name starts SAVE), which are empty real directories. The game writes saves into
    /// BasePath/SAVEn and its transaction files beside them (src/savegame/SaveGame.cs,
    /// SlotTransaction.cs), so with BasePath here a save stays in the temporary home; the shipped
    /// data is read through the links and never copied. Symbolic links need no privilege on
    /// macOS and Linux; on Windows they need Developer Mode, and without it this throws and every
    /// scenario fails rather than run against the real folder.
    /// </summary>
    static string TempGameFolder(string realDir, string dir)
    {
        if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        Directory.CreateDirectory(dir);
        foreach (var entry in Directory.EnumerateFileSystemEntries(realDir))
        {
            string name = Path.GetFileName(entry);
            string target = Path.Combine(dir, name);
            if (name.StartsWith("SAVE", StringComparison.OrdinalIgnoreCase))
            {
                if (Directory.Exists(entry)) Directory.CreateDirectory(target);
                continue;   // a stray SAVE file is left out: nothing of the player's is reachable
            }
            if (Directory.Exists(entry)) Directory.CreateSymbolicLink(target, entry);
            else File.CreateSymbolicLink(target, entry);
        }
        for (int n = 0; n <= 4; n++) Directory.CreateDirectory(Path.Combine(dir, $"SAVE{n}"));
        return dir;
    }

    /// <summary>
    /// Empties the temporary game folder's save slots, as they were when the process started. A
    /// scenario that saves (guard-save-load, uw2-automap-saved) otherwise leaves its slot, and
    /// every later new game then starts the way it does with a saved game there: the title
    /// without the introduction after it (uimanager.TitleFinished), and another main menu.
    /// </summary>
    static void EmptySaveSlots(string gameDir)
    {
        foreach (var entry in Directory.EnumerateFileSystemEntries(gameDir, "SAVE*"))
        {
            var info = new FileInfo(entry);
            if (info.LinkTarget != null) continue;   // never follow a link out of the temporary folder
            bool dir = Directory.Exists(entry);
            if (dir && !Path.GetFileName(entry).Contains('.'))
            {
                // A slot (TempGameFolder made it): empty it.
                foreach (var f in Directory.EnumerateFileSystemEntries(entry))
                {
                    if (Directory.Exists(f) && new FileInfo(f).LinkTarget == null) Directory.Delete(f, recursive: true);
                    else File.Delete(f);
                }
            }
            // SAVEn.txn, SAVEn.tmp-id, SAVEn.old-id: SlotTransaction's files beside the slots.
            else if (dir) Directory.Delete(entry, recursive: true);
            else File.Delete(entry);
        }
    }

    /// <summary>Whether path is inside dir, comparing separators and case loosely (Windows, macOS).</summary>
    static bool IsUnder(string path, string dir)
    {
        static string Norm(string x) => Path.GetFullPath(x).Replace('\\', '/').TrimEnd('/').ToLowerInvariant() + "/";
        return Norm(path).StartsWith(Norm(dir), StringComparison.Ordinal);
    }

    /// <summary>"--key value" pairs; a flag with no value (e.g. --all) maps to "".</summary>
    static Dictionary<string, string> ParseArgs(string[] argv)
    {
        var d = new Dictionary<string, string>();
        for (int i = 0; i < argv.Length; i++)
        {
            if (!argv[i].StartsWith("--")) continue;
            if (i + 1 < argv.Length && !argv[i + 1].StartsWith("--")) d[argv[i]] = argv[++i];
            else d[argv[i]] = "";
        }
        return d;
    }
}

/// <summary>
/// The harness's own negative control: it always fails, so a run that names it must fail
/// unless KNOWN_FAILURES lists it. Run only by name; --all leaves it out. UW2 only, so a
/// run of it boots one game.
/// </summary>
public sealed class HarnessFails : Scenario
{
    public override string Name => "harness-fails";
    public override string[] Games => new[] { "uw2" };
    public override string Cites => "none: a deliberate failure that tests the harness";
    public override Task Setup(ScenarioContext c) => Task.CompletedTask;
    public override Task Act(ScenarioContext c) => c.Frames(1);
    public override string Assert(ScenarioContext c) => "deliberate failure";
}
