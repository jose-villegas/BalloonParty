using Shared.Odometer;
using TMPro;

namespace BalloonParty.Shared.Extensions
{
    internal static class TmpTextExtensions
    {
        private static readonly char[] CharBuffer = new char[14];

        internal static void SetThousands(this TMP_Text label, int value)
        {
            var length = CounterFormat.Write(value, CharBuffer);
            label.SetCharArray(CharBuffer, 0, length);
        }
    }
}
