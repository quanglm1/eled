using DocumentFormat.OpenXml.EMMA;
using eStream.Common.CommonClass;
using eStream.Common.CommonObject;
using eStream.Dto;
using Model;
using NLog;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Http;

namespace eStream.Controllers
{
    [ApiAuthorizeFilter]
    public class mbfController : ApiController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private const int CONNECTED = 1;
        private const int NOT_CONNECTED = 2;

        private int GetUnitId(Entities context, string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return 0;
            }
            code = code.Trim().ToLower();
            var unit = context.Unit.Where(x => x.Status == GlobalConstant.IS_ACTIVE && x.UnitCode.ToLower().Equals(code)).FirstOrDefault();
            if (unit == null)
            {
                return -1;
            }
            return unit.UnitID;
        }

        [HttpGet]
        public MbfUnitDto[] units(int parent_id = 0, int level_type = 0, string name = null, string code = null)
        {
            using (var context = new Entities())
            {
                var query = context.Unit.Where(x => x.Status == GlobalConstant.IS_ACTIVE);
                if (parent_id > 0)
                {
                    query = query.Where(x => x.ParentID == parent_id);
                }
                if (level_type > 0)
                {
                    query = query.Where(x => x.UnitLevel == level_type);
                }
                if (!string.IsNullOrWhiteSpace(name))
                {
                    name = name.Trim().ToLower();
                    query = query.Where(x => x.UnitName.ToLower().Contains(name));
                }
                if (!string.IsNullOrWhiteSpace(code))
                {
                    code = name.Trim().ToLower();
                    query = query.Where(x => x.UnitName.ToLower().Contains(code));
                }
                return query.Select(x => new MbfUnitDto
                {
                    id = x.UnitID,
                    level_type = x.UnitLevel,
                    code = x.UnitCode,
                    name = x.UnitName,
                    parent_id = x.ParentID,
                    phone_number = x.PhoneNumber,
                    email = x.Email,
                    path = x.UnitPath
                }).ToArray();
            }
        }

        [HttpGet]
        public MbfDeviceDto devices(int unit_id = 0, string unit_code = null, int? device_type = null, string code = null, string name = null, int page = 1, int size = 10)
        {
            using (var context = new Entities())
            {
                var query = context.Device.Where(x => x.Status != GlobalConstant.IS_NOT_ACTIVE);
                if (unit_id > 0)
                {
                    string sUnitID = "/" + unit_id + "/";
                    query = query.Where(o => context.Unit.Any(u => u.Status != GlobalConstant.IS_NOT_ACTIVE
                            && u.UnitID == o.UnitID && u.UnitPath.Contains(sUnitID)));
                }
                if (!string.IsNullOrWhiteSpace(unit_code))
                {
                    var unitId = GetUnitId(context, unit_code);
                    string sUnitID = "/" + unitId + "/";
                    query = query.Where(o => context.Unit.Any(u => u.Status != GlobalConstant.IS_NOT_ACTIVE
                            && u.UnitID == o.UnitID && u.UnitPath.Contains(sUnitID)));
                }
                if (!string.IsNullOrWhiteSpace(code))
                {
                    code = code.Trim().ToLower();
                    query = query.Where(x => x.DeviceCode.ToLower().Contains(code));
                }
                if (!string.IsNullOrWhiteSpace(name))
                {
                    name = name.Trim().ToLower();
                    query = query.Where(x => x.DeviceName.ToLower().Contains(name));
                }
                if (device_type.HasValue && device_type >= 0)
                {
                    if (device_type == 0)
                    {
                        query = query.Where(x => x.DeviceType == 0 || x.DeviceType == null);
                    }
                    else
                    {
                        query = query.Where(x => x.DeviceType == device_type);
                    }
                }
                var total = query.Count();
                var devices = query.OrderBy(x => x.DeviceCode).Skip((page - 1) * size).Take(size).Select(x => new MbfDevice
                {
                    id = x.DeviceID,
                    code = x.DeviceCode,
                    name = x.DeviceName,
                    device_type = x.DeviceType,
                    status = x.Status,
                    unit_id = x.UnitID,
                    unit_code = context.Unit.Where(u => u.UnitID == x.UnitID).Select(u => u.UnitCode).FirstOrDefault(),
                    unit_name = context.Unit.Where(u => u.UnitID == x.UnitID).Select(u => u.UnitName).FirstOrDefault()
                }).ToArray();
                return new MbfDeviceDto
                {
                    data = devices,
                    total = total,
                };
            }
        }

        [HttpGet]
        public MbfDeviceStatusDto device_statuses(int unit_id = 0, string unit_code = null, string device_code = null, string device_name = null,
                int status = 0, int connect = 0, int page = 1, int size = 10)
        {
            using (var context = new Entities())
            {
                var query = context.Device.Where(x => x.Status != GlobalConstant.IS_NOT_ACTIVE);
                if (unit_id > 0)
                {
                    string sUnitID = "/" + unit_id + "/";
                    query = query.Where(o => context.Unit.Any(u => u.Status != GlobalConstant.IS_NOT_ACTIVE
                            && u.UnitID == o.UnitID && u.UnitPath.Contains(sUnitID)));
                }
                if (!string.IsNullOrWhiteSpace(unit_code))
                {
                    var unitId = GetUnitId(context, unit_code);
                    string sUnitID = "/" + unitId + "/";
                    query = query.Where(o => context.Unit.Any(u => u.Status != GlobalConstant.IS_NOT_ACTIVE
                            && u.UnitID == o.UnitID && u.UnitPath.Contains(sUnitID)));
                }
                if (!string.IsNullOrWhiteSpace(device_code))
                {
                    device_code = device_code.Trim().ToLower();
                    query = query.Where(x => x.DeviceCode.ToLower().Contains(device_code));
                }
                if (!string.IsNullOrWhiteSpace(device_name))
                {
                    device_name = device_name.Trim().ToLower();
                    query = query.Where(x => x.DeviceName.ToLower().Contains(device_name));
                }
                int total = 0;
                List<MbfDeviceStatus> devices = null;
                List<StatusBO> listDeviceStatus = null;
                int[] deviceIds = null;
                if (status == 0 && connect == 0)
                {
                    devices = query.OrderBy(x => x.DeviceCode).Skip((page - 1) * size).Take(size).Select(x => new MbfDeviceStatus
                    {
                        id = x.DeviceID,
                        code = x.DeviceCode,
                        name = x.DeviceName,
                        status = x.Status,
                        unit_id = x.UnitID,
                        unit_code = context.Unit.Where(u => u.UnitID == x.UnitID).Select(u => u.UnitCode).FirstOrDefault(),
                        unit_name = context.Unit.Where(u => u.UnitID == x.UnitID).Select(u => u.UnitName).FirstOrDefault()
                    }).ToList();
                    total = query.Count();
                    deviceIds = devices.Select(x => x.id).ToArray();
                    listDeviceStatus = ManagerController.GetDeviceStatus(context, deviceIds);
                }
                else
                {
                    SystemConfig sc = context.SystemConfig.FirstOrDefault();
                    int timeout = sc != null ? sc.PlayingTimeout.GetValueOrDefault() : 0;
                    var listDevice = query.Select(x => new MbfDeviceStatus
                    {
                        id = x.DeviceID,
                        code = x.DeviceCode,
                        name = x.DeviceName,
                        status = x.Status,
                        unit_id = x.UnitID,
                        unit_code = context.Unit.Where(u => u.UnitID == x.UnitID).Select(u => u.UnitCode).FirstOrDefault(),
                        unit_name = context.Unit.Where(u => u.UnitID == x.UnitID).Select(u => u.UnitName).FirstOrDefault()
                    }).ToList();

                    deviceIds = listDevice.Select(x => x.id).ToArray();
                    listDeviceStatus = ManagerController.GetDeviceStatus(context, deviceIds);
                    Dictionary<int, int> dicStatus = new Dictionary<int, int>();
                    foreach (StatusBO nowStatus in listDeviceStatus)
                    {
                        if (status > 0 && !ManagerController.IsValidStatus(status, nowStatus))
                        {
                            continue;
                        }
                        if (connect > 0 && !ManagerController.IsValidConnect(connect, nowStatus))
                        {
                            continue;
                        }
                        dicStatus[nowStatus.ID] = GlobalConstant.IS_ACTIVE;
                    }
                    devices = new List<MbfDeviceStatus>();
                    foreach (var device in listDevice)
                    {
                        if (dicStatus.ContainsKey(device.id))
                        {
                            devices.Add(device);
                        }
                    }
                    total = devices.Count;
                    devices = devices.Skip((page - 1) * size).Take(size).ToList();
                }
                foreach (var d in devices)
                {
                    var statusBO = listDeviceStatus.Where(x => x.ID == d.id).FirstOrDefault();
                    if (statusBO != null)
                    {
                        if (statusBO.IsOnline == GlobalConstant.IS_ACTIVE)
                        {
                            d.connect = CONNECTED;
                        }
                        else
                        {
                            d.connect = NOT_CONNECTED;
                        }
                        if (statusBO.IsPlaying == GlobalConstant.IS_ACTIVE)
                        {
                            d.status = GlobalConstant.DEVICE_STATUS_PLAYING;
                        }
                        else if (statusBO.IsStop == GlobalConstant.IS_ACTIVE)
                        {
                            d.status = GlobalConstant.DEVICE_STATUS_STOPPED;
                        }
                        else
                        {
                            d.status = GlobalConstant.DEVICE_STATUS_UNDEFINED;
                        }
                        d.playing_type = statusBO.PlayingType;
                        d.playing_source = statusBO.PlayingSource;
                        d.file_name = statusBO.FileName;
                        if (statusBO.FmStatus == null || statusBO.FmStatus.GetValueOrDefault() < 0)
                        {
                            d.fm_status = GlobalConstant.DEVICE_STATUS_UNDEFINED;
                        }
                        else if (statusBO.FmStatus == GlobalConstant.IS_ACTIVE)
                        {
                            d.fm_status = GlobalConstant.DEVICE_STATUS_PLAYING;
                        }
                        else
                        {
                            d.fm_status = GlobalConstant.DEVICE_STATUS_STOPPED;
                        }
                        if (statusBO.IsFmSwitchOn == GlobalConstant.IS_ACTIVE)
                        {
                            d.fm_connect = CONNECTED;
                        }
                        else
                        {
                            d.fm_connect = NOT_CONNECTED;
                        }
                        d.volume = statusBO.VolumeStatus;
                        d.gps = statusBO.Gps;
                    }
                }
                return new MbfDeviceStatusDto
                {
                    data = devices.ToArray(),
                    total = total
                };
            }
        }

        [HttpPost]
        public SuccessDto device_config(ChangeDeviceConfigDto request)
        {
            if (request == null || request.device_ids == null || !request.device_ids.Any())
            {
                return new SuccessDto { success = false, message = "Danh sách thiết bị không được để trống" };
            }
            if (request.volume == null && request.request_restart == null && request.request_start_stream == null && request.request_stop_stream == null)
            {
                return new SuccessDto { success = false, message = "Chưa chọn lệnh nào để thực hiện" };
            }
            using (var context = new Entities())
            {
                var devices = context.Device.Where(x => request.device_ids.Contains(x.DeviceID)).ToList();
                if (devices.Count != request.device_ids.Distinct().Count())
                {
                    return new SuccessDto { success = false, message = "Có ID thiết bị không tồn tại trong hệ thống" };
                }
                foreach(var device in devices)
                {
                    if (request.volume > 0)
                    {
                        device.IsChangeVolume = GlobalConstant.IS_ACTIVE;
                        DeviceCommandCaching.AddCommand(device.DeviceID, GlobalConstant.DEVICE_COMMAND_CHANGE_VOLUME);
                        device.Volume = request.volume;
                    }
                    if (request.request_restart == 1)
                    {
                        device.IsRestart = GlobalConstant.IS_ACTIVE;
                        DeviceCommandCaching.AddCommand(device.DeviceID, GlobalConstant.DEVICE_COMMAND_RESTART);
                    }
                    if (request.request_start_stream == 1)
                    {
                        var isPlaying = StreamingCaching.IsPlaying(device.DeviceID);
                        if (!isPlaying)
                        {
                            device.IsRequestStart = GlobalConstant.IS_ACTIVE;
                            device.IsRequestStop = null;
                            device.IsRequestForceStop = null;
                        }
                    }
                    if (request.request_stop_stream == 1)
                    {
                        var isPlaying = StreamingCaching.IsPlaying(device.DeviceID);
                        if (isPlaying)
                        {
                            device.IsRequestStop = GlobalConstant.IS_ACTIVE;
                            device.IsRequestForceStop = GlobalConstant.IS_ACTIVE;
                            device.IsRequestStart = null;
                        }
                    }
                }
                context.SaveChanges();
            }
            return new SuccessDto { success = true };
        }

        [HttpGet]
        public MbfDevicePlayingDto[] device_playing(int unit_id = 0, string unit_code = null, int year = 0, int month = 0, int fm_type = 2)
        {
            if (year == 0 || month == 0)
            {
                return null;
            }
            using (var context = new Entities())
            {
                var deviceType = fm_type == 1 ? GlobalConstant.DEVICE_TYPE_FM : fm_type == 2 ? GlobalConstant.DEVICE_TYPE_AUDIO : GlobalConstant.DEVICE_TYPE_MEDIA_NEWS;
                var query = context.Device.Where(x => x.Status != GlobalConstant.IS_NOT_ACTIVE);
                string sUnitID = "/" + unit_id + "/";
                string snUnitID = "-";
                var nUnitId = 0;
                if (!string.IsNullOrWhiteSpace(unit_code))
                {
                    nUnitId = GetUnitId(context, unit_code);
                    snUnitID = "/" + nUnitId + "/";
                }
                var units = context.Unit.Where(x => x.Status == GlobalConstant.IS_ACTIVE
                    && x.UnitLevel != GlobalConstant.UNIT_TYPE_VILLAGE && (unit_id == 0 || x.UnitPath.Contains(sUnitID))
                     && (nUnitId == 0 || x.UnitPath.Contains(snUnitID))).OrderBy(x => x.UnitPath).ToList();
                var listData = (from p in context.DevicePlayingTime
                                join d in context.Device on p.DeviceID equals d.DeviceID
                                join u in context.Unit on d.UnitID equals u.UnitID
                                where (unit_id == 0 || u.UnitID == unit_id || u.UnitPath.Contains(sUnitID))
                                && (nUnitId == 0 || u.UnitID == nUnitId || u.UnitPath.Contains(snUnitID))
                                && p.Year == year && p.Month == month && u.Status == GlobalConstant.IS_ACTIVE && d.Status != GlobalConstant.IS_NOT_ACTIVE
                                && ((fm_type == GlobalConstant.DEVICE_TYPE_AUDIO && d.DeviceType == null) || d.DeviceType == deviceType)
                                group new { p, u } by new { u.UnitID, u.UnitCode, u.UnitName, u.UnitPath, p.DeviceID, p.Date } into g
                                select new
                                {
                                    g.Key.DeviceID,
                                    g.Key.UnitID,
                                    g.Key.UnitPath,
                                    g.Key.UnitCode,
                                    g.Key.UnitName,
                                    g.Key.Date,
                                    TotalTime = g.Sum(x => x.p.TotalMinus)
                                }).ToList();
                var listDevice = (from d in context.Device
                                  join u in context.Unit on d.UnitID equals u.UnitID
                                  where (unit_id == 0 || u.UnitID == unit_id || u.UnitPath.Contains(sUnitID))
                                  && (nUnitId == 0 || u.UnitID == nUnitId || u.UnitPath.Contains(snUnitID))
                                  && u.Status == GlobalConstant.IS_ACTIVE && d.Status != GlobalConstant.IS_NOT_ACTIVE
                                  && ((fm_type == GlobalConstant.DEVICE_TYPE_AUDIO && d.DeviceType == null) || d.DeviceType == deviceType)
                                  select new
                                  {
                                      d.DeviceID,
                                      d.DeviceName,
                                      d.DeviceCode,
                                      u.UnitID,
                                      u.UnitName,
                                      u.UnitCode,
                                      u.UnitPath
                                  }).ToList();
                int days = DateTime.DaysInMonth(year, month);
                var response = new List<MbfDevicePlayingDto>();
                for (var i = 0; i < units.Count; i++)
                {
                    var u = units[i];
                    var unitData = listData.Where(x => (u.UnitLevel == GlobalConstant.UNIT_TYPE_COMMUNE && x.UnitPath.Contains("/" + u.UnitID + "/"))
                    || x.UnitID == u.UnitID).ToList();
                    var listUnitDevice = listDevice.Where(x => (u.UnitLevel == GlobalConstant.UNIT_TYPE_COMMUNE && x.UnitPath.Contains("/" + u.UnitID + "/"))
                    || x.UnitID == u.UnitID).ToList();
                    for (int j = 0; j < listUnitDevice.Count; j++)
                    {
                        var device = listUnitDevice[j];
                        var deviceData = unitData.Where(x => x.DeviceID == device.DeviceID).ToList();

                        for (int day = 1; day <= days; day++)
                        {
                            var playingTime = deviceData.Where(x => x.Date == day).Sum(x => x.TotalTime);
                            var obj = new MbfDevicePlayingDto
                            {
                                id = device.DeviceID,
                                code = device.DeviceCode,
                                name = device.DeviceName,
                                unit_id = device.UnitID,
                                unit_code = device.UnitCode,
                                unit_name = device.UnitName,
                                unit_path = device.UnitPath,
                                day = day,
                                month = month,
                                year = year,
                                total_time = Math.Round(playingTime.Value / 60, 1)
                            };
                            response.Add(obj);
                        }
                    }
                }
                return response.ToArray();
            }
        }

        [HttpGet]
        public MbfChannelDto[] channels(int unit_id = 0, string unit_code = null)
        {
            using (var context = new Entities())
            {
                var query = context.ForwardChanel.Where(x => x.Status == GlobalConstant.IS_ACTIVE);
                if (unit_id > 0)
                {
                    string sUnitID = "/" + unit_id + "/";
                    query = query.Where(o => context.Unit.Any(u => u.Status != GlobalConstant.IS_NOT_ACTIVE
                            && u.UnitID == o.UnitID && u.UnitPath.Contains(sUnitID)));
                }
                if (!string.IsNullOrWhiteSpace(unit_code))
                {
                    string sUnitID = "/" + unit_id + "/";
                    query = query.Where(o => context.Unit.Any(u => u.Status != GlobalConstant.IS_NOT_ACTIVE
                            && u.UnitID == o.UnitID && u.UnitPath.Contains(sUnitID)));
                }
                return query.Select(x => new MbfChannelDto
                {
                    id = x.ChanelID,
                    code = x.ChannelCode,
                    name = x.ChanelName
                }).ToArray();
            }
        }


        [HttpGet]
        public MbfDeviceLogDto logs(int device_id = 0, string device_code = null, short? log_type = null, string from_date = null, string to_date = null, int page = 1, int size = 10)
        {
            using (var _context = new Entities())
            {
                var iQuery = _context.DeviceLog.AsQueryable();
                if (device_id > 0)
                {
                    iQuery = iQuery.Where(x => x.DeviceID == device_id);
                }
                if (!string.IsNullOrWhiteSpace(device_code))
                {
                    var code = device_code.Trim().ToLower();
                    iQuery = iQuery.Where(x => _context.Device.Any(d => d.DeviceID == x.DeviceID && d.DeviceCode.ToLower().Equals(code)));
                }
                if (log_type != null)
                {
                    iQuery = iQuery.Where(x => x.LogCode == log_type);
                }
                if (!string.IsNullOrWhiteSpace(from_date))
                {
                    DateTime date;
                    if (DateTime.TryParseExact(from_date,
                    "d/M/yyyy",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out date))
                    {
                        iQuery = iQuery.Where(x => x.DeviceLogDate >= date);
                    }
                }
                if (!string.IsNullOrWhiteSpace(to_date))
                {
                    DateTime date;
                    if (DateTime.TryParseExact(to_date,
                    "d/M/yyyy",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out date))
                    {
                        date = date.AddDays(1);
                        iQuery = iQuery.Where(x => x.DeviceLogDate < date);
                    }
                }
                var total = iQuery.Count();
                var data = iQuery.OrderByDescending(x => x.DeviceLogID).Skip((page - 1) * size).Take(size)
                    .Select(x => new LogData
                    {
                        id = x.DeviceLogID,
                        device_id = x.DeviceID,
                        log_code = x.LogCode,
                        log_date = x.DeviceLogDate,
                        log_id = x.LogID,
                        status = x.Status,
                        start_stream_time = x.StartStreamTime,
                        playing_source = x.PlayingSource,
                        playing_type = x.PlayingType,
                        live_source = x.LiveSource,
                        message = _context.LogType.Where(l => l.LogCode == x.LogCode).Select(l => l.LogName).FirstOrDefault()
                    }).ToList();
                return new MbfDeviceLogDto { data = data.ToArray(), total = total };
            }
        }
        
        [HttpGet]
        public MbfLinkDto play(int unit_id = 0, string unit_code = "", int play_type = GlobalConstant.PLAY_TYPE_AUDIO)
        {
            if (unit_id <= 0 && string.IsNullOrWhiteSpace(unit_code))
            {
                return new MbfLinkDto();
            }
            using (var context = new Entities())
            {
                if (unit_id <= 0)
                {
                    unit_id = MbfScheduleController.GetUnitId(context, unit_code);
                }

                if (unit_id <= 0)
                {
                    return new MbfLinkDto();
                }
                
                var link = ControlController.SetLive(context, unit_id, play_type);
                if (string.IsNullOrWhiteSpace(link))
                {
                    link = ControlController.SetSchedule(context, unit_id, play_type);
                }

                return new MbfLinkDto
                {
                    url = link
                };
            }
        }

    }
}
