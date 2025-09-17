using eStream.Common.CommonClass;
using eStream.Common.CommonObject;
using eStream.Helpers.Filter;
using eStream.Models;
using Model;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace eStream.Controllers
{
    public partial class ControlController : BaseController
    {
        private readonly Entities _context = new Entities();
        // GET: Center
        [BreadCrumb(ControllerName = "Thiết lập lịch", ActionName = "", AreaName = "Phát thanh")]
        public ActionResult Index()
        {
            return View();
        }

        [BreadCrumb(ControllerName = "Thiết lập lịch", ActionName = "", AreaName = "Bảng tin")]
        public ActionResult IndexMedia()
        {
            return View();
        }

        public PartialViewResult GetSchedule(DateTime? WeekDate, int PlayType = GlobalConstant.PLAY_TYPE_AUDIO)
        {
            ViewData["ListSchedule"] = GetAllSchedule(PlayType);
            ViewData["ListProgramInSchedule"] = GetAllProgramInSchedule(null);
            DateTime startWeek = DateTime.Now.StartOfWeek(DayOfWeek.Monday);
            ViewData["StartDateOfWeek"] = WeekDate != null ? WeekDate : startWeek;
            return PartialView("_ListSchedule");
        }

        public PartialViewResult GetScheduleDays(int ScheduleID, DateTime StartWeek, int isNext)
        {
            ScheduleModel model = _context.Schedule.Where(x => x.ScheduleID == ScheduleID).Select(x => new ScheduleModel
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
            if (model == null)
            {
                throw new BusinessException("Không tồn tại khung giờ phát đã chọn");
            }
            StartWeek = StartWeek.StartOfWeek(DayOfWeek.Monday);
            if (isNext == 1)
            {
                StartWeek = StartWeek.AddDays(7);
            }
            else if (isNext == -1)
            {
                StartWeek = StartWeek.AddDays(-7);
            }
            ViewData["StartDateOfWeek"] = StartWeek;
            ViewData["ListScheduleDay"] = GetAllProgramInSchedule(StartWeek, ScheduleID);
            return PartialView("_Schedule", model);
        }

        public PartialViewResult ReloadScheduleDays(int ScheduleID, DateTime StartWeek)
        {
            ScheduleModel model = _context.Schedule.Where(x => x.ScheduleID == ScheduleID).Select(x => new ScheduleModel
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
            if (model == null)
            {
                throw new BusinessException("Không tồn tại khung giờ phát");
            }
            StartWeek = StartWeek.StartOfWeek(DayOfWeek.Monday);
            ViewData["StartDateOfWeek"] = StartWeek;
            ViewData["ListScheduleDay"] = GetAllProgramInSchedule(StartWeek, ScheduleID);
            return PartialView("_Schedule", model);
        }

        public PartialViewResult ReloadScheduleDaysByProgram(int ProgramID)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            Program entity = _context.Program.Find(ProgramID);
            if (entity == null || user.UnitID != entity.UnitID || entity.ExecuteDate == null)
            {
                throw new BusinessException("Dữ liệu không hợp lệ");
            }
            ScheduleDay sDay = _context.ScheduleDay.Find(entity.ScheduleDayID);
            if (sDay == null)
            {
                throw new BusinessException("Không tồn tại chương trình phát đã chọn");
            }
            DateTime startExDate = entity.ExecuteDate.Value.StartOfWeek(DayOfWeek.Monday);

            ViewData["StartDateOfWeek"] = startExDate;
            ViewData["ListScheduleDay"] = GetAllProgramInSchedule(startExDate, sDay.ScheduleID);
            ScheduleModel model = _context.Schedule.Where(x => x.ScheduleID == sDay.ScheduleID).Select(x => new ScheduleModel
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
            return PartialView("_Schedule", model);
        }

        public PartialViewResult SelectExpDis(List<int> unitIds)
        {
            if (unitIds == null)
            {
                unitIds = new List<int>();
            }
            var listDistrict = _context.Unit.Where(x => x.Status == GlobalConstant.IS_ACTIVE
                    && x.UnitLevel == GlobalConstant.UNIT_TYPE_DISTRICT).OrderBy(x => x.UnitName)
                    .Select(x => new UnitModel
                    {
                        UnitID = x.UnitID,
                        UnitName = x.UnitName
                    }).ToList();
            var selectUnitItems = new List<SelectListItem>();
            foreach (var d in listDistrict)
            {
                var listCommune = _context.Unit.Where(x => x.Status == GlobalConstant.IS_ACTIVE
                    && x.UnitLevel == GlobalConstant.UNIT_TYPE_COMMUNE && x.ParentID == d.UnitID).OrderBy(x => x.UnitName)
                    .Select(x => new UnitModel
                    {
                        UnitID = x.UnitID,
                        UnitName = x.UnitName
                    }).ToList();
                var dis = new SelectListItem
                {
                    Value = d.UnitID.ToString(),
                    Text = d.UnitName,
                    Selected = unitIds != null && unitIds.Contains(d.UnitID)
                };
                selectUnitItems.Add(dis);
                if (unitIds.Contains(d.UnitID))
                {
                    continue;
                }
                foreach (var c in listCommune)
                {
                    var item = new SelectListItem
                    {
                        Value = c.UnitID.ToString(),
                        Text = "..." + c.UnitName,
                        Selected = unitIds != null && unitIds.Contains(c.UnitID),
                    };
                    selectUnitItems.Add(item);
                }
            }
            ViewData["ListUnit"] = selectUnitItems;
            return PartialView("_ListExceptUnit");
        }

        public PartialViewResult PrepareAdd(int? id, int playType = GlobalConstant.PLAY_TYPE_AUDIO)
        {
            // Kiem tra don vi
            UserInfoBO user = SessionManager.GetUserInfoBO();
            var hasPer = user.IsSupperAdmin.GetValueOrDefault() == GlobalConstant.IS_ACTIVE
                || (user.IsAdmin.GetValueOrDefault() == GlobalConstant.IS_ACTIVE
                && (user.UnitLevel == GlobalConstant.UNIT_TYPE_PROVINCE || user.UnitLevel == GlobalConstant.UNIT_TYPE_DISTRICT));
            if (!hasPer)
            {
                throw new BusinessException("Bạn không có quyền cấu hình khung thời gian phát");
            }
            ScheduleModel model = new ScheduleModel { PlayType = playType };
            var listExceptUnitID = new List<int>();
            if (id != null && id > 0)
            {
                model = _context.Schedule.Where(x => x.ScheduleID == id).Select(x => new ScheduleModel
                {
                    ScheduleID = x.ScheduleID,
                    CreateDate = x.CreateDate,
                    Frequency = x.Frequency,
                    OffHour = x.OffHour,
                    OffMinus = x.OffMinus,
                    ScheduleHour = x.ScheduleHour,
                    ScheduleMinus = x.ScheduleMinus,
                    ScheduleName = x.ScheduleName,
                    Status = x.Status,
                    IsHidden = x.IsHidden == GlobalConstant.IS_ACTIVE,
                    DefaultForwardChanelID = x.DefaultForwardChanelID,
                    PlayType = x.PlayType,
                    IsStopStream = x.IsStopStream
                }).FirstOrDefault();
                if (model == null)
                {
                    throw new BusinessException("Không tồn tài khung thời gian phát đã chọn");
                }
                model.ListDay = _context.ScheduleDay.Where(x => x.ScheduleID == id).Select(x => x.DayOfWeek).ToList();
                listExceptUnitID = _context.ScheduleExcept.Where(x => x.ScheduleID == id &&
                _context.Unit.Any(u => u.UnitID == x.UnitID && u.UnitLevel == GlobalConstant.UNIT_TYPE_COMMUNE)
                ).Select(x => x.UnitID).ToList();
                var disIds = _context.ScheduleExcept.Where(x => x.ScheduleID == id &&
                _context.Unit.Any(u => u.UnitID == x.UnitID && u.UnitLevel == GlobalConstant.UNIT_TYPE_DISTRICT)
                ).Select(x => x.UnitID).ToList().Select(x => (int?)x).ToList();
                var communes = _context.Unit.Where(x => x.Status == GlobalConstant.IS_ACTIVE && x.UnitLevel == GlobalConstant.UNIT_TYPE_COMMUNE
                && disIds.Contains(x.ParentID)).ToList();
                foreach (var d in disIds)
                {
                    var disCommunes = communes.Where(x => x.ParentID == d).ToList();
                    var isAll = true;
                    foreach (var c in disCommunes)
                    {
                        if (!listExceptUnitID.Contains(c.UnitID))
                        {
                            isAll = false;
                            break;
                        }
                    }
                    if (isAll)
                    {
                        listExceptUnitID.RemoveAll(x => disCommunes.Any(u => u.UnitID == x));
                        listExceptUnitID.Add(d.Value);
                    }
                }
                model.ListExceptUnitID = listExceptUnitID;
            }
            ViewData["ListDayOfWeek"] = GlobalCommon.DayOfTheWeek();
            ViewData["ListFrequency"] = GlobalCommon.Frequency();
            var listDistrict = _context.Unit.Where(x => x.Status == GlobalConstant.IS_ACTIVE
                    && x.UnitLevel == GlobalConstant.UNIT_TYPE_DISTRICT).OrderBy(x => x.UnitName)
                    .Select(x => new UnitModel
                    {
                        UnitID = x.UnitID,
                        UnitName = x.UnitName
                    }).ToList();
            var selectUnitItems = new List<SelectListItem>();
            foreach (var d in listDistrict)
            {
                var listCommune = _context.Unit.Where(x => x.Status == GlobalConstant.IS_ACTIVE
                    && x.UnitLevel == GlobalConstant.UNIT_TYPE_COMMUNE && x.ParentID == d.UnitID).OrderBy(x => x.UnitName)
                    .Select(x => new UnitModel
                    {
                        UnitID = x.UnitID,
                        UnitName = x.UnitName
                    }).ToList();
                var dis = new SelectListItem
                {
                    Value = d.UnitID.ToString(),
                    Text = d.UnitName,
                };
                selectUnitItems.Add(dis);
                if (listExceptUnitID.Contains(d.UnitID))
                {
                    continue;
                }
                foreach (var c in listCommune)
                {
                    var item = new SelectListItem
                    {
                        Value = c.UnitID.ToString(),
                        Text = "..." + c.UnitName,
                    };
                    selectUnitItems.Add(item);
                }
            }
            ViewData["ListUnit"] = selectUnitItems;
            return PartialView("_Add", model);
        }

        public PartialViewResult PrepareAddOrEditProgram(int ScheduleDayID, DateTime? Date)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            if (Date == null)
            {
                throw new BusinessException("Ngày tháng không hợp lệ");
            }
            ViewData["Date"] = Date;
            DateTime startDate = Date.Value;
            ScheduleDayModel model = _context.ScheduleDay
                .Where(a => a.ScheduleDayID == ScheduleDayID)
                .Select(a => new ScheduleDayModel
                {
                    ScheduleDayID = a.ScheduleDayID,
                    ScheduleID = a.ScheduleID,
                    DayOfWeek = a.DayOfWeek,
                    ListProgram = _context.Program.Where(p => p.ScheduleDayID == ScheduleDayID && p.UnitID == user.UnitID
                    && DbFunctions.TruncateTime(p.ExecuteDate) == DbFunctions.TruncateTime(startDate))
                    .OrderBy(x => x.NumberOrder).ThenBy(x => x.ProgramID)
                    .Select(p => new ScheduleProgramModel
                    {
                        ScheduleID = a.ScheduleID,
                        ScheduleDayID = a.ScheduleDayID,
                        ProgramID = p.ProgramID,
                        Status = p.Status,
                        Title = p.Title,
                        ExcuteDate = p.ExecuteDate
                    }).ToList()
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
            model.PlayType = schedule.PlayType;
            TimeSpan TimeExecute = new TimeSpan(schedule.ScheduleHour.GetValueOrDefault(), schedule.ScheduleMinus.GetValueOrDefault(), 0);
            ViewData["ExStartDate"] = startDate.Date + TimeExecute;
            return PartialView("_AddPrograms", model);
        }

        public PartialViewResult PrepareConvertText(int ScheduleDayID, DateTime? Date)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            if (Date == null)
            {
                throw new BusinessException("Ngày tháng không hợp lệ");
            }
            ViewData["Date"] = Date;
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
            ViewData["Voices"] = GlobalCommon.Voices();
            return PartialView("_AddText", model);
        }

        [HttpPost]
        public PartialViewResult GetPrograms(int ScheduleDayID, DateTime? Date)
        {
            if (Date != null)
            {
                Date = Date.Value.Date;
                UserInfoBO user = SessionManager.GetUserInfoBO();
                List<ScheduleProgramModel> ListSchedulePrograms =
                    (from a in _context.Program
                     join b in _context.ScheduleDay on a.ScheduleDayID equals b.ScheduleDayID
                     where a.ScheduleDayID == ScheduleDayID && DbFunctions.TruncateTime(a.ExecuteDate) == DbFunctions.TruncateTime(Date) && a.UnitID == user.UnitID
                     orderby a.NumberOrder, a.ProgramID
                     select new ScheduleProgramModel
                     {
                         ScheduleID = b.ScheduleID,
                         ScheduleDayID = a.ScheduleDayID,
                         ProgramID = a.ProgramID,
                         FileURL = a.FileUrl,
                         ExcuteDate = a.ExecuteDate,
                         Title = a.Title,
                         FileName = a.FileName == null ? a.Title : a.FileName,
                         CreatedDate = a.CreatedDate,
                         UserName = a.CreatedUser,
                         ProgramType = a.ProgramType,
                         LoopNumber = a.LoopNumber,
                         Duration = a.Duration,
                         ForwardURL = a.ForwardUrl,
                         Status = a.Status
                     }).ToList();
                ViewData["ListSchedulePrograms"] = ListSchedulePrograms;
                ScheduleDay sDay = _context.ScheduleDay.Find(ScheduleDayID);
                if (sDay == null)
                {
                    throw new BusinessException("Không tồn tại chương trình phát đã chọn");
                }
                Schedule schedule = _context.Schedule.Find(sDay.ScheduleID);
                if (schedule == null)
                {
                    throw new BusinessException("Không tồn tại khung giờ phát");
                }
                TimeSpan TimeExecute = new TimeSpan(schedule.ScheduleHour.GetValueOrDefault(), schedule.ScheduleMinus.GetValueOrDefault(), 0);
                //DateTime exStartDate = Date.Value.Date.AddDays(sDay.DayOfWeek - 1).StartOfWeek(DayOfWeek.Monday);
                DateTime exStartDate = Date.Value.Date;
                exStartDate = exStartDate + TimeExecute;
                ViewData["ExStartDate"] = exStartDate;
                return PartialView("_ListPrograms");
            }
            else
            {
                throw new BusinessException("Ngày tháng không hợp lệ");
            }
        }

        public PartialViewResult ViewProgramChanels(int ScheduleDayID, DateTime? Date, int ToApprove = 0)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            Unit objUserUnit = _context.Unit.Find(user.UnitID);
            string sUnitID = "/" + objUserUnit.UnitID + "/";
            List<ScheduleProgramModel> ListSchedulePrograms =
                (from a in _context.Program
                 join b in _context.ScheduleDay on a.ScheduleDayID equals b.ScheduleDayID
                 join d in _context.Unit on a.UnitID equals d.UnitID
                 where a.ScheduleDayID == ScheduleDayID && DbFunctions.TruncateTime(a.ExecuteDate) == DbFunctions.TruncateTime(Date) && (user.IsSupperAdmin == GlobalConstant.IS_ACTIVE || d.UnitPath.Contains(sUnitID))
                 orderby d.UnitPath descending, a.NumberOrder, a.ProgramID
                 select new ScheduleProgramModel
                 {
                     ScheduleID = b.ScheduleID,
                     ScheduleDayID = a.ScheduleDayID,
                     ProgramID = a.ProgramID,
                     FileURL = a.FileUrl,
                     ExcuteDate = a.ExecuteDate,
                     Title = a.Title,
                     FileName = a.FileName,
                     UnitName = d.UnitName,
                     CreatedDate = a.CreatedDate,
                     UserName = a.CreatedUser,
                     ProgramType = a.ProgramType,
                     LoopNumber = a.LoopNumber,
                     Duration = a.Duration,
                     ForwardURL = a.ForwardUrl,
                     Status = a.Status
                 }).ToList();
            ViewData["ListSchedulePrograms"] = ListSchedulePrograms;
            ViewData["Date"] = Date;
            return PartialView("_ViewPrograms");

        }

        private static void ProcessUnitExcept(Entities _context, int scheduleId, ScheduleModel model)
        {
            List<ScheduleExcept> listExistExcept = new List<ScheduleExcept>();
            var communeIds = new List<int>();
            var exceptUnitDistrictIDs = new List<int>();
            if (model.ListExceptUnitID != null && model.ListExceptUnitID.Any())
            {
                foreach (var unitId in model.ListExceptUnitID)
                {
                    var unit = _context.Unit.Find(unitId);
                    if (unit.UnitLevel == GlobalConstant.UNIT_TYPE_DISTRICT)
                    {
                        exceptUnitDistrictIDs.Add(unitId);
                    }
                    else if (unit.UnitLevel == GlobalConstant.UNIT_TYPE_COMMUNE)
                    {
                        communeIds.Add(unitId);
                        if (unit.ParentID.HasValue)
                        {
                            if (!exceptUnitDistrictIDs.Contains(unit.ParentID.Value))
                            {
                                exceptUnitDistrictIDs.Add(unit.ParentID.Value);
                            }
                        }
                    }
                }
            }
            if (scheduleId > 0)
            {
                listExistExcept.AddRange(_context.ScheduleExcept.Where(x => x.ScheduleID == scheduleId).ToList());
                if (exceptUnitDistrictIDs.Any())
                {
                    var disIds = exceptUnitDistrictIDs.Select(x => (int?)x).ToList();
                    var communes = _context.Unit.Where(x => x.UnitLevel == GlobalConstant.UNIT_TYPE_COMMUNE
                     && disIds.Contains(x.ParentID)).ToList();
                    foreach (int unitId in exceptUnitDistrictIDs)
                    {
                        var disCommunes = communes.Where(x => x.ParentID == unitId).ToList();
                        var isAll = true;
                        foreach (var c in disCommunes)
                        {
                            if (communeIds.Contains(c.UnitID))
                            {
                                isAll = false;
                                break;
                            }
                        }
                        if (isAll)
                        {
                            communeIds.AddRange(disCommunes.Select(x => x.UnitID).ToList());
                        }
                        if (listExistExcept.Any(x => x.UnitID == unitId))
                        {
                            listExistExcept.RemoveAll(x => x.UnitID == unitId);
                            continue;
                        }
                        var entity = new ScheduleExcept
                        {
                            UnitID = unitId,
                            ScheduleID = scheduleId
                        };
                        _context.ScheduleExcept.Add(entity);
                    }
                }
                if (communeIds.Any())
                {
                    foreach (int unitId in communeIds)
                    {
                        if (listExistExcept.Any(x => x.UnitID == unitId))
                        {
                            listExistExcept.RemoveAll(x => x.UnitID == unitId);
                            continue;
                        }
                        var entity = new ScheduleExcept
                        {
                            UnitID = unitId,
                            ScheduleID = scheduleId
                        };
                        _context.ScheduleExcept.Add(entity);
                    }
                }
                if (listExistExcept.Any())
                {
                    _context.ScheduleExcept.RemoveRange(listExistExcept);
                }
            }
        }

        private static void CheckUnitScope(Entities context, List<int> scheduleIds, ScheduleModel model)
        {
            var unitIds = context.Unit.Where(x => x.Status == GlobalConstant.IS_ACTIVE
                && (x.UnitLevel == GlobalConstant.UNIT_TYPE_DISTRICT || x.UnitLevel == GlobalConstant.UNIT_TYPE_COMMUNE))
                .Select(x => x.UnitID).ToList();
            var expUnitIds = context.ScheduleExcept.Where(x => (model.ScheduleID <= 0 || x.ScheduleID != model.ScheduleID)
            && scheduleIds.Contains(x.ScheduleID)).Select(x => x.UnitID).ToList();
            var oldAppliedUnits = unitIds.Where(x => !expUnitIds.Contains(x)).ToList();
            var communeIds = new List<int>();
            var exceptUnitDistrictIDs = new List<int>();
            if (model.ListExceptUnitID != null && model.ListExceptUnitID.Any())
            {
                foreach (var unitId in model.ListExceptUnitID)
                {
                    var unit = context.Unit.FirstOrDefault(x => x.UnitID == unitId && x.Status == GlobalConstant.IS_ACTIVE);
                    if (unit.UnitLevel == GlobalConstant.UNIT_TYPE_DISTRICT)
                    {
                        exceptUnitDistrictIDs.Add(unitId);
                    }
                    else if (unit.UnitLevel == GlobalConstant.UNIT_TYPE_COMMUNE)
                    {
                        communeIds.Add(unitId);
                        if (unit.ParentID.HasValue)
                        {
                            if (!exceptUnitDistrictIDs.Contains(unit.ParentID.Value))
                            {
                                exceptUnitDistrictIDs.Add(unit.ParentID.Value);
                            }
                        }
                    }
                }
            }
            var purDisIds = new List<int>();
            if (exceptUnitDistrictIDs.Any())
            {
                purDisIds.AddRange(exceptUnitDistrictIDs);
                var disIds = exceptUnitDistrictIDs.Select(x => (int?)x).ToList();
                var communes = context.Unit.Where(x => x.Status == GlobalConstant.IS_ACTIVE && x.UnitLevel == GlobalConstant.UNIT_TYPE_COMMUNE
                 && disIds.Contains(x.ParentID)).ToList();
                foreach (int unitId in exceptUnitDistrictIDs)
                {
                    var disCommunes = communes.Where(x => x.ParentID == unitId).ToList();
                    var isAll = true;
                    foreach (var c in disCommunes)
                    {
                        if (communeIds.Contains(c.UnitID))
                        {
                            isAll = false;
                            break;
                        }
                    }
                    if (isAll)
                    {
                        communeIds.AddRange(disCommunes.Select(x => x.UnitID).ToList());
                    }
                }
            }
            var curAppliedUnits = unitIds.Where(x => !communeIds.Contains(x) && !purDisIds.Contains(x)).ToList();
            foreach (var uId in oldAppliedUnits)
            {
                if (curAppliedUnits.Contains(uId))
                {
                    var conflicUnit = context.Unit.Find(uId);
                    throw new BusinessException("Đã tồn tại lịch phát sóng trong khung giờ này của đơn vị " + conflicUnit.UnitName);
                }
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult AddOrEdit(ScheduleModel model)
        {
            string msg;
            if (ModelState.IsValid)
            {
                // Kiem tra don vi
                UserInfoBO user = SessionManager.GetUserInfoBO();
                var hasPer = user.IsSupperAdmin.GetValueOrDefault() == GlobalConstant.IS_ACTIVE
                || (user.IsAdmin.GetValueOrDefault() == GlobalConstant.IS_ACTIVE
                && (user.UnitLevel == GlobalConstant.UNIT_TYPE_PROVINCE || user.UnitLevel == GlobalConstant.UNIT_TYPE_DISTRICT));
                if (!hasPer)
                {
                    throw new BusinessException("Bạn không có quyền cấu hình khung thời gian phát");
                }
                else
                {
                    UpsertSchedule(_context, model);
                }
                return Json("Cấu hình khung thời gian thành công", JsonRequestBehavior.AllowGet);
            }
            else
            {
                throw new BusinessException("Dữ liệu không hợp lệ");
            }
        }

        public static Schedule UpsertSchedule(Entities context, ScheduleModel model)
        {
            if (model.Frequency.GetValueOrDefault() == GlobalConstant.SCHEDULE_WEEKLY &&
                (model.ListDay == null || !model.ListDay.Any()))
            {
                throw new BusinessException("Bạn chưa chọn ngày phát");
            }

            Schedule entity = null;
            List<ScheduleDay> listExistDay = new List<ScheduleDay>();
            if (model.ScheduleID > 0)
            {
                entity = context.Schedule.Find(model.ScheduleID);
                if (entity == null)
                {
                    throw new BusinessException("Không tồn tại khung giờ phát đã chọn");
                }

                listExistDay.AddRange(context.ScheduleDay.Where(x => x.ScheduleID == model.ScheduleID).ToList());
                model.TransferToModel(entity);
                var qCheck = context.Schedule.Where(x => x.Status == GlobalConstant.IS_ACTIVE &&
                                                          x.ScheduleID != model.ScheduleID
                                                          && x.PlayType == model.PlayType
                                                          && ((x.StartMinus <= entity.StartMinus &&
                                                               x.EndMinus >= entity.StartMinus) ||
                                                              (x.StartMinus <= entity.EndMinus &&
                                                               x.EndMinus >= entity.EndMinus)
                                                              || (x.StartMinus >= entity.StartMinus &&
                                                                  x.StartMinus <= entity.EndMinus) ||
                                                              (x.EndMinus >= entity.StartMinus &&
                                                               x.EndMinus <= entity.EndMinus)));
                if (entity.Frequency != GlobalConstant.SCHEDULE_DAILY)
                {
                    qCheck = qCheck.Where(x =>
                        context.ScheduleDay.Any(d =>
                            d.ScheduleID == x.ScheduleID && model.ListDay.Contains(d.DayOfWeek)));
                }

                var oldScheduleIds = qCheck.Select(x => x.ScheduleID).ToList();
                if (oldScheduleIds.Any())
                {
                    CheckUnitScope(context, oldScheduleIds, model);
                }
            }
            else
            {
                entity = new Schedule();
                model.TransferToModel(entity);
                var qCheck = context.Schedule.Where(x => x.Status == GlobalConstant.IS_ACTIVE &&
                                                          x.PlayType == model.PlayType
                                                          && ((x.StartMinus <= entity.StartMinus &&
                                                               x.EndMinus >= entity.StartMinus) ||
                                                              (x.StartMinus <= entity.EndMinus &&
                                                               x.EndMinus >= entity.EndMinus)
                                                              || (x.StartMinus >= entity.StartMinus &&
                                                                  x.StartMinus <= entity.EndMinus) ||
                                                              (x.EndMinus >= entity.StartMinus &&
                                                               x.EndMinus <= entity.EndMinus)));
                if (entity.Frequency != GlobalConstant.SCHEDULE_DAILY)
                {
                    qCheck = qCheck.Where(x =>
                        context.ScheduleDay.Any(d =>
                            d.ScheduleID == x.ScheduleID && model.ListDay.Contains(d.DayOfWeek)));
                }

                var oldScheduleIds = qCheck.Select(x => x.ScheduleID).ToList();
                if (oldScheduleIds.Any())
                {
                    CheckUnitScope(context, oldScheduleIds, model);
                }

                entity.Status = GlobalConstant.IS_ACTIVE;
                entity.CreateDate = DateTime.Now;
                context.Schedule.Add(entity);
            }

            context.SaveChanges();
            //Them thoi gian mac dinh tu thu 2 den chu nhat
            List<ScheduleDay> listScheduleDays = new List<ScheduleDay>();
            if (model.Frequency == GlobalConstant.SCHEDULE_DAILY)
            {
                for (int i = 1; i <= GlobalConstant.MAX_DAY_OF_WEEK; i++)
                {
                    if (listExistDay.Any(x => x.DayOfWeek == i))
                    {
                        continue;
                    }

                    ScheduleDay objScheduleDay = new ScheduleDay
                    {
                        DayOfWeek = i,
                        ScheduleID = entity.ScheduleID
                    };
                    listScheduleDays.Add(objScheduleDay);
                }
            }
            else
            {
                foreach (int i in model.ListDay)
                {
                    if (i <= 0 || i > 7)
                    {
                        throw new BusinessException("Ngày phát không hợp lệ");
                    }

                    if (listExistDay.Any(x => x.DayOfWeek == i))
                    {
                        listExistDay.RemoveAll(x => x.DayOfWeek == i);
                        continue;
                    }

                    ScheduleDay objScheduleDay = new ScheduleDay
                    {
                        DayOfWeek = i,
                        ScheduleID = entity.ScheduleID
                    };
                    listScheduleDays.Add(objScheduleDay);
                }

                if (listExistDay.Any())
                {
                    List<int> listScheduleId = listExistDay.Select(x => x.ScheduleDayID).ToList();
                    Program program = context.Program.FirstOrDefault(x => listScheduleId.Contains(x.ScheduleDayID));
                    if (program != null)
                    {
                        int day = listExistDay.Where(x => x.ScheduleDayID == program.ScheduleDayID)
                            .Select(x => x.DayOfWeek).FirstOrDefault();
                        throw new BusinessException("Đã tồn tại chương trình cho thứ " +
                                                    GlobalCommon.GetNameOfDay(day) + " ngày " +
                                                    program.ExecuteDate.Value.ToString("dd/MM/yyyy"));
                    }
                    else
                    {
                        context.ScheduleDay.RemoveRange(listExistDay);
                    }
                }
            }

            context.ScheduleDay.AddRange(listScheduleDays);
            ProcessUnitExcept(context, entity.ScheduleID, model);
            context.SaveChanges();
            ScheduleCaching.LoadCaching();
            var units = context.Unit.ToList();
            foreach (var u in units)
            {
                ScheduleDayCaching.Clear(entity.ScheduleID, DateTime.Now, u.UnitID);
            }

            return entity;
        }

        [HttpPost]
        public JsonResult DeleteScheduleDay(int ProgramID)
        {

            if (ModelState.IsValid)
            {
                // Kiem tra don vi
                UserInfoBO user = SessionManager.GetUserInfoBO();
                Program entity = _context.Program.Find(ProgramID);
                if (entity == null || user.UnitID != entity.UnitID || entity.ExecuteDate == null)
                {
                    throw new BusinessException("Dữ liệu không hợp lệ");
                }
                var objScheduleDay = _context.ScheduleDay.Find(entity.ScheduleDayID);
                var objSchedule = _context.Schedule.Find(objScheduleDay.ScheduleID);
                DateTime currentDt = DateTime.Now;
                long hourOfDay = currentDt.Hour;
                long minuteOfDay = currentDt.Minute;
                long minutes = 60 * hourOfDay + minuteOfDay;
                if (currentDt.Date > entity.ExecuteDate.Value.Date
                    || (currentDt.Date == entity.ExecuteDate.Value.Date && minutes > objSchedule.StartMinus))
                {
                    throw new BusinessException("Bạn không được phép xóa các chương trình phát trong quá khứ");
                }
                List<Program> listProgram = _context.Program.Where(x => x.ScheduleDayID == entity.ScheduleDayID
                && x.ExecuteDate == entity.ExecuteDate && x.UnitID == user.UnitID).ToList();
                DateTime FirstDayOfWeek = DateTime.Now.StartOfWeek(DayOfWeek.Monday);
                TimeSpan TimeExecute = new TimeSpan(objSchedule.ScheduleHour.Value, objSchedule.ScheduleMinus.Value, 0);
                DateTime DateExecute = FirstDayOfWeek.AddDays(objScheduleDay.DayOfWeek - 1).Date + TimeExecute;
                foreach (Program objProgram in listProgram)
                {
                    _context.Program.Remove(objProgram);
                }
                _context.SaveChanges();
                return Json("Xóa chương trình thành công", JsonRequestBehavior.AllowGet);
            }
            else
            {
                throw new BusinessException("Dữ liệu không hợp lệ");
            }
        }

        [HttpPost]
        public JsonResult DeleteProgram(int ProgramID)
        {

            if (ModelState.IsValid)
            {
                // Kiem tra don vi
                UserInfoBO user = SessionManager.GetUserInfoBO();
                Program objProgram = _context.Program.Find(ProgramID);
                if (objProgram != null)
                {
                    if (user.UnitID != objProgram.UnitID || objProgram.ExecuteDate == null)
                    {
                        throw new BusinessException("Dữ liệu không hợp lệ");
                    }
                    var objScheduleDay = _context.ScheduleDay.Find(objProgram.ScheduleDayID);
                    var objSchedule = _context.Schedule.Find(objScheduleDay.ScheduleID);
                    DateTime currentDt = DateTime.Now;
                    long hourOfDay = currentDt.Hour;
                    long minuteOfDay = currentDt.Minute;
                    long minutes = 60 * hourOfDay + minuteOfDay;
                    if (currentDt.Date > objProgram.ExecuteDate.Value.Date
                        || (currentDt.Date == objProgram.ExecuteDate.Value.Date && minutes > objSchedule.StartMinus))
                    {
                        throw new BusinessException("Bạn không được phép xóa các chương trình phát trong quá khứ");
                    }
                    if (user.UnitID == GlobalConstant.UNIT_TYPE_PROVINCE)
                    {
                        _context.Program.Remove(objProgram);
                    }
                    else
                    {
                        if (user.UnitID != objProgram.UnitID)
                        {
                            throw new BusinessException("Dữ liệu không hợp lệ");
                        }
                        else
                        {
                            _context.Program.Remove(objProgram);
                        }
                    }
                }
                else
                {
                    throw new BusinessException("Không tồn tại chương trình hoặc chương trình đã bị xóa");
                };
                var listProgram = _context.Program.Where(x => x.UnitID == user.UnitID
                    && x.ScheduleDayID == objProgram.ScheduleDayID && x.ProgramID != objProgram.ProgramID
                    && DbFunctions.TruncateTime(x.ExecuteDate) == DbFunctions.TruncateTime(objProgram.ExecuteDate))
                    .OrderBy(x => x.NumberOrder).ThenBy(x => x.ProgramID).ToList();
                var idx = 1;
                foreach (var item in listProgram)
                {
                    item.NumberOrder = idx++;
                }
                _context.SaveChanges();
                return Json("Xóa chương trình thành công", JsonRequestBehavior.AllowGet);
            }
            else
            {
                throw new BusinessException("Dữ liệu không hợp lệ");
            }
        }

        [HttpPost]
        public JsonResult ApproveScheduleDay(int id, int status)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            List<Program> programs = _context.Program.Where(x => x.ScheduleDayID == id && x.UnitID == user.UnitID).ToList();
            foreach (Program program in programs)
            {
                program.Status = status;
            }
            _context.SaveChanges();
            if (status == 0)
            {
                return Json("Hủy phê duyệt chương trình phát thành công", JsonRequestBehavior.AllowGet);
            }
            return Json("Phê duyệt chương trình phát thành công", JsonRequestBehavior.AllowGet);

        }

        [HttpPost]
        public JsonResult DeleteSchedule(int ScheduleID)
        {
            // Kiem tra don vi
            UserInfoBO user = SessionManager.GetUserInfoBO();
            if (user.IsSupperAdmin.GetValueOrDefault() == GlobalConstant.IS_ACTIVE
                || (user.IsAdmin.GetValueOrDefault() == GlobalConstant.IS_ACTIVE
                && (user.UnitLevel == GlobalConstant.UNIT_TYPE_PROVINCE || user.UnitLevel == GlobalConstant.UNIT_TYPE_DISTRICT)))
            {
                Schedule objDelete = _context.Schedule.Find(ScheduleID);
                objDelete.Status = GlobalConstant.IS_NOT_ACTIVE;
                _context.SaveChanges();
                ScheduleCaching.LoadCaching();
            }
            else
            {
                throw new BusinessException("Bạn không có quyền xóa khung thời gian");
            }

            _context.SaveChanges();
            return Json("Xóa chương trình thành công", JsonRequestBehavior.AllowGet);
        }

        public static void SplitFiles(Entities context, Schedule objSchedule, List<Program> listProgram)
        {
            if (listProgram.Any())
            {
                foreach (var p in listProgram)
                {
                    p.Status = GlobalConstant.IS_APPROVED;
                    if (p.ProgramType != GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL && !string.IsNullOrWhiteSpace(p.FileUrl)
                        && !string.IsNullOrWhiteSpace(p.FileName))
                    {
                        var listPath = new List<string>();
                        var filePath = p.FileUrl + "/" + p.FileName;
                        if (p.ProgramType == GlobalConstant.PLAYING_SOURCE_TYPE_DOC)
                        {
                            if (p.PlayingSourceID.HasValue)
                            {
                                var image = context.PlayingSource.Find(p.PlayingSourceID);
                                filePath = CombineVideos(p, image.SplitedFolder);
                            }
                            else
                            {
                                filePath = SplitImage(p);
                            }
                            listPath.Add(filePath);
                        }
                        else
                        {
                            listPath.Add(filePath);
                            for (var i = 0; i < p.LoopNumber.GetValueOrDefault() - 1; i++)
                            {
                                listPath.Add(filePath);
                            }
                        }
                        var split = ScheduleUlti.SplitFiles(listPath, objSchedule.PlayType.GetValueOrDefault());
                        p.SplitedFolder = split.TempFolder;
                    }
                }
                var unit = context.Unit.Find(listProgram[0].UnitID);
                var childUnits = context.Unit.Where(x => x.UnitPath.Contains(unit.UnitPath)).ToList();
                foreach (var cu in childUnits)
                {
                    ScheduleDayCaching.Clear(objSchedule.ScheduleID, listProgram[0].ExecuteDate.GetValueOrDefault(), cu.UnitID);
                }
                context.SaveChanges();
            }
        }

        private static string SplitImage(Program program)
        {
            var videoFile = ScheduleUlti.ImageToMp4(program.FileUrl + "/" + program.FileName);
            return CombineVideos(program, videoFile);
        }
        private static string CombineVideos(Program program, string videoFile)
        {
            var loopCount = program.LoopNumber.GetValueOrDefault();
            var loopTime = (int)((program.Duration * (loopCount == 0 ? 1 : loopCount)).GetValueOrDefault() / GlobalConstant.VIDEO_IMAGE_SECONDS);
            var videoPaths = new List<string>();
            for (int i = 0; i < loopTime; i++)
            {
                videoPaths.Add(videoFile);
            }
            return ScheduleUlti.CombineVideos(videoPaths);
        }



        [HttpPost]
        public JsonResult PublishSchedule(ScheduleDayModel model)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            var objScheduleDay = _context.ScheduleDay.Find(model.ScheduleDayID);
            var objSchedule = _context.Schedule.Find(objScheduleDay.ScheduleID);
            DateTime currentDt = DateTime.Now;
            long minutes = GlobalCommon.Getminutes(currentDt);
            if (currentDt.Date > model.Date.GetValueOrDefault().Date
                || (currentDt.Date == model.Date.GetValueOrDefault().Date && minutes > objSchedule.StartMinus))
            {
                throw new BusinessException("Bạn không được phép lên lịch các chương trình phát trong quá khứ hoặc đang phát");
            }
            List<Program> listProgram = _context.Program
                .Where(a => a.ScheduleDayID == model.ScheduleDayID && DbFunctions.TruncateTime(a.ExecuteDate) == DbFunctions.TruncateTime(model.Date)
                && a.UnitID == user.UnitID).ToList();
            SplitFiles(_context, objSchedule, listProgram);
            return Json("Lên lịch phát thành công", JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult OnlyPublishSchedule(int ProgramID)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            Program program = _context.Program.Where(x => x.UnitID == user.UnitID && x.ProgramID == ProgramID).FirstOrDefault();
            if (program == null || user.UnitID != program.UnitID || program.ExecuteDate == null)
            {
                throw new BusinessException("Dữ liệu không hợp lệ");
            }
            var objScheduleDay = _context.ScheduleDay.Find(program.ScheduleDayID);
            var objSchedule = _context.Schedule.Find(objScheduleDay.ScheduleID);
            DateTime currentDt = DateTime.Now;
            long hourOfDay = currentDt.Hour;
            long minuteOfDay = currentDt.Minute;
            long minutes = 60 * hourOfDay + minuteOfDay;
            if (currentDt.Date > program.ExecuteDate.Value.Date
                || (currentDt.Date == program.ExecuteDate.Value.Date && minutes > objSchedule.StartMinus))
            {
                throw new BusinessException("Bạn không được phép lên lịch các chương trình phát trong quá khứ hoặc đang phát");
            }
            var listProgram = _context.Program
                .Where(a => a.ScheduleDayID == program.ScheduleDayID && a.ExecuteDate == program.ExecuteDate).ToList();
            SplitFiles(_context, objSchedule, listProgram);
            return Json("Lên lịch phát thành công", JsonRequestBehavior.AllowGet);
        }

        public JsonResult ChangOrder(List<int> programIds)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            var programs = _context.Program.Where(x => x.UnitID == user.UnitID && programIds.Contains(x.ProgramID)).ToList();
            if (!programs.Any() || programIds.Count != programs.Count)
            {
                throw new BusinessException("Dữ liệu không hợp lệ");
            }
            int idx = 1;
            foreach (var programId in programIds)
            {
                var p = programs.FirstOrDefault(x => x.ProgramID == programId);
                if (p != null)
                {
                    p.NumberOrder = idx++;
                }
            }
            _context.SaveChanges();
            return Json("Thay đổi vị trí thành công", JsonRequestBehavior.AllowGet);
        }

        private Program InsertProgram(ScheduleDay objScheduleDay, DateTime DateExecute, string title = null, string fileName = null, string filePath = null)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            string fileType = GlobalConstant.PLAYING_SOURCE_TYPE_AUDIO;
            if (!string.IsNullOrWhiteSpace(fileName))
            {
                string mimeType = MimeMapping.GetMimeMapping(fileName);
                fileType = mimeType.StartsWith("video") ? GlobalConstant.PLAYING_SOURCE_TYPE_VIDEO
                    : mimeType.StartsWith("audio") ? GlobalConstant.PLAYING_SOURCE_TYPE_AUDIO : GlobalConstant.PLAYING_SOURCE_TYPE_DOC;
            }
            var schedule = _context.Schedule.Find(objScheduleDay.ScheduleID);
            if (schedule.PlayType == GlobalConstant.PLAY_TYPE_AUDIO && fileType != GlobalConstant.PLAYING_SOURCE_TYPE_AUDIO)
            {
                throw new BusinessException("Nguồn phát phải là âm thanh");
            }
            if (schedule.PlayType == GlobalConstant.PLAY_TYPE_MEDIA && fileType != GlobalConstant.PLAYING_SOURCE_TYPE_VIDEO
                && fileType != GlobalConstant.PLAYING_SOURCE_TYPE_DOC)
            {
                throw new BusinessException("Nguồn phát phải là bảng tin (video, hình ảnh)");
            }
            Program Entity = new Program
            {
                ScheduleDayID = objScheduleDay.ScheduleDayID,
                FileUrl = filePath,
                Status = 0,
                UnitID = user.UnitID.Value,
                FileName = fileName,
                Title = !string.IsNullOrEmpty(fileName) ? fileName : title,
                ProgramType = fileType,
                Duration = ScheduleUlti.GetDuration(filePath + "/" + fileName),
                ExecuteDate = DateExecute,
                CreatedUser = user.UserName,
                CreatedDate = DateTime.Now
            };
            // Order
            int max = _context.Program.Where(x => x.ScheduleDayID == objScheduleDay.ScheduleDayID).Count();
            Entity.NumberOrder = max + 1;
            _context.Program.Add(Entity);
            return Entity;
        }

        private void ProcessFile(int playType, ScheduleDay objScheduleDay, DateTime DateExecute, string Title)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            string FilePath = "";
            string FileName = "";
            var fileTypes = (playType == GlobalConstant.PLAY_TYPE_AUDIO ? GlobalConstant.AUDIO_FILE_TYPES : GlobalConstant.MEDIA_FILE_TYPES).Split(',');
            foreach (string objfile in Request.Files)
            {
                var fileContent = Request.Files[objfile];
                if (fileContent != null && fileContent.ContentLength > 0)
                {
                    // and optionally write the file to disk
                    FileName = Path.GetFileName(fileContent.FileName);
                    var ext = Path.GetExtension(fileContent.FileName).ToLower().Substring(1);
                    if (!fileTypes.Contains(ext))
                    {
                        throw new BusinessException(string.Format("File không hỗ trợ, chỉ hỗ trợ các định dạng sau {0}", string.Join(", ", fileTypes)));
                    }
                    FilePath = GlobalConstant.MEDIA_FOLDER + user.UnitID.ToString() + "/"
                        + objScheduleDay.ScheduleID.ToString() + "/" + Guid.NewGuid().ToString();
                    //Check whether Directory (Folder) exists.
                    if (!Directory.Exists(FilePath))
                    {
                        //If Directory (Folder) does not exists. Create it.
                        Directory.CreateDirectory(FilePath);
                    }
                    fileContent.SaveAs(FilePath + "/" + FileName);
                }
                InsertProgram(objScheduleDay, DateExecute, Title, FileName, FilePath);
            }
            _context.SaveChanges();
        }

        public Program ProcessConvertText(ScheduleDay objScheduleDay, DateTime DateExecute, string Text, string Voice, double Rate, string Title)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            Program Entity = InsertProgram(objScheduleDay, DateExecute, Title);
            _context.SaveChanges();
            var isSuccess = VbeeController.ConvertTextAsync(Text, Voice, Rate, Entity.ProgramID, "pro");
            if (!isSuccess)
            {
                throw new BusinessException("Chuyển đổi Text sang Audio thất bại, vui lòng kiểm tra lại");
            }
            return Entity;
        }

        public JsonResult CheckConvertText(int ProgramID)
        {
            var program = _context.Program.Find(ProgramID);
            if (program == null)
            {
                throw new BusinessException("Dữ liệu không hợp lệ");
            }
            var res = string.IsNullOrWhiteSpace(program.FileName) ? 0 : GlobalConstant.IS_ACTIVE;
            return Json(res, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public ActionResult AddToPlaylist(int ScheduleDayID, DateTime Date, string Title, string Text = null, string Voice = null, double Rate = 0)
        {
            //Convert datetime from ScheduleDay and schedule (hour and minus)
            DateTime FirstDayOfWeek = Date.StartOfWeek(DayOfWeek.Monday);
            ScheduleDay objScheduleDay = _context.ScheduleDay.Find(ScheduleDayID);
            Schedule objSchedule = _context.Schedule.Find(objScheduleDay.ScheduleID);
            TimeSpan TimeExecute = new TimeSpan(objSchedule.ScheduleHour.Value, objSchedule.ScheduleMinus.Value, 0);
            DateTime DateExecute = FirstDayOfWeek.AddDays(objScheduleDay.DayOfWeek - 1).Date + TimeExecute;
            if (Request.Files != null && (Text == null || Voice == null))
            {
                ProcessFile(objSchedule.PlayType.GetValueOrDefault(), objScheduleDay, DateExecute, Title);
                return Json("Thêm vào danh sách phát thành công", JsonRequestBehavior.AllowGet);
            }
            else if (Text != null && Voice != null)
            {
                var program = ProcessConvertText(objScheduleDay, DateExecute, Text, Voice, Rate, Title);
                return Json(program.ProgramID, JsonRequestBehavior.AllowGet);
            }
            else
            {
                throw new BusinessException("Dữ liệu không hợp lệ");
            }
        }

        public List<ScheduleModel> GetAllSchedule(int playType)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            List<ScheduleModel> AllSchedule = new List<ScheduleModel>();
            AllSchedule = _context.Schedule
                .Where(a => a.Status == GlobalConstant.IS_ACTIVE && a.PlayType == playType
                && (user.IsSupperAdmin == GlobalConstant.IS_ACTIVE || a.IsHidden == null || a.IsHidden == 0)
                && (user.IsSupperAdmin == GlobalConstant.IS_ACTIVE || !_context.ScheduleExcept.Any(u => u.ScheduleID == a.ScheduleID && u.UnitID == user.UnitID)))
                .OrderBy(x => x.StartMinus)
                .Select(a => new ScheduleModel
                {
                    ScheduleID = a.ScheduleID,
                    ScheduleHour = a.ScheduleHour,
                    ScheduleName = a.ScheduleName,
                    ScheduleMinus = a.ScheduleMinus,
                    OffHour = a.OffHour,
                    OffMinus = a.OffMinus,
                    Status = a.Status,
                    CreateDate = a.CreateDate,
                    IsHidden = a.IsHidden == GlobalConstant.IS_ACTIVE
                }).ToList();
            return AllSchedule;
        }

        public List<ScheduleDayModel> GetAllProgramInSchedule(DateTime? FromDate, int? ScheduleID = null)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            if (FromDate == null)
            {
                FromDate = DateTime.Now;
            }
            FromDate = FromDate.Value.Date.StartOfWeek(DayOfWeek.Monday);
            DateTime EndDate = FromDate.Value.AddDays(7);
            List<ScheduleDayModel> result = (from a in _context.ScheduleDay
                                             join b in _context.Schedule on a.ScheduleID equals b.ScheduleID
                                             where b.Status == GlobalConstant.IS_ACTIVE && (ScheduleID == null || a.ScheduleID == ScheduleID)
                                             orderby a.DayOfWeek
                                             select new ScheduleDayModel
                                             {
                                                 DayOfWeek = a.DayOfWeek,
                                                 ScheduleID = a.ScheduleID,
                                                 ScheduleDayID = a.ScheduleDayID,
                                                 PlayType = b.PlayType,
                                                 ListProgram = _context.Program.Where(p => p.ScheduleDayID == a.ScheduleDayID && p.UnitID == user.UnitID && p.ExecuteDate >= FromDate && p.ExecuteDate < EndDate)
                                                 .OrderBy(x => x.NumberOrder).ThenBy(x => x.ProgramID).Select(p => new ScheduleProgramModel
                                                 {
                                                     ScheduleID = b.ScheduleID,
                                                     ScheduleDayID = a.ScheduleDayID,
                                                     ProgramID = p.ProgramID,
                                                     Status = p.Status,
                                                     ExcuteDate = p.ExecuteDate,
                                                     FileURL = p.FileUrl,
                                                     ForwardURL = p.ForwardUrl
                                                 }).ToList()
                                             }).ToList();
            var listGroupProgram = (from a in _context.ScheduleDay
                                    join b in _context.Schedule on a.ScheduleID equals b.ScheduleID
                                    join c in _context.Program on a.ScheduleDayID equals c.ScheduleDayID
                                    join d in _context.Unit on c.UnitID equals d.UnitID
                                    where b.Status == GlobalConstant.IS_ACTIVE && (ScheduleID == null || a.ScheduleID == ScheduleID)
                                    && c.ExecuteDate >= FromDate && c.ExecuteDate < EndDate
                                    group c by new { c.ScheduleDayID, d.UnitLevel } into g
                                    select new
                                    {
                                        g.Key.UnitLevel,
                                        g.Key.ScheduleDayID,
                                        CountProgram = g.Count(),
                                        Duration = g.Sum(x => x.Duration * (x.LoopNumber == null || x.LoopNumber == 0 ? 1 : x.LoopNumber))
                                    }).ToList();

            foreach (var sd in result)
            {
                var unitPrograms = listGroupProgram.Where(x => x.ScheduleDayID == sd.ScheduleDayID).ToList();
                if (unitPrograms != null && unitPrograms.Any())
                {
                    if (unitPrograms.Where(x => x.UnitLevel == GlobalConstant.UNIT_TYPE_VILLAGE).Sum(x => x.CountProgram) > 0)
                    {
                        sd.HasVilProgram = true;
                        var duration = unitPrograms.Where(x => x.UnitLevel == GlobalConstant.UNIT_TYPE_VILLAGE).Sum(x => x.Duration);
                        sd.VilDuration = GlobalCommon.SecondsToString(duration.GetValueOrDefault());
                    }
                    if (unitPrograms.Where(x => x.UnitLevel == GlobalConstant.UNIT_TYPE_COMMUNE).Sum(x => x.CountProgram) > 0)
                    {
                        sd.HasComProgram = true;
                        var duration = unitPrograms.Where(x => x.UnitLevel == GlobalConstant.UNIT_TYPE_COMMUNE).Sum(x => x.Duration);
                        sd.ComDuration = GlobalCommon.SecondsToString(duration.GetValueOrDefault());
                    }
                    if (unitPrograms.Where(x => x.UnitLevel == GlobalConstant.UNIT_TYPE_DISTRICT).Sum(x => x.CountProgram) > 0)
                    {
                        sd.HasDisProgram = true;
                        var duration = unitPrograms.Where(x => x.UnitLevel == GlobalConstant.UNIT_TYPE_DISTRICT).Sum(x => x.Duration);
                        sd.DisDuration = GlobalCommon.SecondsToString(duration.GetValueOrDefault());
                    }
                    if (unitPrograms.Where(x => x.UnitLevel == GlobalConstant.UNIT_TYPE_PROVINCE).Sum(x => x.CountProgram) > 0)
                    {
                        sd.HasPrvProgram = true;
                        var duration = unitPrograms.Where(x => x.UnitLevel == GlobalConstant.UNIT_TYPE_PROVINCE).Sum(x => x.Duration);
                        sd.PrvDuration = GlobalCommon.SecondsToString(duration.GetValueOrDefault());
                    }
                }
            }
            return result;
        }

        public FileResult Download(int ProgramID, int play = 0)
        {
            Program att = this._context.Program.Find(ProgramID);
            if (att == null)
            {
                throw new BusinessException("Dữ liệu không hợp lệ");
            }
            var filePath = att.FileUrl + "/" + att.FileName;
            byte[] fileData = System.IO.File.ReadAllBytes(filePath);
            if (play == GlobalConstant.IS_ACTIVE)
            {
                string mimeType = MimeMapping.GetMimeMapping(filePath);
                return File(fileData, mimeType, att.FileName);
            }
            return File(fileData, System.Net.Mime.MediaTypeNames.Application.Octet, att.FileName);
        }

        [SkipActionLogFilter]
        [AllowAnonymous]
        public FileResult LiveAudio(int unitID, long bitrate = 128)
        {
            if (bitrate == 0)
            {
                bitrate = GlobalConstant.DEFAULT_BIT_RATE;
            }
            StringBuilder str = GetStreamScheduler(unitID, bitrate, GlobalConstant.PLAY_TYPE_AUDIO);
            string content = str.ToString();
            byte[] arr = Encoding.UTF8.GetBytes(content);

            var cd = new System.Net.Mime.ContentDisposition
            {
                FileName = "playlist.m3u8",
                Inline = false,
            };

            Response.AppendHeader("Content-Disposition", cd.ToString());
            return File(arr, "m3u8");
        }

        [SkipActionLogFilter]
        [AllowAnonymous]
        public FileResult LiveMedia(int unitID)
        {
            StringBuilder str = GetStreamScheduler(unitID, 0, GlobalConstant.PLAY_TYPE_MEDIA);
            string content = str.ToString();
            byte[] arr = Encoding.UTF8.GetBytes(content);

            var cd = new System.Net.Mime.ContentDisposition
            {
                FileName = "playlist.m3u8",
                Inline = false,
            };

            Response.AppendHeader("Content-Disposition", cd.ToString());
            return File(arr, "m3u8");
        }

        public static StringBuilder GetStreamScheduler(int unitID, long bitrate, int playType)
        {
            //Build m3u8 file
            StringBuilder str = new StringBuilder();
            var chunkDuration = playType == GlobalConstant.PLAY_TYPE_AUDIO ? GlobalConstant.CHUNK_DURATION : GlobalConstant.CHUNK_DURATION_VIDEO;
            str.AppendLine("#EXTM3U");
            str.AppendLine("#EXT-X-VERSION:3");
            str.AppendLine("#EXT-X-TARGETDURATION:" + (chunkDuration + 1));
            str.AppendLine("#EXT-X-MEDIA-SEQUENCE:0");
            str.AppendLine("#EXT-X-ALLOW-CACHE:YES");

            var schedule = ScheduleCaching.GetListScheduleNow(unitID, playType, 1).FirstOrDefault();
            if (schedule == null)
            {
                str.AppendLine("#EXT-X-ENDLIST");
                return str;
            }

            var nowProgram = ScheduleDayCaching.GetNowProgram(schedule, unitID);

            if (nowProgram == null || nowProgram.ProgramType == GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL)
            {
                str.AppendLine("#EXT-X-ENDLIST");
                return str;
            }
            var playedTime = nowProgram.TotalDuration - nowProgram.RemainTime - GlobalCommon.GetPreTime(playType);

            int start = 0;
            string folderPath = nowProgram.Url;
            var chunkPrefix = playType == GlobalConstant.PLAY_TYPE_AUDIO ? GlobalConstant.CHUNK_PREFIX : GlobalConstant.CHUNK_PREFIX_VIDEO;
            var chunkSubfix = playType == GlobalConstant.PLAY_TYPE_AUDIO ? GlobalConstant.CHUNK_SUFFIX : ".ts";
            string prefix = GlobalConstant.MEDIA_SERVER + "/" + folderPath + "/" + chunkPrefix;
            var lstDuration = ScheduleUlti.ReadPlayListFile(folderPath);
            string filePathPrefix = GlobalConstant.MEDIA_FOLDER + folderPath + "/" + chunkPrefix;
            string currentFilePath = filePathPrefix + start + chunkSubfix;
            var hasFile = false;
            while (System.IO.File.Exists(currentFilePath))
            {
                if (playedTime > 0)
                {
                    double.TryParse(lstDuration[start].Split(':')[1].TrimEnd(',').Replace(',', '.'),
                        NumberStyles.Any, CultureInfo.InvariantCulture, out double duration);
                    playedTime -= duration;
                }
                else
                {
                    str.AppendLine(lstDuration[start]);
                    str.AppendLine(prefix + start + chunkSubfix);
                    hasFile = true;
                }
                start++;
                currentFilePath = filePathPrefix + start + chunkSubfix;
            }
            if (hasFile)
            {
                str.AppendLine("#EXT-X-ENDLIST");
            }
            return str;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _context.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}