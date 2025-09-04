using AMPServiceLib;
using AvantguardServiceInterfaces.DataStructures.OperationResult;
using HelpFeatureService.Data;
using HelpFeatureService.Database;
using HelpFeatureService.ManualGuide;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace HelpFeatureService
{
    public class HelpService
    {
        public string? workDir;
        private const string storageFileHelp = "SearchDocumentation.db";
        private string _connectionStringHelp => $"Data Source={workDir}\\{storageFileHelp};Pooling=true;FailIfMissing=false;Version=3;Foreign Keys=true";
        public readonly ILogger logger = Logging.Factory.CreateLogger<HelpService>();
        private string _manualGuidePath;

        private DbProvider? _dbProvider { get; set; }
        private DocumentationParser _documentationParser { get; set; }
        private HelpSearchDbWrapper _helpSearchDbWrapper { get; set; }
        public virtual void Init(string workingDir)
        {
            try
            {
                workDir = workingDir;
                _dbProvider = new DbProvider(logger, _connectionStringHelp);
                _dbProvider.SetWorkDir().Wait();

                _manualGuidePath = Directory.GetDirectories(HelpSearchManagerService.PathToManualDocumentation).First();
                _documentationParser = new DocumentationParser();
                _helpSearchDbWrapper = new HelpSearchDbWrapper(_dbProvider, _connectionStringHelp);

                ParseManualGuideAndPopulateDb().Wait();
            }
            catch (Exception ex)
            {
                logger.LogError($"Failed to initialize HelpDbService: {ex.Message}");
            }
        }

        private async Task ParseManualGuideAndPopulateDb()
        {
            try
            {
                var parsedDoc = await _documentationParser.GetAllSearchDocumentation(_manualGuidePath);
                await PopulateDatabaseWithManualGuideArticles(parsedDoc);
            }
            catch (Exception ex)
            {
                logger.LogError("ParseAndPopulateDb : " + ex.ToString());
            }
        }

        public async Task PopulateDatabaseWithManualGuideArticles(List<SearchDocInfo> fileInfos)
        {
            foreach(var fileInfo in fileInfos)
            {
                await _helpSearchDbWrapper.AddDocInfo(fileInfo);
            }
        }

        public async Task<OperationResultWithData<List<SearchDocInfo>>> SearchDocInfo(HelpSearchRequest healpSearchRequest)
        {
            using (SQLiteConnection connection = new SQLiteConnection(_connectionStringHelp))
            {
                await connection.OpenAsync();
                var result = await _helpSearchDbWrapper.SearchFromDocumentation(connection, healpSearchRequest);
                return new OperationResultWithData<List<SearchDocInfo>> (result);
            }
        }
    }
}
