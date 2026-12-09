#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Type;
using BalloonParty.Cheats;
using BalloonParty.Cheats.Autoplay;
using BalloonParty.Configuration.Items;
using BalloonParty.Configuration.Level;
using BalloonParty.Editor.Staging;
using BalloonParty.Game;
using BalloonParty.Game.Level;
using BalloonParty.Game.Run;
using BalloonParty.Projectile;
using BalloonParty.Shared.Diagnostics;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Messages;
using BalloonParty.Shared.Pause;
using BalloonParty.Shared.SceneLight;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Capabilities;
using BalloonParty.Slots.Grid;
using BalloonParty.Solver;
using BalloonParty.Thrower;
using BalloonParty.UI.GameOver;
using MessagePipe;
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
    ///         same levels; the play itself still differs a little from one retake to the next.
    ///     </para>
    ///     <para>
    ///         The README's film (<see cref="RunFilm" />) is a reel of highlights cut from the bot's own play: a run
    ///         from the first level, the dice and the day running as in any run. Where the board offers something
    ///         the reel still lacks (<see cref="Wanted" />: a gift, an item's balloon, the mushrooms' lance, a ripe
    ///         cluster) the bot goes for it if some angle gets it, and otherwise takes its best shot. Before each
    ///         shot the solver foresees what it pops; one that would show something the reel lacks, or score more
    ///         than any before it, is filmed from the aim line to the board settling, every frame a picture and the
    ///         sound each frame made taken from the game's own mix (<c>AudioRenderer</c>) rather than played, and a
    ///         nuke lit along the way is filmed on to its blast. A filmed shot that didn't show what it was filmed
    ///         for is thrown away. The clips follow one another in the order they were played.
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

        // A highlight's clip, in frames of one physics step (0.02 s): the aim line held before each shot, the
        // board left to settle after the last ball lands, and the longest a shot may take to land.
        private const int AimFrames = 30;
        private const int SettleFrames = 60;
        private const int FlightFrames = 400;

        // The longest a nuke's fuse may take to set it off after the lance that lights it has landed, and its
        // blast after.
        private const int NukeFrames = 400;
        private const int BlastFrames = 90;

        // A highlight whose shot misses on the real board is dealt again, on the next seed, up to this many times.
        // A shot only counts as the run's best score past its first few, which score little.
        private const int RecordAfterShots = 15;

        // How many of the board's item balloons the bot weighs going for on a shot.
        private const int ItemHostsWeighed = 3;

        // Real seconds the bot plays for the reel; past them the reel is cut from what it has.
        private const float HuntSeconds = 6600f;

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

        // What the reel shows, one clip each at least, besides the run's best-scoring shot: the mushrooms'
        // chain that earns the lance, the six items, the four gifts, and a ripe bubble cluster burst whole.
        private static readonly string[] Wanted =
        {
            "chain", "bomb", "laser", "lightning", "paint", "shield", "snipe", "heart", "golden", "disco", "nuke",
            "bubbles"
        };

        // The gifts the bot aims for: each pays when popped. A nuke is lit by any hit and goes off by itself.
        private static readonly BalloonType[] AimedGifts = { BalloonType.Heart, BalloonType.Golden, BalloonType.Disco };

        private static readonly List<Clip> Clips = new();

        // What the clips kept so far show.
        private static readonly HashSet<string> Shown = new();

        // What the clip being filmed has shown so far.
        private static readonly HashSet<string> Seen = new();

        // The sound of the clip being filmed, a frame's worth each, kept only if its shot comes off.
        private static readonly List<byte[]> ClipSound = new();

        private static readonly List<Step> Steps = new();

        // What a still does while the world is held, each after its wait in real seconds.
        private static readonly Queue<(float Wait, Action Do)> Hold = new();

        // The balloons gone in each of the last GloryWindowFrames frames.
        private static readonly Queue<(int Frame, int Gone)> Gone = new();

        private static readonly StringBuilder Moments = new();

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
        private static int _channels;
        private static int _filmFrame;
        private static bool _hearing;
        private static bool _wasMuted;
        private static string _clipDir;
        private static int _clipFrames;
        private static string _filmOutcome;
        private static string _only;
        private static int _shots;
        private static int _bestForeseen;
        private static int _runs;
        private static Clip _scoreClip;
        private static bool _nukeLit;
        private static bool _nukeBlown;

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
        ///     <see cref="SoundFile" />, with the rate and the channels in <see cref="SoundFormatFile" />, and what
        ///     each clip shows in <see cref="MomentsFile" />. With <paramref name="only" />, a comma list of
        ///     <see cref="Wanted" />'s names, the bot hunts only those.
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
            _ = FilmPlay();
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

        // The bot plays the run until the reel has all it wants or the time is up, and the reel is put together
        // from the clips kept. What went wrong, if anything, is left in _filmOutcome for the step list.
        private static async Awaitable FilmPlay()
        {
            try
            {
                using var hits = Resolve<ISubscriber<ActorHitMessage>>().Subscribe(OnHit);
                using var lances = Resolve<ISubscriber<MushroomLanceMessage>>().Subscribe(_ => Seen.Add("chain"));
                using var bursts = Resolve<ISubscriber<RipeBubbleBurstMessage>>().Subscribe(OnBurst);
                using var lit = Resolve<ISubscriber<NukeArmedMessage>>().Subscribe(_ => _nukeLit = true);
                using var blown = Resolve<ISubscriber<NukeDetonatedMessage>>().Subscribe(OnBlast);
                StartRun();
                var until = EditorApplication.timeSinceStartup + HuntSeconds;
                while (EditorApplication.timeSinceStartup < until && Lacking().Count > 0)
                {
                    await Awaitable.NextFrameAsync();
                    _playFrame++;
                    _nukeLit &= Lacking().Contains("nuke");
                    if (_nukeLit)
                    {
                        // Lit by a shot that wasn't filmed: its count and its blast are still to come.
                        BeginClip();
                        await FilmNuke();
                        EndClip();
                        Judge(false);
                    }
                    else if (ReadyToShoot())
                    {
                        await PlayShot();
                    }
                }

                Assemble();
                _filmOutcome = "";
            }
            catch (Exception e)
            {
                _filmOutcome = e.ToString();
            }
        }

        // A run from the first level on the reel's seed, the day running from morning as in play.
        private static void StartRun()
        {
            foreach (var dir in Directory.GetDirectories(_outDir, "clip_*"))
            {
                Directory.Delete(dir, true);
            }

            Clips.Clear();
            Shown.Clear();
            _scoreClip = null;
            _shots = 0;
            _bestForeseen = 0;
            _runs = 0;
            _nukeLit = false;
            Unfreeze();
            CheatState.BlockLevelUp = false;
            CheatState.TimeOfDaySpeedScale = 1f;
            CheatState.StartLevel = 1;
            CheatState.PinnedRunSeed = PlaySeed;
            CheatState.ForcedRunSeed = PlaySeed;
            Resolve<RunController>().RestartRun();
            SetAngle(MorningAngle);
            UnityEngine.Random.InitState(PlaySeed);
            Time.captureDeltaTime = Time.fixedDeltaTime;
            _playFrame = 0;
            _nextShotFrame = DealFrames;
        }

        // Whether the bot fires now: in play, the cannon ready, and no sooner than a player would fire again. A
        // lost run is restarted from the first level on the next seed, as a player would press Restart.
        private static bool ReadyToShoot()
        {
            if (Navigation.Current.Value == NavigationState.GameOver)
            {
                CheatState.PinnedRunSeed = PlaySeed + _runs + 1;
                if (AutoplayTap.ButtonThatCalls<GameOverScreen>(nameof(GameOverScreen.OnRestartPressed)))
                {
                    _runs++;
                    _nextShotFrame = _playFrame + DealFrames;
                }

                return false;
            }

            var thrower = Thrower();
            return Navigation.Current.Value == NavigationState.Game &&
                Resolve<ILevelProgress>().Phase.Value == LevelUpPhase.Playing && _playFrame >= _nextShotFrame &&
                thrower != null && thrower.IsReadyToFire();
        }

        // One shot of the bot's, filmed when the solver foresees it showing what the reel lacks or beating the
        // run's best score so far.
        private static async Awaitable PlayShot()
        {
            _nextShotFrame = _playFrame + ShotGapFrames;
            var angle = PickAngle();
            if (float.IsNaN(angle))
            {
                return;
            }

            var foreseen = SceneStage.Foresee(angle, out var score);
            foreseen.IntersectWith(Lacking());
            _shots++;
            var record = _shots > RecordAfterShots && score > _bestForeseen;
            _bestForeseen = Math.Max(_bestForeseen, score);
            if (foreseen.Count == 0 && !record)
            {
                Expect(SceneStage.Fire(angle));
                return;
            }

            BeginClip();
            await FilmShotAt(angle);
            if (_nukeLit && Lacking().Contains("nuke"))
            {
                await FilmNuke();
            }

            // A shield or a snipe arms the next ball, so its clip goes on to that ball's shot.
            if (Seen.Contains("shield") || Seen.Contains("snipe"))
            {
                await FilmUntil(() => Thrower()?.IsReadyToFire() == true, FlightFrames);
                if (Solver().TryFindBestAngle(out var armed))
                {
                    await FilmShotAt(armed);
                }
            }

            EndClip();
            Judge(record);
            _nextShotFrame = _playFrame + ShotGapFrames;
        }

        // Where the bot aims: at what the reel lacks if the board has it and some angle gets it, as a player goes
        // for a gift or an item, else its best shot.
        private static float PickAngle()
        {
            var lacking = Lacking();
            var angle = AimForGift(lacking);
            if (float.IsNaN(angle))
            {
                angle = AimForHost(lacking);
            }

            if (float.IsNaN(angle) && lacking.Contains("chain"))
            {
                angle = AngleOf(SceneStage.Chain());
            }

            return float.IsNaN(angle) && Solver().TryFindBestAngle(out var best) ? best : angle;
        }

        // The best shot that pops a gift the reel lacks, if the board has one; NaN if not.
        private static float AimForGift(HashSet<string> lacking)
        {
            foreach (var gift in AimedGifts)
            {
                var name = gift.ToString().ToLowerInvariant();
                if (lacking.Contains(name) && Find(actor => actor is IBalloonModel balloon && balloon.TypeName == gift) != null)
                {
                    var angle = AngleOf(SceneStage.BestShot(name));
                    if (!float.IsNaN(angle))
                    {
                        return angle;
                    }
                }
            }

            return float.NaN;
        }

        // The best shot that pops one of the first few balloons whose item (or ripe cluster) the reel lacks.
        private static float AimForHost(HashSet<string> lacking)
        {
            var hosts = Hosts(lacking);
            for (var i = 0; i < hosts.Count && i < ItemHostsWeighed; i++)
            {
                var angle = AimAt(hosts[i]);
                if (!float.IsNaN(angle))
                {
                    return angle;
                }
            }

            return float.NaN;
        }

        // The board's balloons that carry an item the reel lacks, or are a ripe cluster when it lacks one.
        private static List<ISlotActor> Hosts(HashSet<string> lacking)
        {
            var hosts = new List<ISlotActor>();
            var grid = Resolve<SlotGrid>();
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    var actor = grid.At(new Vector2Int(col, row));
                    var item = actor is IHasItemSlot holder ? holder.Item.Value : ItemType.None;
                    var ripe = actor is BubbleClusterModel cluster && cluster.Ripe.Value;
                    if (item != ItemType.None && lacking.Contains(Lower(item)) || ripe && lacking.Contains("bubbles"))
                    {
                        hosts.Add(actor);
                    }
                }
            }

            return hosts;
        }

        // What the reel still lacks: of Wanted (or of the names asked for), what no kept clip shows yet.
        private static HashSet<string> Lacking()
        {
            var lacking = new HashSet<string>();
            var only = _only.Length == 0 ? Wanted : _only.Split(',');
            foreach (var kind in Wanted)
            {
                if (!Shown.Contains(kind) && Array.IndexOf(only, kind) >= 0)
                {
                    lacking.Add(kind);
                }
            }

            return lacking;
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

            if (hit.Actor is IBalloonModel balloon && Array.IndexOf(AimedGifts, balloon.TypeName) >= 0)
            {
                Seen.Add(balloon.TypeName.ToString().ToLowerInvariant());
            }
        }

        private static void OnBurst(RipeBubbleBurstMessage burst)
        {
            if (burst.Kind == RipeBurstKind.Ripple)
            {
                Seen.Add("bubbles");
            }
        }

        private static void OnBlast(NukeDetonatedMessage blast)
        {
            _nukeBlown = true;
            Seen.Add("nuke");
        }

        // The clip just filmed is kept if it showed something the reel lacked, or if it is the run's best score
        // yet, which takes that over from the clip that had it.
        private static void Judge(bool record)
        {
            var shows = new HashSet<string>(Seen);
            shows.IntersectWith(Lacking());
            if (shows.Count == 0 && !record)
            {
                DropClip();
                return;
            }

            if (record)
            {
                if (_scoreClip != null)
                {
                    _scoreClip.Shows.Remove("score");
                    if (_scoreClip.Shows.Count == 0)
                    {
                        Directory.Delete(_scoreClip.Dir, true);
                        Clips.Remove(_scoreClip);
                    }
                }

                shows.Add("score");
            }

            var clip = KeepClip(shows);
            _scoreClip = record ? clip : _scoreClip;
            Shown.UnionWith(shows);
        }

        // The lit nuke's count and its blast, and the board a moment after.
        private static async Awaitable FilmNuke()
        {
            _nukeLit = false;
            await FilmUntil(() => _nukeBlown, NukeFrames);
            await FilmFrames(BlastFrames);
        }

        // The solver's best shot that pops this balloon, wherever it stands now; NaN if none does or it is gone.
        private static float AimAt(ISlotActor target)
        {
            var slot = SlotOf(target);
            return slot == null
                ? float.NaN
                : AngleOf(SceneStage.BestShot(FormattableString.Invariant($"{slot.Value.x},{slot.Value.y}")));
        }

        // One shot: the aim line held, the ball fired, and the board until the last ball has landed and settled.
        private static async Awaitable FilmShotAt(float angle)
        {
            Expect(SceneStage.Aim(angle));
            await FilmFrames(AimFrames);
            Expect(SceneStage.Fire(angle));
            var quiet = 0;
            for (var frame = 0; frame < FlightFrames && quiet < SettleFrames; frame++)
            {
                quiet = Resolve<IProjectileRegistry>().InFlightCount == 0 ? quiet + 1 : 0;
                FilmFrame();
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

        // From here the sound each frame makes is taken from the game's mix rather than played, and the frames
        // go to a folder of the clip's own until it is judged.
        private static void BeginClip()
        {
            _clipDir = Path.Combine(_outDir, FormattableString.Invariant($"clip_{Clips.Count + 1:000}_{_shots:0000}"));
            Directory.CreateDirectory(_clipDir);
            _clipFrames = 0;
            ClipSound.Clear();
            Seen.Clear();
            _nukeBlown = false;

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
        }

        // One frame of the clip: the screen as this frame draws it, and the sound this frame made.
        private static void FilmFrame()
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(_clipDir,
                FormattableString.Invariant($"f_{_clipFrames:00000}.png")));
            _clipFrames++;
            var samples = new NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame() * _channels,
                Allocator.Temp);
            AudioRenderer.Render(samples);
            ClipSound.Add(samples.Reinterpret<byte>(sizeof(float)).ToArray());
            samples.Dispose();
        }

        private static Clip KeepClip(HashSet<string> shows)
        {
            using (var sound = File.Create(Path.Combine(_clipDir, SoundFile)))
            {
                foreach (var chunk in ClipSound)
                {
                    sound.Write(chunk, 0, chunk.Length);
                }
            }

            var note = FormattableString.Invariant(
                $"level {Resolve<ILevelProgress>().Level.Value}, run {_runs + 1}, shot {_shots}, the day at {Resolve<TimeOfDayClock>().CurrentAngleDegrees:0} degrees");
            var clip = new Clip(_clipDir, _clipFrames, shows, note);
            Clips.Add(clip);
            return clip;
        }

        // The last frame was written at the end of the frame it was taken in, before this one began.
        private static void DropClip()
        {
            Directory.Delete(_clipDir, true);
            ClipSound.Clear();
        }

        // The kept clips in the order they were played, as one run of frames and one sound.
        private static void Assemble()
        {
            using (var sound = File.Create(Path.Combine(_outDir, SoundFile)))
            {
                foreach (var clip in Clips)
                {
                    for (var frame = 0; frame < clip.Frames; frame++)
                    {
                        File.Move(Path.Combine(clip.Dir, FormattableString.Invariant($"f_{frame:00000}.png")),
                            Path.Combine(_outDir, FormattableString.Invariant($"film_{_filmFrame:00000}.png")));
                        _filmFrame++;
                    }

                    var bytes = File.ReadAllBytes(Path.Combine(clip.Dir, SoundFile));
                    sound.Write(bytes, 0, bytes.Length);
                    Directory.Delete(clip.Dir, true);
                    Moments.AppendLine(FormattableString.Invariant(
                        $"{string.Join(", ", clip.Shows)}: {clip.Frames * Time.fixedDeltaTime:0.0} s, {clip.Note}"));
                }
            }

            var lacking = Lacking();
            if (lacking.Count > 0)
            {
                Moments.AppendLine($"not in the reel: {string.Join(", ", lacking)}");
            }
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

        // Where the balloon stands now, or null once it has left the board.
        private static Vector2Int? SlotOf(ISlotActor target)
        {
            if (target == null)
            {
                return null;
            }

            var grid = Resolve<SlotGrid>();
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    var slot = new Vector2Int(col, row);
                    if (ReferenceEquals(grid.At(slot), target))
                    {
                        return slot;
                    }
                }
            }

            return null;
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

            // Edit-mode tests run in this same domain and read the cheats as they are left.
            CheatState.PinnedRunSeed = 0;
            CheatState.ForcedRunSeed = 0;
            CheatState.BlockLevelUp = false;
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

        // One kept clip: its frames and its sound in a folder of their own until the reel is put together.
        private sealed class Clip
        {
            internal readonly string Dir;
            internal readonly int Frames;
            internal readonly HashSet<string> Shows;
            internal readonly string Note;

            internal Clip(string dir, int frames, HashSet<string> shows, string note)
            {
                Dir = dir;
                Frames = frames;
                Shows = shows;
                Note = note;
            }
        }
    }
}
#endif
