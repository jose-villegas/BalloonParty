using System.Collections.Generic;

namespace BalloonParty.Configuration.Balloons
{
    /// <summary>
    ///     How the board's unbreakables stand in formations: the catalog of templates a reshape picks from, the
    ///     clock they keep, and where each shape may stand.
    /// </summary>
    public interface IUnbreakableFormationSettings
    {
        bool Enabled { get; }

        /// <summary>
        ///     The board's toughs walk as one snake of their own, through the balloons in its way, keeping its order.
        ///     <see cref="ToughSnakeMinMembers" /> toughs on the board start it, with every other tough lined up behind
        ///     it at once; a tough that arrives later joins at its tail. Only while <see cref="Enabled" />.
        /// </summary>
        bool ToughSnakes { get; }

        /// <summary>Fewest toughs (and toughers) on the board that start the tough snake.</summary>
        int ToughSnakeMinMembers { get; }

        /// <summary>
        ///     Seconds of play between the unbreakables' beats. An unbreakable snake steps
        ///     <see cref="SnakeStepsPerBeat" /> times a beat. Every <see cref="BeatsPerCycle" /> beats make a cycle,
        ///     and every <see cref="ReshapeEveryCycles" /> cycles the board takes up a template. It is the board's
        ///     beat: bubble clusters merge on it too, a share of a beat after each one
        ///     (<see cref="IRipeBubbleSettings.MergeOffBeat" />).
        /// </summary>
        float BeatSeconds { get; }

        /// <summary>Beats in one cycle.</summary>
        int BeatsPerCycle { get; }

        /// <summary>
        ///     Cycles between the board's reshapes. On a reshape the board takes up a template from the catalog,
        ///     every unbreakable on it at once; in between every formation holds its shape, whatever it is.
        /// </summary>
        int ReshapeEveryCycles { get; }

        /// <summary>
        ///     Steps an unbreakable snake takes each beat, evenly spaced: 2 steps on the beat and the off-beat.
        /// </summary>
        int SnakeStepsPerBeat { get; }

        /// <summary>Bottom rows a formation never uses, so spawn lines always have room to enter.</summary>
        int BottomClearance { get; }

        /// <summary>
        ///     Bottom rows a horizontal line never uses, at least <see cref="BottomClearance" />, so a wall across
        ///     the board stands well above the cannon.
        /// </summary>
        int HorizontalBottomClearance { get; }

        /// <summary>Seconds of play between the tough snake's steps, on a clock of its own apart from the beat.</summary>
        float ToughSnakeStepSeconds { get; }

        /// <summary>
        ///     The row the tough snake keeps to, counted from the top (0 is the top row). It climbs toward it, and on
        ///     it walks only left and right, so once its body is up the whole snake slides along it.
        /// </summary>
        int ToughSnakeRow { get; }

        /// <summary>A formation picks at random among this many of its least-travel spots.</summary>
        int SpotChoices { get; }

        /// <summary>
        ///     How strongly a cover prefers a gift balloon (golden, heart, disco ball, nuke) to a balloon carrying a
        ///     bomb, a snipe or a lightning, in slots of travel for each member. A spot's cost is the slots its
        ///     members travel to it, plus 3 for each balloon they move out of the way; a gift's spot counts as this
        ///     many slots cheaper for each member of the cover. So the gift is covered unless covering the item
        ///     carrier would save every member more than this many slots on average. 0: no preference, the cheaper
        ///     spot wins.
        /// </summary>
        float GiftCoverPreference { get; }

        /// <summary>Cycles between the beats on which every ring and spinner turns the other way, all together. 0: never.</summary>
        int TurnReverseEveryCycles { get; }

        /// <summary>
        ///     How much each reshape that leaves the board no bigger favours the templates that grow it, by how much
        ///     they grow it: a template that brings n unbreakables more weighs (1 + this × reshapes without growth
        ///     × n) times its own weight. 0: the board's size makes no difference.
        /// </summary>
        float GrowthBias { get; }

        /// <summary>
        ///     How much the level's completion favours the templates that grow the board, by how much they grow it.
        ///     It adds to <see cref="GrowthBias" />'s pull: a template that brings n unbreakables more weighs
        ///     (1 + (this × completion, 0 to 1, + that pull) × n) times its own weight. 0: the level's completion
        ///     makes no difference.
        /// </summary>
        float CompletionBias { get; }

        /// <summary>
        ///     Until a template that moves (<see cref="FormationTemplate.Moves" />) has been picked on the level, how much
        ///     the level's completion favours one: it weighs (1 + this × completion, 0 to 1) times its weight. 0: no pull.
        /// </summary>
        float MovingPity { get; }

        /// <summary>
        ///     The level's completion from which a reshape takes a template that moves, if none has been picked on the
        ///     level yet and one fits the board; past it, the rest only when none does. 0: no guarantee.
        /// </summary>
        float MovingGuaranteedFrom { get; }

        /// <summary>The formation templates a reshape picks from (@ref plan_formation_catalog).</summary>
        IReadOnlyList<FormationTemplate> Templates { get; }
    }
}
