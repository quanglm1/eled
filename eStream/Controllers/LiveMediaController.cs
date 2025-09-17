using eStream.Common.CommonClass;
using eStream.Common.CommonObject;
using eStream.Helpers.Filter;
using eStream.Models;
using Model;
using PagedList;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;
using System.IO.Compression;
using NLog;
using System.Data.SqlClient;

namespace eStream.Controllers
{
    public partial class LiveController
    {
        public PartialViewResult PrepareSource(long liveId, int PlayType = GlobalConstant.PLAY_TYPE_AUDIO)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            var live = _context.Live.Find(liveId);
            if (live == null)
            {
                throw new BusinessException("Không tồn tại chương trình phát");
            }
            ViewData["live"] = live;
            if (PlayType == GlobalConstant.PLAY_TYPE_AUDIO)
            {
                ViewData["PlayingSources"] = GlobalCommon.PlayingSourceTypesAudio();
            }
            else
            {
                ViewData["PlayingSources"] = GlobalCommon.PlayingSourceTypesMedia();
            }
            PrepareDataSearch(_context, true);
            ViewData["choiceUnit"] = "choiceUnitSource";
            return PartialView("_AddSource");
        }

        public PartialViewResult ListPlayingSources(int LiveID, int UnitID = 0, long DirectoryID = 0, string SourceType = null, string SourceName = null, int page = 1)
        {
            var user = SessionManager.GetUserInfoBO();
            var live = _context.Live.Find(LiveID);
            var sourceTypes = new List<string> { GlobalConstant.PLAYING_SOURCE_TYPE_VIDEO, GlobalConstant.PLAYING_SOURCE_TYPE_DOC,
                GlobalConstant.PLAYING_SOURCE_TYPE_FOLDER };
            var channelType = GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL_MEDIA;
            if (live.PlayType == GlobalConstant.PLAY_TYPE_AUDIO)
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
                && !_context.LiveFile.Any(x => x.LiveID == LiveID
                && x.PlayingSourceID == p.ID)
                && p.UnitID == UnitID && p.Ready);
            if (SourceType == GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL)
            {
                query = query.Where(x => x.ChannelType == channelType);
            }
            PagedList<PlayingSourceModel> paginate = new PagedList<PlayingSourceModel>(query, page, GlobalConstant.PAGE_SIZE);
            ViewData["listSource"] = paginate;
            ViewBag.LiveID = LiveID;
            ViewBag.SourceType = SourceType;
            ViewBag.SourceName = SourceName;
            ViewBag.DirectoryID = DirectoryID;
            ViewBag.UnitID = UnitID;
            return PartialView("_LstSource");
        }

        [HttpPost]
        public JsonResult AddSource(long LiveID, List<long> SourceIds)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            var live = _context.Live.Find(LiveID);
            if (live.Status >= GlobalConstant.LIVE_PLAYING)
            {
                throw new BusinessException("Bạn không được phép lên lịch các chương trình đang phát");
            }
            if (SourceIds.Count == 0)
            {
                throw new BusinessException("Vui lòng chọn nguồn phát");
            }
            live.IsChangeFile = GlobalConstant.IS_ACTIVE;
            int max = _context.LiveFile.Where(x => x.LiveID == LiveID).Count();
            var sources = _context.PlayingSource.Where(x => SourceIds.Contains(x.Id)).ToList();
            foreach (var source in sources)
            {
                var channelType = GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL_MEDIA;
                var sourceTypes = new List<string> { GlobalConstant.PLAYING_SOURCE_TYPE_VIDEO, GlobalConstant.PLAYING_SOURCE_TYPE_DOC };
                if (live.PlayType == GlobalConstant.PLAY_TYPE_AUDIO)
                {
                    channelType = GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL_AUDIO;
                    sourceTypes = new List<string> { GlobalConstant.PLAYING_SOURCE_TYPE_AUDIO, GlobalConstant.PLAYING_SOURCE_TYPE_FOLDER };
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
                        throw new BusinessException("Chỉ hỗ trợ nguồn phát âm thanh");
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
                var entity = new LiveFile
                {
                    LiveID = LiveID,
                    PlayingSourceID = source.Id,
                    FileName = fileName,
                    Status = GlobalConstant.IS_DRAF,
                    FileUrl = string.IsNullOrWhiteSpace(filePath) ? null : GlobalConstant.MEDIA_FOLDER + filePath,
                    ProgramType = source.SourceType,
                    Title = source.SourceName,
                    CreatedUser = user.UserName,
                    CreatedDate = DateTime.Now,
                    Duration = source.Duration,
                    ForwardUrl = channelUrl,
                    NumberOrder = ++max
                };
                if (source.SourceType == GlobalConstant.PLAYING_SOURCE_TYPE_DOC)
                {
                    entity.Duration = null;
                    entity.SplitedFolder = null;
                }
                _context.LiveFile.Add(entity);
            }
            _context.SaveChanges();
            return Json("Thêm nguồn phát thành công", JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult RemoveSource(long LiveID, long SourceId)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            var live = _context.Live.Find(LiveID);
            if (live.Status >= GlobalConstant.LIVE_PLAYING)
            {
                throw new BusinessException("Bạn không được phép lên lịch các chương trình đang phát");
            }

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

            var liveFile = _context.LiveFile.Where(x => x.LiveID == LiveID
                && x.PlayingSourceID == SourceId).FirstOrDefault();
            if (liveFile != null)
            {
                live.IsChangeFile = GlobalConstant.IS_ACTIVE;
                _context.LiveFile.Remove(liveFile);
                _context.SaveChanges();
            }
            return Json("Bỏ nguồn phát thành công", JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult AddLoop(long LiveFileID, int? numberLoop)
        {
            var program = _context.LiveFile.Find(LiveFileID);
            if (program == null)
            {
                throw new BusinessException("Không tồn tại chương trình phát");
            }
            var live = _context.Live.Find(program.LiveID);
            if (live.Status >= GlobalConstant.LIVE_PLAYING)
            {
                throw new BusinessException("Chương trình đang phát");
            }
            if (program.ProgramType == GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL || program.ProgramType == GlobalConstant.PLAYING_SOURCE_TYPE_DOC)
            {
                program.Duration = 60 * numberLoop;
            }
            else
            {
                program.LoopCount = numberLoop;
            }
            live.IsChangeFile = GlobalConstant.IS_ACTIVE;
            live.Status = GlobalConstant.LIVE_DRAFF;
            _context.SaveChanges();
            return Json("Cập nhật thông tin phát thành công", JsonRequestBehavior.AllowGet);
        }
    }
}