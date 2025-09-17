using System.Collections.Generic;

namespace eStream.Dto
{
    public class ChangeDeviceConfigDto
    {
        public List<int> device_ids { get; set; }
        public int? volume { get; set; }
        public int? request_stop_stream { get; set; }
        public int? request_start_stream { get; set; }
        public int? request_restart { get; set; }
    }
}