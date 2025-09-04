using AvantguardServiceInterfaces.DataStructures.OperationResult;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Threading.Tasks;

namespace HelpFeatureService.Database
{
    public class DbProvider
    {
        private readonly ILogger _logger;
        public SQLiteConnection _myConnection;
        private string _myConnectionString;

        public DbProvider(ILogger l, string connectionString)
        {
            _logger = l;
            _myConnectionString = connectionString;
        }

        public async Task SetWorkDir()
        {
            _myConnection = await GetConnection(_myConnectionString);
            await InitDb(_myConnection);
            await _myConnection.CloseAsync();
        }

        private async Task<SQLiteConnection> GetConnection(string connectionString)
        {
            var connection = new SQLiteConnection();
            connection.ConnectionString = connectionString;
            await connection.OpenAsync();
            return connection;
        }

        private static IEnumerable<string> GetFileInfoInitSQLStatements()
        {
            yield return @"CREATE TABLE IF NOT EXISTS FILEINFOS (
                            title TEXT,
                            filename TEXT,
                            language TEXT
                            ); ";
        }

        private async Task InitDb(SQLiteConnection myConnection)
        {
            await InitialisationCommand(myConnection, GetFileInfoInitSQLStatements());
        }

        private async Task InitialisationCommand(SQLiteConnection connection, IEnumerable<string> commands)
        {
            await using (var transaction = connection.BeginTransaction())
            {
                try
                {
                    foreach (var sql in commands)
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
                    _logger.LogError(ex, "DbProvider issue while InitialisationCommand" + ex.Message);
                }
                await transaction.CommitAsync();
            }
        }


        public async Task<OperationResult> TransactionCommand(SQLiteConnection connection, List<SQLiteCommand> myCommands, SQLiteTransaction transaction)
        {
            try
            {
                foreach (SQLiteCommand myCommand in myCommands)
                {
                    await myCommand.ExecuteNonQueryAsync();
                }
                await transaction.CommitAsync();
                return new OperationResult();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "DbProvider issue while TransactionCommand: " + ex.Message);
                return new OperationResult("DbProvider issue while TransactionCommand: " + ex.Message);
            }
        }
    }
}
