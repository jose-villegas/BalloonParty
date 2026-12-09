#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BalloonParty.Balloon.Formation;
using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Type;
using BalloonParty.Cheats;
using BalloonParty.Cheats.Autoplay;
using BalloonParty.Configuration.Balloons;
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
    ///         The README's film (<see cref="RunFilm" />) is a reel of highlights, one shot each
    ///         (<see cref="Highlights" />): a board dealt in the highlight's map at its time of day, dressed with
    ///         what it is about (a gift, an item, a ripe bubble cluster, a formation of unbreakables), and the
    ///         solver's shot at it, filmed from the aim line to the board settling, every frame a picture and the
    ///         sound each frame made taken from the game's own mix (<c>AudioRenderer</c>) rather than played. A
    ///         shot that misses on the real board is thrown away and the board dealt again.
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
        private const int HighlightAttempts = 5;

        // The plain balloons nearest the board's middle tried as an item's host, nearest first.
        private const int HostCandidates = 8;

        // Unbreakables put on the board for a formation to gather, and how long it may take them: the run's first
        // reshape, then their walk into the shape.
        private const int FormationMembers = 4;
        private const float FormationSeconds = 8f;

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

        // The film, in order: one shot of each, every map at more than one time of day, and each map's own
        // dynamics (the meadow's mushrooms, the sky's tied toughs, the water's bubbles) and a formation of each
        // kind in the shots that have them.
        private static readonly Highlight[] Highlights =
        {
            new("chain", "meadow", 4, DayAngle, HighlightShot.Chain),
            new("bomb", "sky", 9, DawnAngle, HighlightShot.Item, ItemType.Bomb),
            new("laser", "meadow", 4, DuskAngle, HighlightShot.Item, ItemType.Laser),
            new("lightning", "water", 8, NightAngle, HighlightShot.Item, ItemType.Lightning),
            new("paint", "paper", 7, DayAngle, HighlightShot.Item, ItemType.Paint),
            new("shield", "sky", 9, NightAngle, HighlightShot.Item, ItemType.Shield,
                formation: FormationShapes.Horizontal),
            new("snipe", "water", 8, DuskAngle, HighlightShot.Item, ItemType.Snipe),
            new("heart", "meadow", 4, NightAngle, HighlightShot.Gift, gift: BalloonType.Heart),
            new("golden", "paper", 7, NightAngle, HighlightShot.Gift, gift: BalloonType.Golden,
                formation: FormationShapes.ItemCover),
            new("disco", "water", 8, DawnAngle, HighlightShot.Gift, gift: BalloonType.Disco,
                formation: FormationShapes.DiagonalDownLeft | FormationShapes.DiagonalDownRight),
            new("nuke", "sky", 9, DuskAngle, HighlightShot.Gift, gift: BalloonType.Nuke,
                formation: FormationShapes.Snake),
            new("bubbles", "water", 8, DayAngle, HighlightShot.Cluster),
            new("score", "sky", 9, DayAngle, HighlightShot.Score)
        };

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
        private static FileStream _sound;
        private static int _channels;
        private static int _filmFrame;
        private static bool _hearing;
        private static bool _wasMuted;
        private static int _clipFrom;
        private static bool _happened;
        private static ISlotActor _target;
        private static string _filmOutcome;
        private static string _only;
        private static string _why;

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
                foreach (var highlight in Highlights)
                {
                    if (_only.Length == 0 || Array.IndexOf(_only.Split(','), highlight.Name) >= 0)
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

        // Deals the highlight's board, dresses it and films its shot. A shot that misses on the real board, which
        // moves on while the solver's picture of it doesn't, is thrown away and the board dealt again.
        private static async Awaitable FilmHighlight(Highlight highlight)
        {
            for (var attempt = 0; attempt < HighlightAttempts; attempt++)
            {
                CheatState.FormationShapes = highlight.Formation;
                Expect(SceneStage.Deal(highlight.Scenario, highlight.FromLevel, PlaySeed + attempt));
                SetAngle(highlight.Angle);
                await Seconds(BoardSettleSeconds);
                if (!await Dress(highlight))
                {
                    Missed(highlight, attempt, _why);
                    continue;
                }

                var angle = Aim(highlight);
                if (float.IsNaN(angle))
                {
                    Missed(highlight, attempt, "no angle does it");
                    continue;
                }

                if (await FilmShot(highlight, angle))
                {
                    KeepClip(highlight, attempt);
                    return;
                }

                DropClip();
                Missed(highlight, attempt, FormattableString.Invariant($"the shot at {angle:0.#} degrees didn't do it"));
            }

            Moments.AppendLine(FormattableString.Invariant(
                $"{highlight.Name}: no shot came off in {HighlightAttempts} deals"));
        }

        private static void Missed(Highlight highlight, int attempt, string why)
        {
            Moments.AppendLine(FormattableString.Invariant($"{highlight.Name}, deal {attempt + 1}: {why}"));
        }

        // Puts on the board what the highlight is about: its gift, its item on a balloon the cannon can reach, a
        // ripe bubble cluster, and its formation's unbreakables. False when the board has no place for them.
        private static async Awaitable<bool> Dress(Highlight highlight)
        {
            _target = null;
            if (highlight.Shot == HighlightShot.Gift)
            {
                PlaceGift(highlight.Gift);
                await Seconds(GiftSettleSeconds);
                _target = Find(actor => actor is IBalloonModel balloon && balloon.TypeName == highlight.Gift);
            }

            if (highlight.Formation != FormationShapes.None)
            {
                PlaceUnbreakables();
                if (!await WaitUntil(InFormation, FormationSeconds))
                {
                    _why = "no formation formed";
                    return false;
                }
            }

            switch (highlight.Shot)
            {
                case HighlightShot.Item:
                    return await HostItem(highlight.Item);
                case HighlightShot.Cluster:
                    return await HostCluster();
                default:
                    _why = "the gift isn't on the board";
                    return highlight.Shot != HighlightShot.Gift || _target != null;
            }
        }

        // The item on the plain balloon nearest the middle that some angle pops, nearest first.
        private static async Awaitable<bool> HostItem(ItemType item)
        {
            var candidates = PlainBalloonsByMiddle();
            for (var i = 0; i < candidates.Count && i < HostCandidates; i++)
            {
                var holder = (IHasWriteableItemSlot)candidates[i].Actor;
                holder.Item.Value = item;
                await Seconds(ItemAppearSeconds);
                if (!float.IsNaN(AimAt(candidates[i].Actor)))
                {
                    _target = candidates[i].Actor;
                    return true;
                }

                holder.Item.Value = ItemType.None;
            }

            _why = FormattableString.Invariant($"no angle pops any of {Math.Min(candidates.Count, HostCandidates)} hosts");
            return false;
        }

        // A ripe bubble cluster some angle pops: the board's own cluster if it has one, else one put in the place
        // of the plain balloon nearest the middle that some angle pops.
        private static async Awaitable<bool> HostCluster()
        {
            _target = Find(actor => actor is BubbleClusterModel);
            if (_target == null || float.IsNaN(AimAt(_target)))
            {
                var candidates = PlainBalloonsByMiddle();
                _target = null;
                for (var i = 0; i < candidates.Count && i < HostCandidates && _target == null; i++)
                {
                    if (float.IsNaN(AimAt(candidates[i].Actor)))
                    {
                        continue;
                    }

                    var slot = candidates[i].Slot;
                    Expect(SceneStage.Place(nameof(BalloonType.BubbleCluster), slot.x, slot.y, nameof(ItemType.None), true));
                    await Seconds(ItemAppearSeconds);
                    _target = Resolve<SlotGrid>().At(slot) as BubbleClusterModel;
                }
            }

            if (_target is not BubbleClusterModel cluster)
            {
                _why = "no place for a bubble cluster that a shot can reach";
                return false;
            }

            cluster.SetBubbles(Resolve<IBalloonsConfiguration>().BubbleMergeMax);
            await Seconds(ItemAppearSeconds);
            return true;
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

        private static bool InFormation()
        {
            return Find(actor => actor is IFormationMember { InFormation: { Value: true } }) != null;
        }

        // Where the shot goes, from the board as it stands now; NaN when no angle does what the highlight is for.
        private static float Aim(Highlight highlight)
        {
            switch (highlight.Shot)
            {
                case HighlightShot.Chain:
                    return AngleOf(SceneStage.Chain());
                case HighlightShot.Gift:
                    return AngleOf(SceneStage.BestShot(highlight.Gift.ToString(), highlight.Gift != BalloonType.Heart));
                case HighlightShot.Score:
                    return Solver().TryFindBestAngle(out var best) ? best : float.NaN;
                default:
                    return AimAt(_target);
            }
        }

        // The solver's best shot that pops this balloon, wherever it stands now; NaN if none does or it is gone.
        private static float AimAt(ISlotActor target)
        {
            var slot = SlotOf(target);
            return slot == null
                ? float.NaN
                : AngleOf(SceneStage.BestShot(FormattableString.Invariant($"{slot.Value.x},{slot.Value.y}")));
        }

        // The clip: the aim line held, the shot, and the board until it settles; for an item that arms the ball,
        // the armed ball's own best shot after it. True when the shot did what the highlight is for.
        private static async Awaitable<bool> FilmShot(Highlight highlight, float angle)
        {
            _happened = highlight.Shot == HighlightShot.Score;
            var nuke = highlight.Shot == HighlightShot.Gift && highlight.Gift == BalloonType.Nuke;
            if (nuke)
            {
                _target = null;
            }
            using var hits = Resolve<ISubscriber<ActorHitMessage>>().Subscribe(OnHit);

            // A nuke leaves the board by its own blast, not by a hit that pops it.
            using var blasts = Resolve<ISubscriber<NukeDetonatedMessage>>().Subscribe(_ => _happened = nuke);
            BeginClip();
            await FilmShotAt(angle, highlight.Shot == HighlightShot.Chain);
            if (nuke)
            {
                await FilmUntil(() => _happened, NukeFrames);
                await FilmFrames(BlastFrames);
            }

            if (_happened && highlight.ArmsTheBall)
            {
                await FilmUntil(() => Thrower()?.IsReadyToFire() == true, FlightFrames);
                if (Solver().TryFindBestAngle(out var armed))
                {
                    await FilmShotAt(armed, false);
                }
            }

            EndClip();
            return _happened;
        }

        private static void OnHit(ActorHitMessage hit)
        {
            if (_target != null && hit.Outcome == HitOutcome.Pop && ReferenceEquals(hit.Actor, _target))
            {
                _happened = true;
            }
        }

        // One shot: the aim line held, the ball fired, and the board until the last ball has landed and settled.
        // For a mushroom chain, the shot came off if the ball turned into a lance on the way.
        private static async Awaitable FilmShotAt(float angle, bool chain)
        {
            Expect(SceneStage.Aim(angle));
            await FilmFrames(AimFrames);
            Expect(SceneStage.Fire(angle));
            var quiet = 0;
            for (var frame = 0; frame < FlightFrames && quiet < SettleFrames; frame++)
            {
                var registry = Resolve<IProjectileRegistry>();
                quiet = registry.InFlightCount == 0 ? quiet + 1 : 0;
                if (chain && registry.InFlightCount > 0 && registry.InFlightAt(0).IsPiercing.Value)
                {
                    _happened = true;
                }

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
            ScreenCapture.CaptureScreenshot(Path.Combine(_outDir,
                FormattableString.Invariant($"film_{_filmFrame:00000}.png")));
            _filmFrame++;
            var samples = new NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame() * _channels,
                Allocator.Temp);
            AudioRenderer.Render(samples);
            ClipSound.Add(samples.Reinterpret<byte>(sizeof(float)).ToArray());
            samples.Dispose();
        }

        private static void KeepClip(Highlight highlight, int attempt)
        {
            foreach (var chunk in ClipSound)
            {
                _sound.Write(chunk, 0, chunk.Length);
            }

            Moments.AppendLine(FormattableString.Invariant(
                $"{highlight.Name}: {(_filmFrame - _clipFrom) * Time.fixedDeltaTime:0.0} s, {highlight.Scenario} at {highlight.Angle:0} degrees, deal {attempt + 1}"));
        }

        // The last frame was written at the end of the frame it was taken in, before this one began.
        private static void DropClip()
        {
            for (var frame = _clipFrom; frame < _filmFrame; frame++)
            {
                File.Delete(Path.Combine(_outDir, FormattableString.Invariant($"film_{frame:00000}.png")));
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

        // Real seconds while the game runs at its own pace between clips.
        private static async Awaitable Seconds(float seconds)
        {
            var until = EditorApplication.timeSinceStartup + seconds;
            while (EditorApplication.timeSinceStartup < until)
            {
                await Awaitable.NextFrameAsync();
            }
        }

        private static async Awaitable<bool> WaitUntil(Func<bool> done, float seconds)
        {
            var until = EditorApplication.timeSinceStartup + seconds;
            while (!done())
            {
                if (EditorApplication.timeSinceStartup >= until)
                {
                    return false;
                }

                await Awaitable.NextFrameAsync();
            }

            return true;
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
            _sound?.Dispose();
            _sound = null;
            CheatState.FormationShapes = FormationShapes.None;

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

        private enum HighlightShot
        {
            // A shot that pops the balloon carrying the highlight's item.
            Item,

            // A shot that pops the highlight's gift balloon: a lance for the plated ones and the nuke.
            Gift,

            // A shot off the meadow's mushrooms that earns the lance.
            Chain,

            // A shot that bursts a ripe bubble cluster.
            Cluster,

            // The best-scoring shot the solver finds.
            Score
        }

        private readonly struct Highlight
        {
            internal readonly string Name;
            internal readonly string Scenario;
            internal readonly int FromLevel;
            internal readonly float Angle;
            internal readonly HighlightShot Shot;
            internal readonly ItemType Item;
            internal readonly BalloonType Gift;
            internal readonly FormationShapes Formation;

            // A shield or a snipe pays the next ball, so its clip goes on to that ball's shot.
            internal bool ArmsTheBall => Shot == HighlightShot.Item && Item is ItemType.Shield or ItemType.Snipe;

            internal Highlight(string name, string scenario, int fromLevel, float angle, HighlightShot shot,
                ItemType item = ItemType.None, BalloonType gift = BalloonType.Simple,
                FormationShapes formation = FormationShapes.None)
            {
                Name = name;
                Scenario = scenario;
                FromLevel = fromLevel;
                Angle = angle;
                Shot = shot;
                Item = item;
                Gift = gift;
                Formation = formation;
            }
        }
    }
}
#endif
