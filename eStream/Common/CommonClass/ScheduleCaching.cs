using eStream.Common.CommonObject;
using Model;
using System;
using System.Linq;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.Entity;

namespace eStream.Common.CommonClass
{
    public class PlayUnit
    {
        public List<int> ListPlayableUnitId { get; set; }
        public long Time { get; set; }
        public bool HasDefaultChannel { get; set; }
    }
    public class ScheduleCaching
    {
        private static ConcurrentDictionary<int, PlayUnit> DicPlayableUnitId = new ConcurrentDictionary<int, PlayUnit>();
        public static void LoadCaching(bool isEmpty = false)
        {
            if (!isEmpty)
            {
                CacheHelper.Delete(GlobalConstant.SCHEDULE_CACHE_KEY);
                DicPlayableUnitId.Clear();
            }
            CacheHelper.Add(GlobalConstant.SCHEDULE_CACHE_KEY, GlobalCommon.GetSchedule(), DateTimeOffset.UtcNow.AddHours(1));
        }
        public static List<ScheduleBO> GetListScheduleNow(int exceptUnitId, int? PlayType, int secondBefore)
        {
            if (!(CacheHelper.GetValue(GlobalConstant.SCHEDULE_CACHE_KEY) is Dictionary<DayOfWeek, List<ScheduleBO>> dicSchedule))
            {
                LoadCaching(true);
                dicSchedule = CacheHelper.GetValue(GlobalConstant.SCHEDULE_CACHE_KEY) as Dictionary<DayOfWeek, List<ScheduleBO>>;
            }
            DateTime now = DateTime.Now;
            int seconds = GlobalCommon.GetSeconds(now);
            List<ScheduleBO> listSchedule = new List<ScheduleBO>();
            if (dicSchedule != null && dicSchedule[now.DayOfWeek] != null)
            {
                foreach (var schedule in dicSchedule[now.DayOfWeek])
                {
                    if (schedule.PlayType != PlayType)
                    {
                        continue;
                    }
                    if ((60 * schedule.StartMinus.GetValueOrDefault() - secondBefore) <= seconds && 60 * schedule.EndMinus.GetValueOrDefault() >= seconds)
                    {
                        var listExceptUnitId = schedule.ListExceptUnitID;
                        if (exceptUnitId <= 0 || listExceptUnitId == null || !listExceptUnitId.Contains(exceptUnitId))
                        {
                            SetPlayUnits(schedule);
                            listSchedule.Add(schedule);
                        }
                    }
                }
            }
            return listSchedule;
        }
        private static void SetPlayUnits(ScheduleBO schedule)
        {
            DateTime currentDt = DateTime.Now;
            var time = currentDt.Date.ToFileTimeUtc();
            DicPlayableUnitId.TryGetValue(schedule.ScheduleID, out var play);
            if (play == null || play.Time != time)
            {
                using (var context = new Entities())
                {
                    int dayOfWeek = currentDt.DayOfWeek == DayOfWeek.Sunday ? dayOfWeek = 7 : (int)currentDt.DayOfWeek;
                    ScheduleDay scheduleDay = (from a in context.ScheduleDay
                                               where a.ScheduleID == schedule.ScheduleID
                                               && a.DayOfWeek == dayOfWeek
                                               select a).FirstOrDefault();
                    var listPlayUnitId = new List<int>();
                    if (scheduleDay != null)
                    {
                        listPlayUnitId.AddRange(context.Program.Where(x => x.ScheduleDayID == scheduleDay.ScheduleDayID)
                            .Select(x => x.UnitID).ToList());
                    }
                    if (play == null)
                    {
                        play = new PlayUnit();
                    }
                    play.ListPlayableUnitId = listPlayUnitId.Where(x => !schedule.ListExceptUnitID.Contains(x)).Distinct().ToList();
                    play.Time = time;
                    play.HasDefaultChannel = schedule.DefaultForwardChannelID.GetValueOrDefault() > 0;
                    DicPlayableUnitId[schedule.ScheduleID] = play;
                }
            }
        }
        public static bool IsPlayable(int scheduleId, string unitPath)
        {
            var time = DateTime.Now.Date.ToFileTimeUtc();
            DicPlayableUnitId.TryGetValue(scheduleId, out var play);
            if (play == null || play.Time != time)
            {
                return false;
            }
            if (play.HasDefaultChannel)
            {
                return true;
            }
            var unitIds = unitPath.Split('/').Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => int.Parse(x)).ToList();
            return play.ListPlayableUnitId.Any(x => unitIds.Contains(x));
        }
        public static int GetEndSchedule(int exceptUnitId, int playType, out ScheduleBO nearestSchedule)
        {
            Dictionary<DayOfWeek, List<ScheduleBO>> dicSchedule = CacheHelper.GetValue(GlobalConstant.SCHEDULE_CACHE_KEY) as Dictionary<DayOfWeek, List<ScheduleBO>>;
            if (dicSchedule == null)
            {
                LoadCaching(true);
                dicSchedule = CacheHelper.GetValue(GlobalConstant.SCHEDULE_CACHE_KEY) as Dictionary<DayOfWeek, List<ScheduleBO>>;
            }
            ScheduleBO lastSchedule = null;
            int minDifTime = int.MaxValue;
            nearestSchedule = null;
            if (dicSchedule != null)
            {
                DateTime now = DateTime.Now;
                int seconds = GlobalCommon.GetSeconds(now);
                List<ScheduleBO> listSchedule = dicSchedule[now.DayOfWeek];
                if (listSchedule != null)
                {
                    foreach (var schedule in dicSchedule[now.DayOfWeek])
                    {
                        if (schedule.PlayType != playType)
                        {
                            continue;
                        }
                        var listExceptUnitId = schedule.ListExceptUnitID;
                        if (exceptUnitId > 0 && (listExceptUnitId == null || !listExceptUnitId.Contains(exceptUnitId)))
                        {
                            int difTime = seconds - 60 * schedule.EndMinus.GetValueOrDefault();
                            if (difTime > 0 && difTime < minDifTime)
                            {
                                minDifTime = difTime;
                                lastSchedule = schedule;
                                nearestSchedule = schedule;
                            }
                        }
                    }
                }
            }
            if (lastSchedule != null)
            {
                return minDifTime;
            }
            return 0;
        }
    }
}