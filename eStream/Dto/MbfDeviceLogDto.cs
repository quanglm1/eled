using eStream.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace eStream.Dto
{
    public class MbfDeviceLogDto
    {
        public LogData[] data { get; set; }
        public int total { get; set; }
    }

    public class LogData
    {
        public long id { get; set; }
        public long? log_id { get; set; }
        public short? log_code { get; set; }
        public string message { get; set; }
        public DateTime? log_date { get; set; }
        public int device_id { get; set; }
        public bool? status { get; set; }
        public DateTime? start_stream_time { get; set; }
        public string playing_source { get; set; }
        public string live_source { get; set; }
        public string playing_type { get; set; }
    }
}