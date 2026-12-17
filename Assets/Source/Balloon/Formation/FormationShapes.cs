using System;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     A set of <see cref="FormationShape" />s, one bit each: the cheat that keeps a board's templates to those
    ///     made of these shapes (<c>CheatState.FormationShapes</c>).
    /// </summary>
    [Flags]
    internal enum FormationShapes
    {
        None = 0,
        Horizontal = 1 << (int)FormationShape.Horizontal,
        DiagonalDownRight = 1 << (int)FormationShape.DiagonalDownRight,
        DiagonalDownLeft = 1 << (int)FormationShape.DiagonalDownLeft,
        ItemCover = 1 << (int)FormationShape.ItemCover,
        Snake = 1 << (int)FormationShape.Snake,
        Ring = 1 << (int)FormationShape.Ring,
        Spinner = 1 << (int)FormationShape.Spinner,
        Hinge = 1 << (int)FormationShape.Hinge,
        SpinningCross = 1 << (int)FormationShape.SpinningCross,
        SpinningTube = 1 << (int)FormationShape.SpinningTube,
        Slider = 1 << (int)FormationShape.Slider,
        Propeller = 1 << (int)FormationShape.Propeller,
        Boomerang = 1 << (int)FormationShape.Boomerang,
        All = Horizontal | DiagonalDownRight | DiagonalDownLeft | ItemCover | Snake | Ring | Spinner | Hinge
              | SpinningCross | SpinningTube | Slider | Propeller | Boomerang
    }

    internal static class FormationShapesExtensions
    {
        internal static bool Allows(this FormationShapes shapes, FormationShape shape)
        {
            return ((int)shapes & 1 << (int)shape) != 0;
        }
    }
}
