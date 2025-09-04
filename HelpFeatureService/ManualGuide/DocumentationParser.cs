using HelpFeatureService.Configuration;
using HelpFeatureService.Data;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HelpFeatureService.ManualGuide
{
    public class DocumentationParser
    {
        private List<string> _languages = DefaultLanguage.GetAllLanguage();
        private string _manualGuidePath;

        public DocumentationParser()
        {
        }

        public async Task<List<SearchDocInfo>> GetAllSearchDocumentation(string manualGuidePath)
        {
            _manualGuidePath = manualGuidePath;
            var allManualArticles = await MapDocumentation(GetFolderParsers(_languages));
            return allManualArticles.ToList();
        }

        private List<HtmlFolderParser> GetFolderParsers(List<string> languages)
        {
            List<HtmlFolderParser> folderParsers = new();
            foreach (string language in languages)
            {
                var manualGuideLanguage = new ManualGuideLanguage(_manualGuidePath, language);
                var folderParser = new HtmlFolderParser(manualGuideLanguage);
                folderParsers.Add(folderParser);
            }
            return folderParsers;
        }

        private async Task<List<SearchDocInfo>> MapDocumentation(List<HtmlFolderParser> folderParsers)
        {
            var parseFolderTasks = new List<Task<List<SearchDocInfo>>>();
            foreach (var folderParser in folderParsers)
            {
                var task = folderParser.ParseFolderToFilesInfoAsync();
                parseFolderTasks.Add(task);
            }

            var filesInfos = await Task.WhenAll(parseFolderTasks);
            return FlattenFilesArray(filesInfos);
        }

        private List<SearchDocInfo> FlattenFilesArray(List<SearchDocInfo>[] filesInfos)
        {
            List<SearchDocInfo> fileInfos = new();
            foreach (var filesInfo in filesInfos)
                fileInfos.AddRange(filesInfo);

            return fileInfos;
        }
    }
}
