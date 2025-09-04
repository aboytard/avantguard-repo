using HelpFeatureService.Configuration;
using HelpFeatureService.ManualGuide;
using NUnit.Framework;

namespace HelpFeatureServiceTests
{
    public class HtmlFileParserTests
    {
        private HtmlFileParser _htmlFileParser;
        private ManualGuideLanguage _manualGuideLanguage;

        [SetUp]
        public void Setup()
        {
            _manualGuideLanguage = new ManualGuideLanguage(".\\", DefaultLanguage.English);
        }

        [Test]
        public async Task GetFileInfo_Should_Get_FileInfo()
        {
            _htmlFileParser = new HtmlFileParser(_manualGuideLanguage, "7043427595.html");
            var result = await _htmlFileParser.GetFileInfo("7043427595");
            Assert.IsTrue(result.Filename == "7043427595");
            Assert.IsNotNull(result.Title);
            Assert.IsNotNull(result.Language);
        }
    }
}