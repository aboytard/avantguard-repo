namespace ToolCommunicationService.DataTypes
{
    public class NotUniqueToolCheckException : Exception
    {
        public NotUniqueToolCheckException(string message) : base(message) { }
    }

    public class NotUniqueVersionException : Exception
    {
        public NotUniqueVersionException(string message) : base(message) { }
    }
}
