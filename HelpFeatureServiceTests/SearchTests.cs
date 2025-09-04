using AMPServiceLib;
using HelpFeatureService.Configuration;
using HelpFeatureService.Data;
using HelpFeatureService.Database;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using System.Data.SQLite;

namespace HelpFeatureServiceTests
{
    public class SearchTests
    {
        private string _dbDir;
        private HelpSearchDbWrapper _helpSearchDbWrapper;

        private const string storageFileHelp = "SearchDocumentation.db";
        private string _connectionStringHelp { get; set; } 
        private readonly ILogger _logger = Logging.Factory.CreateLogger<SearchTests>();
        private DbProvider _dbProvider;

        [SetUp]
        public async Task SetUp()
        {
            _dbDir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())).FullName;
            _connectionStringHelp = $"Data Source={_dbDir}\\{storageFileHelp};Pooling=true;FailIfMissing=false;Version=3;Foreign Keys=true";
            _dbProvider = new DbProvider(_logger, _connectionStringHelp);
            _helpSearchDbWrapper = new HelpSearchDbWrapper(_dbProvider, _connectionStringHelp);
            _dbProvider.SetWorkDir().Wait();
            
        }

        [TearDown]
        public void Cleanup()
        {
            _helpSearchDbWrapper = null;
            GC.Collect();
            GC.WaitForPendingFinalizers();
            try
            {
                Directory.Delete(_dbDir, true);
            }
            catch (Exception)
            {
                // ignored
            }
        }

        [Test]
        public async Task SearchMissingCharacters()
        {
            await FillArticles();
            using (var sQLiteConnection = new SQLiteConnection(_connectionStringHelp))
            {
                await sQLiteConnection.OpenAsync();
                var result = await _helpSearchDbWrapper.SearchFromDocumentation(sQLiteConnection, new HelpSearchRequest()
                {
                    Text = "/",
                    MatchWholeWord = false
                });
                Assert.IsTrue(result.Count == 0);
            }
        }

        [Test]
        public async Task SearchMissingWord()
        {
            await FillArticles();
            using (var sQLiteConnection = new SQLiteConnection(_connectionStringHelp))
            {
                await sQLiteConnection.OpenAsync();
                var result = await _helpSearchDbWrapper.SearchFromDocumentation(sQLiteConnection, new HelpSearchRequest()
                {
                    Text = "coco",
                    MatchWholeWord = true
                });
                Assert.IsTrue(result.Count == 0);
            }
        }

        [Test]
        public async Task SearchNotWholeWord()
        {
            await FillArticles();
            using (var sQLiteConnection = new SQLiteConnection(_connectionStringHelp))
            {
                await sQLiteConnection.OpenAsync();
                var result = await _helpSearchDbWrapper.SearchFromDocumentation(sQLiteConnection, new HelpSearchRequest()
                {
                    Text = "to",
                    MatchWholeWord = false,
                    Language = DefaultLanguage.English
                });
                Assert.IsTrue(result.Count == 3);
            }
        }

        [Test]
        public async Task SearchWholeWord()
        {
            await FillArticles();
            using (var sQLiteConnection = new SQLiteConnection(_connectionStringHelp))
            {
                await sQLiteConnection.OpenAsync();
                var result = await _helpSearchDbWrapper.SearchFromDocumentation(sQLiteConnection, new HelpSearchRequest()
                {
                    Text = "to",
                    MatchWholeWord = true,
                    Language = DefaultLanguage.English

                });
                Assert.IsTrue(result.Count == 2);
            }
        }

        private async Task FillArticles()
        {
            var docSearch0 = new SearchDocInfo()
            {
                Title = "Tool",
                Filename = "coco.fr",
                Language = DefaultLanguage.English,
            };
            await _helpSearchDbWrapper.AddDocInfo(docSearch0);

            var docSearch1 = new SearchDocInfo()
            {
                Title = "Me to you",
                Filename = "kiki.fr",
                Language = DefaultLanguage.English,
            };
            await _helpSearchDbWrapper.AddDocInfo(docSearch1);

            var docSearch2 = new SearchDocInfo()
            {
                Title = "(To test)",
                Filename = "coki.fr",
                Language = DefaultLanguage.English,
            };
            await _helpSearchDbWrapper.AddDocInfo(docSearch2);
        }
    }
}
