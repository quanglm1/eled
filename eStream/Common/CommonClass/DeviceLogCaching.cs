using System.Collections.Concurrent;

namespace eStream.Common.CommonClass
{
    public class DeviceLogCaching
    {
        private static readonly int MaxDuplicateTime = 5;
        private static readonly string PrefixKey = "DEVICE_LOG";
        private static readonly ConcurrentDictionary<string, DeviceLogCode> DicDeviceLog = new ConcurrentDictionary<string, DeviceLogCode>();
        public static bool SetLog(int deviceId, short logCode)
        {
            var key = PrefixKey + "_" + deviceId;
            var num = 0;
            if (DicDeviceLog.TryGetValue(key, out var curLogCode) && logCode == curLogCode.LogCode)
            {
                num = curLogCode.Number;
            }
            var newLogCode = new DeviceLogCode
            {
                LogCode = logCode,
                Number = num + 1
            };
            DicDeviceLog[key] = newLogCode;
            return newLogCode.Number <= MaxDuplicateTime;
        }
    }

    public class DeviceLogCode
    {
        public short LogCode { get; set; }
        public int Number { get; set; }
    }
}