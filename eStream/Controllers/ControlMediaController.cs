using eStream.Common.CommonClass;
using eStream.Common.CommonObject;
using eStream.Models;
using Model;
using PagedList;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace eStream.Controllers
{
    public partial class ControlController
    {
        public PartialViewResult PrepareSource(int ScheduleDayID, DateTime? Date, int PlayType = GlobalConstant.PLAY_TYPE_AUDIO)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            ViewData["Date"] = Date ?? throw new BusinessException("Ngày tháng không hợp lệ");
            DateTime startDate = Date.Value;
            ConvertTextModel model = _context.ScheduleDay
                .Where(a => a.ScheduleDayID == ScheduleDayID)
                .Select(a => new ConvertTextModel
                {
                    ScheduleDayID = a.ScheduleDayID,
                    ScheduleID = a.ScheduleID
                }).FirstOrDefault();
            if (model == null)
            {
                throw new BusinessException("Không tồn tại chương trình phải chọn");
            }
            Schedule schedule = _context.Schedule.Find(model.ScheduleID);
            if (schedule == null)
            {
                throw new BusinessException("Không tồn tại khung giờ phát");
            }
            TimeSpan TimeExecute = new TimeSpan(schedule.ScheduleHour.GetValueOrDefault(), schedule.ScheduleMinus.GetValueOrDefault(), 0);
            ViewData["ExStartDate"] = startDate.Date + TimeExecute;
            model.PlayType = PlayType;
            if (PlayType == GlobalConstant.PLAY_TYPE_AUDIO)
            {
                ViewData["PlayingSources"] = GlobalCommon.PlayingSourceTypesAudio();
            }
            else
            {
                ViewData["PlayingSources"] = GlobalCommon.PlayingSourceTypesMedia();
            }
            PrepareDataSearch(_context, true);
            return PartialView("_AddSource", model);
        }

        public PartialViewResult ListPlayingSources(int ScheduleDayID, DateTime Date, int UnitID = 0, long DirectoryID = 0, string SourceType = null, string SourceName = null, int page = 1)
        {
            var user = SessionManager.GetUserInfoBO();
            DateTime FirstDayOfWeek = Date.StartOfWeek(DayOfWeek.Monday);
            ScheduleDay objScheduleDay = _context.ScheduleDay.Find(ScheduleDayID);
            Schedule objSchedule = _context.Schedule.Find(objScheduleDay.ScheduleID);
            TimeSpan TimeExecute = new TimeSpan(objSchedule.ScheduleHour.Value, objSchedule.ScheduleMinus.Value, 0);
            DateTime DateExecute = FirstDayOfWeek.AddDays(objScheduleDay.DayOfWeek - 1).Date + TimeExecute;
            DateTime currentDt = DateTime.Now;
            var channelType = GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL_MEDIA;
            var sourceTypes = new List<string> { GlobalConstant.PLAYING_SOURCE_TYPE_VIDEO, GlobalConstant.PLAYING_SOURCE_TYPE_DOC,
                GlobalConstant.PLAYING_SOURCE_TYPE_FOLDER };
            if (objSchedule.PlayType == GlobalConstant.PLAY_TYPE_AUDIO)
            {
                channelType = GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL_AUDIO;
                sourceTypes = new List<string> { GlobalConstant.PLAYING_SOURCE_TYPE_AUDIO, GlobalConstant.PLAYING_SOURCE_TYPE_FOLDER };
            }
            if (UnitID == 0)
            {
                UnitID = _context.Unit.Where(x => x.Status == GlobalConstant.IS_ACTIVE && x.ParentID == null).Select(x => x.UnitID).FirstOrDefault();
            }
            var query = PlayingSourceController.BuildPlayingSourcesQuery(_context, UnitID, DirectoryID, SourceType, SourceName)
                .Where(p => (sourceTypes.Contains(p.SourceType)
                || (p.SourceType == GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL && p.ChannelType == channelType))
                && !_context.Program.Any(x => x.ScheduleDayID == objScheduleDay.ScheduleDayID
                && DbFunctions.TruncateTime(x.ExecuteDate) == DbFunctions.TruncateTime(Date)
                && x.PlayingSourceID == p.ID) && p.Ready
                && p.UnitID == UnitID);
            PagedList<PlayingSourceModel> paginate = new PagedList<PlayingSourceModel>(query, page, GlobalConstant.PAGE_SIZE);
            ViewData["listSource"] = paginate;
            ViewBag.ScheduleDayID = ScheduleDayID;
            ViewBag.Date = Date;
            ViewBag.SourceType = SourceType;
            ViewBag.SourceName = SourceName;
            ViewBag.DirectoryID = DirectoryID;
            ViewBag.UnitID = UnitID;
            return PartialView("_LstSource");
        }

        [HttpPost]
        public JsonResult AddSource(int ScheduleDayID, DateTime Date, List<long> SourceIds)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            DateTime FirstDayOfWeek = Date.StartOfWeek(DayOfWeek.Monday);
            ScheduleDay objScheduleDay = _context.ScheduleDay.Find(ScheduleDayID);
            Schedule objSchedule = _context.Schedule.Find(objScheduleDay.ScheduleID);
            TimeSpan TimeExecute = new TimeSpan(objSchedule.ScheduleHour.Value, objSchedule.ScheduleMinus.Value, 0);
            DateTime DateExecute = FirstDayOfWeek.AddDays(objScheduleDay.DayOfWeek - 1).Date + TimeExecute;
            DateTime currentDt = DateTime.Now;
            long minutes = GlobalCommon.Getminutes(currentDt);
            if (currentDt.Date > Date.Date
                || (currentDt.Date == Date.Date && minutes > objSchedule.StartMinus))
            {
                throw new BusinessException("Bạn không được phép lên lịch các chương trình phát trong quá khứ hoặc đang phát");
            }
            if (SourceIds.Count == 0)
            {
                throw new BusinessException("Vui lòng chọn nguồn phát");
            }
            int max = _context.Program.Where(x => x.ScheduleDayID == objScheduleDay.ScheduleDayID).Count();

            var sources = _context.PlayingSource.Where(x => SourceIds.Contains(x.Id)).ToList();
            foreach (var source in sources)
            {
                var channelType = GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL_MEDIA;
                var sourceTypes = new List<string> { GlobalConstant.PLAYING_SOURCE_TYPE_VIDEO, GlobalConstant.PLAYING_SOURCE_TYPE_DOC,
                    GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL };
                if (objSchedule.PlayType == GlobalConstant.PLAY_TYPE_AUDIO)
                {
                    channelType = GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL_AUDIO;
                    sourceTypes = new List<string> { GlobalConstant.PLAYING_SOURCE_TYPE_AUDIO, GlobalConstant.PLAYING_SOURCE_TYPE_FOLDER,
                    GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL};
                }
                if (!sourceTypes.Contains(source.SourceType))
                {
                    throw new BusinessException("Loại nguồn phát không hợp lệ");
                }

                string channelUrl = null;
                string fileName = null;
                string filePath = null;
                if (source.SourceType == GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL)
                {
                    var channel = _context.ForwardChanel.Find(source.ForwardChannelId);
                    if (channel == null || channel.Status != GlobalConstant.IS_ACTIVE)
                    {
                        throw new BusinessException("Có nguồn phát đã chọn không tồn tại trong hệ thống hoặc đã bị xóa");
                    }
                    if (channel.MediaType != channelType)
                    {
                        throw new BusinessException("Loại nguồn phát không hợp lệ");
                    }
                    channelUrl = channel.LinkUrl;
                }
                else
                {
                    var file = _context.FileStorage.Find(source.FileId);
                    if (file == null || file.Status != GlobalConstant.IS_ACTIVE)
                    {
                        throw new BusinessException("Có nguồn phát đã chọn không tồn tại trong hệ thống hoặc đã bị xóa");
                    }
                    filePath = file.FilePath;
                    fileName = file.SafeFileName;
                }
                Program entity = new Program
                {
                    ScheduleDayID = objScheduleDay.ScheduleDayID,
                    PlayingSourceID = source.Id,
                    FileName = fileName,
                    FileUrl = string.IsNullOrWhiteSpace(fileName) ? null : GlobalConstant.MEDIA_FOLDER + filePath,
                    Status = GlobalConstant.IS_DRAF,
                    ProgramType = source.SourceType,
                    UnitID = user.UnitID.Value,
                    Title = source.SourceName,
                    ExecuteDate = DateExecute,
                    CreatedUser = user.UserName,
                    CreatedDate = DateTime.Now,
                    SplitedFolder = source.SplitedFolder,
                    Duration = source.Duration,
                    ForwardUrl = channelUrl,
                    NumberOrder = ++max
                };
                if (source.SourceType == GlobalConstant.PLAYING_SOURCE_TYPE_DOC)
                {
                    entity.Duration = null;
                    entity.SplitedFolder = null;
                }
                _context.Program.Add(entity);
            }
            _context.SaveChanges();
            return Json("Thêm nguồn phát thành công", JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult RemoveSource(int ScheduleDayID, DateTime Date, long SourceId)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            DateTime FirstDayOfWeek = Date.StartOfWeek(DayOfWeek.Monday);
            ScheduleDay objScheduleDay = _context.ScheduleDay.Find(ScheduleDayID);
            Schedule objSchedule = _context.Schedule.Find(objScheduleDay.ScheduleID);
            TimeSpan TimeExecute = new TimeSpan(objSchedule.ScheduleHour.Value, objSchedule.ScheduleMinus.Value, 0);
            DateTime DateExecute = FirstDayOfWeek.AddDays(objScheduleDay.DayOfWeek - 1).Date + TimeExecute;
            DateTime currentDt = DateTime.Now;
            long minutes = GlobalCommon.Getminutes(currentDt);
            if (currentDt.Date > Date.Date
                || (currentDt.Date == Date.Date && minutes > objSchedule.StartMinus))
            {
                throw new BusinessException("Bạn không được phép lên lịch các chương trình phát trong quá khứ hoặc đang phát");
            }
            int max = _context.Program.Where(x => x.ScheduleDayID == objScheduleDay.ScheduleDayID).Count();

            var source = _context.PlayingSource.Find(SourceId);
            if (source.SourceType != GlobalConstant.PLAYING_SOURCE_TYPE_AUDIO && source.SourceType != GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL)
            {
                throw new BusinessException("Chỉ hỗ trợ nguồn phát âm thanh");
            }

            if (source.SourceType == GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL)
            {
                var channel = _context.ForwardChanel.Find(source.ForwardChannelId);
                if (channel == null || channel.Status != GlobalConstant.IS_ACTIVE)
                {
                    throw new BusinessException("Có nguồn phát đã chọn không tồn tại trong hệ thống hoặc đã bị xóa");
                }
                if (channel.MediaType != GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL_AUDIO)
                {
                    throw new BusinessException("Chỉ hỗ trợ nguồn phát âm thanh");
                }
            }

            var program = _context.Program.Where(x => x.ScheduleDayID == objScheduleDay.ScheduleDayID
                && DbFunctions.TruncateTime(x.ExecuteDate) == DbFunctions.TruncateTime(Date)
                && x.PlayingSourceID == SourceId).FirstOrDefault();
            if (program != null)
            {
                _context.Program.Remove(program);
                _context.SaveChanges();
            }
            return Json("Bỏ nguồn phát thành công", JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult AddLoop(int programID, int? numberLoop)
        {
            var program = _context.Program.Find(programID);
            if (program == null)
            {
                throw new BusinessException("Không tồn tại chương trình phát");
            }
            var objScheduleDay = _context.ScheduleDay.Find(program.ScheduleDayID);
            var objSchedule = _context.Schedule.Find(objScheduleDay.ScheduleID);
            DateTime currentDt = DateTime.Now;
            long minutes = GlobalCommon.Getminutes(currentDt);
            if (currentDt.Date > program.ExecuteDate.GetValueOrDefault().Date
                || (currentDt.Date == program.ExecuteDate.GetValueOrDefault().Date && minutes > objSchedule.StartMinus))
            {
                throw new BusinessException("Bạn không được phép lên lịch các chương trình phát trong quá khứ hoặc đang phát");
            }
            if (program.ProgramType == GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL || program.ProgramType == GlobalConstant.PLAYING_SOURCE_TYPE_DOC)
            {
                program.Duration = 60 * numberLoop;
            }
            else
            {
                program.LoopNumber = numberLoop;
            }
            program.Status = 0;
            _context.SaveChanges();
            return Json("Cập nhật thông tin phát thành công", JsonRequestBehavior.AllowGet);
        }
    }
}