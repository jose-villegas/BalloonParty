using System.Collections.Generic;
using UniRx;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     The game's text in the player's language. Keys come from <see cref="LocalizationKeys" />; a template's values
    ///     are filled by name (<see cref="LocalizationArgs" />, <see cref="NamedFormat" />). A key missing from the
    ///     language's table is written from the source table and logged once; a key in no table is written as the key
    ///     and logged once as an error.
    /// </summary>
    internal interface ILocalizer
    {
        /// <summary>The language text is written in; text on screen is written again when it changes.</summary>
        IReadOnlyReactiveProperty<Language> Language { get; }

        /// <summary>Every language the game is written in, the source first.</summary>
        IReadOnlyList<Language> Languages { get; }

        string Get(string key);

        /// <summary>The key's text, or false if no table has the key (nothing is logged).</summary>
        bool TryGet(string key, out string text);

        string Format(string key, string name, object value);

        string Format(string key, string firstName, object firstValue, string secondName, object secondValue);

        /// <summary>
        ///     The key's form for <paramref name="count" /> by the language's plural rule (<c>key.one</c>,
        ///     <c>key.few</c>...; plain <c>key</c> where the table gives one text), with the count as <c>{count}</c>.
        /// </summary>
        string Plural(string key, long count);
    }
}
