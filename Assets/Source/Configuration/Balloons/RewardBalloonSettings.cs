using System;
using System.Collections.Generic;
using UnityEngine;

namespace BalloonParty.Configuration.Balloons
{
    [Serializable]
    public class RewardBalloonSettings : IRewardBalloonSettings
    {
        [Tooltip("The level's completion (each colour's points, capped at the goal, over all the goals) from which " +
                 "an ordinary level that won its golden balloon brings it.")]
        [SerializeField] [Range(0f, 1f)] private float _goldenAtCompletion = 0.5f;

        [Tooltip("Off a purple level, every this many levels from the Sure Golden Level on rolls once for a single " +
                 "golden balloon, which comes at Golden At Completion. 1 = every level. 0 turns the roll off.")]
        [SerializeField] [Min(0)] private int _ordinaryGoldenEveryLevels = 1;

        [Tooltip("The chance, 0 to 1, that such a level gets its golden balloon, at the sure level. It eases off " +
                 "the further the run goes (Ordinary Chance Halved After Levels), and each level without one raises " +
                 "it (Ordinary Chance Growth Per Level).")]
        [SerializeField] [Range(0f, 1f)] private float _ordinaryGoldenChance = 0.15f;

        [Tooltip("A level that always brings a single golden balloon, the player's first sight of one, with no " +
                 "roll. 0 for none.")]
        [SerializeField] [Min(0)] private int _sureGoldenLevel = 5;

        [Tooltip("How much of the sure level is done when its golden balloon comes, 0 to 1: early, so the " +
                 "player meets it with the level still ahead of them.")]
        [SerializeField] [Range(0f, 1f)] private float _sureGoldenAtCompletion = 0.1f;

        [Tooltip("Spawn lines between a purple level's reward rolls, golden and heart each counted on its own. Each " +
                 "kind's first roll comes on the first line it can; lines while one of that kind is on the board " +
                 "don't count.")]
        [SerializeField] [Min(1)] private int _purpleRollEveryLines = 6;

        [Tooltip("The level's completion, 0 to 1, from which a purple level rolls for golden balloons.")]
        [SerializeField] [Range(0f, 1f)] private float _purpleGoldenAtCompletion = 0.15f;

        [Tooltip("A purple level's golden balloons: the chance each roll brings the next one, the first entry for " +
                 "the first. The count caps the level's golden balloons. Never more than one on the board.")]
        [SerializeField] [Range(0f, 1f)] private float[] _purpleGoldenChances = { 0.35f, 0.2f, 0.1f };

        [Tooltip("A purple level's heart balloons, rolled from the level's start, at full hearts too (a heart popped " +
                 "there goes past the maximum): the chance each roll brings the next one, the first entry for the " +
                 "first. The count caps the level's heart balloons. The roll while hurt and its cooldown are off on a " +
                 "purple level. Never more than one on the board.")]
        [SerializeField] [Range(0f, 1f)] private float[] _purpleHeartChances = { 0.3f, 0.15f, 0.06f };

        [Tooltip("The disco ball (PLAN-DiscoBalloon) follows the golden balloon's rules with its own numbers, a little " +
                 "more often than the golden and less than the heart. The level's completion from which an " +
                 "ordinary level that won its disco ball brings it.")]
        [SerializeField] [Range(0f, 1f)] private float _discoAtCompletion = 0.35f;

        [Tooltip("Off a purple level, every this many levels from the Sure Disco Level on rolls once for a single " +
                 "disco ball, which comes at Disco At Completion. 1 = every level. 0 turns the roll off.")]
        [SerializeField] [Min(0)] private int _ordinaryDiscoEveryLevels = 1;

        [Tooltip("The chance, 0 to 1, that such a level gets its disco ball, at the sure level. It eases off and " +
                 "grows as the golden balloon's does.")]
        [SerializeField] [Range(0f, 1f)] private float _ordinaryDiscoChance = 0.17f;

        [Tooltip("A level that always brings a single disco ball, the player's first sight of one, with no roll. " +
                 "After the golden balloon's sure level, so the player already knows only a pierce breaks a plated " +
                 "balloon. 0 for none.")]
        [SerializeField] [Min(0)] private int _sureDiscoLevel = 8;

        [Tooltip("How much of the sure level is done when its disco ball comes, 0 to 1: early, so the rainbow board " +
                 "has the level still ahead of it.")]
        [SerializeField] [Range(0f, 1f)] private float _sureDiscoAtCompletion = 0.15f;

        [Tooltip("The level's completion, 0 to 1, from which a purple level rolls for disco balls.")]
        [SerializeField] [Range(0f, 1f)] private float _purpleDiscoAtCompletion = 0.25f;

        [Tooltip("A purple level's disco balls: the chance each roll brings the next one, the first entry for the " +
                 "first. 1 makes it sure: every purple level gets one. The count caps the level's disco balls. Never " +
                 "more than one on the board.")]
        [SerializeField] [Range(0f, 1f)] private float[] _purpleDiscoChances = { 1f, 0.25f, 0.15f };

        [Tooltip("How the golden balloon's and the disco ball's ordinary chances ease off over a run: each is " +
                 "halved this many levels past its sure level, a third at twice that, and so on. 0 = they never ease.")]
        [SerializeField] [Min(0)] private int _ordinaryChanceHalvedAfterLevels = 20;

        [Tooltip("Soft pity for the golden balloon and the disco ball off purple: each level since the last one of " +
                 "that kind was placed adds this to its ordinary chance, so an eased chance never stays low. At 0.11 " +
                 "each comes on average every 3.4 levels, a little more often early in the run than late.")]
        [SerializeField] [Range(0f, 1f)] private float _ordinaryChanceGrowthPerLevel = 0.11f;

        [Tooltip("The disco ball's soft pity inside a level: an ordinary level that lost its roll rolls again each " +
                 "time this much more of it is done (0.15 = at 15%, 30%, ... 90%). A level takes longer the deeper " +
                 "the run, so the ball that speeds it up gets likelier the longer the level lasts. 0 = off.")]
        [SerializeField] [Range(0f, 1f)] private float _discoPityEveryCompletion = 0.15f;

        [Tooltip("The chance of the first of those rolls, 0 to 1. Each later one adds it again: at 0.02 they are " +
                 "2%, 4%, ... 12%, about one level in three that lost its first roll.")]
        [SerializeField] [Range(0f, 1f)] private float _discoPityChancePerStep = 0.02f;

        [Tooltip("Chance per second of play of a heart balloon while one heart is missing, off a purple level, " +
                 "rolled as each spawn line comes for the seconds since the one before. Full hearts never roll one.")]
        [SerializeField] [Range(0f, 1f)] private float _heartChanceMissingOne = 0.0053f;

        [Tooltip("Chance per second of play of a heart balloon while two or more hearts are missing.")]
        [SerializeField] [Range(0f, 1f)] private float _heartChanceMissingTwo = 0.016f;

        [Tooltip("Seconds of play after a heart balloon is placed before another can roll.")]
        [SerializeField] [Min(0f)] private float _heartCooldownSeconds = 17f;

        [Tooltip("How every heart balloon's chance eases off over a run, a purple level's too: halved this many " +
                 "levels in, a third at twice that. 0 is never.")]
        [SerializeField] [Min(0)] private int _heartChanceHalvedAfterLevels = 12;

        [Tooltip("Real seconds to return to full speed after a Disco, Golden or Lucky Wrap pop. Zero disables it.")]
        [SerializeField, Min(0f)] private float _popSlowMoSeconds = 0.26f;

        [Tooltip("Starting speed of the board and golden spiral on a reward pop.")]
        [SerializeField, Range(0.05f, 1f)] private float _popSlowMoTimeScale = 0.25f;

        public float PopSlowMoSeconds => _popSlowMoSeconds;
        public float PopSlowMoTimeScale => _popSlowMoTimeScale;
        public float GoldenAtCompletion => _goldenAtCompletion;
        public int OrdinaryGoldenEveryLevels => _ordinaryGoldenEveryLevels;
        public float OrdinaryGoldenChance => _ordinaryGoldenChance;
        public int SureGoldenLevel => _sureGoldenLevel;
        public float SureGoldenAtCompletion => _sureGoldenAtCompletion;
        public int PurpleRollEveryLines => Mathf.Max(1, _purpleRollEveryLines);
        public float PurpleGoldenAtCompletion => _purpleGoldenAtCompletion;
        public IReadOnlyList<float> PurpleGoldenChances => _purpleGoldenChances;
        public IReadOnlyList<float> PurpleHeartChances => _purpleHeartChances;
        public float DiscoAtCompletion => _discoAtCompletion;
        public int OrdinaryDiscoEveryLevels => _ordinaryDiscoEveryLevels;
        public float OrdinaryDiscoChance => _ordinaryDiscoChance;
        public int OrdinaryChanceHalvedAfterLevels => _ordinaryChanceHalvedAfterLevels;
        public float OrdinaryChanceGrowthPerLevel => _ordinaryChanceGrowthPerLevel;
        public float DiscoPityEveryCompletion => _discoPityEveryCompletion;
        public float DiscoPityChancePerStep => _discoPityChancePerStep;
        public int SureDiscoLevel => _sureDiscoLevel;
        public float SureDiscoAtCompletion => _sureDiscoAtCompletion;
        public float PurpleDiscoAtCompletion => _purpleDiscoAtCompletion;
        public IReadOnlyList<float> PurpleDiscoChances => _purpleDiscoChances;
        public float HeartChanceMissingOne => _heartChanceMissingOne;
        public float HeartChanceMissingTwo => _heartChanceMissingTwo;
        public float HeartCooldownSeconds => _heartCooldownSeconds;
        public int HeartChanceHalvedAfterLevels => _heartChanceHalvedAfterLevels;
    }
}
