using AvantguardServiceInterfaces.DataStructures.FWCheck;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Data.SQLite;
using ToolCommunicationService.DataTypes;
using ToolCommunicationService.Interfaces;

namespace ToolCommunicationService.StorageProvider
{
    public class SQLStorageProvider : IStorageProvider
    {
        private readonly ILogger logger;
        private string StoragePath => Path.Combine(workingDir, storageName);
        private string ConnectionString => $"Data Source={StoragePath};Pooling=true;FailIfMissing=false;Version=3;";

        private string storageName = "firmware.sqlite";
        private string workingDir;

        public SQLStorageProvider(string initialFirmwareListPath, string workingDir, ILogger logger)
        {
            this.workingDir = workingDir;
            this.logger = logger;
            Init(initialFirmwareListPath);
        }

        public async Task<FirmwareVersionList> GetFirmwareList()
        {
            await using var connection = await GetConnection();

            return await SQLHelper.GetToolChecks(connection);
        }

        public async Task<OPControllerToolCheck> GetToolCheckByToolSystemType(int systemTypeValue)
        {
            await using var connection = await GetConnection();

            var (toolCheck, _) = await SQLHelper.GetToolCheckByToolSystemType(systemTypeValue, connection);

            return toolCheck;
        }

        public async Task<OPControllerToolCheck> GetToolCheckByToolSystemType(string type)
        {
            await using var connection = await GetConnection();
            return await SQLHelper.GetToolCheckByToolSystemType(type, connection);
        }

        public async Task<OPControllerToolCheck> GetToolCheckByToolName(string toolname)
        {
            await using var connection = await GetConnection();
            return await SQLHelper.GetToolCheckByToolName(toolname, connection);
        }

        public async Task<OPControllerToolCheck> GetToolCheckByToolSystemType(SystemTypeEnum typeEnum)
        {
            await using var connection = await GetConnection();
            return await SQLHelper.GetToolCheckByToolSystemType(typeEnum, connection);
        }

        public async Task UpdateFirmware(Dictionary<int, OPControllerToolCheck> toolChecks)
        {
            await using var connection = await GetConnection();
            await using var transaction = connection.BeginTransaction();

            try
            {
                var existingToolChecks = await SQLHelper.GetToolCheckSystemTypeValues(connection);
                foreach (var checkPair in toolChecks)
                {
                    await SQLHelper.InsertToolCheck(checkPair.Value, connection, transaction);
                }
                foreach (var toRemove in existingToolChecks.Where(toolCheckInfo => !toolChecks.ContainsKey(toolCheckInfo.SystemTypeValue)))
                {
                    await SQLHelper.PrepareRemoveToolCheckCommand(toRemove.SystemTypeValue, connection, transaction).ExecuteNonQueryAsync();
                    await SQLHelper.PrepareRemoveVersionsCommand(toRemove.ToolCheckId, connection, transaction).ExecuteNonQueryAsync();
                }
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                logger.LogError($"Inserting failed: [{ex.Message}]");
            }
            await transaction.CommitAsync();
        }

        private async void Init(string initialFirmwareListPath)
        {
            bool firstInit = File.Exists(StoragePath) == false;

            await using var connection = await GetConnection();
            await InitTableAsync(connection);

            if (firstInit)
            {
                var toolChecks = JsonConvert.DeserializeObject<List<OPControllerToolCheck>>(File.ReadAllText(initialFirmwareListPath));
                FillInitialData(toolChecks);
            }
        }

        private async void FillInitialData(IEnumerable<OPControllerToolCheck> toolChecks)
        {
            foreach (var toolCheck in toolChecks)
            {
                await AddInitialToolCheck(toolCheck);
            }
        }

        private async Task AddInitialToolCheck(OPControllerToolCheck toolCheck)
        {
            logger.LogInformation($"Adding toolCheck {toolCheck.ToolTypeName}");
            await using var connection = await GetConnection();
            await using var transaction = connection.BeginTransaction();
            try
            {
                await SQLHelper.PrepareInsertToolCheckCommand(toolCheck, connection, transaction).ExecuteNonQueryAsync();

                int toolCheckIndex = (int)connection.LastInsertRowId;
                foreach (var version in toolCheck.ControllerVersionItems)
                {
                    await AddInitialVersion(version, connection, transaction, toolCheckIndex);
                }
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                var errorMessage = $"Adding toolCheck [{toolCheck.ToolTypeName}] failed";
                logger.LogError(ex, errorMessage);
            }
            await transaction.CommitAsync();
        }

        private async Task AddInitialVersion(ControllerVersionItem version, SQLiteConnection connection, SQLiteTransaction transaction, int toolCheckId)
        {
            logger.LogInformation($"\tAdding version {version.Version}");
            try
            {
                await SQLHelper.PrepareInsertVersionCommand(version, toolCheckId, connection, transaction).ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                var errorMessage = $"Adding version [{version.Version}] failed";
                logger.LogError(ex, errorMessage);
            }
        }

        private async Task InitTableAsync(SQLiteConnection connection)
        {
            await using (var transaction = connection.BeginTransaction())
            {
                try
                {
                    foreach (var sql in SQLHelper.GetInitSQLCommands())
                    {
                        await using (var command = new SQLiteCommand(sql, connection, transaction))
                        {
                            await command.ExecuteNonQueryAsync();
                        }
                    }
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    logger.LogError(ex, $"Error trying to create database: {ex.Message}");
                    throw;
                }
                await transaction.CommitAsync();
            }
        }

        private async Task<SQLiteConnection> GetConnection()
        {
            var connection = new SQLiteConnection(ConnectionString);
            try
            {
                await connection.OpenAsync();
            }
            catch (Exception ex)
            {
                var errorMessage = $"Failed to open a connection to {ConnectionString}";
                logger.LogError(ex, errorMessage);
                throw;
            }
            return connection;
        }
    }
}
