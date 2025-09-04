using HelpFeatureService.ManualGuide;
using NUnit.Framework;

namespace HelpFeatureServiceTests
{
    public class DocumentationParserTests
    {
        private DocumentationParser _documentationParser;

        private string currentDir = AppDomain.CurrentDomain.BaseDirectory;
        private string relativePathToRoot = "..\\..\\..\\..\\..\\";
        private string pathToDoc = "help-manual\\html\\25494725131_internal";

        private string _folderPath;

        [SetUp]
        public void Setup()
        {
            _documentationParser = new DocumentationParser();
            _folderPath = currentDir + relativePathToRoot + pathToDoc;
        }

        [Test]
        public void GetAllSearchDocumentation_Should_Return_ListOfFileName()
        {
            var result = _documentationParser.GetAllSearchDocumentation(_folderPath);
            Assert.IsNotNull(result);
        }
    }
}
