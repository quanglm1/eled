using System;
using System.Collections.Generic;

namespace eStream.Dto
{
    public class MbfScheduleLogResponse
    {
        public List<MbfScheduleLog> data { get; set; }
        public int total { get; set; }
    }
    public class MbfScheduleLog
    {
        public long rec_id { get; set; }
        public string unit_code { get; set; }
        public DateTime sent_at { get; set; }
        public int rec_type { get; set; }
        public int status { get; set; }
        public int priority { get; set; }
        public int device_type { get; set; }
        public DateTime? played_at { get; set; }
        public int rec_minute_time { get; set; }
        public List<string> rec_files { get; set; }
        public List<int> rec_play_time { get; set; }
    }
}
