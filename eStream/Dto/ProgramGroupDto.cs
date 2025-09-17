
using System.Collections.Generic;

namespace eStream.Dto
{
    public class ProgramGroupDto
    {
        public string ProgramType { get; set; }
        public string Url { get; set; }
        public string ChannelCode { get; set; }
        public string FileName { get; set; }
        public int IsFm { get; set; }
        public double FmFreq { get; set; }
        public double TotalDuration { get; set; }
        public double RemainTime { get; set; }
    }
}