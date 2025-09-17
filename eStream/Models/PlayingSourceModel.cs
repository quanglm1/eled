using eStream.Common.CommonClass;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace eStream.Models
{
    public class PlayingSourceModel
    {
        public string SourceName { get; set; }
        public string Name { get; set; }
        public DateTime? UpdateDate { get; set; }
        public string UpdateDateFormat
        {
            get
            {
                if (UpdateDate == null)
                {
                    return string.Empty;
                }
                return string.Format("{0:dd/MM/yyyy HH:mm:ss}", UpdateDate);
            }
        }
        public double? Duration { get; set; }
        public string DurationFormat
        {
            get
            {
                if (Duration == null)
                {
                    return string.Empty;
                }
                return GlobalCommon.SecondsToString(Duration.GetValueOrDefault());
            }
        }
        public string SourceType { get; set; }
        public string ChannelType { get; set; }
        public string UnitName { get; set; }
        public string ForwardURL { get; set; }
        public long FileSize { get; set; }
        public long ID { get; set; }
        public int? UnitID { get; set; }
        public long? FileId { get; set; }
        public int? FowardChannelId { get; set; }
        public bool Ready { get; set; }
    }
}