namespace ToolCalibrationCheckService.CustomException
{
    public class ControllerException : Exception
    {
        public ControllerException(string message) : base(message) { }
    }
}
