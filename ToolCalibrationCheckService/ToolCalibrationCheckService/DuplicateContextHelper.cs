using AMPServiceLib.DataStructures;

namespace ToolCalibrationCheckService
{
    public static class DuplicateContextHelper
    {
        public static ServiceInterfaceDescriptors GetDescriptorsForTighteningControl(string equipmentIndex) => new(("controller", equipmentIndex));
    }
}
