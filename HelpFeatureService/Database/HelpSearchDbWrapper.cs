using AvantguardServiceInterfaces.DataStructures.OperationResult;
using HelpFeatureService.Data;
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Threading.Tasks;

namespace HelpFeatureService.Database
{
    public class HelpSearchDbWrapper
    {
        private string _myConnectionString;
        private DbProvider _dbProvider;

        public HelpSearchDbWrapper(DbProvider dbProvider, string connectionString) 
        {
            _myConnectionString = connectionString;
            _dbProvider = dbProvider;
        }

        public async Task<OperationResult> AddDocInfo(SearchDocInfo searchDocInfo)
        {
            try
            {
                var myCommands = new List<SQLiteCommand>();
                var myResponse = searchDocInfo;

                using (SQLiteConnection connection = new SQLiteConnection(_myConnectionString))
                {
                    await connection.OpenAsync();
                    var alreadyExist = await Get(connection, searchDocInfo.Title);
                    if (String.IsNullOrEmpty(alreadyExist.Title))
                    {
                        await using (var transaction = connection.BeginTransaction())
                        {
                            myCommands.Add(this.Add(connection, transaction, myResponse));
                            await _dbProvider.TransactionCommand(connection, myCommands, transaction);
                        }
                    }
                }
                return new OperationResult();
            }
            catch (Exception ex)
            {
                return new OperationResult(ex.Message);
            }
        }

        public SQLiteCommand Add(SQLiteConnection sQLiteConnection, SQLiteTransaction transaction, SearchDocInfo searchDocInfo)
        {
            SQLiteCommand myCommand = new SQLiteCommand("", sQLiteConnection, transaction);
            myCommand.CommandText = "INSERT INTO FILEINFOS (title, filename, language) VALUES (@1,@2,@3)";
            var withBlock = myCommand.Parameters;
            withBlock.Clear();
            withBlock.Add(new SQLiteParameter("@1", searchDocInfo.Title));
            withBlock.Add(new SQLiteParameter("@2", searchDocInfo.Filename));
            withBlock.Add(new SQLiteParameter("@3", searchDocInfo.Language));
            return myCommand;
        }

        public async Task<SearchDocInfo> Get(SQLiteConnection sQLiteConnection, string title)
        {
            var myRequest = "SELECT * FROM FILEINFOS WHERE title = '" + title + "'";
            var command = new SQLiteCommand(myRequest, sQLiteConnection);
            var searchDocInfo = new SearchDocInfo();
            using (var reader = await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    if (reader.HasRows)
                    {
                        searchDocInfo.Title = reader["title"].ToString();   
                        searchDocInfo.Filename = reader["filename"].ToString();
                        searchDocInfo.Language = reader["language"].ToString();
                    }
                }
            }
            return searchDocInfo;
        }

        public async Task<List<SearchDocInfo>> SearchFromDocumentation(SQLiteConnection sQLiteConnection, HelpSearchRequest searchRequest)
        {
            List<SearchDocInfo> searchDocs = new();
            string myRequest = !searchRequest.MatchWholeWord
            ? "SELECT * FROM FILEINFOS WHERE title LIKE '%" + searchRequest.Text + "%' AND language = '" + searchRequest.Language + "'"
            : "SELECT * FROM FILEINFOS WHERE language = '" + searchRequest.Language + "'";

            var command = new SQLiteCommand(myRequest, sQLiteConnection);
            using (var reader = await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    if (reader.HasRows &&
                        (!searchRequest.MatchWholeWord ||
                            TitleContainsFullWord(reader["title"].ToString(), searchRequest.Text)))
                    {
                        var docInfo = new SearchDocInfo()
                        {
                            Title = reader["title"].ToString(),
                            Filename = reader["filename"].ToString(),
                            Language = reader["language"].ToString(),
                        };
                        searchDocs.Add(docInfo);
                    }
                }
            }
            return searchDocs;
        }

        private bool TitleContainsFullWord(string value, string text)
        {
            bool IsWordSeparator(char ch) => char.IsWhiteSpace(ch) || (char.IsPunctuation(ch) && ch != '_');

            var idx = value.IndexOf(text, StringComparison.OrdinalIgnoreCase);
            while (idx != -1)
            {
                bool startsWord = true, endsWord = true;
                if (idx > 0)
                {
                    startsWord = IsWordSeparator(value[idx - 1]);
                }
                if (idx + text.Length < value.Length)
                {
                    endsWord = IsWordSeparator(value[idx + text.Length]);
                }
                if (startsWord && endsWord)
                {
                    return true;
                }
                idx = value.IndexOf(text, idx + text.Length, StringComparison.OrdinalIgnoreCase);
            }
            return false;
        }
    }
}
