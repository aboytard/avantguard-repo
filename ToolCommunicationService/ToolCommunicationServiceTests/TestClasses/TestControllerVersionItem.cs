using AvantguardServiceInterfaces.DataStructures.FWCheck;

namespace ToolCommunicationServiceTests.TestClasses
{
    internal class TestControllerVersionItem : ControllerVersionItem
    {
        public static string TestGetDotNumber(string str)
        {
            return GetDotNumber(str);
        }
    }
}
