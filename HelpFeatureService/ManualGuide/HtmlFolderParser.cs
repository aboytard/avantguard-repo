using HelpFeatureService.Configuration;
using HelpFeatureService.Data;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace HelpFeatureService.ManualGuide
{
    public class HtmlFolderParser
    {
        public ManualGuideLanguage ManualGuideLanguage { get; private set; }

        public string[] FilePaths { get; set; }

        public HtmlFolderParser(ManualGuideLanguage manualGuideLanguage)
        {
            ManualGuideLanguage = manualGuideLanguage;
            SetFilePaths();
        }

        public void SetFilePaths()
        {
            FilePaths = Directory.GetFiles(ManualGuideLanguage.FolderPath, "*.html", SearchOption.AllDirectories);
        }

        public async Task<List<SearchDocInfo>> ParseFolderToFilesInfoAsync()
        {
            var fileTasks = new List<Task<SearchDocInfo>>();
            foreach (var filePath in FilePaths)
            {
                var fileParser = new HtmlFileParser(ManualGuideLanguage, filePath);
                var task = fileParser.GetFileInfo(fileParser.ManualGuideId);
                fileTasks.Add(task);
            }
            var fileInfos = await Task.WhenAll(fileTasks);
            return fileInfos.ToList();
        }
    }
}
