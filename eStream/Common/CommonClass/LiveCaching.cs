using eStream.Common.CommonObject;
using eStream.Controllers;
using eStream.Dto;
using Model;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace eStream.Common.CommonClass
{
    public class LiveCaching
    {
        public static void Clear(long liveID, int unitId)
        {
            var key = GlobalConstant.LIVE_CACHE_KEY + liveID + "_" + unitId + "_";
            if (CacheHelper.GetValue(key) is Dictionary<double, ProgramGroupDto> dicScheduleDay)
            {
                CacheHelper.Delete(key);
            }
        }

        public static ProgramGroupDto GetNowProgram(long liveID, int unitID, int? seconds)
        {
            var dicAllScheduleDayPrograms = GetAllScheduleDayPrograms(liveID, unitID);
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

        public static ProgramGroupDto GetNowProgram(Live live, int unitID)
        {
            var seconds = GlobalCommon.GetSeconds(DateTime.Now) - GlobalCommon.GetSeconds(live.PlayTime.Value);
            return GetNowProgram(live.LiveID, unitID, seconds);
        }

        public static ProgramGroupDto GetNowProgram(Live live, int unitID, DateTime? time)
        {
            if (time == null)
            {
                return null;
            }
            var seconds = GlobalCommon.GetSeconds(time.Value) - GlobalCommon.GetSeconds(live.PlayTime.Value);
            return GetNowProgram(live.LiveID, unitID, seconds);
        }

        private static ForwardChanel GetFwChannelBySourceID(long? sourceID, Entities context)
        {
            return (from c in context.ForwardChanel
                    join p in context.PlayingSource on c.ChanelID equals p.ForwardChannelId
                    where p.Id == sourceID
                    select c).FirstOrDefault();
        }

        private static Dictionary<double, ProgramGroupDto> GetAllScheduleDayPrograms(long liveId, int unitID)
        {
            var currentDt = DateTime.Now;
            var key = GlobalConstant.LIVE_CACHE_KEY + liveId + "_" + unitID + "_";
            if (CacheHelper.GetValue(key) is Dictionary<double, ProgramGroupDto> dicLiveFiles)
            {
                return dicLiveFiles;
            }
            using (var context = new Entities())
            {
                dicLiveFiles = new Dictionary<double, ProgramGroupDto>();
                var live = context.Live.Find(liveId);
                var addTime = GlobalCommon.GetAddTime(live.PlayType);
                Unit unit = context.Unit.Find(unitID);
                var config = context.OrderConfig.First();
                var programs = context.LiveFile.Where(x => x.LiveID == liveId).OrderBy(x => x.NumberOrder).ThenBy(x => x.LiveFileID).ToList();
                if (programs.Any())
                {
                    double totalTime = 0;
                    foreach (var p in programs)
                    {
                        var programTime = (p.Duration * (p.LoopCount == null || p.LoopCount == 0 ? 1 : p.LoopCount + 1)).GetValueOrDefault();
                        totalTime += programTime;
                        if (p.ProgramType == GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL)
                        {
                            var channel = GetFwChannelBySourceID(p.PlayingSourceID, context);
                            double keyChannelTime = totalTime;
                            if (p.Duration.GetValueOrDefault() == 0)
                            {
                                keyChannelTime = double.MaxValue;
                            }
                            dicLiveFiles[keyChannelTime] = new ProgramGroupDto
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
                            dicLiveFiles[totalTime] = new ProgramGroupDto
                            {
                                ProgramType = p.ProgramType,
                                TotalDuration = programTime + addTime,
                                Url = p.SplitedFolder,
                                FileName = p.FileName
                            };
                        }
                    }
                }
                CacheHelper.Add(key, dicLiveFiles, DateTimeOffset.UtcNow.AddHours(24));
                return dicLiveFiles;
            }
        }
    }
}