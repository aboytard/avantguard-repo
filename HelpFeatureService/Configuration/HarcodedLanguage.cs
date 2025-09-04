using System.Collections.Generic;

namespace HelpFeatureService.Configuration
{
    public static class DefaultLanguage
    {
        public const string English = "\"en-US\"";
        public const string Chinese = "\"zh-CN\"";
        public const string German = "\"de-DE\"";
        public const string Czech = "\"cs-CZ\"";
        public const string Spanish = "\"es-ES\"";
        public const string French = "\"fr-FR\"";
        public const string Italian = "\"it-IT\"";
        public const string Japanese = "\"ja-JP\"";
        public const string Corean = "\"ko-KR\"";
        public const string Polish = "\"pl-PL\"";
        public const string Portuguese = "\"pt-BR\"";
        public const string Sweddish = "\"sv-SE\"";

        public static List<string> GetAllLanguage()
        {
            return new List<string>()
            {
                English,
                German,
                Chinese,
                Czech,
                Spanish,
                French,
                Italian,
                Japanese,
                Corean,
                Polish,
                Portuguese,
                Sweddish
            };
        }
    }

    public class ManualGuideLanguagePath
    {
        public const string English = "\\en-US";
        public const string German = "\\de-DE";
        public const string Chinese = "\\zh-CN";
        public const string Czech = "\\cs-CZ";
        public const string Spanish = "\\es-ES";
        public const string French = "\\fr-FR";
        public const string Italian = "\\it-IT";
        public const string Japanese = "\\ja-JP";
        public const string Corean = "\\ko-KR";
        public const string Polish = "\\pl-PL";
        public const string Portuguese = "\\pt-BR";
        public const string Sweddish = "\\sv-SE";
    }

    public class ManualGuideLanguage
    {
        public string Language { get; private set; }
        public string FolderPath { get; private set; }

        public ManualGuideLanguage(string htmlGlobalDirectory, string language)
        {
            Language = language;
            SetPathFromLanguage(htmlGlobalDirectory, language);
        }

        private void SetPathFromLanguage(string rootFolderPath, string language)
        {
            if (language == DefaultLanguage.English)
                FolderPath = rootFolderPath + ManualGuideLanguagePath.English;

            else if (language == DefaultLanguage.German)
                FolderPath = rootFolderPath + ManualGuideLanguagePath.German;

            else if (language == DefaultLanguage.Chinese)
                FolderPath = rootFolderPath + ManualGuideLanguagePath.Chinese;

            else if (language == DefaultLanguage.Czech)
                FolderPath = rootFolderPath + ManualGuideLanguagePath.Czech;

            else if (language == DefaultLanguage.Spanish)
                FolderPath = rootFolderPath + ManualGuideLanguagePath.Spanish;

            else if (language == DefaultLanguage.French)
                FolderPath = rootFolderPath + ManualGuideLanguagePath.French;

            else if (language == DefaultLanguage.Italian)
                FolderPath = rootFolderPath + ManualGuideLanguagePath.Italian;

            else if (language == DefaultLanguage.Japanese)
                FolderPath = rootFolderPath + ManualGuideLanguagePath.Japanese;

            else if (language == DefaultLanguage.Corean)
                FolderPath = rootFolderPath + ManualGuideLanguagePath.Corean;

            else if (language == DefaultLanguage.Polish)
                FolderPath = rootFolderPath + ManualGuideLanguagePath.Polish;

            else if (language == DefaultLanguage.Portuguese)
                FolderPath = rootFolderPath + ManualGuideLanguagePath.Portuguese;

            else if (language == DefaultLanguage.Sweddish)
                FolderPath = rootFolderPath + ManualGuideLanguagePath.Sweddish;
        }
    }
}
