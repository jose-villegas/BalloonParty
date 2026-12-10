using UniRx;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     The game's text in the player's language. A key missing from that language's table is written in English
    ///     and logged once; a key in no table is written as the key and logged once as an error.
    /// </summary>
    internal interface ILocalizer
    {
        /// <summary>The language text is written in; text on screen is written again when it changes.</summary>
        IReadOnlyReactiveProperty<Language> Language { get; }

        string Get(string key);

        /// <summary>The key's text, or false if no table has the key (nothing is logged).</summary>
        bool TryGet(string key, out string text);

        /// <summary>The key's text as a <see cref="string.Format(string, object)" /> template, numbers in the device's format.</summary>
        string Format(string key, object arg);

        string Format(string key, object first, object second);

        /// <summary>
        ///     The key's form for <paramref name="count" /> (<c>key.one</c> or <c>key.other</c>, by the language's
        ///     plural rule; plain <c>key</c> where the table has no forms), formatted with the count as <c>{0}</c>.
        /// </summary>
        string Plural(string key, long count);
    }
}
