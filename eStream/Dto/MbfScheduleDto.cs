using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using eStream.Common.CommonClass;
using eStream.Models;
using Model;

namespace eStream.Dto
{
    public class MbfScheduleDto
    {
        public long rec_id { get; set; }
        public string rec_summary { get; set; }
        public int play_type { get; set; }
        public int rec_type { get; set; }
        public int[] rec_play_time { get; set; }
        public int rec_play_repeat_type { get; set; }
        public int[] play_repeat_days { get; set; }
        public string default_forward_chanel_code { get; set; }
        public string[] except_unit_codes { get; set; }
    }

    public class MbfCreateScheduleDto
    {
        public long rec_id { get; set; }
        public string rec_summary { get; set; }
        public int? start_hour { get; set; }
        public int? start_minus { get; set; }
        public int? off_hour { get; set; }
        public int? off_minus { get; set; }
        public List<string> except_unit_codes { get; set; }
        public List<int> except_unit_ids { get; set; }
        public string default_forward_chanel_code { get; set; }
        public int? default_forward_chanel_id { get; set; }
        public int play_type { get; set; }
        public int rec_play_repeat_type { get; set; }
        public List<int> play_repeat_days { get; set; }

        public ScheduleModel ToModel()
        {
            var model = new ScheduleModel
            {
                ScheduleID = (int)rec_id,
                ScheduleName = rec_summary,
                ScheduleHour = start_hour.GetValueOrDefault(),
                ScheduleMinus = start_minus.GetValueOrDefault(),
                OffHour = off_hour.GetValueOrDefault(),
                OffMinus = off_minus.GetValueOrDefault(),
                Frequency = rec_play_repeat_type,
                IsHidden = false,
                DefaultForwardChanelID = default_forward_chanel_id,
                PlayType = play_type,
                ListDay = play_repeat_days,
                ListExceptUnitID = except_unit_ids
            };

            model.ScheduleFullTime = model.ScheduleHour == null ? string.Empty : (model.ScheduleHour < 10 ? "0" + model.ScheduleHour : model.ScheduleHour + "") + ":" + (model.ScheduleMinus < 10 ? "0" + model.ScheduleMinus : model.ScheduleMinus + "");
            model.OffFullTime = model.OffHour == null ? string.Empty : (model.OffHour < 10 ? "0" + model.OffHour : model.OffHour + "") + ":" + (model.OffMinus < 10 ? "0" + model.OffMinus : model.OffMinus + "");
            return model;
        }
        
        public void SetUnitIDs(Entities context)
        {
            if (except_unit_codes == null || !except_unit_codes.Any())
            {
                except_unit_ids = new List<int>();
                return;
            }

            var codes = except_unit_codes.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim().ToLower())
                .ToList();
            except_unit_ids = context.Unit.Where(x => x.Status == GlobalConstant.IS_ACTIVE && codes.Contains(x.UnitCode.ToLower()))
                .Select(x => x.UnitID).ToList();
        }
        
        public void SetChannel(Entities context)
        {
            if (string.IsNullOrWhiteSpace(default_forward_chanel_code))
            {
                except_unit_ids = new List<int>();
                return;
            }

            var code = default_forward_chanel_code.Trim().ToLower();
            var channel = context.ForwardChanel.FirstOrDefault(x => x.Status == GlobalConstant.IS_ACTIVE && (x.ChannelCode.ToLower() == code || x.LinkUrl == code));
            if (channel == null)
            {
                if (int.TryParse(code, out var channelId))
                {
                    channel = context.ForwardChanel.FirstOrDefault(x => x.ChanelID == channelId && x.Status == GlobalConstant.IS_ACTIVE);
                }
            }
            if (channel != null)
            {
                default_forward_chanel_id = channel.ChanelID;
            }
        }
    }
}