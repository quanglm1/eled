using eStream.Common;
using eStream.Common.CommonClass;
using eStream.Common.CommonObject;
using eStream.Dto;
using eStream.Models;
using Model;
using NLog;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Http;

namespace eStream.Controllers
{
    public class CommandController : ApiController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        [HttpPost]
        [HttpGet]
        public BaseResponseDto GetCommand(CommandRequestDto request)
        {
            try
            {
                CommandResponseDto res = new CommandResponseDto();
                List<CommandDto> listCommand = new List<CommandDto>();
                List<LogDto> listLog = new List<LogDto>();
                res.listcommand = listCommand;
                res.listlog = listLog;
                string rsaid = request.rsaid;
                // Check and stream for all units
                if (string.IsNullOrWhiteSpace(rsaid))
                {
                    return res;
                }
                DeviceSms sendSms = null;
                DeviceCmd sendCmd = null;
                using (Entities context = new Entities())
                {
                    Device device = context.Device.Where(x => x.FullDeviceCode.Equals(rsaid)).FirstOrDefault();
                    var playType = GlobalConstant.PLAY_TYPE_AUDIO;
                    if (device != null && device.DeviceType == GlobalConstant.DEVICE_TYPE_MEDIA_NEWS)
                    {
                        playType = GlobalConstant.PLAY_TYPE_MEDIA;
                    }
                    if (device == null)
                    {
                        var shortCode = GlobalCommon.FormatDeviceCode(rsaid);
                        device = context.Device.Where(x => x.DeviceCode.Equals(shortCode)).FirstOrDefault();
                        if (device == null)
                        {
                            device = new Device
                            {
                                FullDeviceCode = rsaid,
                                DeviceCode = shortCode,
                                CreateDate = DateTime.Now,
                                Status = GlobalConstant.IS_ACTIVE,
                                IsChangeSyncTime = GlobalConstant.IS_ACTIVE,
                                IsChangeVolume = GlobalConstant.IS_ACTIVE,
                                Volume = GlobalConstant.DEFAULT_VOLUME,
                                SyncTime = GlobalConstant.DEFAULT_SYNC_TIME,
                                Bitrate = GlobalConstant.BITRATE_128,
                                NoVOV = 0,
                                Version = request.version,
                                SimSer = FormatSimSer(request.sim_ser),
                                LastSyncDate = DateTime.Now.Date
                            };
                            context.Device.Add(device);
                            context.SaveChanges();
                            StreamingCaching.SetIsOnline(device.DeviceID, true);
                            StreamingCaching.SetVolumeStatus(device.DeviceID, request);
                            StreamingCaching.SetDeviceExt(device.DeviceID, request);
                        }
                    }
                    else
                    {
                        if (device.UnitID == null)
                        {
                            return new BaseResponseDto();
                        }
                        // Kiem tra lenh de cap nhat trang thai lenh cu da thuc hien neu trang thai la true
                        var addLog = true;
                        if (request.listlog != null && request.listlog.Any())
                        {
                            var isPending = true;
                            foreach (var log in request.listlog)
                            {
                                var difLog = DeviceLogCaching.SetLog(device.DeviceID, log.logcode);
                                if (difLog)
                                {
                                    isPending = false;
                                }
                            }
                            if (isPending)
                            {
                                addLog = false;
                            }
                        }
                        StreamingCaching.SetVolumeStatus(device.DeviceID, request);
                        StreamingCaching.SetDeviceExt(device.DeviceID, request);
                        SystemConfig sc = context.SystemConfig.FirstOrDefault();
                        if (device.LastSyncDate == null)
                        {
                            device.LastSyncDate = DateTime.Now.Date;
                        }
                        if (request.version != null)
                        {
                            device.Version = request.version;
                        }
                        if (request.sim_ser != null)
                        {
                            device.SimSer = FormatSimSer(request.sim_ser);
                        }
                        if (!string.IsNullOrWhiteSpace(request.sendsms))
                        {
                            sendSms = new DeviceSms { CreatedDate = DateTime.Now, DeviceID = device.DeviceID, SmsContent = request.sendsms };
                            context.DeviceSms.Add(sendSms);
                        }
                        if (!string.IsNullOrWhiteSpace(request.consres))
                        {
                            sendCmd = new DeviceCmd { CreatedDate = DateTime.Now, DeviceID = device.DeviceID, Command = request.consres };
                            context.DeviceCmd.Add(sendCmd);
                        }
                        #region Xu ly phan log de khong gui lap lenh
                        if (request.power.GetValueOrDefault() == GlobalConstant.IS_ACTIVE)
                        {
                            StreamingCaching.SetIsFmSwitchOnOrOff(device.DeviceID, GlobalConstant.IS_ACTIVE);
                        }
                        else if (request.power.HasValue && request.power.GetValueOrDefault() == GlobalConstant.IS_NOT_ACTIVE)
                        {
                            StreamingCaching.SetIsFmSwitchOnOrOff(device.DeviceID, GlobalConstant.IS_NOT_ACTIVE);
                        }
                        else
                        {
                            StreamingCaching.SetIsFmSwitchOnOrOff(device.DeviceID, GlobalConstant.N_A);
                        }
                        // Remove expired commands
                        DeviceCommandCaching.RemoveExpiredCommands(device, request.listlog);
                        DeviceLog startStreamLog = null;
                        if (request.listlog != null && request.listlog.Any())
                        {
                            foreach (DeviceLogDto log in request.listlog)
                            {
                                DateTime logDate;
                                if (DateTime.TryParseExact(log.datetime,
                                "yyyy-M-d HH:mm:ss",
                                CultureInfo.InvariantCulture,
                                DateTimeStyles.None, out logDate))
                                {
                                    var deviceLog = new DeviceLog
                                    {
                                        DeviceID = device.DeviceID,
                                        LogCode = log.logcode,
                                        LogID = log.logid,
                                        LogDate = logDate,
                                        Status = log.status,
                                        DeviceLogDate = DateTime.Now
                                    };
                                    if (log.status)
                                    {
                                        short logCode = log.logcode;
                                        switch (logCode)
                                        {
                                            case GlobalConstant.DEVICE_COMMAND_CHANGE_CONN:
                                                device.ChangeConn = null;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_SEND_SMS:
                                                device.ProSmsID = null;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_UPDATE_OS:
                                                device.IsUpdateOS = null;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_CHANGE_VOLUME:
                                                device.IsChangeVolume = null;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_CHECK_INTERVAL:
                                                device.IsChangeSyncTime = null;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_CHANGE_DOMAIN:
                                                device.IsChangeDomain = null;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_RESTART:
                                                device.IsRestart = null;
                                                StreamingCaching.RemoveStreamingInfo(device.DeviceID);
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_SHUTDOWN:
                                                device.IsShutdown = null;
                                                StreamingCaching.RemoveStreamingInfo(device.DeviceID);
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_START_STREAM:
                                                device.IsRequestStart = null;
                                                device.IsStoping = null;
                                                startStreamLog = deviceLog;
                                                addLog = false;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_FM_START:
                                                device.IsRequestStart = null;
                                                device.IsStoping = null;
                                                device.IsFmStart = null;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_STOP_STREAM:
                                                device.IsRequestStop = null;
                                                StreamingCaching.SetIsPlaying(device.DeviceID, false);
                                                StreamingCaching.SetIsStop(device.DeviceID, true);
                                                // Insert thoi gian
                                                StreamingTimer.SetTimer(device, context, true);
                                                StreamingFmTimer.SetTimer(device, context, true);
                                                StreamingCaching.DicPlaying[device.DeviceID] = null;

                                                // Danh dau la co lenh stop
                                                device.IsStoping = GlobalConstant.IS_ACTIVE;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_VERSION:
                                                device.IsSendVersion = null;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_TIMER:
                                                device.IsChangeTimer = null;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_TURN_ON_FM:
                                                device.IsFmSwitchOn = null;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_TURN_OFF_FM:
                                                device.IsFmSwitchOff = null;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_SWITCH_LEVEL1:
                                                device.IsChangeLevelSwitch = null;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_SWITCH_LEVEL2:
                                                device.IsChangeLevelSwitch = null;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_SWITCH_LEVEL3:
                                                device.IsChangeLevelSwitch = null;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_SWITCH_LEVEL4:
                                                device.IsChangeLevelSwitch = null;
                                                break;
                                            case GlobalConstant.DEVICE_COMMAND_SWITCH_LEVEL5:
                                                device.IsChangeLevelSwitch = null;
                                                break;
                                        }
                                    }
                                    if (addLog)
                                    {
                                        context.DeviceLog.Add(deviceLog);
                                    }
                                    listLog.Add(new LogDto { logid = log.logid });
                                }
                            }
                        }
                        #endregion

                        #region Cac lenh co ban
                        FmStartDto fmStart = null;
                        if (!string.IsNullOrWhiteSpace(request.version))
                        {
                            device.Version = request.version.Trim();
                        }
                        if (request.streaming.GetValueOrDefault())
                        {
                            StreamingCaching.SetIsPlaying(device.DeviceID, true, true);
                            StreamingCaching.SetIsStop(device.DeviceID, false);
                            // Set timer
                            StreamingTimer.SetTimer(device, context);
                        }
                        if (request.signal != null)
                        {
                            StreamingCaching.SetFmStatus(device.DeviceID, request.signal);
                            if (request.signal.Value == GlobalConstant.IS_ACTIVE)
                            {
                                StreamingFmTimer.SetTimer(device, context);
                            }
                        }
                        if (device.IsSendVersion.GetValueOrDefault() == GlobalConstant.IS_ACTIVE)
                        {
                            VersionDto version = new VersionDto();
                            version.version = true;
                            listCommand.Add(version);
                        }
                        if (device.LevelSwitch > 0 && device.IsChangeLevelSwitch.GetValueOrDefault() == GlobalConstant.IS_ACTIVE)
                        {
                            SwitchLevelDto level = new SwitchLevelDto();
                            level.levelswitch = device.LevelSwitch.GetValueOrDefault();
                            listCommand.Add(level);
                        }
                        if (device.IsUpdateOS.GetValueOrDefault() == GlobalConstant.IS_ACTIVE)
                        {
                            if (sc != null && !string.IsNullOrWhiteSpace(sc.OsUpdatePath))
                            {
                                UpdateOSDto updateOS = new UpdateOSDto();
                                updateOS.updateos = sc.OsUpdatePath;
                                listCommand.Add(updateOS);
                                device.IsUpdateOS = null;
                                DeviceLog deviceLog = new DeviceLog
                                {
                                    DeviceID = device.DeviceID,
                                    LogCode = GlobalConstant.DEVICE_COMMAND_UPDATE_OS,
                                    LogID = 0,
                                    LogDate = DateTime.Now,
                                    Status = true,
                                    DeviceLogDate = DateTime.Now
                                };
                                context.DeviceLog.Add(deviceLog);
                            }
                        }
                        if (device.IsChangeVolume.GetValueOrDefault() == GlobalConstant.IS_ACTIVE)
                        {
                            VolumeDto volume = new VolumeDto();
                            volume.changevolume = device.Volume.GetValueOrDefault();
                            listCommand.Add(volume);
                        }
                        if (device.IsChangeSyncTime.GetValueOrDefault() == GlobalConstant.IS_ACTIVE)
                        {
                            CheckIntervalDto checkInterval = new CheckIntervalDto();
                            checkInterval.checkinterval = device.SyncTime.GetValueOrDefault();
                            listCommand.Add(checkInterval);
                        }
                        //if (device.IsFmStart.GetValueOrDefault() == GlobalConstant.IS_ACTIVE
                        //    && device.IsSupportFm.GetValueOrDefault() == GlobalConstant.IS_ACTIVE)
                        //{
                        //    fmStart = new FmStartDto();
                        //    fmStart.startfm = device.FmFreq.GetValueOrDefault();
                        //}
                        if (request.getconfig.HasValue && request.getconfig.Value)
                        {
                            var configVolume = new ConfigVolumeDto();
                            configVolume.volume = device.Volume.GetValueOrDefault();
                            listCommand.Add(configVolume);
                            var configInterval = new ConfigIntervalDto();
                            configInterval.interval = device.SyncTime.GetValueOrDefault();
                            listCommand.Add(configInterval);
                        }
                        if (device.IsChangeDomain.GetValueOrDefault() == GlobalConstant.IS_ACTIVE)
                        {
                            if (sc != null && !string.IsNullOrWhiteSpace(sc.Domain))
                            {
                                DomainDto domain = new DomainDto();
                                domain.changedomain = sc.Domain + "/api/Command/GetCommand";
                                listCommand.Add(domain);
                            }
                        }
                        if (device.IsFmSwitchOn.GetValueOrDefault() == GlobalConstant.IS_ACTIVE)
                        {
                            SwitchDto stop = new SwitchDto();
                            stop.@switch = true;
                            listCommand.Add(stop);
                        }
                        if (device.IsFmSwitchOff.GetValueOrDefault() == GlobalConstant.IS_ACTIVE)
                        {
                            SwitchDto stop = new SwitchDto();
                            stop.@switch = false;
                            listCommand.Add(stop);
                        }
                        if (device.ProSmsID.GetValueOrDefault() > 0)
                        {
                            var proSms = context.ProMessage.Find(device.ProSmsID);
                            if (proSms != null)
                            {
                                SmsSendDto sms = new SmsSendDto();
                                sms.sendsms = proSms.MessageType + ": " + proSms.MessagePhone;
                                listCommand.Add(sms);
                            }
                            else
                            {
                                device.ProSmsID = null;
                            }
                        }
                        if (device.CmdID.GetValueOrDefault() > 0)
                        {
                            var cmd = context.Command.Find(device.CmdID);
                            if (cmd != null)
                            {
                                CmdSendDto cmdSend = new CmdSendDto();
                                cmdSend.conscmd = cmd.Value;
                                listCommand.Add(cmdSend);
                            }
                            device.CmdID = null;
                        }
                        if (device.ChangeConn.GetValueOrDefault() == GlobalConstant.IS_ACTIVE)
                        {
                            if (GlobalConstant.CONNECTION_TYPES.Contains(device.ConnType))
                            {
                                ChangeConnDto cnn = new ChangeConnDto();
                                cnn.changeconn = device.ConnType;
                                listCommand.Add(cnn);
                            }
                        }
                        #endregion

                        #region Streaming
                        OrderConfig config = context.OrderConfig.First();
                        StreamingCaching.DicPlaying.TryGetValue(device.DeviceID, out PlayingDto nowPlaying);
                        long nowLiveID = nowPlaying != null ? nowPlaying.NowLiveID : 0;
                        string programType = nowPlaying != null ? nowPlaying.ProgramType : "";
                        string link = nowPlaying != null ? nowPlaying.Link : "";
                        StreamingBO oldStreaming = StreamingCaching.GetStreamingInfo(device.DeviceID);
                        bool isStop = oldStreaming != null && oldStreaming.IsStop;
                        bool prePlaying = oldStreaming != null && oldStreaming.IsPlaying;
                        var unit = context.Unit.Where(x => x.UnitID == device.UnitID).Select(x => new UnitModel
                        {
                            UnitID = x.UnitID,
                            UnitPath = x.UnitPath
                        }).FirstOrDefault();
                        int minCountFile = (sc == null || sc.StreamingCountFile.GetValueOrDefault() == 0 ? GlobalConstant.DEFAULT_STREAMING_COUNT_FILE : sc.StreamingCountFile.GetValueOrDefault());
                        DateTime currentDt = DateTime.Now;
                        ProgramGroupDto nowLiveFile = null;
                        var lives = (from l in context.Live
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
                                     select l).ToList();
                        Live live = null;
                        var waitForStreamingFile = false;
                        foreach (var l in lives)
                        {
                            if (l.LiveSource.GetValueOrDefault() == GlobalConstant.LIVE_SOURCE_STREAMING)
                            {
                                var count = LiveController.GetStreamingCount(context, l);
                                if (count >= minCountFile)
                                {
                                    live = l;
                                    break;
                                }
                                else
                                {
                                    waitForStreamingFile = true;
                                }
                            }
                            else
                            {
                                live = l;
                                break;
                            }
                        }
                        bool living = false;
                        var isStopLiving = false;
                        if (live != null)
                        {
                            nowLiveFile = LiveCaching.GetNowProgram(live, unit.UnitID);
                            if (live.LiveType == GlobalConstant.LIVE_TYPE_CHOICE)
                            {
                                if (context.LiveDevice.Any(x => x.LiveID == live.LiveID && x.DeviceID == device.DeviceID))
                                {
                                    living = true;
                                }
                            }
                            else
                            {
                                living = true;
                            }
                            if (prePlaying && (live.LiveID != nowLiveID
                                || (nowLiveFile == null && live.LiveSource.GetValueOrDefault() == GlobalConstant.LIVE_SOURCE_FILE)
                                || IsStop(nowLiveFile, programType, link)))
                            {
                                isStopLiving = true;
                            }
                            else
                            {
                                live.LiveID = live.LiveID;
                            }
                        }
                        else if (nowLiveID > 0)
                        {
                            isStopLiving = true;
                        }

                        StartStreamDto start = null;
                        int unitID = device.UnitID.GetValueOrDefault();

                        int waitingAutioDur = (sc != null && sc.IsWaitingOn.GetValueOrDefault() == GlobalConstant.IS_ACTIVE) ? GlobalConstant.WAITING_AUDIO_DURATION : 1;
                        ScheduleBO currentSchedule = ScheduleCaching.GetListScheduleNow(unitID, playType, waitingAutioDur).FirstOrDefault();
                        if (request.streaming.GetValueOrDefault())
                        {
                            if (live == null && currentSchedule == null)
                            {
                                isStopLiving = true;
                            }
                            else if (live == null && !ScheduleCaching.IsPlayable(currentSchedule.ScheduleID, unit.UnitPath))
                            {
                                isStopLiving = true;
                            }
                        }
                        if (device.IsRequestStart.GetValueOrDefault() == GlobalConstant.IS_ACTIVE && device.IsRequestForceStop.GetValueOrDefault() == 0)
                        {
                            if (sc != null)
                            {
                                if (living && !isStopLiving)
                                {
                                    if (live.LiveSource.GetValueOrDefault() == GlobalConstant.LIVE_SOURCE_VOV)
                                    {
                                        if (live.ChannelID != null)
                                        {
                                            var channel = context.ForwardChanel.Find(live.ChannelID);
                                            if (channel != null)
                                            {
                                                if (channel.Fm == GlobalConstant.IS_ACTIVE)
                                                {
                                                    if (device.IsSupportFm.GetValueOrDefault() == GlobalConstant.IS_ACTIVE)
                                                    {
                                                        fmStart = new FmStartDto
                                                        {
                                                            startfm = channel.FmFreq.GetValueOrDefault()
                                                        };
                                                    }
                                                }
                                                else
                                                {
                                                    start = new StartStreamDto
                                                    {
                                                        startstream = channel.LinkUrl
                                                    };
                                                }
                                            }
                                        }
                                        else if (!string.IsNullOrWhiteSpace(live.Url))
                                        {
                                            start = new StartStreamDto
                                            {
                                                startstream = live.Url
                                            };
                                        }
                                    }
                                    else
                                    {
                                        start = new StartStreamDto
                                        {
                                            startstream = GetLiveUrl(sc.Domain, playType,
                                                        device.Bitrate.HasValue ? device.Bitrate.Value : GlobalConstant.DEFAULT_BIT_RATE, unitID)
                                        };
                                    }
                                }
                                else
                                {
                                    start = new StartStreamDto
                                    {
                                        startstream = GetScheduleUrl(sc.Domain, playType,
                                                        device.Bitrate.HasValue ? device.Bitrate.Value : GlobalConstant.DEFAULT_BIT_RATE, unitID)
                                    };
                                }
                            }
                        }
                        if (device.IsRequestStop.GetValueOrDefault() == GlobalConstant.IS_ACTIVE || isStopLiving)
                        {
                            StopStreamDto stop = new StopStreamDto();
                            stop.stopstream = true;
                            listCommand.Add(stop);
                            StreamingCaching.DicPlaying[device.DeviceID] = null;
                        }

                        if (isStopLiving && nowLiveID > 0)
                        {
                            var oldLive = context.Live.Find(nowLiveID);
                            if (oldLive.LiveSource == GlobalConstant.LIVE_SOURCE_FILE && oldLive.Status == GlobalConstant.LIVE_PLAYING)
                            {
                                LiveController.StopStreamLive(context, oldLive, device.DeviceID);
                            }
                        }
                        if (living)
                        {
                            ForwardChanel channel = null;
                            if (live.LiveSource.GetValueOrDefault() == GlobalConstant.LIVE_SOURCE_VOV)
                            {
                                if (live.ChannelID != null)
                                {
                                    channel = context.ForwardChanel.Find(live.ChannelID);
                                }
                            }
                            #region Check gui stop
                            if (!isStopLiving && device.IsRequestStop.GetValueOrDefault() == 0 && device.IsRequestForceStop.GetValueOrDefault() == 0)
                            {
                                if (nowPlaying == null)
                                {
                                    nowPlaying = new PlayingDto();
                                    start = new StartStreamDto();
                                    if (live.LiveSource.GetValueOrDefault() == GlobalConstant.LIVE_SOURCE_VOV)
                                    {
                                        if (channel != null)
                                        {
                                            if (channel.Fm == GlobalConstant.IS_ACTIVE)
                                            {
                                                if (device.IsSupportFm.GetValueOrDefault() == GlobalConstant.IS_ACTIVE)
                                                {
                                                    fmStart = new FmStartDto();
                                                    fmStart.startfm = channel.FmFreq.GetValueOrDefault();
                                                }
                                                nowPlaying.PlayingSource = "FM " + Convert.ToInt32(channel.FmFreq.GetValueOrDefault()) + "MHz";
                                            }
                                            else
                                            {
                                                string vovLink = channel.LinkUrl;
                                                start.startstream = vovLink;
                                                nowPlaying.PlayingSource = channel.ChannelCode;
                                            }
                                        }
                                    }
                                    else
                                    {
                                        start.startstream = GetLiveUrl(sc.Domain, playType,
                                                        device.Bitrate.HasValue ? device.Bitrate.Value : GlobalConstant.DEFAULT_BIT_RATE, unitID);
                                        if (live.LiveSource == GlobalConstant.LIVE_SOURCE_STREAMING)
                                        {
                                            nowPlaying.PlayingSource = GlobalConstant.PLAYING_SOURCE_MICRO;
                                        }
                                        else
                                        {
                                            nowPlaying.PlayingSource = GlobalConstant.PLAYING_SOURCE_FILE;
                                        }
                                    }
                                }
                                nowPlaying.PlayingType = GlobalConstant.PLAYING_TYPE_LIVE;
                                nowPlaying.NowLiveID = live.LiveID;
                                if (nowLiveFile != null)
                                {
                                    nowPlaying.ProgramType = nowLiveFile.ProgramType;
                                    nowPlaying.Link = nowLiveFile.Url;
                                    nowPlaying.FileName = nowLiveFile.FileName;
                                }
                                StreamingCaching.DicPlaying[device.DeviceID] = nowPlaying;
                            }
                            #endregion
                            // Neu co phat truc tiep xu ly rieng
                            // Xu ly doi voi truong hop thiet bi dang phat
                            // Check thoi gian
                            if (oldStreaming == null)
                            {
                                double totalTime = live != null && live.TotalDuration.HasValue ? live.TotalDuration.Value : 1;
                                StreamingCaching.SetPlayingTime(device.DeviceID);
                                oldStreaming = StreamingCaching.GetStreamingInfo(device.DeviceID);
                            }
                            if (oldStreaming != null && !isStopLiving && !isStop && device.IsRequestForceStop.GetValueOrDefault() == 0)
                            {
                                bool isPlaying = StreamingCaching.UpdateStreaming(device.DeviceID, request.streaming.GetValueOrDefault(), GlobalConstant.COMMAND_PLAYING_TIME);
                                if (!isPlaying)
                                {
                                    if (live.LiveSource.GetValueOrDefault() == GlobalConstant.LIVE_SOURCE_VOV)
                                    {
                                        if (live.ChannelID != null)
                                        {
                                            if (channel != null)
                                            {
                                                if (channel.Fm == GlobalConstant.IS_ACTIVE)
                                                {
                                                    if (device.IsFmStart.GetValueOrDefault() == 0)
                                                    {
                                                        if (request.listlog != null && request.listlog.Any(x => x.logcode == GlobalConstant.DEVICE_COMMAND_FM_FREQ))
                                                        {
                                                            fmStart = new FmStartDto();
                                                            fmStart.startfm = channel.FmFreq.GetValueOrDefault();
                                                        }
                                                        else
                                                        {
                                                            FmFreqDto fmFreq = new FmFreqDto();
                                                            fmFreq.freqfm = channel.FmFreq.GetValueOrDefault();
                                                            listCommand.Add(fmFreq);
                                                        }
                                                    }
                                                }
                                                else
                                                {
                                                    start = new StartStreamDto();
                                                    start.startstream = channel.LinkUrl;
                                                }
                                            }
                                        }
                                        else if (!string.IsNullOrWhiteSpace(live.Url))
                                        {
                                            start = new StartStreamDto
                                            {
                                                startstream = live.Url
                                            };
                                        }
                                    }
                                    else if (sc != null)
                                    {
                                        start = new StartStreamDto();
                                        start.startstream = GetLiveUrl(sc.Domain, playType,
                                                        device.Bitrate.HasValue ? device.Bitrate.Value : GlobalConstant.DEFAULT_BIT_RATE, unitID);
                                    }
                                    StreamingCaching.SetIsPlaying(device.DeviceID, false);
                                    // Play thi add thoi gian playing
                                    double? totalTime = live.TotalDuration.HasValue ? live.TotalDuration.Value : 1;
                                    StreamingCaching.SetPlayingTime(device.DeviceID);
                                }
                            }
                        }
                        else if (!isStopLiving && !waitForStreamingFile)
                        {
                            if (device.IsRequestStop.GetValueOrDefault() == 0 && device.IsRequestForceStop.GetValueOrDefault() == 0)
                            {
                                // Stop stream
                                if (currentSchedule == null)
                                {
                                    int shutdowTimeout = ScheduleCaching.GetEndSchedule(unitID, playType, out ScheduleBO nearestSchedule);
                                    if (shutdowTimeout > 0 && shutdowTimeout <= sc.ShutdownTimeout.GetValueOrDefault())
                                    {
                                        if (nearestSchedule == null || nearestSchedule.IsStopStream.GetValueOrDefault() == 0)
                                        {
                                            ShutdownDto shutdown = new ShutdownDto();
                                            shutdown.shutdown = true;
                                            listCommand.Add(shutdown);
                                            if (device.IsShutdown != null)
                                            {
                                                device.IsShutdown = null;
                                            }
                                        }
                                        else if (device.IsStoping.GetValueOrDefault() == 0)
                                        {
                                            StopStreamDto stopStream = new StopStreamDto();
                                            stopStream.stopstream = true;
                                            listCommand.Add(stopStream);
                                        }
                                    }
                                    StreamingTimer.SetTimer(device, context, true);
                                    StreamingFmTimer.SetTimer(device, context, true);
                                    StreamingCaching.RemoveStreamingInfo(device.DeviceID);
                                    StreamingCaching.DicPlaying[device.DeviceID] = null;
                                    start = null;
                                }
                                else if (!currentSchedule.Ishidden)
                                {
                                    // Xu ly doi voi truong hop thiet bi dang phat
                                    // Check thoi gian
                                    var nowProgram = ScheduleDayCaching.GetNowProgram(currentSchedule, unitID);
                                    bool isPlaying = StreamingCaching.UpdateStreaming(device.DeviceID, request.streaming.GetValueOrDefault(), GlobalConstant.COMMAND_PLAYING_TIME);
                                    var stopProgram = false;
                                    if (isPlaying && (nowProgram == null || IsStop(nowProgram, programType, link)))
                                    {
                                        stopProgram = true;
                                    }

                                    if (!stopProgram)
                                    {
                                        if (nowProgram != null)
                                        {
                                            if (nowPlaying == null)
                                            {
                                                nowPlaying = new PlayingDto();
                                            }
                                            nowPlaying.PlayingSource = GlobalConstant.PLAYING_SOURCE_FILE;
                                            nowPlaying.PlayingType = GlobalConstant.PLAYING_TYPE_SCHEDULE;
                                            nowPlaying.LiveSource = 0;
                                            StreamingCaching.DicPlaying[device.DeviceID] = nowPlaying;
                                            if (!isPlaying)
                                            {
                                                if (nowProgram.ProgramType == GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL)
                                                {
                                                    SetForward(nowProgram, device, out start, out fmStart);
                                                }
                                                else
                                                {
                                                    start = new StartStreamDto
                                                    {
                                                        startstream = GetScheduleUrl(sc.Domain, playType,
                                                            device.Bitrate.HasValue ? device.Bitrate.Value : GlobalConstant.DEFAULT_BIT_RATE, unitID)
                                                    };
                                                }
                                                StreamingCaching.SetIsPlaying(device.DeviceID, false);
                                            }
                                            nowPlaying.ProgramType = nowProgram.ProgramType;
                                            nowPlaying.Link = nowProgram.Url;
                                            nowPlaying.FileName = nowProgram.FileName;
                                            if (nowPlaying.ProgramType == GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL)
                                            {
                                                if (nowProgram.IsFm == GlobalConstant.IS_ACTIVE)
                                                {
                                                    nowPlaying.PlayingSource = "FM " + Convert.ToInt32(nowProgram.FmFreq) + "MHz";
                                                }
                                                else
                                                {
                                                    nowPlaying.PlayingSource = nowProgram.ChannelCode;
                                                }
                                            }
                                        }
                                    }
                                    else
                                    {
                                        StopStreamDto stopStream = new StopStreamDto();
                                        stopStream.stopstream = true;
                                        listCommand.Add(stopStream);
                                    }
                                }
                            }
                        }
                        if (fmStart != null && device.IsRequestStop.GetValueOrDefault() == 0 && !isStopLiving)
                        {
                            // Neu du dieu kien gui lenh start va khong co log gui stop truoc do thi gui lenh phat FM
                            listCommand.Add(fmStart);
                        }
                        if (start != null && !string.IsNullOrWhiteSpace(start.startstream)
                            && fmStart == null && device.IsRequestStop.GetValueOrDefault() == 0 && !isStopLiving)
                        {
                            // Neu du dieu kien gui lenh start va khong co log gui stop truoc do thi gui lenh phat
                            listCommand.Add(start);
                            if (startStreamLog != null)
                            {
                                startStreamLog.StartUrl = start.startstream;
                                startStreamLog.StartStreamTime = DateTime.Now;
                            }
                        }
                        if (device.IsRestart.GetValueOrDefault() == GlobalConstant.IS_ACTIVE)
                        {
                            RestartDto restart = new RestartDto();
                            restart.restart = true;
                            listCommand.Add(restart);
                            device.IsRequestStart = null;
                        }
                        if (device.IsShutdown.GetValueOrDefault() == GlobalConstant.IS_ACTIVE)
                        {
                            ShutdownDto shutdown = new ShutdownDto();
                            shutdown.shutdown = true;
                            listCommand.Add(shutdown);
                            device.IsShutdown = null;
                            StreamingCaching.RemoveStreamingInfo(device.DeviceID);
                        }
                        if (!StreamingCaching.IsOnline(device.DeviceID))
                        {
                            SwitchLevelDto level = new SwitchLevelDto();
                            level.levelswitch = device.LevelSwitch.GetValueOrDefault();
                            listCommand.Add(level);
                        }
                        StreamingCaching.SetIsOnline(device.DeviceID, true);
                        if (nowPlaying != null)
                        {
                            if (startStreamLog != null)
                            {
                                startStreamLog.PlayingSource = nowPlaying.PlayingSource;
                                startStreamLog.LiveSource = nowPlaying.GetLiveSourceName();
                                startStreamLog.PlayingType = nowPlaying.GetPlayingTypeName();
                                startStreamLog.StartStreamTime = DateTime.Now;
                            }
                        }
                        #endregion
                        context.SaveChanges();
                        if (sendSms != null)
                        {
                            StreamingCaching.SetLastSms(device.DeviceID, sendSms.ID);
                        }
                        if (sendCmd != null)
                        {
                            StreamingCaching.SetLastCmd(device.DeviceID, sendCmd.ID);
                        }
                    }
                }
                if (res.HasValue())
                {
                    return res;
                }
                else
                {
                    return new BaseResponseDto();
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                Logger.Error(ex.StackTrace);
                throw ex;
            }
        }

        private bool IsStop(ProgramGroupDto nowProgram, string programType, string link)
        {
            if (nowProgram == null || string.IsNullOrWhiteSpace(programType))
            {
                return false;
            }
            if (programType != nowProgram.ProgramType && programType == GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL)
            {
                return true;
            }
            if (programType == GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL && link != nowProgram.Url)
            {
                return true;
            }
            return false;
        }

        private string GetScheduleUrl(string domain, int playType, int bitrate, int unitID)
        {
            if (playType == GlobalConstant.PLAY_TYPE_AUDIO)
            {
                return domain + "/Control/LiveAudio?unitId=" + unitID + "&bitrate=" + bitrate;
            }
            return domain + "/Control/LiveMedia?unitId=" + unitID;
        }

        private string GetLiveUrl(string domain, int playType, int bitrate, int unitID)
        {
            if (playType == GlobalConstant.PLAY_TYPE_AUDIO)
            {
                return domain + "/Live/LiveAudio?unitId=" + unitID + "&bitrate=" + bitrate;
            }
            return domain + "/Live/LiveMedia?unitId=" + unitID;
        }

        private string FormatSimSer(string simSer)
        {
            if (string.IsNullOrWhiteSpace(simSer))
            {
                return null;
            }
            return simSer.Substring(0, simSer.Length - 1);
        }

        private void SetForward(ProgramGroupDto program, Device device, out StartStreamDto start, out FmStartDto fmStart)
        {
            start = null;
            fmStart = null;
            if (!string.IsNullOrWhiteSpace(program.ChannelCode) || program.FmFreq > 0)
            {
                if (program.FmFreq > 0)
                {
                    fmStart = new FmStartDto();
                    fmStart.startfm = program.FmFreq;
                }
                else
                {
                    start = new StartStreamDto();
                    start.startstream = program.Url;
                }
            }
        }

        [HttpPost]
        [HttpGet]
        public SyncTimeDto SyncTime(CommandRequestDto request)
        {
            SyncTimeDto syncTime = new SyncTimeDto();
            string rsaid = request.rsaid;
            if (string.IsNullOrWhiteSpace(rsaid))
            {
                return syncTime;
            }

            using (Entities context = new Entities())
            {
                Device device = context.Device.Where(x => x.FullDeviceCode.Equals(rsaid)).FirstOrDefault();
                if (device == null)
                {
                    return syncTime;
                }
                else
                {
                    syncTime.synctime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                }
            }
            return syncTime;
        }

        public static string GetScheduleStreamUnitPath(UnitModel unit, ScheduleBO currentSchedule, Entities Context)
        {
            if (currentSchedule == null)
            {
                return unit.UnitPath;
            }
            DateTime currentDt = DateTime.Now;
            int dayOfWeek = currentDt.DayOfWeek == DayOfWeek.Sunday ? dayOfWeek = 7 : (int)currentDt.DayOfWeek;
            ScheduleDay scheduleDay = (from a in Context.ScheduleDay
                                       where a.ScheduleID == currentSchedule.ScheduleID
                                       && a.DayOfWeek == dayOfWeek
                                       select a).FirstOrDefault();
            if (scheduleDay != null)
            {
                return (from p in Context.Program
                        join u in Context.Unit on p.UnitID equals u.UnitID
                        where p.ScheduleDayID == scheduleDay.ScheduleDayID
                        && p.Status == GlobalConstant.IS_APPROVED
                        && DbFunctions.TruncateTime(p.ExecuteDate) == DbFunctions.TruncateTime(currentDt)
                        && unit.UnitPath.Contains(u.UnitPath)
                        orderby u.UnitLevel descending
                        select u.UnitPath).FirstOrDefault();
            }
            return null;
        }

        private ForwardChanel GetFwChannelBySourceID(long? sourceID, Entities context)
        {
            return (from c in context.ForwardChanel
                    join p in context.PlayingSource on c.ChanelID equals p.ForwardChannelId
                    where p.Id == sourceID
                    select c).FirstOrDefault();
        }

        [HttpGet]
        public string Encode(string deviceCode)
        {
            if (string.IsNullOrWhiteSpace(deviceCode))
            {
                return string.Empty;
            }
            return RSAUtils.Encrypt(deviceCode);
        }
    }
}
