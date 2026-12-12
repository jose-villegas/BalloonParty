#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.IO;
using System.Text;
using BalloonParty.Balloon.Controller;
using BalloonParty.Balloon.Formation;
using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Reward;
using BalloonParty.Balloon.Type;
using BalloonParty.Cheats;
using BalloonParty.Cheats.Autoplay;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.CardReveal;
using BalloonParty.Configuration.Items;
using BalloonParty.Configuration.Level;
using BalloonParty.Editor.Staging;
using BalloonParty.Game;
using BalloonParty.Game.CardReveal;
using BalloonParty.Game.Level;
using BalloonParty.Game.Run;
using BalloonParty.Item.Snipe;
using BalloonParty.Projectile;
using BalloonParty.Projectile.Model;
using BalloonParty.Shared;
using BalloonParty.Shared.Diagnostics;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Messages;
using BalloonParty.Shared.Pause;
using BalloonParty.Shared.SceneLight;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Actor.Archetype;
using BalloonParty.Slots.Capabilities;
using BalloonParty.Slots.Grid;
using BalloonParty.Solver;
using BalloonParty.Thrower;
using MessagePipe;
using Newtonsoft.Json.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using VContainer;
using Object = UnityEngine.Object;

namespace BalloonParty.Editor
{
    /// <summary>
    ///     Takes the repository README's pictures in Play mode, as a fixed script, so they can be retaken after any
    ///     change to the game's look with nothing chosen by hand. Each scenario and the bonus level's page: a bot
    ///     plays the level and the still is its best moment, the one with the most balloons popping at once, taken
    ///     at morning and at night. Each item: set off on a balloon in the middle of a fresh board, frozen at the
    ///     moment its effect is fullest. Each gift balloon: a few seconds of it in the middle of such a board, as a
    ///     run of squares cut out round it, at night (its own light shows best in the dark), for an animation.
    ///     PNGs, then <see cref="DoneFile" />, holding "ok" or what went wrong. Run by
    ///     <c>Tools/readme_shots/capture.py</c>, which composes them.
    ///     <para>
    ///         While the bot plays, and while a gift is filmed, every frame lasts one physics step whatever the
    ///         real frame took (<c>Time.captureDeltaTime</c>), so the game runs at its own pace however long a
    ///         picture takes to write. The run's seed is fixed (<see cref="PlaySeed" />), so every retake plays the
    ///         same levels; the play itself still differs a little from one retake to the next. The film's boards run
    ///         a physics step a frame from their deal on, so each plays out the same in every take.
    ///     </para>
    ///     <para>
    ///         The README's film (<see cref="RunFilm" />) is a reel of combinations (<see cref="Highlights" />). It
    ///         opens on the frame page's shot: the board <c>Tools/frame/glory.json</c> writes, built as
    ///         <c>frame_doc.py</c> builds it, and its lance into the nuke. Each of the others is a board dealt in the
    ///         highlight's map at its time of day, a few of the bot's own shots on it, then dressed with what the
    ///         combination needs (gifts, items, a ripe bubble cluster, a formation of unbreakables) round the middle,
    ///         and the shot that sets it all off for the most score (<c>SceneStage.BestCombo</c>). A clip is that one
    ///         shot, uncut from its aim line until a moment after it has set off what it was aimed for: what comes
    ///         before it passes off camera, and a lit nuke counts a fuse of <see cref="FuseSeconds" />, short enough
    ///         to show whole. Every frame is a picture, with the sound it made taken from the game's own mix
    ///         (<c>AudioRenderer</c>) rather than played. A combination the game doesn't set off on the real board is thrown away and the board dealt again.
    ///     </para>
    /// </summary>
    internal static class ReadmeShotCapture
    {
        internal const string DoneFile = "done.txt";

        private const string MomentsFile = "moments.txt";
        private const float MorningAngle = 60f;
        private const float NightAngle = 300f;
        private const float ItemAngle = 120f;
        private const string FireCheat = "Fire Best Shot";

        // Past level 1's single colour, so an item's effect reads against a mixed board, and short of the
        // levels whose starting board overflows at once.
        private const int ItemLevel = 3;

        // How long a ball armed by a popped item takes to be the held one, before it's fired.
        private const float ArmSeconds = 0.6f;
        private const float LaunchTimeout = 120f;
        private const float BoardSettleSeconds = 3f;
        private const float ItemAppearSeconds = 1.5f;
        private const float LightSettleSeconds = 1.5f;
        private const float FrameSeconds = 0.4f;
        private const int ScenarioSearchLevels = 500;

        // Every retake plays the same levels: the run's seed, and the dice each level starts from.
        private const int PlaySeed = 7;

        // The longest the bot plays a scenario's level, in frames of one physics step each: 30 s of game time.
        private const int PlayFrames = 1500;

        // A level is dealt and in play within this many frames of its jump.
        private const int DealFrames = 150;

        // Real seconds a level's play may take, its stills included, before the script gives up on it.
        private const float PlayTimeout = 600f;

        // The least frames between two of the bot's shots: a player's pace, not a machine's.
        private const int ShotGapFrames = 20;

        // A moment's glory is the balloons gone from the board in this many frames up to it, plus the balls in
        // flight. Under MinGlory a moment is not worth a still.
        private const int GloryWindowFrames = 20;
        private const int MinGlory = 7;

        // A burst's shapes, smoke and light are fullest about this long after its pops begin.
        private const int GloryDelayFrames = 12;

        // A still wants a board in it: with fewer balloons left than this (a nuke's blast nearly done) it is
        // not taken.
        private const int MinOnBoard = 8;

        // Two colours and no armour yet: nothing walks across a gift while it is filmed.
        private const int GiftLevel = 2;

        // The balloon it replaces pops as it is placed, and that pop's pieces and score are gone by then.
        private const float GiftSettleSeconds = 2.5f;

        // A gift's picture is a square round the balloon, this share of the frame's width across: the balloon,
        // its rays and a ring of neighbours.
        private const float GiftCropShare = 0.26f;

        // A gift's animation: this many pictures, one every GiftEveryFrames frames of game time.
        private const int GiftPictures = 48;
        private const int GiftEveryFrames = 3;

        // The film's other times of day, as Tools/stage names them.
        private const float DawnAngle = 45f;
        private const float DayAngle = 135f;
        private const float DuskAngle = 225f;

        // A highlight's clip, in frames of one physics step (0.02 s): how long the lead-in shot flies before the
        // wait for the next ball, the aim line held before its shot, how long it stays on a shot after what it was
        // aimed for is set off, and the longest a shot or a wait may take.
        private const int LeadInFrames = 25;
        private const int AimFrames = 20;
        private const int TailFrames = 30;
        private const int FlightFrames = 400;

        // The bot's own shots on a dealt board before it is dressed, and the longest one may take, in real seconds.
        private const int WarmUpShots = 2;
        private const float ShotSeconds = 10f;

        // The longest a nuke's fuse may take to set it off after the lance that lights it has landed, and its
        // blast after.
        private const int NukeFrames = 400;
        private const int BlastFrames = 60;

        // A clip that plays out stays on after its shot's tail until the ball has landed, at most PlayOutLongest,
        // and PlayOutFrames at least, so a blast plays out too; then PlayOutLanded more.
        private const int PlayOutFrames = 60;
        private const int PlayOutLongestFrames = 75;
        private const int PlayOutLandedFrames = 10;
        private const int RevealFrames = 400;

        // A golden balloon as the solver names it: only its own clip pops one.
        private const string Golden = "golden";

        // The shields the disco clip's lance is given on top of its own, to fly on through the board it paints.
        private const int DiscoShields = 6;

        // Frames past a disco wave's own seconds for its last sweep, before a board it painted is filled again.
        private const int WaveOutFrames = 30;

        // The disco clip's length: the lance breaking the ball and bouncing off it, the wave on its way.
        private const float DiscoSeconds = 3f;

        // The ring clip's length: the ball's run of ricochets inside a ring, and a moment after.
        private const float RingSeconds = 2.5f;

        // The bubbles clip: two spinners of three, their centres SpinnersApart slots apart or more, each in a field
        // of bubble clusters that reaches FieldReach slots round it. RipeNearSpinners clusters round each spinner
        // ripen RipeAheadSeconds before the shot, long enough to swell and take on their warning colour; one
        // cluster at each field's edge ripens earlier, so that its fuse runs out FoamLeadSeconds into the ball's
        // flight and it coats the balloons beside it in soap while the clip runs. Lines come in only every
        // QuietLineSeconds from the dressing to the clip's end, as one would find the full board with no room and
        // cost a heart. The clip's length from its aim line.
        private const int SpinnersApart = 4;
        private const int FieldReach = 2;
        private const int RipeNearSpinners = 3;
        private const float FoamLeadSeconds = 0.8f;
        private const float RipeAheadSeconds = 2.5f;
        private const float QuietLineSeconds = 600f;
        private const float BubbleSeconds = 3.5f;

        // How often a line comes in during a full board's shot.
        private const float FullBoardLineSeconds = 0.5f;

        // The spinner's line: how far from the cannon (in slot widths) the line's own extension may pass, the
        // longest the clip waits for the spinner to come round to it (six beats), how long the clip shows the aim
        // line along it before the turn onto it, and how near their slots (in slot widths) the turning members are
        // when the lance is fired, to reach them as they land.
        private const float LineTolerance = 0.35f;
        private const int AlignFrames = 900;
        private const int LineLeadFrames = 10;
        private const float LandingReach = 0.3f;

        // How many toughs below the spinner's round stay on its board; the rest give way to plain balloons.
        private const int ToughsKept = 2;

        // How many of the places round the middle a golden balloon that goes where its shot reaches is tried in.
        private const int GoldenPlaces = 16;

        // The count a nuke the film's shot lights runs, after its heart, instead of the game's: short enough to show
        // whole (CheatState.NukeFuseSeconds).
        private const float FuseSeconds = 1f;

        // A written board is dealt twice, and each deal let settle this long, as frame_doc.py builds it; then, when
        // the setup doesn't say, its balloons settle and the scene warms as long as frame_doc.py lets them.
        private const int WrittenDeals = 2;
        private const float WrittenDealSeconds = 1.5f;
        private const float WrittenSettleSeconds = 1.5f;
        private const float WrittenWarmSeconds = 0.5f;

        // A highlight whose shot misses on the real board is dealt again, on the next seed, up to this many times.
        private const int HighlightAttempts = 8;

        // Unbreakables put on the board for a formation to gather, and how long it may take them: the run's first
        // reshape, then their walk into the shape. Rings are put down whole, two of them.
        private const int FormationMembers = 4;
        private const int Rings = 2;

        // A ring's turn glides for about a fifth of a beat: its shot is solved this far into the beat. How many turns
        // a ring is given to bring its opening round to the cannon.
        private const float TurnLandedShare = 0.2f;
        private const int RingTurns = 6;
        private const int RingRicochets = 10;

        // The game's ball parts from the solver's after a few ricochets, so a ring shot that falls short is fired
        // again, as many times as this, after a later turn.
        private const int RingShots = 8;

        // Ring centres this many slots apart leave three between their nearest members, farther than across a ring,
        // so a run that stays within a ring's width (RingReachSlots of them) stays in one.
        private const int RingsApart = 5;
        private const float RingReachSlots = 2f;

        // The game tells a ricochet by the balloon it bounced off, not by where the ball touched it: one ring's
        // members lie within about 2.65 slots corner to corner of the box round them, and nearest members of two
        // rings are farther apart than that.
        private const float RingMembersReachSlots = 2.75f;

        // HexCoordinates' directions toward the cannon below.
        private const int SouthEast = 1;
        private const int SouthWest = 2;
        private const float FormationSeconds = 12f;

        // Real seconds the whole film may take.
        private const float FilmTimeout = 7200f;

        private const string SoundFile = "sound.f32";
        private const string SoundFormatFile = "sound.txt";

        private static readonly (ScenarioKind Kind, string Name)[] Scenarios =
        {
            (ScenarioKind.Sky, "sky"), (ScenarioKind.Ground, "meadow"), (ScenarioKind.Water, "water"),
            (ScenarioKind.Paper, "bonus")
        };

        // A gift is filmed at night only: its rays and its own light show best in the dark.
        private static readonly (float Angle, string Name)[] GiftTimes =
        {
            (NightAngle, "night")
        };

        private static readonly (BalloonType Type, string Name)[] Gifts =
        {
            (BalloonType.Golden, "golden"), (BalloonType.Heart, "heart"), (BalloonType.Disco, "disco"),
            (BalloonType.Nuke, "nuke")
        };

        // Each item and when its effect is fullest, in seconds of game time: after its balloon pops, or for an
        // item that arms the ball (Fires), after the armed ball is fired, since its effect rides on the ball.
        private static readonly (ItemType Item, float Seconds, bool Fires)[] Items =
        {
            (ItemType.Bomb, 0.3f, false), (ItemType.Laser, 0.3f, false), (ItemType.Lightning, 0.2f, false),
            (ItemType.Paint, 0.4f, false), (ItemType.Shield, 0.2f, true), (ItemType.Snipe, 0.3f, true)
        };

        private static readonly float[] BurstSeconds = { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.8f, 1f, 1.2f };

        // The film, in order, about 20 s: the frame page's shot, then combinations, each a shot that sets off
        // several things at once or one that arms the ball for the next, aimed for the most it can score. Between
        // them every item but the shield and the snipe, a disco ball, a golden balloon and the free card it deals,
        // the mushrooms' lance and a ripe bubble cluster; every map at more than one time of day, and formations
        // that hold still, turn and cover, none on the bonus level, which has no threats. The other lances are the
        // Sharpshooter card's: one through a spinner the moment its line lines up with the shot, one on the bonus
        // level's full board through a disco ball in its lowest row, its shields carrying it on through the
        // balloons the ball painted rainbow, and the closing one through a formation's cover into a bomb.
        private static readonly Highlight[] Highlights =
        {
            Highlight.Written("frame-nuke", "Tools/frame/glory.json"),
            new("bomb-laser", "sky", 9, DawnAngle, "bomb,laser", items: new[] { ItemType.Bomb, ItemType.Laser }),
            new("lightning-paint", "paper", 7, DayAngle, "lightning,paint",
                items: new[] { ItemType.Lightning, ItemType.Paint }),
            new("spinner-lance", "sky", 3, DuskAngle, "unbreakables5", lance: true,
                formation: FormationShapes.Spinner, granted: true, aligned: true),
            new("disco-rainbows", "paper", 7, NightAngle, "disco", lance: true, gifts: new[] { BalloonType.Disco },
                granted: true, playOut: true, full: true, low: true, shields: DiscoShields, landed: true,
                straight: true, seconds: DiscoSeconds),
            new("bubbles-spinners", "water", 8, DayAngle, "bubbles", formation: FormationShapes.Spinner,
                bubbleField: true, playOut: true, seconds: BubbleSeconds),
            new("ring-ricochets", "water", 8, DawnAngle, "ricochets10", formation: FormationShapes.Ring,
                playOut: true, landed: true, seconds: RingSeconds),
            new("chain-golden", "meadow", 4, DayAngle, "chain,golden", gifts: new[] { BalloonType.Golden },
                playOut: true, freeCard: UpgradeKind.ItemOdds, seek: true),
            new("snipe-bomb", "water", 8, NightAngle, "bomb", lance: true, formation: FormationShapes.ItemCover,
                cover: ItemType.Bomb, granted: true, playOut: true)
        };

        // What the clip being filmed has set off, named as the highlights name it.
        private static readonly HashSet<string> Seen = new();

        // The plain balloons a full board is filled with: one point, three and seven.
        private static readonly BalloonType[] PlainMix =
        {
            BalloonType.Simple, BalloonType.SimpleSilver, BalloonType.SimpleGold
        };

        // For a ring that no angle got ten ricochets out of: where its members stood after each turn tried, and the
        // most ricochets any angle made there.
        private static readonly StringBuilder TurnsTried = new();

        // The sound of the clip being filmed, a frame's worth each, kept only if its shot comes off.
        private static readonly List<byte[]> ClipSound = new();

        private static readonly List<Step> Steps = new();

        // What a still does while the world is held, each after its wait in real seconds.
        private static readonly Queue<(float Wait, Action Do)> Hold = new();

        // The balloons gone in each of the last GloryWindowFrames frames.
        private static readonly Queue<(int Frame, int Gone)> Gone = new();

        private static readonly StringBuilder Moments = new();

        // The spinner's line, and the unbreakables put down on it.
        private static readonly HashSet<Vector2Int> Line = new();
        private static readonly HashSet<IWriteableSlotActor> LineMembers = new();

        // The unbreakables put down for the rings: the board may have moved them off their slots since.
        private static readonly HashSet<IWriteableSlotActor> RingMembers = new();

        // What the spinner did while the clip waited for it: '.' an off-beat ('f' after it when a member is out of
        // formation, 'x' when its slots bar both turns), 'c' or 'a' a turn clockwise or not off the line, 'L' one
        // onto it, '?' any other change of its slots, and how many of its members it stands on when that is not
        // all of them.
        private static readonly StringBuilder Turns = new();

        private static string _outDir;
        private static int _index;
        private static double _stepStartedAt;
        private static IWriteableSlotActor _host;
        private static Vector3 _hostPosition;
        private static BalloonType _gift;
        private static GameObject _runner;
        private static ThrowerLifetimeScope _throwerScope;
        private static int _frame;
        private static int _playFrame;
        private static int _nextShotFrame;
        private static int _occupied;
        private static int _goneInWindow;
        private static int _bestGlory;
        private static int _pendingGlory;
        private static int _takeAt;
        private static double _holdStepAt;
        private static FileStream _sound;
        private static int _channels;
        private static int _filmFrame;
        private static bool _hearing;
        private static bool _wasMuted;
        private static int _clipFrom;
        private static string _filmOutcome;
        private static string _only;
        private static string _why;

        // What a kept clip adds to its line in moments.txt, the way a failed deal says why it failed.
        private static string _clipNote = "";

        // How long after leaving the cannon the rings' shot has for its ricochets before the rings turn again, and
        // how far apart its ricochets may land: inside one ring. A run of them seen in the game so far, its count
        // and the box round where it hit.
        private static float _ringReach = float.PositiveInfinity;
        private static float _ringMembersReach = float.PositiveInfinity;
        private static string _ringAnswer = "";
        private static int _ricochetsBefore;
        private static Vector2 _ricochetsMin;
        private static Vector2 _ricochetsMax;

        // The angle that fires along the spinner's line.
        private static float _lineAngle;
        private static Vector2Int _lineCentre;

        // The balloon a straight shot is fired at: the first gift, or the ripe cluster when there is none.
        private static IBalloonModel _straightAt;

        /// <summary>
        ///     Starts the shots into <paramref name="outDir" />; Play mode must be on, at the launch screen or about to
        ///     reach it. With <paramref name="burst" />, each item is taken at a run of moments instead of its own, to
        ///     choose those moments by.
        /// </summary>
        internal static string Run(string outDir, bool burst)
        {
            return Start(outDir, () => Plan(burst));
        }

        /// <summary>
        ///     Starts the README's film into <paramref name="outDir" />, as <see cref="Run" /> starts the shots: its
        ///     frames as <c>film_NNNNN.png</c>, one a physics step, and its sound as raw 32-bit floats in
        ///     <see cref="SoundFile" />, with the rate and the channels in <see cref="SoundFormatFile" />. With
        ///     <paramref name="only" />, a comma list of highlights' names, only those.
        /// </summary>
        internal static string RunFilm(string outDir, string only)
        {
            _only = only ?? "";
            return Start(outDir, PlanFilm);
        }

        private static string Start(string outDir, Action plan)
        {
            if (!EditorApplication.isPlaying)
            {
                return "Play mode is off";
            }

            _outDir = outDir;
            Directory.CreateDirectory(outDir);
            File.Delete(Path.Combine(outDir, DoneFile));
            Steps.Clear();
            Hold.Clear();
            Moments.Clear();
            plan();
            _index = 0;
            _frame = 0;
            _stepStartedAt = EditorApplication.timeSinceStartup;

            // Stepped from the player's own loop, once a frame, so a step that counts frames counts every one;
            // it also keeps going while the Editor is in the background, where its own update can stall.
            Application.runInBackground = true;
            Object.DestroyImmediate(_runner);
            _runner = new GameObject(nameof(ReadmeShotCapture)) { hideFlags = HideFlags.HideAndDontSave };
            Object.DontDestroyOnLoad(_runner);
            _runner.AddComponent<Runner>();
            return $"started, {Steps.Count} steps";
        }

        private static void PlanLaunch()
        {
            Until(() => Navigation.Current.Value == NavigationState.Launch, LaunchTimeout);
            Wait(1.5f);
            Until(() => AutoplayTap.LaunchNewRun(), LaunchTimeout);
            Until(() => Navigation.Current.Value == NavigationState.Game, LaunchTimeout);
            Do(Prepare);
        }

        private static void Plan(bool burst)
        {
            PlanLaunch();
            foreach (var (item, seconds, fires) in Items)
            {
                PlanItem(item, fires, burst ? BurstSeconds : new[] { seconds });
            }

            foreach (var (type, name) in Gifts)
            {
                PlanGift(type, name);
            }

            foreach (var (kind, name) in Scenarios)
            {
                PlanScenario(kind, name);
            }

            Do(Unfreeze);
        }

        private static void PlanFilm()
        {
            PlanLaunch();
            Do(StartFilm);
            Until(() => _filmOutcome != null, FilmTimeout);
            Do(EndFilm);
        }

        private static void StartFilm()
        {
            OpenSound();
            _filmOutcome = null;
            _ = FilmHighlights();
        }

        private static void EndFilm()
        {
            if (_filmOutcome.Length > 0)
            {
                throw new InvalidOperationException(_filmOutcome);
            }
        }

        private static void PlanGift(BalloonType type, string name)
        {
            Do(() =>
            {
                Unfreeze();
                CheatState.StartLevel = GiftLevel;
                Resolve<RunController>().RestartRun();
            });
            Wait(BoardSettleSeconds);
            Do(() => PlaceGift(type));
            Wait(GiftSettleSeconds);

            // Held while the light changes, so the board fills no further than its few filmed seconds need.
            Do(FreezeWorld);
            foreach (var (angle, time) in GiftTimes)
            {
                Do(() => SetAngle(angle));
                Wait(LightSettleSeconds);
                Do(() =>
                {
                    Time.captureDeltaTime = Time.fixedDeltaTime;
                    Unfreeze();
                });
                Frames(GiftPictures * GiftEveryFrames, frame => FilmGift(frame, $"gift_{name}_{time}"));
                Do(() =>
                {
                    Time.captureDeltaTime = 0f;
                    FreezeWorld();
                });
            }
        }

        private static void PlanItem(ItemType item, bool fires, IReadOnlyList<float> moments)
        {
            Do(() =>
            {
                Unfreeze();
                CheatState.StartLevel = ItemLevel;
                Resolve<RunController>().RestartRun();
            });
            Wait(BoardSettleSeconds);
            Do(() =>
            {
                SetAngle(ItemAngle);
                Arm(item);
            });
            Wait(ItemAppearSeconds);
            Do(Pop);
            if (fires)
            {
                Wait(ArmSeconds);
                Do(Fire);
            }

            var since = 0f;
            for (var i = 0; i < moments.Count; i++)
            {
                var name = moments.Count == 1 ? $"item_{Lower(item)}" : $"item_{Lower(item)}_{moments[i]:0.0}";
                Wait(moments[i] - since);
                since = moments[i];
                Freeze(name);
            }

            Wait(1.5f);
        }

        private static void PlanScenario(ScenarioKind kind, string name)
        {
            Do(() => StartPlay(kind));
            Until(() => PlayOn(name), PlayTimeout);
            Do(EndPlay);
        }

        // Pauses the game, takes the shot once the paused frame is drawn, and lets it run on.
        private static void Freeze(string name)
        {
            Do(FreezeWorld);
            Wait(FrameSeconds);
            Do(() => Capture(name));
            Wait(FrameSeconds);
            Do(Unfreeze);
        }

        private static void FreezeWorld()
        {
            Resolve<ITimeScaleClaims>().ClaimExclusive(TimeScaleSource.Capture, 0f);
        }

        private static void Unfreeze()
        {
            Resolve<ITimeScaleClaims>().ReleaseExclusive(TimeScaleSource.Capture);
        }

        private static void Prepare()
        {
            CheatState.PinnedRunSeed = PlaySeed;
            CheatState.TimeOfDaySpeedScale = 0f;
            CheatState.BlockLevelUp = true;
            var fps = Object.FindAnyObjectByType<FPSCounter>();
            if (fps != null)
            {
                fps.enabled = false;
            }
        }

        // Puts the item on the plain balloon nearest the board's middle, so its effect has board all round it.
        private static void Arm(ItemType item)
        {
            (_host, _hostPosition, _) = MiddlePlainBalloon();
            ((IHasWriteableItemSlot)_host).Item.Value = item;
        }

        // Swaps the plain balloon nearest the board's middle for the gift, so the picture has board all round it.
        private static void PlaceGift(BalloonType type)
        {
            var (_, _, slot) = MiddlePlainBalloon();
            _gift = type;
            var placed = SceneStage.Place(type.ToString(), slot.x, slot.y, "None", true);
            if (placed.StartsWith("error", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(placed);
            }
        }

        // One picture of the gift's film every GiftEveryFrames frames, round the gift wherever the board has
        // carried it by now: there is one of its kind on the board.
        private static void FilmGift(int frame, string name)
        {
            if (frame % GiftEveryFrames != 0)
            {
                return;
            }

            var size = Mathf.RoundToInt(Camera.main.pixelWidth * GiftCropShare);
            SceneStage.Capture(Path.Combine(_outDir, $"{name}_{frame / GiftEveryFrames:00}.png"), _gift.ToString(),
                size);
        }

        private static (IWriteableSlotActor Actor, Vector3 Position, Vector2Int Slot) MiddlePlainBalloon()
        {
            var actors = PlainBalloonsByMiddle();
            if (actors.Count == 0)
            {
                throw new InvalidOperationException("No plain balloon in the middle of the board");
            }

            return actors[0];
        }

        // The plain balloons with no item, nearest the middle of the board first.
        private static List<(IWriteableSlotActor Actor, Vector3 Position, Vector2Int Slot)> PlainBalloonsByMiddle()
        {
            var grid = Resolve<SlotGrid>();
            var actors = new List<(IWriteableSlotActor Actor, Vector3 Position, Vector2Int Slot)>();
            var middle = Vector3.zero;
            var occupied = 0;
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    var slot = new Vector2Int(col, row);
                    var actor = grid.At(slot);
                    if (actor == null)
                    {
                        continue;
                    }

                    var position = grid.IndexToWorldPosition(slot);
                    middle += position;
                    occupied++;
                    if (actor is IHasWriteableItemSlot holder && holder.Item.Value == ItemType.None &&
                        !holder.Color.Value.StartsWith("__"))
                    {
                        actors.Add((actor, position, slot));
                    }
                }
            }

            middle /= Math.Max(1, occupied);
            actors.Sort((a, b) => (a.Position - middle).sqrMagnitude.CompareTo((b.Position - middle).sqrMagnitude));
            return actors;
        }

        // A piercing hit from below, as a shot going up would make: it pops the balloon whatever it is.
        private static void Pop()
        {
            var hit = ActorHitMessage.From((IHitable)_host, _hostPosition, Vector3.up,
                new DamageContext(1, DamageFlags.Piercing));
            Resolve<IHitDispatcher>().Dispatch(hit);
        }

        private static void Fire()
        {
            Solver().Execute();
        }

        private static FireBestShotCheat Solver()
        {
            foreach (var cheat in Resolve<IEnumerable<ICheat>>())
            {
                if (cheat is FireBestShotCheat solver)
                {
                    return solver;
                }
            }

            throw new InvalidOperationException($"No {FireCheat} cheat");
        }

        // The first level of the seed's run that opens a stretch of the scenario, so each retake jumps to the same one.
        private static void JumpTo(ScenarioKind kind)
        {
            var pacing = Resolve<ILevelPacingConfiguration>();

            // The backdrop, not the schedule: a bonus level inside a stretch shows its page, not the stretch.
            var level = JumpToScenarioCheat.NextStretchStart(l => pacing.BackdropForLevel(l, PlaySeed), 1, kind,
                ScenarioSearchLevels);
            if (level < 1)
            {
                throw new InvalidOperationException($"No {kind} stretch in the first {ScenarioSearchLevels} levels");
            }

            CheatState.StartLevel = level;
            CheatState.ForcedRunSeed = PlaySeed;
            Resolve<RunController>().RestartRun();
        }

        // Real play on the scenario's level: the score counts, the bars fill and a heart can be lost. From here
        // every frame is one physics step long, so the level plays at its own pace while stills are written, and
        // its dice start from the seed.
        private static void StartPlay(ScenarioKind kind)
        {
            Unfreeze();
            CheatState.BlockLevelUp = false;
            JumpTo(kind);
            SetAngle(MorningAngle);
            UnityEngine.Random.InitState(PlaySeed);
            Time.captureDeltaTime = Time.fixedDeltaTime;
            Hold.Clear();
            Gone.Clear();
            _playFrame = 0;
            _nextShotFrame = ShotGapFrames;
            _occupied = 0;
            _goneInWindow = 0;
            _bestGlory = 0;
            _pendingGlory = 0;
            _takeAt = -1;
        }

        private static void EndPlay()
        {
            Time.captureDeltaTime = 0f;
            CheatState.BlockLevelUp = true;
        }

        // One frame of the bot's play, or one step of a still being taken; true once the level's play is over.
        private static bool PlayOn(string name)
        {
            if (Hold.Count > 0)
            {
                StepHold();
                return false;
            }

            // The level's play ends with its time, with the run, or with the level itself: a level-up waits on
            // a card being picked. A level just dealt is not yet in play for a moment, which is not its end.
            var lost = Navigation.Current.Value != NavigationState.Game;
            var inPlay = Resolve<ILevelProgress>().Phase.Value == LevelUpPhase.Playing;
            if (_playFrame >= PlayFrames || lost || !inPlay && _playFrame > DealFrames)
            {
                return HasItsStill(name, lost);
            }

            if (inPlay)
            {
                Shoot();
            }

            WatchForGlory(name, Glory());
            _playFrame++;
            return false;
        }

        // Every highlight in turn. What went wrong, if anything, is left in _filmOutcome for the step list.
        private static async Awaitable FilmHighlights()
        {
            try
            {
                using var hits = Resolve<ISubscriber<ActorHitMessage>>().Subscribe(OnHit);
                using var lances = Resolve<ISubscriber<MushroomLanceMessage>>().Subscribe(_ => Seen.Add("chain"));
                using var bursts = Resolve<ISubscriber<RipeBubbleBurstMessage>>().Subscribe(OnBurst);
                using var ricochets = Resolve<ISubscriber<DeflectChainMessage>>().Subscribe(OnRicochets);
                using var blasts = Resolve<ISubscriber<NukeDetonatedMessage>>().Subscribe(_ => Seen.Add("nuke"));

                // Not a combination's own: a lit nuke that hasn't blown yet tells a late blast from a missed nuke.
                using var lit = Resolve<ISubscriber<NukeArmedMessage>>().Subscribe(_ => Seen.Add("lit"));
                foreach (var highlight in Highlights)
                {
                    if (_only.Length > 0 && Array.IndexOf(_only.Split(','), highlight.Name) < 0)
                    {
                        continue;
                    }

                    if (highlight.Setup.Length > 0)
                    {
                        await FilmWritten(highlight);
                    }
                    else
                    {
                        await FilmHighlight(highlight);
                    }
                }

                _filmOutcome = "";
            }
            catch (Exception e)
            {
                _filmOutcome = e.ToString();
            }
        }

        // Deals the highlight's board, plays a few shots on it, dresses it and films its combination. One that
        // doesn't come off on the real board, which moves on while the solver's picture of it doesn't, is thrown
        // away and the board dealt again.
        private static async Awaitable FilmHighlight(Highlight highlight)
        {
            for (var attempt = 0; attempt < HighlightAttempts; attempt++)
            {
                CheatState.FormationShapes = highlight.Formation;
                CheatState.CheapestFormationSpot = highlight.Aligned || highlight.BubbleField
                    || highlight.Formation == FormationShapes.Ring;
                // A board reshapes seldom: the unbreakables put down form on the next cycle instead, and stay.
                CheatState.KeepFormations = highlight.Formation != FormationShapes.None;
                CheatState.SpawnLineSeconds = 0f;

                // Unlocked, as in play: the level lock that keeps the stills' boards also holds the score at 0.
                CheatState.BlockLevelUp = false;
                CheatState.HoldLevelUp = false;
                CheatState.FreeCard = null;

                // Every frame a physics step from the deal on, as in the clip, so a board plays out the same in
                // every take: the seeded draws and the flights land on the same frames however long one takes.
                Time.captureDeltaTime = Time.fixedDeltaTime;
                Expect(SceneStage.Deal(highlight.Scenario, highlight.FromLevel, PlaySeed + attempt));
                SetAngle(highlight.Angle);
                await Seconds(BoardSettleSeconds);
                await WarmUp();

                // Dressing pops the balloons the combination takes the place of, which may finish a colour set, and
                // a level-up would take the loaded ball off the thrower; the shot holds level-ups too.
                CheatState.HoldLevelUp = true;

                // A full board is dressed after its lead-in shot, which would clear much of it.
                if (!highlight.Full && !await Dress(highlight))
                {
                    Missed(highlight, attempt, _why);
                    continue;
                }

                // The rings' shot is looked for after each of their turns (AimAfterATurn), not only as they stand.
                if (!highlight.Lance && highlight.Formation != FormationShapes.Ring && float.IsNaN(Aim(highlight.Shot)))
                {
                    Missed(highlight, attempt, $"no angle sets off {highlight.Shot}");
                    continue;
                }

                if (await FilmCombination(highlight))
                {
                    KeepClip(highlight, attempt);
                    return;
                }

                DropClip();
                Missed(highlight, attempt, _why);
            }

            Moments.AppendLine(FormattableString.Invariant(
                $"{highlight.Name}: no shot came off in {HighlightAttempts} deals"));
        }

        // The frame page's shot: the setup's board as it writes it, then its shot, with no lead-in, from the board
        // standing. One that doesn't come off is built again. As on the frame page, no balloons come on their own
        // (CheatState.EmptyBoard, as the scene stage sets it): the deal brings only the level's obstacles and the
        // board is the setup's, and no new line comes in during the clip.
        private static async Awaitable FilmWritten(Highlight written)
        {
            CheatState.EmptyBoard = true;
            try
            {
                await FilmWrittenBoard(written);
            }
            finally
            {
                CheatState.EmptyBoard = false;
            }
        }

        private static async Awaitable FilmWrittenBoard(Highlight written)
        {
            var board = WrittenBoard.Load(Path.Combine(Directory.GetParent(Application.dataPath)!.FullName,
                written.Setup));
            var highlight = board.AsHighlight(written.Name, written.Setup);
            for (var attempt = 0; attempt < HighlightAttempts; attempt++)
            {
                CheatState.FormationShapes = FormationShapes.None;
                CheatState.CheapestFormationSpot = false;
                CheatState.KeepFormations = false;
                CheatState.SpawnLineSeconds = 0f;
                CheatState.BlockLevelUp = false;
                Time.captureDeltaTime = Time.fixedDeltaTime;
                await Build(board);
                await WaitUntil(() => Thrower()?.IsReadyToFire() == true, ShotSeconds);
                Seen.Clear();
                var answer = SceneStage.BestCombo(board.Then, board.Lance, board.Spare);
                var angle = AngleOf(answer);
                if (float.IsNaN(angle))
                {
                    Missed(highlight, attempt, $"{answer}; on the board: {SceneStage.List().Replace('\n', ';')}");
                    continue;
                }

                // Fired at once at the angle solved on the board as built, as frame_doc.py fires it: held for an
                // aim line, the board floats on and the shot solved again parts from the page's.
                Moments.AppendLine(FormattableString.Invariant($"{highlight.Name}, deal {attempt + 1}: {answer}"));
                BeginClip();
                await FilmFiredAt(angle, board.Then);
                EndClip();
                if (Seen.IsSupersetOf(highlight.Shown))
                {
                    KeepClip(highlight, attempt);
                    return;
                }

                DropClip();
                Missed(highlight, attempt, $"the shot set off {SeenList()}, not {board.Then}");
            }

            Moments.AppendLine(FormattableString.Invariant(
                $"{highlight.Name}: no shot came off in {HighlightAttempts} builds"));
        }

        // The board as frame_doc.py builds it: dealt twice, the setup's bushes stood and its balloons placed where
        // the deal left a slot empty, then its time of day.
        private static async Awaitable Build(WrittenBoard board)
        {
            for (var deal = 0; deal < WrittenDeals; deal++)
            {
                Expect(SceneStage.Deal(board.Scenario, board.Level, board.Seed));
                await Seconds(WrittenDealSeconds);
            }

            var grid = Resolve<SlotGrid>();
            foreach (var cell in board.Cells)
            {
                if (!grid.IsEmpty(cell.Slot.x, cell.Slot.y))
                {
                    continue;
                }

                if (cell.Actor.Length > 0)
                {
                    Expect(SceneStage.PlaceActor(cell.Actor, cell.Slot.x, cell.Slot.y));
                    continue;
                }

                Expect(SceneStage.Place(cell.Type, cell.Slot.x, cell.Slot.y, cell.Item, true, cell.Color));
                if (cell.Full)
                {
                    Expect(SceneStage.Bubbles(cell.Slot.x, cell.Slot.y));
                }
            }

            await Seconds(board.Settle);
            if (!float.IsNaN(board.Time))
            {
                SetAngle(board.Time);
            }

            await Seconds(board.Warm);
        }

        private static void Missed(Highlight highlight, int attempt, string why)
        {
            Moments.AppendLine(FormattableString.Invariant($"{highlight.Name}, deal {attempt + 1}: {why}"));
        }

        // The bot's own best shots on the fresh board first, so the board is one in play when the highlight comes:
        // some of it cleared, the score running.
        private static async Awaitable WarmUp()
        {
            for (var shot = 0; shot < WarmUpShots; shot++)
            {
                await WaitUntil(() => Thrower()?.IsReadyToFire() == true, ShotSeconds);
                if (Solver().TryFindBestAngle(out var angle))
                {
                    Expect(SceneStage.Fire(angle));
                }

                await WaitUntil(() => Resolve<IProjectileRegistry>().InFlightCount == 0, ShotSeconds);
            }
        }

        // Puts on the board what the combination needs: the item its formation covers on the plain balloon
        // nearest the middle, then the formation's unbreakables, then its gifts, its items and its ripe cluster on
        // the plain balloons round the one nearest the middle, so a shot can set them off together. False when the
        // board has no room for them, the formation doesn't form or it covers something else.
        private static async Awaitable<bool> Dress(Highlight highlight)
        {
            if (highlight.BubbleField)
            {
                return await DressBubbleField();
            }

            if (highlight.Cover != ItemType.None)
            {
                ((IHasWriteableItemSlot)PlainBalloonsByMiddle()[0].Actor).Item.Value = highlight.Cover;
            }

            if (highlight.Formation != FormationShapes.None)
            {
                var rings = highlight.Formation == FormationShapes.Ring;
                if (rings)
                {
                    if (!PlaceRings())
                    {
                        return false;
                    }
                }
                else if (!highlight.Aligned)
                {
                    PlaceUnbreakables();
                }
                else if (!PlaceLine())
                {
                    return false;
                }

                // Unbreakables that come in with new lines while the rings form go: one standing where it would close
                // a wall with a ring keeps the ring from forming where it was put (CheatState.KeepFormations).
                // The spinner's line must be the formation, not just any one standing.
                var gathered = rings ? Rings * FormationRing.MostMembers : highlight.Aligned ? Line.Count : 1;
                if (!await WaitUntil(() => (!rings || ClearStrayUnbreakables())
                        && (highlight.Aligned ? LineInFormation() : InFormation() >= gathered), FormationSeconds))
                {
                    _why = $"no formation of {gathered} formed ({MembersStanding()} stood in one, of "
                        + $"{Count(actor => actor is IBalloonModel { TypeName: BalloonType.Unbreakable })} unbreakables)";
                    return false;
                }

                if (highlight.Aligned && !Line.SetEquals(LineSlots()))
                {
                    _why = "the spinner formed off its line";
                    return false;
                }

                if (highlight.Cover != ItemType.None && !Covers(highlight.Cover))
                {
                    _why = $"the formation covers something other than the {Lower(highlight.Cover)}";
                    return false;
                }
            }

            if (highlight.Full && !await FillBoardPlain())
            {
                return false;
            }

            var places = highlight.Low ? PlacesAtTheBottom() : PlacesRoundTheMiddle();
            var needed = highlight.Gifts.Length + highlight.Items.Length + (highlight.Ripe ? 1 : 0);
            if (places.Count < needed)
            {
                _why = $"{places.Count} plain balloons for {needed} places";
                return false;
            }

            if (highlight.Seek && !PlaceGoldenWhereItGoes(highlight, places))
            {
                _why = $"no place round the middle where a shot that sets off {highlight.Shot} reaches a golden balloon";
                return false;
            }

            var next = 0;
            _straightAt = null;
            foreach (var gift in highlight.Gifts)
            {
                if (highlight.Seek && gift == BalloonType.Golden)
                {
                    continue;
                }

                var slot = places[next++].Slot;
                Expect(SceneStage.Place(gift.ToString(), slot.x, slot.y, nameof(ItemType.None), true));
                _straightAt ??= Resolve<SlotGrid>().At(slot) as IBalloonModel;
            }

            foreach (var item in highlight.Items)
            {
                ((IHasWriteableItemSlot)places[next++].Actor).Item.Value = item;
            }

            if (highlight.Ripe)
            {
                var slot = places[next].Slot;
                Expect(SceneStage.Place(nameof(BalloonType.BubbleCluster), slot.x, slot.y, nameof(ItemType.None), true));
                await Seconds(ItemAppearSeconds);
                if (Resolve<SlotGrid>().At(slot) is BubbleClusterModel cluster)
                {
                    cluster.SetBubbles(Resolve<IBalloonsConfiguration>().BubbleMergeMax);
                    _straightAt ??= cluster;
                }
            }

            await Seconds(GiftSettleSeconds);
            return true;
        }

        // The bubbles clip's board, filled with plain balloons (FillBoardPlain). Two spinners of three on it
        // (SpinnerCentres), each on a diagonal and put down only once the one before has formed, so that each forms
        // a spinner of three rather than all six one of five. Every other slot within FieldReach of a centre gets a
        // bubble cluster one bubble short of full, at once: with two full clusters on the board no merge fills
        // another (RipeRoom), so the field stays as it is put down. One cluster at each field's edge, the one with
        // the most plain balloons beside it, is full and ripens, and the board waits until its fuse has
        // FoamLeadSeconds left when the ball is fired; RipeAheadSeconds before that, RipeNearSpinners of the
        // clusters still standing in each field ripen, the lowest first and none beside another or a foaming one.
        // While it waits, an unbreakable a new line brings goes before it can join a spinner, and what the lines
        // brought below the field leaves the board unpopped at the end. False, and why in _why, when the board has
        // no room for the spinners or one doesn't form.
        private static async Awaitable<bool> DressBubbleField()
        {
            CheatState.SpawnLineSeconds = QuietLineSeconds;
            if (!await FillBoardPlain())
            {
                return false;
            }

            var grid = Resolve<SlotGrid>();
            var settings = Resolve<IBalloonsConfiguration>().UnbreakableFormation;
            var lastRow = grid.Rows - 1 - settings.BottomClearance;
            var centres = SpinnerCentres(grid, lastRow, grid.Rows - 1 - settings.HorizontalBottomClearance);
            if (centres == null)
            {
                _why = $"no room on the board for two spinners of three {SpinnersApart} slots apart";
                return false;
            }

            var members = new HashSet<Vector2Int>();
            if (!await PlaceSpinnersOfThree(centres, members))
            {
                return false;
            }

            var field = PlaceField(grid, centres, lastRow);
            var edge = field.FindAll(slot => NearestCentre(centres, slot).Distance == FieldReach);
            var foamingSlots = new List<Vector2Int>();
            var foaming = RipenFoaming(grid, centres, edge, foamingSlots);
            var nearlyFull = Resolve<IBalloonsConfiguration>().BubbleMergeMax - 1;
            foreach (var slot in field)
            {
                if (!foamingSlots.Contains(slot))
                {
                    Expect(SceneStage.Bubbles(slot.x, slot.y, nearlyFull));
                }
            }

            await Seconds(ItemAppearSeconds);
            var lead = FoamLeadSeconds + AimFrames * Time.fixedDeltaTime;
            var fuse = Resolve<IBalloonsConfiguration>().RipeBubble.FuseSeconds;
            if (!await WaitUntil(() => foaming.TrueForAll(cluster => cluster.Ripe.Value), ItemAppearSeconds)
                || !await WaitUntil(() => ClearStrayUnbreakables() && foaming.TrueForAll(
                    cluster => cluster.FuseLeft.Value <= lead + RipeAheadSeconds), fuse))
            {
                _why = "the clusters at the fields' edges didn't ripen";
                return false;
            }

            var ripe = RipenNearSpinners(grid, centres, field, foamingSlots);
            await WaitUntil(() => ClearStrayUnbreakables()
                && foaming.TrueForAll(cluster => cluster.FuseLeft.Value <= lead), RipeAheadSeconds);
            LeaveBelow(grid, lastRow);
            _clipNote = $" (spinners round {centres[0]} and {centres[1]}, {InFormation()} unbreakables in formation;"
                + $" {field.Count} clusters, foaming at {string.Join(" ", foamingSlots)}, ripe at {string.Join(" ", ripe)})";
            return true;
        }

        // Every balloon below a row taken out of play with no hit and no pop, so a reward balloon among them sets
        // nothing off.
        private static void LeaveBelow(SlotGrid grid, int lastRow)
        {
            var registry = Resolve<BalloonControllerRegistry>();
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = lastRow + 1; row < grid.Rows; row++)
                {
                    if (grid.At(new Vector2Int(col, row)) is IBalloonModel balloon)
                    {
                        registry.TryLeave(balloon, 0f);
                    }
                }
            }
        }

        // A bubble cluster on every slot within FieldReach of a centre that no unbreakable stands in; their slots.
        private static List<Vector2Int> PlaceField(SlotGrid grid, Vector2Int[] centres, int lastRow)
        {
            var field = new List<Vector2Int>();
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row <= lastRow; row++)
                {
                    var slot = new Vector2Int(col, row);
                    // The spinners turn on the beat, so a member may stand anywhere in its round by now.
                    if (grid.At(slot) is not IBalloonModel { TypeName: BalloonType.Unbreakable }
                        && NearestCentre(centres, slot).Distance <= FieldReach)
                    {
                        field.Add(slot);
                        Expect(SceneStage.Place(nameof(BalloonType.BubbleCluster), col, row, nameof(ItemType.None),
                            true));
                    }
                }
            }

            return field;
        }

        // Three unbreakables on a diagonal through each centre, the second spinner's put down once the first has
        // formed; their slots go into members. False, and why in _why, when one doesn't form.
        private static async Awaitable<bool> PlaceSpinnersOfThree(Vector2Int[] centres, HashSet<Vector2Int> members)
        {
            for (var i = 0; i < centres.Length; i++)
            {
                var axis = SouthEast + i;
                var line = new[]
                {
                    centres[i], HexCoordinates.Step(centres[i], axis),
                    HexCoordinates.Step(centres[i], axis + HexCoordinates.Directions / 2)
                };
                foreach (var slot in line)
                {
                    members.Add(slot);
                    if (!Stands(BalloonType.Unbreakable, slot))
                    {
                        return false;
                    }
                }

                var formed = members.Count;
                if (!await WaitUntil(() => InFormation() >= formed, FormationSeconds))
                {
                    _why = $"spinner {i + 1} didn't form ({MembersStanding()} stood in one)";
                    return false;
                }
            }

            return true;
        }

        // On each field's edge, the cluster with the most plain balloons beside it (the lowest of those) filled to
        // ripen; its slot goes into slots.
        private static List<BubbleClusterModel> RipenFoaming(SlotGrid grid, Vector2Int[] centres,
            IReadOnlyList<Vector2Int> edge, List<Vector2Int> slots)
        {
            var foaming = new List<BubbleClusterModel>();
            for (var i = 0; i < centres.Length; i++)
            {
                var index = i;
                var own = edge.Where(slot => NearestCentre(centres, slot).Index == index).ToList();
                own.Sort((a, b) => PlainBesides(grid, a) != PlainBesides(grid, b)
                    ? PlainBesides(grid, b).CompareTo(PlainBesides(grid, a))
                    : b.y.CompareTo(a.y));
                if (own.Count > 0 && grid.At(own[0]) is BubbleClusterModel cluster)
                {
                    slots.Add(own[0]);
                    foaming.Add(cluster);
                    Expect(SceneStage.Bubbles(own[0].x, own[0].y));
                }
            }

            return foaming;
        }

        // RipeNearSpinners clusters in each field filled to ripen, the lowest first, none beside another or beside a
        // foaming cluster; their slots.
        private static List<Vector2Int> RipenNearSpinners(SlotGrid grid, Vector2Int[] centres,
            IEnumerable<Vector2Int> field, IReadOnlyList<Vector2Int> foaming)
        {
            var places = field.OrderByDescending(slot => slot.y).ToList();
            var ripened = new List<Vector2Int>();
            var near = new int[centres.Length];
            foreach (var slot in places)
            {
                var index = NearestCentre(centres, slot).Index;
                if (near[index] == RipeNearSpinners || grid.At(slot) is not BubbleClusterModel
                    || ripened.Exists(other => HexCoordinates.Distance(other, slot) < 2)
                    || foaming.Any(other => HexCoordinates.Distance(other, slot) < 2))
                {
                    continue;
                }

                ripened.Add(slot);
                near[index]++;
                Expect(SceneStage.Bubbles(slot.x, slot.y));
            }

            return ripened;
        }

        // Two slots a spinner of three can turn round with a row of balloons below its round, on either side of the
        // board's middle and SpinnersApart slots or more apart, one lower than the other, as low as that lets them
        // go. Null when there are none.
        private static Vector2Int[] SpinnerCentres(SlotGrid grid, int lastRow, int lastFlatRow)
        {
            Vector2Int[] best = null;
            var lowest = -1;
            for (var a = 0; a < grid.Columns * grid.Rows; a++)
            {
                var high = new Vector2Int(a % grid.Columns, a / grid.Columns);
                if (!FormationSpinner.IsCentre(grid, high, 1, lastRow - 1, lastFlatRow))
                {
                    continue;
                }

                for (var b = 0; b < grid.Columns * grid.Rows; b++)
                {
                    var low = new Vector2Int(b % grid.Columns, b / grid.Columns);
                    if (low.y <= high.y || high.y + low.y <= lowest
                        || !FormationSpinner.IsCentre(grid, low, 1, lastRow - 1, lastFlatRow)
                        || grid.IndexToWorldPosition(high).x < 0f == grid.IndexToWorldPosition(low).x < 0f
                        || HexCoordinates.Distance(high, low) < SpinnersApart)
                    {
                        continue;
                    }

                    lowest = high.y + low.y;
                    best = new[] { low, high };
                }
            }

            return best;
        }

        // The centre nearest a slot, and how many slots away it is.
        private static (int Index, int Distance) NearestCentre(Vector2Int[] centres, Vector2Int slot)
        {
            var nearest = (Index: 0, Distance: int.MaxValue);
            for (var i = 0; i < centres.Length; i++)
            {
                var distance = HexCoordinates.Distance(centres[i], slot);
                if (distance < nearest.Distance)
                {
                    nearest = (i, distance);
                }
            }

            return nearest;
        }

        // How many of a slot's neighbours are plain balloons, which a foaming cluster coats.
        private static int PlainBesides(SlotGrid grid, Vector2Int slot)
        {
            var plain = 0;
            for (var direction = 0; direction < HexCoordinates.Directions; direction++)
            {
                var near = HexCoordinates.Step(slot, direction);
                if (grid.InBounds(near) && grid.At(near) is BalloonModel { TypeName: BalloonType.Simple
                        or BalloonType.SimpleSilver or BalloonType.SimpleGold })
                {
                    plain++;
                }
            }

            return plain;
        }

        // The board filled with plain balloons in their own colours (FillBoard). A disco ball dealt on it is popped by
        // the fill, and its wave would paint the new board rainbow and owe the next lines rainbow: the wave plays out
        // unfilmed, the board is filled again and the lines are forgotten. A dealt nuke's blast would clear the board,
        // so such a deal is turned down. False then, with why in _why.
        private static async Awaitable<bool> FillBoardPlain()
        {
            if (Stands(BalloonType.Nuke))
            {
                _why = "a nuke stood on the board to be filled";
                return false;
            }

            if (!FillBoard())
            {
                return true;
            }

            await PassFrames(StepsIn(Resolve<IBalloonsConfiguration>().DiscoWave.Seconds) + WaveOutFrames);
            FillBoard();
            Resolve<RainbowLines>().ResetRun(0);
            return true;
        }

        // Every slot from the top row down to the lowest a formation may stand in gets a plain balloon with no item,
        // whatever stood there: simple, silver and gold in turn, so two in three score more than one; the rows below
        // it are cleared. Items are taken off first, as a balloon replaced or cleared is popped. True when a disco
        // ball was among them.
        private static bool FillBoard()
        {
            var grid = Resolve<SlotGrid>();
            var lastRow = grid.Rows - 1 - Resolve<IBalloonsConfiguration>().UnbreakableFormation.BottomClearance;
            var disco = false;
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    var actor = grid.At(new Vector2Int(col, row));
                    disco |= actor is IBalloonModel { TypeName: BalloonType.Disco };
                    if (actor is IHasWriteableItemSlot holder)
                    {
                        holder.Item.Value = ItemType.None;
                    }

                    if (row <= lastRow)
                    {
                        var type = PlainMix[(col + row) % PlainMix.Length];
                        Expect(SceneStage.Place(type.ToString(), col, row, nameof(ItemType.None), true));
                    }
                }
            }

            Expect(SceneStage.Clear(0, lastRow + 1, grid.Columns - 1, grid.Rows - 1));
            return disco;
        }

        private static bool Stands(BalloonType type)
        {
            var grid = Resolve<SlotGrid>();
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    if (grid.At(new Vector2Int(col, row)) is IBalloonModel balloon && balloon.TypeName == type)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The golden balloon in the first of the places round the middle where the solver finds the clip's shot
        // reaches it (SceneStage.GoldenSpot), that place then taken out of places. False when none.
        private static bool PlaceGoldenWhereItGoes(
            Highlight highlight, List<(IWriteableSlotActor Actor, Vector3 Position, Vector2Int Slot)> places)
        {
            var candidates = new List<Vector2Int>();
            for (var i = 0; i < places.Count && i < GoldenPlaces; i++)
            {
                candidates.Add(places[i].Slot);
            }

            var spot = SceneStage.GoldenSpot(highlight.Shot, candidates);
            if (spot == null)
            {
                return false;
            }

            var slot = spot.Value;
            places.RemoveAll(place => place.Slot == slot);
            Expect(SceneStage.Place(nameof(BalloonType.Golden), slot.x, slot.y, nameof(ItemType.None), true));
            return true;
        }

        // The plain balloon nearest the middle, then the others by how near they are to it.
        private static List<(IWriteableSlotActor Actor, Vector3 Position, Vector2Int Slot)> PlacesRoundTheMiddle()
        {
            var places = PlainBalloonsByMiddle();
            if (places.Count > 1)
            {
                var anchor = places[0].Position;
                places.Sort((a, b) => (a.Position - anchor).sqrMagnitude.CompareTo((b.Position - anchor).sqrMagnitude));
            }

            return places;
        }

        // The plain balloons in the board's lowest row first, nearest the middle of the screen first in each row.
        private static List<(IWriteableSlotActor Actor, Vector3 Position, Vector2Int Slot)> PlacesAtTheBottom()
        {
            var places = PlainBalloonsByMiddle();
            places.Sort((a, b) => a.Slot.y != b.Slot.y
                ? b.Slot.y.CompareTo(a.Slot.y)
                : Mathf.Abs(a.Position.x).CompareTo(Mathf.Abs(b.Position.x)));
            return places;
        }

        // Four unbreakables in the plain balloons' places nearest the middle, for the formation to gather.
        private static void PlaceUnbreakables()
        {
            var candidates = PlainBalloonsByMiddle();
            for (var i = 0; i < candidates.Count && i < FormationMembers; i++)
            {
                Expect(SceneStage.Place(nameof(BalloonType.Unbreakable), candidates[i].Slot.x, candidates[i].Slot.y,
                    nameof(ItemType.None), true));
            }
        }

        private static bool Covers(ItemType item)
        {
            foreach (var host in Resolve<ICoveredHosts>().CoveredHosts)
            {
                if (host.Actor is IHasItemSlot holder && holder.Item.Value == item)
                {
                    return true;
                }
            }

            return false;
        }

        private static int InFormation()
        {
            return Count(actor => actor is IFormationMember { InFormation: { Value: true } });
        }

        // Five unbreakables on a diagonal through a slot a spinner can turn round, the diagonal whose own extension
        // passes nearest the cannon, straight or off the side walls (at most two bounces: a lance bounces off a wall
        // until it has plowed something), so a lance fired along it takes the whole line in one pass. The spinner
        // forms where its members already stand, so it forms on that line, and comes back onto it every third
        // beat. Its slots may hold anything that carries no item and is no reward, which the line takes the
        // place of. False when no such diagonal passes within LineTolerance of the cannon, and why in _why.
        private static bool PlaceLine()
        {
            var grid = Resolve<SlotGrid>();
            var settings = Resolve<IBalloonsConfiguration>().UnbreakableFormation;
            var lastRow = grid.Rows - 1 - settings.BottomClearance;
            var lastFlatRow = grid.Rows - 1 - settings.HorizontalBottomClearance;
            var cannons = CannonImages();
            ClearUnbreakables();
            var width = Vector2.Distance(grid.IndexToWorldPosition(Vector2Int.zero),
                grid.IndexToWorldPosition(Vector2Int.right));
            var nearest = LineTolerance * width;
            var nearestAny = float.PositiveInfinity;
            var nearestBars = "";
            var line = new Vector2Int[FormationSpinner.MostMembers];
            var best = Array.Empty<Vector2Int>();
            var from = cannons[0];
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    var centre = new Vector2Int(col, row);
                    if (!FormationSpinner.IsCentre(grid, centre, FormationSpinner.Reach, lastRow, lastFlatRow))
                    {
                        continue;
                    }

                    // Directions 1 and 2 (south-east, south-west) are the two diagonals; 0 is the flat line.
                    for (var axis = 1; axis < FormationSpinner.Axes; axis++)
                    {
                        foreach (var cannon in cannons)
                        {
                            var off = LineOffset(grid, centre, axis, cannon.At, line, out var clear);
                            if (off < nearestAny)
                            {
                                nearestAny = off;
                                nearestBars = Bars(grid, line, centre);
                            }

                            if (clear && off < nearest)
                            {
                                nearest = off;
                                best = (Vector2Int[])line.Clone();
                                from = cannon;
                            }
                        }
                    }
                }
            }

            if (best.Length == 0)
            {
                _why = FormattableString.Invariant(
                    $"no diagonal clear for the line points at the cannon (the nearest, clear or not, passes {nearestAny / width:0.00} slots off; in its way: {nearestBars})");
                return false;
            }

            ClearCloudsFrom(Round(best[FormationSpinner.Reach]));
            Line.Clear();
            foreach (var slot in best)
            {
                Line.Add(slot);
                if (!Stands(BalloonType.Unbreakable, slot))
                {
                    return false;
                }
            }

            LineMembers.Clear();
            foreach (var slot in best)
            {
                LineMembers.Add(grid.At(slot));
            }

            // A spinner can't turn into a tough or an unbreakable (SnakeWalk.IsOpen): those in its round give way
            // to plain balloons.
            foreach (var slot in Round(best[FormationSpinner.Reach]))
            {
                if (!Line.Contains(slot) && !SnakeWalk.IsOpen(grid, slot) && !Stands(BalloonType.Simple, slot))
                {
                    return false;
                }
            }

            if (!KeepToughsBelow(best[FormationSpinner.Reach]))
            {
                return false;
            }

            // The way out of the cannon: along the line, its side turned once for each wall it comes off.
            _lineCentre = best[FormationSpinner.Reach];
            var along = (Vector2)grid.IndexToWorldPosition(_lineCentre) - from.At;
            _lineAngle = Mathf.Atan2(along.y, from.Mirrored ? -along.x : along.x) * Mathf.Rad2Deg;
            return true;
        }

        // Two rings of five unbreakables, each round a slot a ring can turn round, as low on the board as they go: one
        // on each side, so neither stands in the way into the other, and one lower than the other, apart, so together
        // they close no wall. The lower one's opening faces the cannon's side and the upper one's the other way, so
        // after any turn one faces down or both face the side walls. Each forms where its members stand. What the
        // ring takes the place of goes, and its centre and opening give way to plain balloons when a ring couldn't
        // turn into them. False, and why in _why, when the board has no room for them.
        private static bool PlaceRings()
        {
            var grid = Resolve<SlotGrid>();
            var lastRow = grid.Rows - 1 - Resolve<IBalloonsConfiguration>().UnbreakableFormation.BottomClearance;
            ClearUnbreakables();
            RingMembers.Clear();
            Vector2Int? low = null;
            Vector2Int? high = null;
            var lowest = -1;
            for (var a = 0; a < grid.Columns * grid.Rows; a++)
            {
                var first = new Vector2Int(a % grid.Columns, a / grid.Columns);
                for (var b = 0; b < grid.Columns * grid.Rows; b++)
                {
                    var second = new Vector2Int(b % grid.Columns, b / grid.Columns);
                    if (second.y < first.y || first.y + second.y <= lowest || !RingsFit(grid, first, second, lastRow))
                    {
                        continue;
                    }

                    lowest = first.y + second.y;
                    high = first;
                    low = second;
                }
            }

            if (low == null)
            {
                _why = "no room on the board for two rings apart";
                return false;
            }

            var slot = Vector2.Distance(grid.IndexToWorldPosition(Vector2Int.zero),
                grid.IndexToWorldPosition(Vector2Int.right));
            _ringReach = RingReachSlots * slot;
            _ringMembersReach = RingMembersReachSlots * slot;
            var toCannon = grid.IndexToWorldPosition(low.Value).x < 0f ? SouthEast : SouthWest;
            return PlaceRing(grid, low.Value, toCannon)
                && PlaceRing(grid, high.Value, (toCannon + HexCoordinates.Directions / 2) % HexCoordinates.Directions);
        }

        // Both slots a ring can turn round, on either side of the board's middle, RingsApart slots or more apart.
        private static bool RingsFit(SlotGrid grid, Vector2Int first, Vector2Int second, int lastRow)
        {
            if (!FormationRing.IsCentre(grid, first, lastRow) || !FormationRing.IsCentre(grid, second, lastRow)
                || grid.IndexToWorldPosition(first).x < 0f == grid.IndexToWorldPosition(second).x < 0f
                || HexCoordinates.Distance(first, second) < RingsApart)
            {
                return false;
            }

            var taken = new HashSet<Vector2Int>(RingRound(first));
            foreach (var slot in RingRound(second))
            {
                foreach (var near in RingRound(slot))
                {
                    if (taken.Contains(near))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // Five unbreakables round centre, every neighbour but the one toward opening.
        private static bool PlaceRing(SlotGrid grid, Vector2Int centre, int opening)
        {
            ClearCloudsFrom(new List<Vector2Int>(RingRound(centre)) { centre });
            for (var i = 1; i < HexCoordinates.Directions; i++)
            {
                var slot = HexCoordinates.Step(centre, (opening + i) % HexCoordinates.Directions);
                if (!Stands(BalloonType.Unbreakable, slot))
                {
                    return false;
                }

                RingMembers.Add(grid.At(slot));
            }

            foreach (var slot in new[] { centre, HexCoordinates.Step(centre, opening) })
            {
                if (!SnakeWalk.IsOpen(grid, slot) && !Stands(BalloonType.Simple, slot))
                {
                    return false;
                }
            }

            return true;
        }

        private static IEnumerable<Vector2Int> RingRound(Vector2Int centre)
        {
            for (var direction = 0; direction < HexCoordinates.Directions; direction++)
            {
                yield return HexCoordinates.Step(centre, direction);
            }
        }

        // A balloon of type put in slot in place of what is there. False, and why in _why, when what is there
        // doesn't go: a pop only cracks some balloons.
        private static bool Stands(BalloonType type, Vector2Int slot)
        {
            var reply = SceneStage.Place(type.ToString(), slot.x, slot.y, nameof(ItemType.None), true);
            if (reply.StartsWith("error", StringComparison.Ordinal))
            {
                _why = $"no {type} could stand at {slot.x},{slot.y} ({reply})";
                return false;
            }

            return true;
        }

        // The unbreakables not put down for the rings and in no formation go. Always true, so it can lead a wait's
        // test.
        private static bool ClearStrayUnbreakables()
        {
            var grid = Resolve<SlotGrid>();
            var registry = Resolve<BalloonControllerRegistry>();
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    var actor = grid.At(new Vector2Int(col, row));
                    if (actor is IBalloonModel { TypeName: BalloonType.Unbreakable } held && !RingMembers.Contains(actor)
                        && held is not IFormationMember { InFormation: { Value: true } })
                    {
                        registry.TryPopSingle(held, false);
                    }
                }
            }

            return true;
        }

        // Every unbreakable off the board, as a cleared board's balloons go (a pop doesn't take one away): a new
        // deal leaves the last deal's line standing.
        private static void ClearUnbreakables()
        {
            var grid = Resolve<SlotGrid>();
            var registry = Resolve<BalloonControllerRegistry>();
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    if (grid.At(new Vector2Int(col, row)) is IBalloonModel { TypeName: BalloonType.Unbreakable } held)
                    {
                        registry.TryPopSingle(held, false);
                    }
                }
            }
        }

        // The cannon's pivot, and where it stands as seen down a path that came off the side walls, each wall a
        // mirror: mirrored once (an odd number of bounces) or not, up to two bounces either way.
        private static List<(Vector2 At, bool Mirrored)> CannonImages()
        {
            Vector2 pivot = Object.FindAnyObjectByType<ThrowerView>().transform.position;
            var walls = Resolve<IProjectileFlightConfig>().LimitsClockwise;
            var across = 2f * (walls.y - walls.w);
            var images = new List<(Vector2 At, bool Mirrored)>();
            for (var n = -1; n <= 1; n++)
            {
                images.Add((new Vector2(pivot.x + n * across, pivot.y), false));
                images.Add((new Vector2(2f * walls.w - pivot.x + n * across, pivot.y), true));
            }

            return images;
        }

        // How far the cannon is from the line of the diagonal through centre along axis, the line's slots left in
        // line; clear when the line may take the place of everything on it, and the rest of its round lets it turn
        // or may give way to a balloon that does.
        private static float LineOffset(SlotGrid grid, Vector2Int centre, int axis, Vector2 cannon,
            Vector2Int[] line, out bool clear)
        {
            var reach = FormationSpinner.Reach;
            clear = true;
            for (var i = 0; i < line.Length; i++)
            {
                line[i] = i < reach
                    ? FormationSpinner.Out(centre, axis, reach - i)
                    : FormationSpinner.Out(centre, axis + HexCoordinates.Directions / 2, i - reach);
                clear &= MayGiveWay(grid.At(line[i]));
            }

            foreach (var slot in Round(centre))
            {
                clear &= SnakeWalk.IsOpen(grid, slot) || MayGiveWay(grid.At(slot));
            }

            Vector2 from = grid.IndexToWorldPosition(line[0]);
            Vector2 to = grid.IndexToWorldPosition(line[^1]);
            var along = (to - from).normalized;
            var toCannon = cannon - from;
            return Mathf.Abs(along.x * toCannon.y - along.y * toCannon.x);
        }

        // What stands in the way of the line on line turning round centre, by kind.
        private static string Bars(SlotGrid grid, Vector2Int[] line, Vector2Int centre)
        {
            var bars = new List<string>();
            foreach (var slot in line)
            {
                if (!MayGiveWay(grid.At(slot)))
                {
                    bars.Add($"{Kind(grid.At(slot))} on the line at {slot.x},{slot.y}");
                }
            }

            foreach (var slot in Round(centre))
            {
                if (!SnakeWalk.IsOpen(grid, slot) && !MayGiveWay(grid.At(slot)))
                {
                    bars.Add($"{Kind(grid.At(slot))} at {slot.x},{slot.y}");
                }
            }

            return string.Join(", ", bars);
        }

        // The toughs walk as a snake, and one that walks into the spinner's round bars its turn: those level with
        // the round or above it give way to plain balloons, and of those below it only the ToughsKept lowest stay.
        private static bool KeepToughsBelow(Vector2Int centre)
        {
            var grid = Resolve<SlotGrid>();
            var deepest = centre.y;
            foreach (var slot in Round(centre))
            {
                deepest = Math.Max(deepest, slot.y);
            }

            var toughs = new List<Vector2Int>();
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    if (grid.At(new Vector2Int(col, row)) is ToughBalloonModel)
                    {
                        toughs.Add(new Vector2Int(col, row));
                    }
                }
            }

            toughs.Sort((a, b) => b.y.CompareTo(a.y));
            var kept = 0;
            foreach (var slot in toughs)
            {
                if (slot.y > deepest && kept < ToughsKept)
                {
                    kept++;
                    continue;
                }

                if (!Stands(BalloonType.Simple, slot))
                {
                    return false;
                }
            }

            return true;
        }

        // The sky's clouds off slots (a spinner can't turn through one), the rest of them put back where they were.
        private static void ClearCloudsFrom(IEnumerable<Vector2Int> slots)
        {
            var grid = Resolve<SlotGrid>();
            var cleared = new HashSet<Vector2Int>(slots);
            var kept = new List<Vector2Int>();
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    var slot = new Vector2Int(col, row);
                    if (grid.At(slot) is PuffObstacleModel && !cleared.Contains(slot))
                    {
                        kept.Add(slot);
                    }
                }
            }

            Expect(SceneStage.Strip("clouds"));
            foreach (var slot in kept)
            {
                Expect(SceneStage.PlaceActor(nameof(GridActorType.Puff), slot.x, slot.y));
            }
        }

        private static string Kind(IWriteableSlotActor actor)
        {
            return actor is IBalloonModel balloon ? balloon.TypeName.ToString() : actor?.GetType().Name ?? "nothing";
        }

        // Every slot a spinner turning round centre passes through.
        private static IEnumerable<Vector2Int> Round(Vector2Int centre)
        {
            for (var direction = 0; direction < HexCoordinates.Directions; direction++)
            {
                for (var distance = 1; distance <= FormationSpinner.Reach; distance++)
                {
                    yield return FormationSpinner.Out(centre, direction, distance);
                }
            }
        }

        // Nothing, a cloud (ClearCloudsFrom takes it away), or a balloon that carries no item and is no reward, and
        // that a pop takes away (not an unbreakable): the spinner's line may take its place.
        private static bool MayGiveWay(IWriteableSlotActor actor)
        {
            if (actor is null or PuffObstacleModel)
            {
                return true;
            }

            if (actor is IHasItemSlot holder && holder.Item.Value != ItemType.None)
            {
                return false;
            }

            return actor is IBalloonModel
            {
                TypeName: BalloonType.Simple or BalloonType.SimpleSilver or BalloonType.SimpleGold
                or BalloonType.Rainbow or BalloonType.Tough or BalloonType.Tougher
            };
        }

        // Where the line's unbreakables stand now.
        private static HashSet<Vector2Int> LineSlots()
        {
            var grid = Resolve<SlotGrid>();
            var slots = new HashSet<Vector2Int>();
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    var slot = new Vector2Int(col, row);
                    if (LineMembers.Contains(grid.At(slot)))
                    {
                        slots.Add(slot);
                    }
                }
            }

            return slots;
        }

        private static bool OnTheLine()
        {
            return Line.SetEquals(LineSlots());
        }

        // Lets the spinner turn, unfilmed, until it is LineLeadFrames from the beat whose turn takes it onto its
        // line. On each off-beat that long before a beat (the board's own clock,
        // IBoardBeat), the turn about to come is planned as the game plans it (FormationSpinner.TryTurn), the way the
        // last turn went or back the other way when that way is barred; or, when a turn the plan missed takes it
        // there, as it lands, its members only setting off along their arcs. False when none comes within
        // AlignFrames.
        private static async Awaitable<bool> PassToTheLine()
        {
            var beat = Resolve<IBoardBeat>();
            var beatSeconds = Resolve<IBalloonsConfiguration>().UnbreakableFormation.BeatSeconds;
            var share = 1f - (LineLeadFrames * Time.fixedDeltaTime / beatSeconds);
            var offBeats = beat.OffBeats(share);
            var before = LineSlots();
            bool? clockwise = null;
            var due = false;
            Turns.Clear();
            await PassUntil(() =>
            {
                var now = LineSlots();
                if (!now.SetEquals(before))
                {
                    var turnedClockwise = Turned(before, true).SetEquals(now);
                    var turnedBack = Turned(before, false).SetEquals(now);
                    if (turnedClockwise || turnedBack)
                    {
                        clockwise = turnedClockwise;
                    }

                    Turns.Append(now.SetEquals(Line) ? "L" : turnedClockwise ? "c" : turnedBack ? "a" : "?");
                    if (now.Count != Line.Count)
                    {
                        Turns.Append(now.Count);
                    }

                    before = now;

                    // Landing on the line, the spinner's members are only setting off along their arcs.
                    if (now.SetEquals(Line))
                    {
                        due = true;
                        return true;
                    }
                }

                var count = beat.OffBeats(share);
                if (count == offBeats)
                {
                    return false;
                }

                offBeats = count;
                Turns.Append('.');
                if (!LineInFormation())
                {
                    Turns.Append('f');
                }

                if (!CanTurn(true) && !CanTurn(false))
                {
                    Turns.Append('x');
                }

                due = clockwise != null && !now.SetEquals(Line) && Turned(now, TurnsClockwise(clockwise.Value))
                    .SetEquals(Line);
                return due;
            }, AlignFrames);
            return due;
        }

        // Which way the spinner's next turn goes: clockwise, the way it went last, unless that turn is barred.
        private static bool TurnsClockwise(bool clockwise)
        {
            return CanTurn(clockwise) ? clockwise : !clockwise;
        }

        // Whether the line's slots let it turn that way (FormationSpinner.TryTurn, the wall left out).
        private static bool CanTurn(bool clockwise)
        {
            var members = new List<IWriteableFormationMember>();
            foreach (var member in LineMembers)
            {
                if (member is IWriteableFormationMember formationMember)
                {
                    members.Add(formationMember);
                }
            }

            var moves = new List<SlotMove>();
            return FormationSpinner.TryTurn(Resolve<SlotGrid>(), _lineCentre, members, clockwise, null, moves);
        }

        private static bool LineInFormation()
        {
            foreach (var member in LineMembers)
            {
                if (member is not IFormationMember { InFormation: { Value: true } })
                {
                    return false;
                }
            }

            return true;
        }

        // The line's slots one turn round its centre.
        private static HashSet<Vector2Int> Turned(HashSet<Vector2Int> slots, bool clockwise)
        {
            var turned = new HashSet<Vector2Int>();
            foreach (var slot in slots)
            {
                turned.Add(FormationSpinner.TryLocate(_lineCentre, slot, FormationSpinner.Reach, out var direction,
                    out var distance)
                    ? FormationSpinner.Out(_lineCentre, direction + (clockwise ? 1 : -1), distance)
                    : slot);
            }

            return turned;
        }

        // The lance along the spinner's line: the clip starts with the aim line along it just before the spinner
        // turns onto it, and the lance is fired as the turning members near their slots, to reach them as they land.
        // True when the whole line went; else why not is in _why.
        private static async Awaitable<bool> FilmAlongTheLine(Highlight highlight)
        {
            BeginClip();
            if (!await PassToTheLine())
            {
                _why = $"the spinner didn't come round to its line (beats and turns: {Turns})";
                return false;
            }

            Expect(SceneStage.Aim(_lineAngle));
            await FilmUntil(OnTheLine, LineLeadFrames * 2);
            if (!OnTheLine())
            {
                _why = "the spinner turned off its line";
                return false;
            }

            var onTheLine = _filmFrame - _clipFrom;
            var farthest = LineFarthest();
            var beatSeconds = Resolve<IBalloonsConfiguration>().UnbreakableFormation.BeatSeconds;
            await FilmUntil(LineLanding, StepsIn(beatSeconds));
            _clipNote = FormattableString.Invariant(
                $" (beats and turns: {Turns}; on its line at frame {onTheLine}, its farthest member {farthest:0.00} slots off its slot; fired at frame {_filmFrame - _clipFrom})");
            if (Thrower()?.IsReadyToFire() != true)
            {
                _why = "the loaded ball was taken off while it was aimed";
                return false;
            }

            Seen.Clear();
            await FilmFiredAt(_lineAngle, highlight.Shot);
            _why = $"the shot set off {SeenList()}, not all of {string.Join(",", highlight.Shown)}";
            return Seen.IsSupersetOf(highlight.Shown);
        }

        // Whether every member of the spinner's line is within LandingReach of its slot.
        private static bool LineLanding()
        {
            return LineFarthest() <= LandingReach;
        }

        // How far, in slot widths, the member of the spinner's line farthest from its slot stands from it.
        private static float LineFarthest()
        {
            var grid = Resolve<SlotGrid>();
            var width = Vector2.Distance(grid.IndexToWorldPosition(Vector2Int.zero),
                grid.IndexToWorldPosition(Vector2Int.right));
            var farthest = 0f;
            foreach (var member in LineMembers)
            {
                var slot = ((IDynamicSlotActor)member).SlotIndex.Value;
                var view = grid.ViewAt(slot);
                farthest = view == null
                    ? float.PositiveInfinity
                    : Mathf.Max(farthest, Vector2.Distance(view.transform.position, grid.IndexToWorldPosition(slot)) / width);
            }

            return farthest;
        }

        // The highest-scoring angle whose flight sets off all of a comma list (the best shot of all for an empty
        // one), the ball armed as a lance first with lance; NaN when none does.
        private static float Aim(string kinds, bool lance = false, string spare = "")
        {
            return AngleOf(SceneStage.BestCombo(kinds, lance, spare));
        }

        // The combination's own shot: straight at the balloon it is for when it is to be, else the solver's best.
        private static float AimFor(Highlight highlight)
        {
            return highlight.Straight
                ? AngleTowardStraightAt()
                : Aim(highlight.Shot, highlight.Lance, highlight.ShotSpare);
        }

        // The aim angle from the cannon straight at the balloon a straight shot is for, wherever the board has moved
        // it; NaN when it has left the board.
        private static float AngleTowardStraightAt()
        {
            var grid = Resolve<SlotGrid>();
            if (_straightAt == null || grid.At(_straightAt.SlotIndex.Value) != _straightAt)
            {
                return float.NaN;
            }

            Vector2 pivot = Object.FindAnyObjectByType<ThrowerView>().transform.position;
            var toward = (Vector2)grid.IndexToWorldPosition(_straightAt.SlotIndex.Value) - pivot;
            return Mathf.Atan2(toward.y, toward.x) * Mathf.Rad2Deg;
        }

        // The rings' shot: the angle that traps the ball best inside one ring, RingRicochets ricochets at least; NaN
        // when no angle makes that many. The run may go on past the rings' next turn, which the solver doesn't see:
        // it parts from the game's after a few ricochets anyway.
        private static float AimForRicochets()
        {
            _ringAnswer = SceneStage.BestRicochets(RingRicochets, float.PositiveInfinity, _ringReach);
            return AngleOf(_ringAnswer);
        }

        // A ring turns on every beat, and only an opening that faces the cannon lets a ball in to ricochet round it:
        // its shot is solved once a turn has landed (the solver's picture of the rings holds still), and on the next
        // turn again while no angle does it, until the openings have been all the way round. NaN when none does.
        private static async Awaitable<float> AimAfterATurn()
        {
            var beat = Resolve<IBoardBeat>();
            var beatSeconds = Resolve<IBalloonsConfiguration>().UnbreakableFormation.BeatSeconds;
            var beatFrames = StepsIn(beatSeconds);
            for (var turn = 0; turn < RingTurns; turn++)
            {
                var landed = beat.OffBeats(TurnLandedShare);
                await PassUntil(() => beat.OffBeats(TurnLandedShare) != landed, beatFrames + 1);
                // The board goes on while the rings turn, and may take the loaded ball off it (a wave, the run ending).
                if (Thrower()?.IsReadyToFire() != true)
                {
                    TurnsTried.Append(" [no ball loaded]");
                    return float.NaN;
                }

                var angle = AimForRicochets();
                if (!float.IsNaN(angle))
                {
                    return angle;
                }

                TurnsTried.Append($" [{MembersStanding()}: {SceneStage.MostRicochets()}]");
            }

            return float.NaN;
        }

        // The clip: the combination's aim line and its shot (and, after a shield or a snipe, the armed ball's, the
        // first shot sparing what the second is for), uncut, ending a moment after. A granted lance is the
        // Sharpshooter's, given off camera to the ball loaded after a lead-in shot that spares the combination
        // (ISnipeGuarantee, the path the card's own gifts take). True when the game set off everything the
        // combination is for; else why not is in _why.
        private static async Awaitable<bool> FilmCombination(Highlight highlight)
        {
            Seen.Clear();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            await WaitUntil(() => Thrower()?.IsReadyToFire() == true, ShotSeconds);
            if (highlight.Granted)
            {
                var leadIn = Aim("", false, highlight.Spare);
                if (float.IsNaN(leadIn) || Thrower()?.IsReadyToFire() != true)
                {
                    _why = "no lead-in shot to load the granted lance after";
                    return false;
                }

                Resolve<ISnipeGuarantee>().GuaranteeNext();
                Expect(SceneStage.Fire(leadIn));
                await PassFrames(LeadInFrames);
                await PassUntil(() => Thrower()?.IsReadyToFire() == true, FlightFrames);
                var loaded = Resolve<IProjectileRegistry>().Loaded as IWriteableProjectileModel;
                if (loaded?.IsPiercing.Value != true)
                {
                    _why = "the ball loaded after the lead-in shot wasn't granted a lance";
                    return false;
                }

                // The solver reads the loaded ball's shields, so it aims the lance for where they carry it.
                loaded.ShieldsRemaining.Value += highlight.Shields;
            }

            if (highlight.Full)
            {
                // Once the lead-in ball has landed, so it can't fly on into the balloons filled in.
                await PassUntil(() => Resolve<IProjectileRegistry>().InFlightCount == 0, FlightFrames);
                if (!await Dress(highlight))
                {
                    return false;
                }
            }

            if (highlight.Aligned)
            {
                var along = await FilmAlongTheLine(highlight);
                EndClip();
                return along;
            }

            if (highlight.Formation == FormationShapes.Ring)
            {
                return await FilmRingShots(highlight);
            }

            var angle = AimFor(highlight);
            if (float.IsNaN(angle))
            {
                _why = $"no angle sets off {highlight.Shot}";
                return false;
            }

            return await FilmShot(highlight, angle);
        }

        // Shots into the rings, each after a turn, until one ricochets inside a ring as many times as it is for; each
        // that falls short is dropped from the clip.
        private static async Awaitable<bool> FilmRingShots(Highlight highlight)
        {
            TurnsTried.Clear();
            for (var shot = 0; shot < RingShots; shot++)
            {
                await PassUntil(() => Thrower()?.IsReadyToFire() == true, FlightFrames);

                // Unbreakables come in with new lines, and could walk up beside a ring to form one of their own.
                ClearStrayUnbreakables();
                var angle = await AimAfterATurn();
                if (float.IsNaN(angle))
                {
                    _why = $"no angle sets off {highlight.Shot} (members and most ricochets after each turn, and the "
                        + $"shots that fell short:{TurnsTried})";
                    return false;
                }

                if (await FilmShot(highlight, angle))
                {
                    return true;
                }

                TurnsTried.Append($" [shot of {SeenRicochets()}, the solver's {_ringAnswer}]");
                DropClip();
            }

            _why = $"no shot of {RingShots} ricochets {RingRicochets} times inside a ring:{TurnsTried}";
            return false;
        }

        // The combination's shot from its angle, and its play out; true when the game set off all it is for.
        private static async Awaitable<bool> FilmShot(Highlight highlight, float angle)
        {
            var rings = highlight.Formation == FormationShapes.Ring;
            Seen.Clear();
            BeginClip();

            // A shot that wins the level would hand the screen to the level-up before it has played out.
            CheatState.HoldLevelUp = highlight.PlayOut;
            CheatState.FreeCard = highlight.FreeCard;

            // A full board is kept full: lines come in fast behind the lance that clears it.
            CheatState.SpawnLineSeconds = highlight.Full ? FullBoardLineSeconds
                : highlight.BubbleField ? QuietLineSeconds : 0f;
            if (!await FilmShotAt(angle, () => rings ? AimForRicochets() : AimFor(highlight), highlight.Shot))
            {
                EndClip();
                return false;
            }

            if (highlight.Then.Length > 0)
            {
                await FilmUntil(() => Thrower()?.IsReadyToFire() == true, FlightFrames);
                var then = Aim(highlight.Then);
                if (!await FilmShotAt(float.IsNaN(then) ? Aim("") : then, () => Aim(highlight.Then), highlight.Then))
                {
                    EndClip();
                    return false;
                }
            }

            if (highlight.Seconds > 0f)
            {
                await FilmFrames(Math.Max(0, StepsIn(highlight.Seconds) - (_filmFrame - _clipFrom)));
            }
            else if (highlight.PlayOut)
            {
                var from = _filmFrame;
                await FilmUntil(() => Resolve<IProjectileRegistry>().InFlightCount == 0,
                    highlight.Landed ? FlightFrames : PlayOutLongestFrames);
                // A card won on the way (the golden balloon's) is revealed over the board: its balloon pops, and the
                // clip ends once the card's ribbons have burst out of it into place.
                var reveals = Resolve<ICardReveals>();
                if (reveals.Current.Value != null)
                {
                    await FilmUntil(() => reveals.Shown.Value, RevealFrames);
                    await FilmFrames(StepsIn(Resolve<ICardRevealSettings>().RibbonBurstSeconds));
                }
                else
                {
                    await FilmFrames(Math.Max(PlayOutLandedFrames, PlayOutFrames - (_filmFrame - from)));
                }
            }

            EndClip();
            _why = $"the shot set off {SeenList()}, not all of {string.Join(",", highlight.Shown)}"
                + (rings ? $" (the solver's {_ringAnswer})" : "");
            return Seen.IsSupersetOf(highlight.Shown);
        }

        private static int SeenRicochets()
        {
            var n = 0;
            while (Seen.Contains("ricochets" + (n + 1)))
            {
                n++;
            }

            return n;
        }

        private static string SeenList()
        {
            return Seen.Count > 0 ? string.Join(",", Seen) : "nothing";
        }

        // One shot: the aim line held, the ball fired, and the flight until what it was aimed for is set off and a
        // moment more, or until the last ball lands. A nuke goes on through its fuse to its blast. The board moves
        // while the aim line is held, so the ball goes at the angle aimed again as it leaves, when there is one. The
        // board may take the loaded ball off while it is aimed (a line costing a heart, the run ending): false then,
        // with nothing fired.
        private static async Awaitable<bool> FilmShotAt(float angle, Func<float> aimAgain, string kinds)
        {
            Expect(SceneStage.Aim(angle));
            await FilmFrames(AimFrames);
            if (Thrower()?.IsReadyToFire() != true)
            {
                _why = "the loaded ball was taken off while it was aimed";
                TurnsTried.Append(" [no ball loaded]");
                return false;
            }

            var again = aimAgain();
            await FilmFiredAt(float.IsNaN(again) ? angle : again, kinds);
            return true;
        }

        // The ball fired at once and its flight filmed, as FilmShotAt films it after the aim line.
        private static async Awaitable FilmFiredAt(float angle, string kinds)
        {
            var wanted = new HashSet<string>(kinds.Split(','));
            wanted.Remove("");
            CheatState.NukeFuseSeconds = wanted.Contains("nuke") ? FuseSeconds : 0f;
            try
            {
                Expect(SceneStage.Fire(angle));
                await FilmUntil(() => wanted.Count > 0 && Seen.IsSupersetOf(wanted)
                    || Resolve<IProjectileRegistry>().InFlightCount == 0, FlightFrames);
                await FilmFrames(TailFrames);
                if (wanted.Contains("nuke"))
                {
                    await FilmUntil(() => Seen.Contains("nuke"), NukeFrames);
                    await FilmFrames(BlastFrames);
                }
            }
            finally
            {
                CheatState.NukeFuseSeconds = 0f;
            }
        }

        // A popped balloon shows its item, or itself when it is a gift.
        private static void OnHit(ActorHitMessage hit)
        {
            if (hit.Outcome != HitOutcome.Pop)
            {
                return;
            }

            if (hit.Actor is IHasItemSlot holder && holder.Item.Value != ItemType.None)
            {
                Seen.Add(Lower(holder.Item.Value));
            }

            if (hit.Actor is IBalloonModel balloon && balloon.TypeName is BalloonType.Heart or BalloonType.Golden
                    or BalloonType.Disco)
            {
                Seen.Add(balloon.TypeName.ToString().ToLowerInvariant());
            }

            // Counted as the solver names them: unbreakablesN for every N up to how many went.
            if (hit.Actor is IBalloonModel { TypeName: BalloonType.Unbreakable })
            {
                var n = 1;
                while (Seen.Contains("unbreakables" + n))
                {
                    n++;
                }

                Seen.Add("unbreakables" + n);
            }
        }

        // Named as the solver names them: ricochetsN for every N up to the run's length, while it stays inside a ring.
        private static void OnRicochets(DeflectChainMessage run)
        {
            Vector2 at = run.Position;
            var startsOver = run.Count <= _ricochetsBefore;
            _ricochetsBefore = run.Count;
            _ricochetsMin = startsOver ? at : Vector2.Min(_ricochetsMin, at);
            _ricochetsMax = startsOver ? at : Vector2.Max(_ricochetsMax, at);
            if ((_ricochetsMax - _ricochetsMin).magnitude > _ringMembersReach)
            {
                return;
            }

            for (var n = 1; n <= run.Count; n++)
            {
                Seen.Add("ricochets" + n);
            }
        }

        private static void OnBurst(RipeBubbleBurstMessage burst)
        {
            if (burst.Kind == RipeBurstKind.Ripple)
            {
                Seen.Add("bubbles");
            }
        }

        // Frames that pass at the clip's pace without being filmed.
        private static async Awaitable PassFrames(int frames)
        {
            for (var frame = 0; frame < frames; frame++)
            {
                await Awaitable.NextFrameAsync();
            }
        }

        private static async Awaitable FilmFrames(int frames)
        {
            for (var frame = 0; frame < frames; frame++)
            {
                FilmFrame();
                await Awaitable.NextFrameAsync();
            }
        }

        private static async Awaitable FilmUntil(Func<bool> done, int frames)
        {
            for (var frame = 0; frame < frames && !done(); frame++)
            {
                FilmFrame();
                await Awaitable.NextFrameAsync();
            }
        }

        private static string FramePath(int frame)
        {
            return Path.Combine(_outDir, FormattableString.Invariant($"film_{frame:00000}.png"));
        }

        // Frames that pass at the clip's pace without being filmed until done, at most frames of them.
        private static async Awaitable PassUntil(Func<bool> done, int frames)
        {
            for (var frame = 0; frame < frames && !done(); frame++)
            {
                await Awaitable.NextFrameAsync();
            }
        }

        // From here each frame lasts one physics step whatever the real frame took, and its sound is taken from
        // the game's mix rather than played.
        private static void BeginClip()
        {
            _clipFrom = _filmFrame;
            ClipSound.Clear();
            Time.captureDeltaTime = Time.fixedDeltaTime;

            // The Game view's Mute Audio silences the taken mix as well; while it is taken, nothing reaches the
            // speakers anyway.
            _wasMuted = EditorUtility.audioMasterMute;
            EditorUtility.audioMasterMute = false;
            AudioRenderer.Start();
            _hearing = true;
        }

        private static void EndClip()
        {
            StopHearing();
            Time.captureDeltaTime = 0f;
        }

        // One frame of the clip: the screen as this frame draws it, and the sound this frame made.
        private static void FilmFrame()
        {
            ScreenCapture.CaptureScreenshot(FramePath(_filmFrame));
            _filmFrame++;
            ClipSound.Add(TakeSound());
        }

        // The sound this frame made, from the game's mix.
        private static byte[] TakeSound()
        {
            var samples = new NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame() * _channels,
                Allocator.Temp);
            AudioRenderer.Render(samples);
            var bytes = samples.Reinterpret<byte>(sizeof(float)).ToArray();
            samples.Dispose();
            return bytes;
        }

        private static void KeepClip(Highlight highlight, int attempt)
        {
            foreach (var chunk in ClipSound)
            {
                _sound.Write(chunk, 0, chunk.Length);
            }

            // capture.py reads the frames to end the film on a whole clip.
            Moments.AppendLine(FormattableString.Invariant(
                $"{highlight.Name}: {(_filmFrame - _clipFrom) * Time.fixedDeltaTime:0.0} s, {highlight.Scenario} at {highlight.Angle:0} degrees, deal {attempt + 1}, frames {_clipFrom}-{_filmFrame - 1}{_clipNote}"));
            _clipNote = "";

            // A clip that fails before it begins drops nothing, not this one.
            _clipFrom = _filmFrame;
        }

        // The last frame was written at the end of the frame it was taken in, before this one began.
        private static void DropClip()
        {
            for (var frame = _clipFrom; frame < _filmFrame; frame++)
            {
                File.Delete(FramePath(frame));
            }

            _filmFrame = _clipFrom;
            ClipSound.Clear();
        }

        private static void OpenSound()
        {
            _channels = AudioSettings.GetConfiguration().speakerMode switch
            {
                AudioSpeakerMode.Mono => 1,
                AudioSpeakerMode.Quad => 4,
                AudioSpeakerMode.Surround => 5,
                AudioSpeakerMode.Mode5point1 => 6,
                AudioSpeakerMode.Mode7point1 => 8,
                _ => 2
            };
            _sound = File.Create(Path.Combine(_outDir, SoundFile));
            _filmFrame = 0;
            File.WriteAllText(Path.Combine(_outDir, SoundFormatFile),
                FormattableString.Invariant($"{AudioSettings.outputSampleRate} {_channels}"));
        }

        private static void StopHearing()
        {
            if (!_hearing)
            {
                return;
            }

            _hearing = false;
            AudioRenderer.Stop();
            EditorUtility.audioMasterMute = _wasMuted;
        }

        // Seconds of the game's time, a physics step a frame.
        private static async Awaitable Seconds(float seconds)
        {
            await PassFrames(StepsIn(seconds));
        }

        private static async Awaitable<bool> WaitUntil(Func<bool> done, float seconds)
        {
            for (var frame = StepsIn(seconds); !done(); frame--)
            {
                if (frame <= 0)
                {
                    return false;
                }

                await Awaitable.NextFrameAsync();
            }

            return true;
        }

        private static int StepsIn(float seconds)
        {
            return Mathf.CeilToInt(seconds / Time.fixedDeltaTime);
        }

        private static ISlotActor Find(Func<ISlotActor, bool> match)
        {
            var grid = Resolve<SlotGrid>();
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    var actor = grid.At(new Vector2Int(col, row));
                    if (actor != null && match(actor))
                    {
                        return actor;
                    }
                }
            }

            return null;
        }

        // The slots of the unbreakables standing in a formation.
        private static string MembersStanding()
        {
            var slots = new List<string>();
            var grid = Resolve<SlotGrid>();
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    if (grid.At(new Vector2Int(col, row)) is IFormationMember { InFormation: { Value: true } })
                    {
                        slots.Add($"{col},{row}");
                    }
                }
            }

            return string.Join(" ", slots);
        }

        private static int Count(Func<ISlotActor, bool> match)
        {
            var grid = Resolve<SlotGrid>();
            var count = 0;
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    var actor = grid.At(new Vector2Int(col, row));
                    if (actor != null && match(actor))
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        // A stage call's answer, or what went wrong as an exception.
        private static void Expect(string reply)
        {
            if (reply.StartsWith("error", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(reply);
            }
        }

        // The angle a stage answer leads with ("angle 79.333 (...)"), or NaN for an error.
        private static float AngleOf(string reply)
        {
            if (!reply.StartsWith("angle ", StringComparison.Ordinal))
            {
                return float.NaN;
            }

            var end = reply.IndexOf(' ', 6);
            return float.Parse(end < 0 ? reply.Substring(6) : reply.Substring(6, end - 6), CultureInfo.InvariantCulture);
        }

        private static void StepHold()
        {
            if (EditorApplication.timeSinceStartup - _holdStepAt < Hold.Peek().Wait)
            {
                return;
            }

            Hold.Dequeue().Do();
            _holdStepAt = EditorApplication.timeSinceStartup;
        }

        // Whether the level, its play over, has a still; one that never had a burst big enough gets the board
        // as the bot leaves it.
        private static bool HasItsStill(string name, bool lost)
        {
            if (_bestGlory > 0)
            {
                return true;
            }

            if (lost)
            {
                throw new InvalidOperationException($"The {name} level was lost before any moment worth a still");
            }

            TakeStill(name, 1);
            return false;
        }

        // A still is taken a little after each moment that beats every one before it, over the last, so the
        // one left at the end is the level's best.
        private static void WatchForGlory(string name, int glory)
        {
            if (_takeAt < 0)
            {
                // Not while the level is still being dealt: its balloons change slots as they settle.
                if (_playFrame > DealFrames && glory >= MinGlory && glory > _bestGlory)
                {
                    _pendingGlory = glory;
                    _takeAt = _playFrame + GloryDelayFrames;
                }

                return;
            }

            _pendingGlory = Math.Max(_pendingGlory, glory);
            if (_playFrame < _takeAt)
            {
                return;
            }

            _takeAt = -1;
            if (_occupied >= MinOnBoard)
            {
                TakeStill(name, _pendingGlory);
            }
        }

        // The bot: the solver's best shot whenever the cannon is ready, no sooner than a player would fire again.
        private static void Shoot()
        {
            if (_playFrame < _nextShotFrame)
            {
                return;
            }

            var thrower = Thrower();
            if (thrower == null || !thrower.IsReadyToFire() || !Solver().TryFindBestAngle(out var angle))
            {
                return;
            }

            thrower.FireAt(ShotBoardGather.DirectionFromDegrees(angle));
            _nextShotFrame = _playFrame + ShotGapFrames;
        }

        private static ThrowerController Thrower()
        {
            if (_throwerScope == null)
            {
                _throwerScope = Object.FindAnyObjectByType<ThrowerLifetimeScope>();
            }

            return _throwerScope == null || _throwerScope.Container == null
                ? null
                : _throwerScope.Container.Resolve<ThrowerController>();
        }

        // How much is going on this frame: the balloons that left the board in the last GloryWindowFrames
        // frames, plus the balls in flight.
        private static int Glory()
        {
            var grid = Resolve<SlotGrid>();
            var occupied = 0;
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    if (grid.At(new Vector2Int(col, row)) is BalloonModelBase)
                    {
                        occupied++;
                    }
                }
            }

            var gone = Math.Max(0, _occupied - occupied);
            _occupied = occupied;
            Gone.Enqueue((_playFrame, gone));
            _goneInWindow += gone;
            while (Gone.Peek().Frame <= _playFrame - GloryWindowFrames)
            {
                _goneInWindow -= Gone.Dequeue().Gone;
            }

            return _goneInWindow + Resolve<IProjectileRegistry>().InFlightCount;
        }

        // Holds the world, takes it at morning and at night over the level's last still, and plays on.
        private static void TakeStill(string name, int glory)
        {
            _bestGlory = glory;
            Moments.AppendLine(FormattableString.Invariant(
                $"{name}: glory {glory} at {_playFrame * Time.fixedDeltaTime:0.0} s"));
            FreezeWorld();
            _holdStepAt = EditorApplication.timeSinceStartup;
            Hold.Enqueue((FrameSeconds, () => Capture($"scene_{name}_morning")));
            Hold.Enqueue((FrameSeconds, () => SetAngle(NightAngle)));
            Hold.Enqueue((LightSettleSeconds, () => Capture($"scene_{name}_night")));
            Hold.Enqueue((FrameSeconds, () => SetAngle(MorningAngle)));
            Hold.Enqueue((LightSettleSeconds, Unfreeze));
        }

        private static void SetAngle(float degrees)
        {
            Resolve<TimeOfDayClock>().SetAngleDegrees(degrees);
        }

        private static void Capture(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(_outDir, name + ".png"));
        }

        private static T Resolve<T>()
        {
            return Object.FindAnyObjectByType<GameLifetimeScope>().Container.Resolve<T>();
        }

        private static string Lower(ItemType item)
        {
            return item.ToString().ToLowerInvariant();
        }

        private static void Tick()
        {
            try
            {
                while (_index < Steps.Count)
                {
                    var step = Steps[_index];
                    if (step.Frames > 0)
                    {
                        // One frame of it a call, so it sees every frame the game plays.
                        step.EachFrame(_frame);
                        _frame++;
                        if (_frame >= step.Frames)
                        {
                            _frame = 0;
                            _index++;
                            _stepStartedAt = EditorApplication.timeSinceStartup;
                        }

                        return;
                    }

                    var elapsed = (float)(EditorApplication.timeSinceStartup - _stepStartedAt);
                    if (elapsed < step.Wait || step.Until != null && !step.Until())
                    {
                        if (step.Until != null && elapsed > step.Timeout)
                        {
                            Finish($"step {_index} timed out");
                        }

                        return;
                    }

                    step.Do?.Invoke();
                    _index++;
                    _stepStartedAt = EditorApplication.timeSinceStartup;
                }
            }
            catch (Exception e)
            {
                Finish($"step {_index} failed: {e}");
                return;
            }

            Finish("ok");
        }

        private static void Finish(string outcome)
        {
            var runner = _runner;
            _runner = null;
            Object.Destroy(runner);
            _throwerScope = null;
            Time.captureDeltaTime = 0f;
            StopHearing();
            _sound?.Dispose();
            _sound = null;
            CheatState.FormationShapes = FormationShapes.None;
            CheatState.EmptyBoard = false;

            // Edit-mode tests run in this same domain and read the cheats as they are left.
            CheatState.PinnedRunSeed = 0;
            CheatState.ForcedRunSeed = 0;
            CheatState.BlockLevelUp = false;
            CheatState.HoldLevelUp = false;
            CheatState.FreeCard = null;
            CheatState.CheapestFormationSpot = false;
            CheatState.KeepFormations = false;
            CheatState.SpawnLineSeconds = 0f;
            CheatState.TimeOfDaySpeedScale = 1f;
            CheatState.StartLevel = 1;
            CheatState.AnyCheatUsed = false;
            if (EditorApplication.isPlaying && Object.FindAnyObjectByType<GameLifetimeScope>() != null)
            {
                Unfreeze();
            }

            File.WriteAllText(Path.Combine(_outDir, MomentsFile), Moments.ToString());
            File.WriteAllText(Path.Combine(_outDir, DoneFile), outcome);
        }

        private static void Do(Action action)
        {
            Steps.Add(new Step(0f, null, 0f, action, 0, null));
        }

        private static void Wait(float seconds)
        {
            Steps.Add(new Step(seconds, null, 0f, null, 0, null));
        }

        // Asks once a frame of the game until the answer is yes.
        private static void Until(Func<bool> condition, float timeout)
        {
            Steps.Add(new Step(0f, condition, timeout, null, 0, null));
        }

        // Calls eachFrame once a frame of the game, with the frame's number from 0, for that many frames.
        private static void Frames(int frames, Action<int> eachFrame)
        {
            Steps.Add(new Step(0f, null, 0f, null, frames, eachFrame));
        }

        private sealed class Runner : MonoBehaviour
        {
            private void Update()
            {
                Tick();
            }

            // Play mode left while the script ran: the object goes with it.
            private void OnDestroy()
            {
                if (_runner == gameObject)
                {
                    Finish($"Play mode ended at step {_index}");
                }
            }
        }

        private readonly struct Step
        {
            internal readonly float Wait;
            internal readonly Func<bool> Until;
            internal readonly float Timeout;
            internal readonly Action Do;
            internal readonly int Frames;
            internal readonly Action<int> EachFrame;

            internal Step(float wait, Func<bool> until, float timeout, Action @do, int frames, Action<int> eachFrame)
            {
                Wait = wait;
                Until = until;
                Timeout = timeout;
                Do = @do;
                Frames = frames;
                EachFrame = eachFrame;
            }
        }

        private readonly struct Highlight
        {
            internal readonly string Name;
            internal readonly string Scenario;
            internal readonly int FromLevel;
            internal readonly float Angle;

            // What its shot sets off (a comma list, as SceneStage.BestCombo takes it), and what the next ball's
            // shot sets off after a shield has armed it.
            internal readonly string Shot;
            internal readonly string Then;

            // The ball loaded as a lance, and whether the Sharpshooter grants it rather than the clip arming it.
            internal readonly bool Lance;
            internal readonly bool Granted;

            // It stays on until its ball has landed and a blast has played out, with level-ups held from its shot
            // on (the score still counts).
            internal readonly bool PlayOut;

            // A spinner put down on a diagonal that points at the cannon, its shot fired along that line as the
            // spinner turns back onto it.
            internal readonly bool Aligned;

            // Its board filled from the top down to its lowest balloon before it is dressed, after the lead-in shot
            // (off camera), so a disco ball's wave has nearly all of it to paint, and the shields its granted lance
            // is given on top of its own.
            internal readonly bool Full;
            internal readonly int Shields;

            // Its gifts, items and ripe cluster in the board's lowest row rather than round the middle: the shot
            // reaches them first.
            internal readonly bool Low;

            // It stays on until its ball has landed however long it flies, its flight being the clip.
            internal readonly bool Landed;

            // Its shot fired from the cannon straight at its first gift, or at its ripe cluster when it has none.
            internal readonly bool Straight;

            // Above 0, the clip's whole length in seconds from its aim line, cut there whatever still flies.
            internal readonly float Seconds;

            // The card its golden balloon deals; null for the deal's own. Whether its golden balloon goes where the
            // solver finds its shot reaches one, rather than by the middle.
            internal readonly UpgradeKind? FreeCard;
            internal readonly bool Seek;
            internal readonly BalloonType[] Gifts;
            internal readonly ItemType[] Items;
            internal readonly bool Ripe;
            internal readonly FormationShapes Formation;

            // Its board the bubbles clip's (DressBubbleField): two spinners of three in a field of bubble clusters.
            internal readonly bool BubbleField;

            // The item the formation gathers round (FormationShapes.ItemCover); None for none.
            internal readonly ItemType Cover;

            // A frame setup (relative to the repository) whose written board the clip plays; empty for a dealt one.
            internal readonly string Setup;

            // What its shot leaves standing: what the next ball's shot is for, and a golden balloon when the clip
            // isn't one's, whose free card's reveal belongs to the clip that is.
            internal string ShotSpare =>
                Shown.Contains(Golden) ? Then : string.Join(",", Then, Golden).Trim(',');

            // What the game must set off for the clip to be kept.
            internal HashSet<string> Shown => SetOf(Shot + "," + Then);

            // What the lead-in shot must leave standing: everything put on the board for the combination.
            internal string Spare
            {
                get
                {
                    var spare = new HashSet<string>(Shown) { Golden };
                    foreach (var gift in Gifts)
                    {
                        spare.Add(gift.ToString().ToLowerInvariant());
                    }

                    foreach (var item in Items)
                    {
                        spare.Add(Lower(item));
                    }

                    if (Cover != ItemType.None)
                    {
                        spare.Add(Lower(Cover));
                    }

                    if (Ripe)
                    {
                        spare.Add("bubbles");
                    }

                    return string.Join(",", spare);
                }
            }

            internal Highlight(string name, string scenario, int fromLevel, float angle, string shot,
                string then = "", bool lance = false, BalloonType[] gifts = null, ItemType[] items = null,
                bool ripe = false, FormationShapes formation = FormationShapes.None, ItemType cover = ItemType.None,
                bool granted = false, bool playOut = false, bool aligned = false, UpgradeKind? freeCard = null,
                bool seek = false, string setup = "", bool full = false, int shields = 0, bool low = false,
                bool landed = false, bool straight = false, float seconds = 0f, bool bubbleField = false)
            {
                Name = name;
                Scenario = scenario;
                FromLevel = fromLevel;
                Angle = angle;
                Shot = shot;
                Then = then;
                Lance = lance;
                Granted = granted;
                PlayOut = playOut;
                Aligned = aligned;
                Full = full;
                Shields = shields;
                Low = low;
                Landed = landed;
                Straight = straight;
                Seconds = seconds;
                FreeCard = freeCard;
                Seek = seek;
                Gifts = gifts ?? Array.Empty<BalloonType>();
                Items = items ?? Array.Empty<ItemType>();
                Ripe = ripe;
                Formation = formation;
                BubbleField = bubbleField;
                Cover = cover;
                Setup = setup;
            }

            // A clip of a frame setup's board and shot, all of which the setup itself says.
            internal static Highlight Written(string name, string setup)
            {
                return new Highlight(name, "", 0, 0f, "", setup: setup);
            }

            private static HashSet<string> SetOf(string list)
            {
                var set = new HashSet<string>(list.Split(','));
                set.Remove("");
                return set;
            }
        }

        // A frame setup (Tools/frame/README.md): its scene, its board in rows of text through its legend, and its
        // shot (the best that pops its "then", as a lance with "lance", sparing "spare"). The film takes only that
        // kind of setup: one that strips the board, or whose shot is a chain or an angle of its own, is refused.
        private sealed class WrittenBoard
        {
            // The times of day a setup may name, as Tools/stage/stage.py takes them.
            private static readonly Dictionary<string, float> Times = new()
            {
                { "dawn", DawnAngle }, { "day", DayAngle }, { "noon", DayAngle }, { "dusk", DuskAngle },
                { "night", 315f }
            };

            internal readonly string Scenario;
            internal readonly int Level;
            internal readonly int Seed;
            internal readonly float Time;
            internal readonly float Settle;
            internal readonly float Warm;
            internal readonly string Then;
            internal readonly bool Lance;
            internal readonly string Spare;

            // The setup's bushes first, as the deal stands them before any balloon: balloons float round them.
            internal readonly List<WrittenCell> Cells = new();

            // Time is NaN when the setup leaves the time of day as the deal has it.
            private WrittenBoard(JObject setup)
            {
                var scene = (JObject)setup["scene"] ?? new JObject();
                var shot = (JObject)setup["shot"] ?? new JObject();
                Refuse(scene, "strip");
                Refuse(shot, "chain", "angle", "margin");
                if ((bool?)shot["best"] == false)
                {
                    throw new InvalidOperationException("the film takes only a setup whose shot is its best");
                }

                Scenario = (string)scene["scenario"] ?? "";
                Level = (int?)scene["level"] ?? 0;
                Seed = (int?)scene["seed"] ?? 0;
                Time = TimeOf(scene["time"]);
                Settle = (float?)setup["settle"] ?? WrittenSettleSeconds;
                Warm = (float?)setup["warm"] ?? WrittenWarmSeconds;
                Then = (string)shot["then"] ?? "nuke";
                Lance = (bool?)shot["lance"] ?? false;
                Spare = (string)shot["spare"] ?? "";

                var legend = (JObject)setup["legend"] ?? new JObject();
                var top = (int?)setup["top_row"] ?? 0;
                var left = (int?)setup["left_column"] ?? 0;
                var balloons = new List<WrittenCell>();
                var rows = (JArray)setup["board"] ?? new JArray();
                for (var row = 0; row < rows.Count; row++)
                {
                    var line = (string)rows[row];
                    for (var col = 0; col < line.Length; col++)
                    {
                        var key = line[col].ToString();
                        if (key is " " or ".")
                        {
                            continue;
                        }

                        if (legend[key] is not JObject entry)
                        {
                            throw new InvalidOperationException($"board character '{key}' is not in the legend");
                        }

                        var cell = new WrittenCell(new Vector2Int(left + col, top + row), entry);
                        (cell.Actor.Length > 0 ? Cells : balloons).Add(cell);
                    }
                }

                Cells.AddRange(balloons);
            }

            internal static WrittenBoard Load(string path)
            {
                return new WrittenBoard(JObject.Parse(File.ReadAllText(path)));
            }

            private static void Refuse(JObject part, params string[] keys)
            {
                foreach (var key in keys)
                {
                    if (part[key] != null)
                    {
                        throw new InvalidOperationException($"the film can't play a setup with \"{key}\"");
                    }
                }
            }

            private static float TimeOf(JToken time)
            {
                if (time == null)
                {
                    return float.NaN;
                }

                return time.Type == JTokenType.String && Times.TryGetValue((string)time, out var named)
                    ? named
                    : (float)time;
            }

            internal Highlight AsHighlight(string name, string setup)
            {
                return new Highlight(name, Scenario, Level, float.IsNaN(Time) ? 0f : Time, Then, lance: Lance,
                    setup: setup);
            }
        }

        private readonly struct WrittenCell
        {
            internal readonly Vector2Int Slot;
            internal readonly string Type;
            internal readonly string Color;
            internal readonly string Item;
            internal readonly string Actor;
            internal readonly bool Full;

            internal WrittenCell(Vector2Int slot, JObject entry)
            {
                Slot = slot;
                Type = (string)entry["type"] ?? nameof(BalloonType.Simple);
                Color = (string)entry["color"] ?? "";
                Item = (string)entry["item"] ?? nameof(ItemType.None);
                Actor = (string)entry["actor"] ?? "";
                Full = (bool?)entry["full"] ?? false;
            }
        }
    }
}
#endif
