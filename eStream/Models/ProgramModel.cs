using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace eStream.Models
{
    public class ProgramModel
    {
        public int UnitID { get; set; }
        public double? Duration { get; set; }
        public int? LoopNumber { get; set; }
        public string SplitedFolder { get; set; }
        public string ProgramType { get; set; }
        public string FileUrl { get; set; }
        public string FileName { get; set; }
    }
}