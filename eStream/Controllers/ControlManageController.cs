using eStream.Common.CommonClass;
using eStream.Common.CommonObject;
using eStream.Dto;
using eStream.Helpers.Filter;
using eStream.Models;
using Model;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Entity;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace eStream.Controllers
{
    public partial class ControlController
    {
        public PartialViewResult OpenCloneScheduleDay(int ScheduleDayID, DateTime Date, int PlayType = GlobalConstant.PLAY_TYPE_AUDIO)
        {
            var scheduleDay = _context.ScheduleDay.Find(ScheduleDayID);
            var schedule = _context.Schedule.Where(x => x.ScheduleID == scheduleDay.ScheduleID)
                .Select(x => new ScheduleModel
                {
                    ScheduleID = x.ScheduleID,
                    CreateDate = x.CreateDate,
                    Frequency = x.Frequency,
                    OffHour = x.OffHour,
                    OffMinus = x.OffMinus,
                    ScheduleHour = x.ScheduleHour,
                    ScheduleMinus = x.ScheduleMinus,
                    ScheduleName = x.ScheduleName,
                    Status = x.Status
                }).FirstOrDefault();
            var listSchedule = GetAllSchedule(PlayType);
            var listScheduleItem = new List<SelectListItem>();
            foreach (var s in listSchedule)
            {
                listScheduleItem.Add(new SelectListItem
                {
                    Value = s.ScheduleID.ToString(),
                    Text = s.ScheduleName + " " + s.ScheduleFullTime + " - " + s.OffFullTime
                });
            }
            ViewData["Date"] = Date;
            TimeSpan TimeExecute = new TimeSpan(schedule.ScheduleHour.GetValueOrDefault(), schedule.ScheduleMinus.GetValueOrDefault(), 0);
            ViewData["ExStartDate"] = Date.Date + TimeExecute;
            ViewData["ListSchedule"] = listScheduleItem;
            ViewData["Schedule"] = schedule;
            var model = new CloneScheduleDayModel
            {
                ScheduleID = schedule.ScheduleID,
                ScheduleDayID = scheduleDay.ScheduleDayID,
                Date = Date
            };
            return PartialView("_Clone", model);
        }

        public JsonResult CloneScheduleDay(CloneScheduleDayModel model)
        {
            DateTime cloneDate;
            if (!DateTime.TryParseExact(model.CloneDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out cloneDate))
            {
                throw new BusinessException("Ngày copy không hợp lệ");
            }
            if (cloneDate.CompareTo(model.Date) == 0 && model.CloneScheduleID == model.ScheduleID)
            {
                throw new BusinessException("Copy trùng khung thời gian và ngày");
            }
            var startWeek = cloneDate.StartOfWeek(DayOfWeek.Monday);
            int day = 1 + (cloneDate - startWeek).Days;
            var cloneScheduleDay = _context.ScheduleDay.Where(x => x.DayOfWeek == day && x.ScheduleID == model.CloneScheduleID).FirstOrDefault();
            if (cloneScheduleDay == null)
            {
                throw new BusinessException("Ngày " + model.CloneDate + " không có chương trình phát");
            }
            UserInfoBO user = SessionManager.GetUserInfoBO();
            var clonePrograms = _context.Program.Where(x => x.ScheduleDayID == cloneScheduleDay.ScheduleDayID && x.UnitID == user.UnitID
                                    && DbFunctions.TruncateTime(x.ExecuteDate) == DbFunctions.TruncateTime(cloneDate)).ToList();
            foreach (var cp in clonePrograms)
            {
                Program newProgram = new Program
                {
                    ScheduleDayID = model.ScheduleDayID,
                    FileUrl = cp.FileUrl,
                    Status = cp.Status,
                    UnitID = user.UnitID.Value,
                    FileName = cp.FileName,
                    Title = cp.Title,
                    ExecuteDate = model.Date,
                    CreatedUser = user.UserName,
                    CreatedDate = DateTime.Now,
                    NumberOrder = cp.NumberOrder,
                    Duration = cp.Duration,
                    SplitedFolder = cp.SplitedFolder
                };
                _context.Program.Add(newProgram);
            }
            _context.SaveChanges();
            return Json("Copy chương trình phát thành công", JsonRequestBehavior.AllowGet);
        }

        public static string SetSchedule(Entities context, int unitID, int playType)
        {
            SystemConfig sc = context.SystemConfig.FirstOrDefault();
            int waitingAutioDur = (sc != null && sc.IsWaitingOn.GetValueOrDefault() == GlobalConstant.IS_ACTIVE) ? GlobalConstant.WAITING_AUDIO_DURATION : 1;
            ScheduleBO currentSchedule = ScheduleCaching.GetListScheduleNow(unitID, playType,
                waitingAutioDur).OrderByDescending(x => x.ScheduleID).FirstOrDefault();
            if (currentSchedule == null)
            {
                return string.Empty;
            }
            var nowProgram = ScheduleDayCaching.GetNowProgram(currentSchedule, unitID);
            if (nowProgram != null)
            {
                if (nowProgram.ProgramType == GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL)
                {
                    return nowProgram.Url;
                }
                else
                {
                    if (playType == GlobalConstant.PLAY_TYPE_AUDIO)
                    {
                        return "/Control/LiveAudio?unitId=" + unitID;
                    }
                    return "/Control/LiveMedia?unitId=" + unitID;
                }
            }
            return string.Empty;
        }

        public static string SetLive(Entities context, int unitID, int playType)
        {
            Unit unit = context.Unit.Find(unitID);
            OrderConfig config = context.OrderConfig.First();
            DateTime currentDt = DateTime.Now;
            long seconds = GlobalCommon.GetSeconds(currentDt);
            var live = (from l in context.Live
                        join u in context.Unit on l.UnitID equals u.UnitID
                        where l.Status >= GlobalConstant.LIVE_PLAYING && l.PlayType == playType
                        && unit.UnitPath.Contains(u.UnitPath)
                       && (l.LiveSource != GlobalConstant.LIVE_SOURCE_FILE
                                     || (l.TotalDuration != null && (l.PlayTime == null || DbFunctions.DiffSeconds(l.PlayTime, currentDt) < l.TotalDuration)))
                        orderby (u.UnitLevel == GlobalConstant.UNIT_TYPE_VILLAGE ? config.VillageOrder
                                : u.UnitLevel == GlobalConstant.UNIT_TYPE_COMMUNE ? config.CommuneOrder
                                : u.UnitLevel == GlobalConstant.UNIT_TYPE_DISTRICT ? config.DistrictOrder
                                : u.UnitLevel == GlobalConstant.UNIT_TYPE_PROVINCE ? config.ProvinceOrder : 0),
                                l.LiveID
                        select l).FirstOrDefault();
            if (live == null)
            {
                return string.Empty;
            }
            string link = "/Live/LiveAudio?unitID=" + unitID + "&bitrate=" + GlobalConstant.DEFAULT_BIT_RATE;
            if (playType == GlobalConstant.PLAY_TYPE_MEDIA)
            {
                return "/Live/LiveMedia?unitId=" + unitID;
            }
            if (live.LiveSource.GetValueOrDefault() == GlobalConstant.LIVE_SOURCE_VOV)
            {
                if (live.ChannelID != null)
                {
                    var channel = context.ForwardChanel.Find(live.ChannelID);
                    if (channel != null)
                    {
                        link = channel.LinkUrl;
                    }
                }
            }
            return link;
        }

        public PartialViewResult OpenPlay(int unitID = 0, int playType = GlobalConstant.PLAY_TYPE_AUDIO)
        {
            if (unitID == 0)
            {
                var user = SessionManager.GetUserInfoBO();
                unitID = user.UnitID.Value;
            }
            var link = SetLive(_context, unitID, playType);
            if (string.IsNullOrWhiteSpace(link))
            {
                link = SetSchedule(_context, unitID, playType);
            }
            if (string.IsNullOrWhiteSpace(link))
            {
                throw new BusinessException("Hiện tại chưa có chương trình phát");
            }
            ViewData["Link"] = link;
            ViewData["PlayType"] = playType;
            return PartialView("_Play");
        }
    }
}