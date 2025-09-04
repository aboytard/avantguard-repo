using HelpFeatureService.Configuration;
using HelpFeatureService.Data;
using HtmlAgilityPack;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace HelpFeatureService.ManualGuide
{
    public class HtmlFileParser
    {
        private ManualGuideLanguage manualGuideLanguage;

        public string FilePath { get; private set; }
        public ManualGuideLanguage ManualGuideLanguage { get; private set; }
        public string ManualGuideId { get; private set; }
        public HtmlDocument HtmlDoc { get; private set; }

        public HtmlFileParser(ManualGuideLanguage manualGuideLanguage, string filePath)
        {
            ManualGuideLanguage = manualGuideLanguage;
            FilePath = filePath;
            ManualGuideId = Path.GetFileNameWithoutExtension(filePath);
        }

        public async Task<SearchDocInfo> GetFileInfo(string manualId)
        {
            HtmlDoc = await LoadHtmlDocument(FilePath);
            var title = GetLastTitleFromHtmlNode(HtmlDoc.DocumentNode);
            return new SearchDocInfo()
            {
                Title = title,
                Filename = manualId,
                Language = ManualGuideLanguage.Language
            };
        }

        protected string GetLastTitleFromHtmlNode(HtmlNode htmlNode)
        {
            if (htmlNode.SelectNodes("//head//title").Last()?.InnerText == "Avantguard")
                return "index";
            else
                return htmlNode.SelectNodes("//body//ol//li").Last()?.InnerText;
        }

        private async Task<HtmlDocument> LoadHtmlDocument(string htmlPath)
        {
            HtmlDocument htmlDoc = new HtmlDocument();
            string htmlTest = await File.ReadAllTextAsync(htmlPath);
            htmlDoc.LoadHtml(htmlTest);
            return htmlDoc;
        }
    }
}
