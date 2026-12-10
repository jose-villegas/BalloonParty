using System.Collections.Generic;
using BalloonParty.Localization;

namespace BalloonParty.Tests.Localization
{
    /// <summary>A <see cref="Localizer" /> over small tables written in the test, in English to start with.</summary>
    internal static class TestLocalizer
    {
        internal static Localizer Create(string english, string spanish = "", string chinese = "")
        {
            return new Localizer(new Dictionary<Language, StringTable>
            {
                [Language.English] = StringTable.Parse(english),
                [Language.Spanish] = StringTable.Parse(spanish),
                [Language.ChineseSimplified] = StringTable.Parse(chinese)
            }, Language.English);
        }
    }
}
