using AvantguardServiceInterfaces.DataStructures.FWCheck;
using System.Data;
using System.Data.Common;
using System.Data.SQLite;
using ToolCommunicationService.DataTypes;

namespace ToolCommunicationService.StorageProvider
{
    public class SQLHelper
    {
        public class ToolCheckIndexInfo
        {
            public int ToolCheckId { get; set; }
            public int SystemTypeValue { get; set; }
        }

        public static IEnumerable<string> GetInitSQLCommands()
        {
            yield return @"CREATE TABLE IF NOT EXISTS ToolChecks
                        (   
                            toolCheckId INTEGER PRIMARY KEY AUTOINCREMENT,
                            systemTypeEnum TEXT NOT NULL,
                            systemTypeValue INTEGER NOT NULL UNIQUE,
                            toolTypeName TEXT NOT NULL,
                            enabled TEXT NOT NULL,
                            systemTypeName TEXT DEFAULT NULL
                        )";
            yield return @"CREATE TABLE IF NOT EXISTS VersionItems
                        (
                            version TEXT NOT NULL,
                            validType TEXT NOT NULL,
                            enabled TEXT NOT NULL,
                            checkPartialString TEXT NOT NULL,
                            description TEXT DEFAULT NULL,
                            regExValue TEXT DEFAULT NULL,
                            toolCheckId INTEGER NOT NULL,
                            FOREIGN KEY (toolCheckId) REFERENCES ToolChecks(toolCheckId),
                            UNIQUE (version, toolCheckId)
                        )";
        }

        public static SQLiteCommand PrepareUpdateToolCheckCommand(OPControllerToolCheck toolCheck, SQLiteConnection connection, SQLiteTransaction transaction)
        {
            var stringCommand = "UPDATE ToolChecks set systemTypeEnum = @systemTypeEnum," +
                "toolTypeName = @toolTypeName, enabled = @enabled," +
                "systemTypeName = @systemTypeName WHERE systemTypeValue = @systemTypeValue";
            var command = new SQLiteCommand(stringCommand, connection) { Transaction = transaction };
            command.Parameters.Add("@systemTypeEnum", DbType.String);
            command.Parameters.Add("@systemTypeValue", DbType.Int32);
            command.Parameters.Add("@toolTypeName", DbType.String);
            command.Parameters.Add("@enabled", DbType.String);
            command.Parameters.Add("@systemTypeName", DbType.String);
            command.Prepare();
            command.Parameters[0].Value = toolCheck.SystemType.ToString();
            command.Parameters[1].Value = toolCheck.SystemTypeValue;
            command.Parameters[2].Value = toolCheck.ToolTypeName;
            command.Parameters[3].Value = toolCheck.Enabled.ToString();
            command.Parameters[4].Value = toolCheck.SystemTypeName;

            return command;
        }

        public static SQLiteCommand PrepareUpdateVersionCommand(ControllerVersionItem version, SQLiteConnection connection, SQLiteTransaction transaction)
        {
            var stringCommand = "UPDATE VersionItems set validType = @validType," +
                "enabled = @enabled, checkPartialString = @checkPartialString," +
                "description = @description, regExValue=@regExValue WHERE version = @version";
            var command = new SQLiteCommand(stringCommand, connection) { Transaction = transaction };
            command.Parameters.Add("@version", DbType.String);
            command.Parameters.Add("@validType", DbType.String);
            command.Parameters.Add("@enabled", DbType.String);
            command.Parameters.Add("@checkPartialString", DbType.String);
            command.Parameters.Add("@description", DbType.String);
            command.Parameters.Add("@regExValue", DbType.String);
            command.Prepare();
            command.Parameters[0].Value = version.Version;
            command.Parameters[1].Value = version.ValidType.ToString();
            command.Parameters[2].Value = version.Enabled;
            command.Parameters[3].Value = version.CheckPartialString;
            command.Parameters[4].Value = version.Description;
            command.Parameters[5].Value = version.RegExValue;

            return command;
        }

        public static SQLiteCommand PrepareInsertToolCheckCommand(OPControllerToolCheck toolCheck, SQLiteConnection connection, SQLiteTransaction transaction)
        {
            var stringCommand = "INSERT INTO ToolChecks (systemTypeEnum, systemTypeValue, toolTypeName, enabled, systemTypeName) VALUES (@systemTypeEnum, @systemTypeValue, @toolTypeName, @enabled, @systemTypeName)";
            var command = new SQLiteCommand(stringCommand, connection) { Transaction = transaction };
            command.Parameters.Add("@systemTypeEnum", DbType.String);
            command.Parameters.Add("@systemTypeValue", DbType.Int32);
            command.Parameters.Add("@toolTypeName", DbType.String);
            command.Parameters.Add("@enabled", DbType.String);
            command.Parameters.Add("@systemTypeName", DbType.String);
            command.Prepare();
            command.Parameters[0].Value = toolCheck.SystemType.ToString();
            command.Parameters[1].Value = toolCheck.SystemTypeValue;
            command.Parameters[2].Value = toolCheck.ToolTypeName;
            command.Parameters[3].Value = toolCheck.Enabled.ToString();
            command.Parameters[4].Value = toolCheck.SystemTypeName;

            return command;
        }

        public static SQLiteCommand PrepareInsertVersionCommand(ControllerVersionItem version, int toolCheckId, SQLiteConnection connection, SQLiteTransaction transaction)
        {
            var stringCommand = "INSERT INTO VersionItems (version, validType, enabled, checkPartialString, description, regExValue, toolCheckId) VALUES (@version, @validType, @enabled, @checkPartialString, @description, @regExValue, @toolCheckId)";
            var command = new SQLiteCommand(stringCommand, connection) { Transaction = transaction };
            command.Parameters.Add("@version", DbType.String);
            command.Parameters.Add("@validType", DbType.String);
            command.Parameters.Add("@enabled", DbType.String);
            command.Parameters.Add("@checkPartialString", DbType.String);
            command.Parameters.Add("@description", DbType.String);
            command.Parameters.Add("@regExValue", DbType.String);
            command.Parameters.Add("@toolCheckId", DbType.Int32);
            command.Prepare();
            command.Parameters[0].Value = version.Version;
            command.Parameters[1].Value = version.ValidType.ToString();
            command.Parameters[2].Value = version.Enabled;
            command.Parameters[3].Value = version.CheckPartialString;
            command.Parameters[4].Value = version.Description;
            command.Parameters[5].Value = version.RegExValue;
            command.Parameters[6].Value = toolCheckId;

            return command;
        }

        public static SQLiteCommand PrepareRemoveVersionsCommand(string version, int toolCheckId, SQLiteConnection connection, SQLiteTransaction transaction)
        {
            var stringCommand = "DELETE FROM VersionItems WHERE toolCheckId = @toolCheckId AND version = @version";
            var command = new SQLiteCommand(stringCommand, connection) { Transaction = transaction };
            command.Parameters.Add("@toolCheckId", DbType.Int32);
            command.Parameters.Add("@version", DbType.String);
            command.Prepare();
            command.Parameters[0].Value = toolCheckId;
            command.Parameters[1].Value = version;

            return command;
        }

        public static SQLiteCommand PrepareRemoveVersionsCommand(int toolCheckId, SQLiteConnection connection, SQLiteTransaction transaction)
        {
            var stringCommand = "DELETE FROM VersionItems WHERE toolCheckId = @toolCheckId";
            var command = new SQLiteCommand(stringCommand, connection) { Transaction = transaction };
            command.Parameters.Add("@toolCheckId", DbType.Int32);
            command.Prepare();
            command.Parameters[0].Value = toolCheckId;

            return command;
        }

        public static SQLiteCommand PrepareRemoveToolCheckCommand(int typeValue, SQLiteConnection connection, SQLiteTransaction transaction)
        {
            var stringCommand = "DELETE FROM ToolChecks WHERE systemTypeValue = @systemTypeValue";
            var command = new SQLiteCommand(stringCommand, connection) { Transaction = transaction };
            command.Parameters.Add("@systemTypeValue", DbType.Int32);
            command.Prepare();
            command.Parameters[0].Value = typeValue;

            return command;
        }

        public static async Task<FirmwareVersionList> GetToolChecks(SQLiteConnection connection)
        {
            var stringCommand = @"SELECT * FROM ToolChecks";
            var command = new SQLiteCommand(stringCommand, connection);
            command.Prepare();

            await using var reader = await command.ExecuteReaderAsync();
            var result = new FirmwareVersionList
            {
                FirmwareList = new List<OPControllerToolCheck>()
            };

            while (await reader.ReadAsync())
            {
                int toolCheckId = reader.GetInt32(0);
                var versions = await GetVersions(connection, toolCheckId);

                result.FirmwareList.Add(ReadToolCheck(reader, versions));
            }

            return result;
        }

        public static async Task<IEnumerable<ToolCheckIndexInfo>> GetToolCheckSystemTypeValues(SQLiteConnection connection)
        {
            var stringCommand = @"SELECT SystemTypeValue, toolCheckId FROM ToolChecks";
            var command = new SQLiteCommand(stringCommand, connection);
            command.Prepare();

            var result = new List<ToolCheckIndexInfo>();
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                int systemTypeValue = reader.GetInt32(0);
                int toolCheckId = reader.GetInt32(1);
                result.Add(new ToolCheckIndexInfo { SystemTypeValue = systemTypeValue, ToolCheckId = toolCheckId });
            }

            return result;
        }

        public static async Task<IEnumerable<ControllerVersionItem>> GetVersions(SQLiteConnection connection, int toolCheckId)
        {
            var result = new List<ControllerVersionItem>();
            var command = PrepareSelectVersionCommand(toolCheckId, connection);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.Add(ReadVersion(reader));
            }

            return result;
        }

        public static async Task<(OPControllerToolCheck, int)> GetToolCheckByToolSystemType(int systemTypeValue, SQLiteConnection connection)
        {
            var stringCommand = @"SELECT * FROM ToolChecks WHERE systemTypeValue == @systemTypeValue";
            var command = new SQLiteCommand(stringCommand, connection);
            command.Parameters.Add("@systemTypeValue", DbType.Int32);
            command.Prepare();
            command.Parameters[0].Value = systemTypeValue;

            await using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                int toolCheckId = reader.GetInt32(0);
                var versions = await GetVersions(connection, toolCheckId);

                return (ReadToolCheck(reader, versions), toolCheckId);
            }

            return (null, -1);
        }

        public static async Task<OPControllerToolCheck> GetToolCheckByToolSystemType(string systemType, SQLiteConnection connection)
        {
            var stringCommand = @"SELECT * FROM ToolChecks WHERE systemTypeName == @systemTypeName";
            var command = new SQLiteCommand(stringCommand, connection);
            command.Parameters.Add("@systemTypeName", DbType.String);
            command.Prepare();
            command.Parameters[0].Value = systemType;

            await using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                int toolCheckId = reader.GetInt32(0);
                var versions = await GetVersions(connection, toolCheckId);

                return ReadToolCheck(reader, versions);
            }

            return null;
        }

        public static async Task<OPControllerToolCheck> GetToolCheckByToolSystemType(SystemTypeEnum typeEnum, SQLiteConnection connection)
        {
            var stringCommand = @"SELECT * FROM ToolChecks WHERE systemTypeEnum == @systemTypeEnum";
            var command = new SQLiteCommand(stringCommand, connection);
            command.Parameters.Add("@systemTypeEnum", DbType.String);
            command.Prepare();
            command.Parameters[0].Value = typeEnum;

            await using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                int toolCheckId = reader.GetInt32(0);
                var versions = await GetVersions(connection, toolCheckId);

                return ReadToolCheck(reader, versions);
            }

            return null;
        }

        public static async Task<OPControllerToolCheck> GetToolCheckByToolName(string toolName, SQLiteConnection connection)
        {
            var stringCommand = @"SELECT * FROM ToolChecks WHERE toolTypeName == @toolTypeName";
            var command = new SQLiteCommand(stringCommand, connection);
            command.Parameters.Add("@toolTypeName", DbType.String);
            command.Prepare();
            command.Parameters[0].Value = toolName;

            await using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                int toolCheckId = reader.GetInt32(0);
                var versions = await GetVersions(connection, toolCheckId);
                return ReadToolCheck(reader, versions);
            }

            return null;
        }

        public static async Task InsertToolCheck(OPControllerToolCheck toolCheck, SQLiteConnection connection, SQLiteTransaction transaction)
        {
            var (existingToolCheck, existingIndex) = await GetToolCheckByToolSystemType(toolCheck.SystemTypeValue, connection);
            if (existingToolCheck != null)
            {
                var existingVersions = await GetVersions(connection, existingIndex);
                var versionsToRemove = existingVersions.Where(v => !toolCheck.ControllerVersionItems.Contains(v));

                existingToolCheck.SystemType = toolCheck.SystemType;
                existingToolCheck.ToolTypeName = toolCheck.ToolTypeName;
                existingToolCheck.SystemTypeName = toolCheck.SystemTypeName;
                existingToolCheck.SystemType = toolCheck.SystemType;
                existingToolCheck.Enabled = toolCheck.Enabled;
                existingToolCheck.ControllerVersionItems = toolCheck.ControllerVersionItems;

                await PrepareUpdateToolCheckCommand(existingToolCheck, connection, transaction).ExecuteNonQueryAsync();
                foreach (var version in toolCheck.ControllerVersionItems)
                {
                    var rows = await PrepareUpdateVersionCommand(version, connection, transaction).ExecuteNonQueryAsync();
                    if (rows == 0)
                        await PrepareInsertVersionCommand(version, existingIndex, connection, transaction).ExecuteNonQueryAsync();
                }

                foreach (var toRemove in versionsToRemove)
                {
                    await PrepareRemoveVersionsCommand(toRemove.Version, existingIndex, connection, transaction).ExecuteNonQueryAsync();
                }
            }
            else
            {
                await PrepareInsertToolCheckCommand(toolCheck, connection, transaction).ExecuteNonQueryAsync();
                existingIndex = (int)connection.LastInsertRowId;
                foreach (var version in toolCheck.ControllerVersionItems)
                {
                    await PrepareInsertVersionCommand(version, existingIndex, connection, transaction).ExecuteNonQueryAsync();
                }
            }
        }

        private static SQLiteCommand PrepareSelectVersionCommand(int toolCheckId, SQLiteConnection connection)
        {
            var stringCommand = @"SELECT * FROM VersionItems WHERE toolCheckId == @toolCheckId";
            var command = new SQLiteCommand(stringCommand, connection);
            command.Parameters.Add("@toolCheckId", DbType.Int32);
            command.Prepare();
            command.Parameters[0].Value = toolCheckId;

            return command;
        }

        private static OPControllerToolCheck ReadToolCheck(DbDataReader reader, IEnumerable<ControllerVersionItem> versions)
        {
            return new OPControllerToolCheck
            {
                SystemType = Enum.Parse<SystemTypeEnum>(reader.GetString(1)),
                SystemTypeValue = reader.GetInt32(2),
                ToolTypeName = reader.GetString(3),
                Enabled = bool.Parse(reader.GetString(4)),
                SystemTypeName = reader.GetValue(5) as string,
                ControllerVersionItems = versions.ToList()
            };
        }

        private static ControllerVersionItem ReadVersion(DbDataReader reader)
        {
            var v = new ControllerVersionItem
            {
                Version = reader.GetString(0),
                ValidType = Enum.Parse<ValidTypeEnum>(reader.GetString(1)),
                Enabled = bool.Parse(reader.GetString(2)),
                CheckPartialString = bool.Parse(reader.GetString(3)),
                Description = reader.GetValue(4) as string,
                RegExValue = reader.GetValue(5) as string
            };

            return v;
        }
    }
}
