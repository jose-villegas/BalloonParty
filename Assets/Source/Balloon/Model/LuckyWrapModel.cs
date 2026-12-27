namespace BalloonParty.Balloon.Model
{
    internal sealed class LuckyWrapModel : PlatedBalloonModel
    {
        private bool _opened;

        internal LuckyWrapModel(BalloonModelConfig config) : base(config)
        {
        }

        // A plowed reward may be reported twice, even across nested item hits.
        internal bool TryOpen()
        {
            if (_opened)
            {
                return false;
            }

            _opened = true;
            return true;
        }
    }
}
