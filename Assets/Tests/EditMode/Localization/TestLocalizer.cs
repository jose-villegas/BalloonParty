using BalloonParty.Localization;

namespace BalloonParty.Tests.Localization
{
    /// <summary>
    ///     A <see cref="Localizer" /> over small tables written in the test: English (the source, used to start with),
    ///     Spanish and Simplified Chinese, each given its header here; or tables whose headers the test writes.
    /// </summary>
    internal static class TestLocalizer
    {
        internal static Localizer Create(string english, string spanish = "", string chinese = "")
        {
            return FromTables(Table("en", "English", "one", english), Table("es", "Español", "one", spanish),
                Table("zh-Hans", "简体中文", "none", chinese, "@matches = zh zh-CN zh-Hans"));
        }

        internal static Localizer FromTables(params string[] tables)
        {
            return new Localizer(LanguageSet.Parse(tables));
        }

        internal static string Table(string code, string name, string plural, string body, string extraHeader = "")
        {
            return $"@code = {code}\n@name = {name}\n@plural = {plural}\n{extraHeader}\n{body}";
        }

        internal static void UseCode(this Localizer localizer, string code)
        {
            localizer.Use(localizer.Set.Find(code));
        }
    }
}
