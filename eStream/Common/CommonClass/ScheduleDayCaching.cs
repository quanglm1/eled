using eStream.Common.CommonObject;
using eStream.Dto;
using Model;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace eStream.Common.CommonClass
{
    public class ScheduleDayCaching
    {
        public static void Clear(long ScheduleID, DateTime currentDt, int unitId)
        {
            var key = GlobalConstant.SCHEDULE_DAY_CACHE_KEY + ScheduleID + "_" + unitId + "_" + currentDt.ToString("ddMMyyyy");
            if (CacheHelper.GetValue(key) is Dictionary<double, ProgramGroupDto> dicScheduleDay)
            {
                CacheHelper.Delete(key);
            }
        }
        private static ForwardChanel GetFwChannelBySourceID(long? sourceID, Entities context)
        {
            return (from c in context.ForwardChanel
                    join p in context.PlayingSource on c.ChanelID equals p.ForwardChannelId
                    where p.Id == sourceID
                    select c).FirstOrDefault();
        }

        public static ProgramGroupDto GetNowProgram(ScheduleBO schedule, int unitID, int? seconds)
        {
            var dicAllScheduleDayPrograms = GetAllScheduleDayPrograms(schedule, unitID);
            var sValue = seconds.GetValueOrDefault();
            foreach (var item in dicAllScheduleDayPrograms)
            {
                if (item.Key > sValue)
                {
                    item.Value.RemainTime = item.Key - sValue;
                    return item.Value;
                }
            }
            return null;
        }

        public static ProgramGroupDto GetNowProgram(ScheduleBO schedule, int unitID)
        {
            var seconds = GlobalCommon.GetSeconds(DateTime.Now) - 60 * schedule.StartMinus;
            return GetNowProgram(schedule, unitID, seconds);
        }

        public static ProgramGroupDto GetNowProgram(ScheduleBO schedule, int unitID, DateTime? time)
        {
            if (time == null)
            {
                return null;
            }
            var seconds = GlobalCommon.GetSeconds(time.Value) - 60 * schedule.StartMinus;
            return GetNowProgram(schedule, unitID, seconds);
        }

        private static Dictionary<double, ProgramGroupDto> GetAllScheduleDayPrograms(ScheduleBO schedule, int unitID)
        {
            var currentDt = DateTime.Now;
            var key = GlobalConstant.SCHEDULE_DAY_CACHE_KEY + schedule.ScheduleID + "_" + unitID + "_" + currentDt.ToString("ddMMyyyy");
            if (CacheHelper.GetValue(key) is Dictionary<double, ProgramGroupDto> dicScheduleDay)
            {
                return dicScheduleDay;
            }
            using (var context = new Entities())
            {
                dicScheduleDay = new Dictionary<double, ProgramGroupDto>();
                int dayOfWeek = currentDt.DayOfWeek == DayOfWeek.Sunday ? dayOfWeek = 7 : (int)currentDt.DayOfWeek;
                ScheduleDay scheduleDay = (from a in context.ScheduleDay
                                           where a.ScheduleID == schedule.ScheduleID
                                           && a.DayOfWeek == dayOfWeek
                                           select a).FirstOrDefault();
                if (scheduleDay != null)
                {
                    Unit unit = context.Unit.Find(unitID);
                    var config = context.OrderConfig.First();
                    var programs = (from p in context.Program
                                    join u in context.Unit on p.UnitID equals u.UnitID
                                    where p.ScheduleDayID == scheduleDay.ScheduleDayID
                                    && p.Status == GlobalConstant.IS_APPROVED
                                    && DbFunctions.TruncateTime(p.ExecuteDate) == DbFunctions.TruncateTime(currentDt)
                                    && unit.UnitPath.Contains(u.UnitPath)
                                    orderby (u.UnitLevel == GlobalConstant.UNIT_TYPE_VILLAGE ? config.VillageOrder
                                    : u.UnitLevel == GlobalConstant.UNIT_TYPE_COMMUNE ? config.CommuneOrder
                                    : u.UnitLevel == GlobalConstant.UNIT_TYPE_DISTRICT ? config.DistrictOrder
                                    : u.UnitLevel == GlobalConstant.UNIT_TYPE_PROVINCE ? config.ProvinceOrder : 0),
                                    p.NumberOrder, p.ProgramID
                                    select p).ToList();

                    var addTime = GlobalCommon.GetAddTime(schedule.PlayType);
                    var hasNonStopChannel = false;
                    if (programs.Any())
                    {
                        double totalTime = 0;
                        foreach (var p in programs)
                        {
                            var programTime = (p.Duration * (p.LoopNumber == null || p.LoopNumber == 0 ? 1 : p.LoopNumber)).GetValueOrDefault();
                            totalTime += programTime;
                            if (p.ProgramType == GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL)
                            {
                                var channel = GetFwChannelBySourceID(p.PlayingSourceID, context);
                                double keyChannelTime = totalTime;
                                if (p.Duration.GetValueOrDefault() == 0)
                                {
                                    keyChannelTime = double.MaxValue;
                                    hasNonStopChannel = true;
                                }
                                dicScheduleDay[keyChannelTime] = new ProgramGroupDto
                                {
                                    ChannelCode = channel.ChannelCode,
                                    FmFreq = channel.FmFreq.GetValueOrDefault(),
                                    IsFm = channel.Fm.GetValueOrDefault(),
                                    ProgramType = p.ProgramType,
                                    Url = channel.LinkUrl
                                };
                            }
                            else
                            {
                                totalTime += addTime;
                                dicScheduleDay[totalTime] = new ProgramGroupDto
                                {
                                    ProgramType = p.ProgramType,
                                    TotalDuration = programTime + addTime,
                                    FileName = p.FileName,
                                    Url = p.SplitedFolder
                                };
                            }
                        }
                    }
                    if (!hasNonStopChannel)
                    {
                        var defaultFwChannelId = schedule.DefaultForwardChannelID;
                        if (defaultFwChannelId.HasValue)
                        {
                            ForwardChanel channel = context.ForwardChanel.Where(x => x.ChanelID == defaultFwChannelId).FirstOrDefault();
                            if (channel != null)
                            {
                                dicScheduleDay[double.MaxValue] = new ProgramGroupDto
                                {
                                    ChannelCode = channel.ChannelCode,
                                    FmFreq = channel.FmFreq.GetValueOrDefault(),
                                    IsFm = channel.Fm.GetValueOrDefault(),
                                    ProgramType = GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL,
                                    Url = channel.LinkUrl
                                };
                            }
                        }
                    }
                    CacheHelper.Add(key, dicScheduleDay, DateTimeOffset.UtcNow.AddHours(24));
                }
                return dicScheduleDay;
            }
        }
    }
}