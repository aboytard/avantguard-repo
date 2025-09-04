namespace ToolCalibrationCheckService.CustomException
{
    public class AlreadyStartedCalibrationException : Exception
    {
        public AlreadyStartedCalibrationException(string message) : base(message)
        { }
    }
}
