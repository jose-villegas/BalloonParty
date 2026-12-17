using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace BalloonParty.Configuration.Balloons
{
    [Serializable]
    public class UnbreakableFormationSettings : IUnbreakableFormationSettings
    {
        [Tooltip("Off: unbreakables never form up nor are called, and toughs never snake.")]
        [SerializeField] private bool _enabled = true;

        [Tooltip("The board's toughs (and toughers) walk as one snake of their own, through the balloons in its " +
                 "way, keeping its order. Once Tough Snake Min Members toughs are on the board it starts " +
                 "from the biggest group with the rest lined up behind it at once, and each tough that lands later falls in " +
                 "behind its tail as soon as it lands.")]
        [SerializeField] private bool _toughSnakes = true;

        [Tooltip("Bottom rows a formation never uses, so spawn lines always have room to enter.")]
        [SerializeField] [Min(0)] private int _bottomClearance = 2;

        [Tooltip("Bottom rows a horizontal line never uses, so a wall " +
                 "across the board stands well above the cannon rather than walling it in; diagonals leave lanes " +
                 "open and keep Bottom Clearance. Never less than Bottom Clearance.")]
        [SerializeField] [Min(0)] private int _horizontalBottomClearance = 4;

        [Tooltip("Seconds of play between the tough snake's steps, on a clock of its own apart from the beat. A " +
                 "pause or a doomed shot holds it.")]
        [SerializeField] [Min(0.1f)] private float _toughSnakeStepSeconds = 1.5f;

        [Tooltip("Fewest toughs (and toughers) on the board that start the tough snake. Apart from Min Members, " +
                 "which the unbreakables' formations keep, so a pair of toughers walks as one too.")]
        [SerializeField] [Min(1)] private int _toughSnakeMinMembers = 2;

        [Tooltip("The row the tough snake keeps to, counted from the top (0 is the top row). It climbs toward it, " +
                 "and on it walks only left and right, so once its body is up the whole snake slides along it.")]
        [SerializeField] [Min(0)] private int _toughSnakeRow = 1;

        [Tooltip("A formation picks at random among this many of its least-travel spots, so it doesn't " +
                 "always form in the same place. 1 = always the least travel.")]
        [SerializeField] [Min(1)] private int _spotChoices = 3;

        [Tooltip("How strongly a cover prefers a gift balloon (golden, heart, disco ball, nuke) to a balloon " +
                 "carrying a bomb, a snipe or a lightning. In slots of travel for each member: a spot costs the " +
                 "slots its members travel to it, plus 3 for each balloon they move out of the way, and a gift's " +
                 "spot counts as this many slots cheaper for each member. At 2, three unbreakables cover the " +
                 "gift unless covering the item carrier would cost over 6 slots less. 0 = no preference: the " +
                 "cheaper spot wins.")]
        [SerializeField] [Min(0f)] private float _giftCoverPreference = 2f;

        [Header("Clock")]
        [Tooltip("Seconds of play between the unbreakables' beats. An unbreakable snake steps Snake Steps Per " +
                 "Beat times a beat, and bubble clusters merge on its off-beat. A pause holds the clock; a doomed shot " +
                 "does not.")]
        [FormerlySerializedAs("_snakeStepSeconds")]
        [SerializeField] [Min(0.1f)] private float _beatSeconds = 1.7f;

        [Tooltip("Beats in a cycle, the clock the unbreakables keep together: every Reshape Every Cycles of " +
                 "them the board takes up a template.")]
        [SerializeField] [Min(1)] private int _beatsPerCycle = 2;

        [Tooltip("Cycles between the board's reshapes. On a reshape the board takes up a template from the " +
                 "catalog, every unbreakable on it at once; in between every formation holds its shape.")]
        [SerializeField] [Min(1)] private int _reshapeEveryCycles = 6;

        [Tooltip("Steps an unbreakable snake takes each beat, evenly spaced: 2 = on the beat and the off-beat, " +
                 "so it walks quicker than the tough snake while keeping the unbreakables' rhythm.")]
        [SerializeField] [Min(1)] private int _snakeStepsPerBeat = 2;

        [Header("Rings and spinners")]
        [Tooltip("Cycles between the beats on which every ring and every spinner turns the other way. It is one " +
                 "beat for the whole board, so they all turn back together. 0 = they never turn back by " +
                 "themselves.")]
        [SerializeField] [Min(0)] private int _turnReverseEveryCycles = 0;

        [Header("Templates")]
        [Tooltip("The formation templates a reshape picks from: each a set of formations, where and from which " +
                 "level it may stand, and its share among those that match the board.")]
        [SerializeField] private FormationTemplate[] _templates = Array.Empty<FormationTemplate>();

        [Tooltip("How much each reshape that leaves the board no bigger favours the templates that grow it, by " +
                 "how much they grow it: a template that brings n unbreakables more weighs (1 + this × reshapes " +
                 "without growth × n) times its own weight. At 0.25, after two reshapes without growth a template " +
                 "bringing six more is four times as likely as one of the board's count. 0 = the weights alone.")]
        [SerializeField] [Min(0f)] private float _growthBias = 0.25f;

        [Tooltip("How much the level's completion favours the templates that grow the board, by how much they grow " +
                 "it: a template that brings n unbreakables more weighs (1 + this × completion × n) times its own " +
                 "weight, and Growth Bias adds its pull to that. At 1, halfway through a level a template bringing " +
                 "six more is four times as likely as one of the board's count, and at its end seven times. " +
                 "0 = the level's completion makes no difference.")]
        [SerializeField] [Min(0f)] private float _completionBias = 1f;

        [Tooltip("How much the level's completion favours a template that moves (a snake, ring, spinner, hinge or " +
                 "spinning cross) while none has been picked on the level yet: it weighs (1 + this × completion) " +
                 "times its weight. At 2, halfway through a level it is twice as likely. 0 = no pull.")]
        [SerializeField] [Min(0f)] private float _movingPity = 2f;

        [Tooltip("The level's completion, 0 to 1, from which a reshape takes a template that moves if none has " +
                 "been picked on the level yet and one fits the board. 0 = no guarantee.")]
        [SerializeField] [Range(0f, 1f)] private float _movingGuaranteedFrom = 0.8f;

        public bool Enabled => _enabled;
        public bool ToughSnakes => _toughSnakes;
        public float BeatSeconds => Mathf.Max(0.1f, _beatSeconds);
        public int BeatsPerCycle => Mathf.Max(1, _beatsPerCycle);
        public int SnakeStepsPerBeat => Mathf.Max(1, _snakeStepsPerBeat);
        public int ReshapeEveryCycles => Mathf.Max(1, _reshapeEveryCycles);
        public int BottomClearance => _bottomClearance;
        public int HorizontalBottomClearance => Mathf.Max(_horizontalBottomClearance, _bottomClearance);
        public float ToughSnakeStepSeconds => Mathf.Max(0.1f, _toughSnakeStepSeconds);
        public int ToughSnakeMinMembers => Mathf.Max(1, _toughSnakeMinMembers);
        public int ToughSnakeRow => Mathf.Max(0, _toughSnakeRow);
        public int SpotChoices => _spotChoices;
        public float GiftCoverPreference => Mathf.Max(0f, _giftCoverPreference);
        public int TurnReverseEveryCycles => Mathf.Max(0, _turnReverseEveryCycles);
        public float GrowthBias => Mathf.Max(0f, _growthBias);
        public float CompletionBias => Mathf.Max(0f, _completionBias);
        public float MovingPity => Mathf.Max(0f, _movingPity);
        public float MovingGuaranteedFrom => Mathf.Clamp01(_movingGuaranteedFrom);
        public IReadOnlyList<FormationTemplate> Templates => _templates;
    }
}
