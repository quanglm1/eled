using eStream.Common.CommonClass;
using eStream.Dto;
using Model;
using Newtonsoft.Json;
using NLog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Web.Http;

namespace eStream.Controllers
{
    public class VbeeController : ApiController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        [HttpPost]
        [HttpGet]
        public bool GetProgramFile(int id, VbeeFileDto request)
        {
            if (request != null && request.status == "SUCCESS" && !string.IsNullOrWhiteSpace(request.audio_link))
            {
                if (request.app_id != GlobalConstant.VBEE_APPLICATION_ID)
                {
                    return false;
                }
                try
                {
                    DownloadProgram(id, request.audio_link);
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "error when download program file");
                    Logger.Error(ex.Message);
                    Logger.Error(ex.StackTrace);
                    Logger.Error("ID: " + id);
                    Logger.Error("Link: " + request.audio_link);
                    Logger.Error(JsonConvert.SerializeObject(request));
                    return false;
                }
            }
            return true;
        }

        [HttpPost]
        [HttpGet]
        public bool GetLiveFile(int id, VbeeFileDto request)
        {
            if (request != null && request.status == "SUCCESS" && !string.IsNullOrWhiteSpace(request.audio_link))
            {
                if (request.app_id != GlobalConstant.VBEE_APPLICATION_ID)
                {
                    return false;
                }
                try
                {
                    DownloadLive(id, request.audio_link);
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "error when download file live");
                    Logger.Error(ex.Message);
                    Logger.Error(ex.StackTrace);
                    Logger.Error("ID: " + id);
                    Logger.Error("Link: " + request.audio_link);
                    Logger.Error(JsonConvert.SerializeObject(request));
                    return false;
                }
            }
            return true;
        }

        [HttpPost]
        [HttpGet]
        public bool GetSourceFile(long id, VbeeFileDto request)
        {
            if (request != null && request.status == "SUCCESS" && !string.IsNullOrWhiteSpace(request.audio_link))
            {
                if (request.app_id != GlobalConstant.VBEE_APPLICATION_ID)
                {
                    return false;
                }
                try
                {
                    DownloadSource(id, request.audio_link);
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "error when download file source");
                    Logger.Error(ex.Message);
                    Logger.Error(ex.StackTrace);
                    Logger.Error("ID: " + id);
                    Logger.Error("Link: " + request.audio_link);
                    Logger.Error(JsonConvert.SerializeObject(request));
                    return false;
                }
            }
            return true;
        }

        public void DownloadProgram(int programID, string link)
        {
            using (var _context = new Entities())
            {
                string fileName = Guid.NewGuid().ToString() + ".mp3";
                var program = _context.Program.Find(programID);
                ScheduleDay objScheduleDay = _context.ScheduleDay.Find(program.ScheduleDayID);
                string filePath = GlobalConstant.MEDIA_FOLDER + program.UnitID.ToString() + "/" +
                    objScheduleDay.ScheduleID.ToString() + "/" + Guid.NewGuid().ToString();
                //Check whether Directory (Folder) exists.
                if (!Directory.Exists(filePath))
                {
                    //If Directory (Folder) does not exists. Create it.
                    Directory.CreateDirectory(filePath);
                }
                GlobalCommon.DownloadFile(link, filePath + "/" + fileName);
                program.FileUrl = filePath;
                program.FileName = fileName;
                program.Duration = ScheduleUlti.GetDuration(program.FileUrl + "/" + program.FileName);
                _context.SaveChanges();
            }
        }

        public void DownloadSource(long sourceID, string link)
        {
            using (var _context = new Entities())
            {
                string fileName = Guid.NewGuid().ToString() + ".mp3";
                var source = _context.PlayingSource.Find(sourceID);
                var now = DateTime.Now;
                var filePath = "" + now.Year + "/" + now.Month + "/" + now.Day + "/" + source.UnitId;
                var fullFilePath = PlayingSourceController.GetFullFilePath(filePath, fileName);
                GlobalCommon.DownloadFile(link, fullFilePath);
                var file = new FileStorage
                {
                    FileName = fileName,
                    FilePath = filePath,
                    SafeFileName = fileName,
                    Status = GlobalConstant.IS_ACTIVE,
                    ContentType = "audio/mpeg",
                    FileType = "mp3",
                    FileSize = new FileInfo(fullFilePath).Length,
                };
                long directoryId = 0;
                if (long.TryParse(source.DisplayName, out directoryId))
                {
                    file.DirectoryId = directoryId;
                    var dirPath = "";
                    if (directoryId > 0)
                    {
                        var directory = _context.FileStorage.Find(directoryId);
                        if (directory != null)
                        {
                            filePath = directory.FilePath + "/" + directory.SafeFileName;
                            dirPath = (string.IsNullOrWhiteSpace(directory.DirectoryPath) ? "/" : directory.DirectoryPath) + directory.Id + "/";
                            file.DirectoryPath = dirPath;
                        }
                    }
                }
                _context.FileStorage.Add(file);
                _context.SaveChanges();
                source.DisplayName = fileName;
                source.FileId = file.Id;
                source.Status = GlobalConstant.IS_ACTIVE;
                source.Duration = ScheduleUlti.GetDuration(filePath + "/" + fileName);
                _context.SaveChanges();
            }
        }

        public void DownloadLive(long liveFileID, string link)
        {
            using (var _context = new Entities())
            {
                string fileName = Guid.NewGuid().ToString() + ".mp3";
                var liveFile = _context.LiveFile.Find(liveFileID);
                var live = _context.Live.Find(liveFile.LiveID);
                string filePath = GlobalConstant.MEDIA_FOLDER +
                    live.UnitID.ToString() + "/" + "Live" + "/" + live.LiveID.ToString() + "/" + Guid.NewGuid().ToString();
                //Check whether Directory (Folder) exists.
                if (!Directory.Exists(filePath))
                {
                    //If Directory (Folder) does not exists. Create it.
                    Directory.CreateDirectory(filePath);
                }
                GlobalCommon.DownloadFile(link, filePath + "/" + fileName);
                liveFile.FileUrl = filePath;
                liveFile.FileName = fileName;
                liveFile.Duration = ScheduleUlti.GetDuration(filePath + "/" + fileName);
                _context.SaveChanges();
            }
        }

        public static bool ConvertTextAsync(string text, string voice, double rate, long id, string typeFile = "live")
        {
            try
            {
                using (HttpClient client = new HttpClient())
                {
                    string url = GlobalConstant.VBEE_URL_CALLBACK + "/api/Vbee/";
                    if (typeFile == "pro")
                    {
                        url += "GetProgramFile/" + id;
                    }
                    else if (typeFile == "source")
                    {
                        url += "GetSourceFile/" + id;
                    }
                    else
                    {
                        url += "GetLiveFile/" + id;
                    }
                    var values = new Dictionary<string, object>
                {
                    { "input_text",  text },
                    { "dictionary_id", GlobalConstant.VBEE_DICTIONARY_ID },
                    { "app_id", GlobalConstant.VBEE_APPLICATION_ID },
                    { "voice_code", voice },
                    { "speed_rate",  rate.ToString() },
                    { "audio_type",  "mp3" },
                    { "bitrate", 128},
                    { "callback_url",  url }
                };
                    var content = JsonConvert.SerializeObject(values);
                    client.DefaultRequestHeaders.Accept.Clear();
                    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", GlobalConstant.VBEE_AUTH_TOKEN);
                    var httpContent = new StringContent(content, System.Text.Encoding.UTF8, "application/json");
                    var response = client.PostAsync(GlobalConstant.VBEE_CONVERT_API, httpContent).Result;
                    if (response.IsSuccessStatusCode)
                    {
                        var responseString = response.Content.ReadAsStringAsync().Result;
                        var data = JsonConvert.DeserializeObject<VbeeConvertDto>(responseString);
                        if (data.status_code == 0)
                        {
                            return true;
                        }
                    }
                    return false;

                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "error when convert text to voice");
                return false;
            }
        }
    }
}
