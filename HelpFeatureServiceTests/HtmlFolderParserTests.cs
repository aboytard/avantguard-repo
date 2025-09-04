using HelpFeatureService.Configuration;
using HelpFeatureService.ManualGuide;
using NUnit.Framework;

namespace HelpFeatureServiceTests
{
    public class HtmlFolderParserTests
    {
        public string _currentDir = AppDomain.CurrentDomain.BaseDirectory;
        private string _relativePathToRoot = "..\\..\\..\\..\\";
        public string _pathToDoc = "misc\\help-manual\\html\\25494725131_internal";

        private ManualGuideLanguage _manualGuideLanguageEnglish;

        private HtmlFolderParser _htmlFolderParser;

        [SetUp]
        public void Setup()
        {
            _manualGuideLanguageEnglish = new ManualGuideLanguage(_currentDir + _relativePathToRoot + _pathToDoc, DefaultLanguage.English);
            _htmlFolderParser = new(_manualGuideLanguageEnglish);
        }

        [Test]
        public void htmlFolder_Should_Have_FilePathProperty()
        {
            Assert.IsNotNull(_htmlFolderParser.FilePaths);
        }

        [Test]
        public async Task ParseFolderToFilesInfoAsync_Should_Return_List_Of_SearchDocInfo()
        {
            var fileInfos = await _htmlFolderParser.ParseFolderToFilesInfoAsync();
            Assert.IsNotNull(fileInfos.Count() == 176);
            Assert.IsTrue(!String.IsNullOrEmpty(fileInfos.First().Title));
        }
    }
}
