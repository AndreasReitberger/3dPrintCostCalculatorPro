using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PrintCostCalculator3d.Models.Settings
{
    public class LocalizationManager
    {
        const string _defaultCultureCode = "en-US";

        //const string _baseFlagImageUri = @"pack://application:,,,/WpfFramework;component/Resources/Localization/Flags/";
        const string _baseFlagImageUri = @"/Resources/Localization/Flags/";

        static LocalizationManager? _instance;

        public static LocalizationManager GetInstance(string cultureCode = _defaultCultureCode)
        {
            _instance ??= new LocalizationManager(cultureCode);
            return _instance;
        }

        public static Uri GetImageUri(string cultureCode) => new(_baseFlagImageUri + cultureCode + ".png", UriKind.Relative);

        public static List<LocalizationInfo> List =>
        [
            //new LocalizationInfo("English", "English", GetImageUri("en-US"), "Andreas", "en-US",100, true),
            //https://www.fincher.org/Utilities/CountryLanguageList.shtml
            new LocalizationInfo("English", "English", GetImageUri("en-US"), "Andreas", "en-US", 100, true),
            new LocalizationInfo("German", "Deutsch",  GetImageUri("de-DE"), "Andreas", "de-DE", Strings.ResourceManager.GetPercantageTranslationProgress(new CultureInfo("de-DE")), true),
            new LocalizationInfo("German - Switzerland", "Deutsch - Schweiz", GetImageUri("de-DE"), "Andreas", "de-CH", Strings.ResourceManager.GetPercantageTranslationProgress(new CultureInfo("de-CH")), true),
            new LocalizationInfo("French", "Français", GetImageUri("fr-FR"), "Sébastien", "fr-FR", Strings.ResourceManager.GetPercantageTranslationProgress(new CultureInfo("fr-FR")), false),
            new LocalizationInfo("Estonian", "Eesti Keel", GetImageUri("et-EE"), "Laur", "et-EE", Strings.ResourceManager.GetPercantageTranslationProgress(new CultureInfo("et-EE")), false),

            new LocalizationInfo("Czech", "český", GetImageUri("cs-CZ"), "", "cs-CZ",Strings.ResourceManager.GetPercantageTranslationProgress(new CultureInfo("cs-CZ")), false),
            new LocalizationInfo("Dutch", "Nederlands",GetImageUri("nl-NL"), "", "nl-NL",Strings.ResourceManager.GetPercantageTranslationProgress(new CultureInfo("nl-NL")), false),
            new LocalizationInfo("Russian", "Русский", GetImageUri("ru-RU"), "", "ru-RU", Strings.ResourceManager.GetPercantageTranslationProgress(new CultureInfo("ru-RU")), false),
            new LocalizationInfo("Spanish", "Español", GetImageUri("es-ES"), "", "es-ES", Strings.ResourceManager.GetPercantageTranslationProgress(new CultureInfo("es-ES")), false),
            new LocalizationInfo("Swedish", "Svenska",GetImageUri("sv-SE"), "", "sv-SE", Strings.ResourceManager.GetPercantageTranslationProgress(new CultureInfo("sv-SE")), false),
            new LocalizationInfo("Japanese", "日本人", GetImageUri("ja-JP"), "", "ja-JP", Strings.ResourceManager.GetPercantageTranslationProgress(new CultureInfo("ja-JP")), false),
            new LocalizationInfo("Norwegian", "BokmÃ¥l", GetImageUri("nb-NO"), "Allram", "nb-NO", Strings.ResourceManager.GetPercantageTranslationProgress(new CultureInfo("nb-NO")), false),
            new LocalizationInfo("Norwegian", "Nynorsk", GetImageUri("nb-NO"), "Allram", "nn-NO", Strings.ResourceManager.GetPercantageTranslationProgress(new CultureInfo("nn-NO")), false),
            new LocalizationInfo("Italian", "Italiano", GetImageUri("it-IT"), "Filippo", "it-IT", Strings.ResourceManager.GetPercantageTranslationProgress(new CultureInfo("it-IT")), false),
            new LocalizationInfo("Afrikaans", "Afrikaans", GetImageUri("af-ZA"), "", "af-ZA", Strings.ResourceManager.GetPercantageTranslationProgress(new CultureInfo("af-ZA")), false),
            new LocalizationInfo("Hungarian", "Magyar", GetImageUri("hu-HU"), "", "hu-HU", Strings.ResourceManager.GetPercantageTranslationProgress(new CultureInfo("hu-HU")), false),
            new LocalizationInfo("Brazilian", "Brasileira", GetImageUri("pt-BR"), "Raphael", "pt-BR", Strings.ResourceManager.GetPercantageTranslationProgress(new CultureInfo("pt-BR")), false),

        ];


        public LocalizationInfo Current { get; set; } = new LocalizationInfo();

        public CultureInfo Culture { get; set; } = CultureInfo.CurrentCulture;

        LocalizationManager(string cultureCode = _defaultCultureCode)
        {
            if (string.IsNullOrEmpty(cultureCode))
                cultureCode = CultureInfo.CurrentCulture.Name;

            LocalizationInfo info = GetLocalizationInfoBasedOnCode(cultureCode) ?? List.First();

            if (info.Code != List.First().Code)
            {
                Change(info);
            }
            else
            {
                Current = info;
                Culture = new CultureInfo(info.Code);
            }
        }

        public static LocalizationInfo? GetLocalizationInfoBasedOnCode(string cultureCode)
        {
            return List.FirstOrDefault(x => x.Code == cultureCode);
        }


        public void Change(LocalizationInfo info)
        {
            Current = info;

            Culture = new CultureInfo(info.Code);
        }
    }
}
