using eStream.Common.CommonObject;
using eStream.Common.CommonClass;
using eStream.Helpers.Filter;
using eStream.Models;
using Model;
using PagedList;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace eStream.Controllers
{
    public class PlayingSourceController : BaseController
    {
        private readonly Entities _context = new Entities();
        // GET: /Source/
        [BreadCrumb(ControllerName = "Thông tin nguồn", ActionName = "Danh sách", AreaName = "Thông tin")]
        public ActionResult Index()
        {
            PrepareDataSearch(_context, true);
            return View();
        }

        public static IQueryable<PlayingSourceModel> BuildPlayingSourcesQuery(Entities context, int? UnitID, long DirectoryID = 0, string SourceType = null, string SourceName = null)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            var query = context.PlayingSource.Where(x => x.Status == GlobalConstant.IS_ACTIVE);
            if (!string.IsNullOrWhiteSpace(SourceType))
            {
                var sourceType = SourceType.Trim().ToLower();
                if (sourceType == GlobalConstant.PLAYING_SOURCE_TYPE_FOLDER.ToLower())
                {
                    query = query.Where(x => x.SourceType.ToLower().Equals(sourceType));
                }
                else
                {
                    query = query.Where(x => x.SourceType.ToLower().Equals(sourceType)
                    || (x.SourceType.Equals(GlobalConstant.PLAYING_SOURCE_TYPE_FOLDER)
                    && context.FileStorage.Any(d => d.Id == x.FileId
                    && context.FileStorage.Any(f => f.DirectoryPath.Contains("/" + d.Id + "/")
                    && context.PlayingSource.Any(s => s.FileId == f.Id && s.SourceType.ToLower().Equals(sourceType))))));
                }
            }
            if (!string.IsNullOrWhiteSpace(SourceName))
            {
                var sourceName = SourceName.Trim().ToLower();
                query = query.Where(x => x.DisplayName.ToLower().Contains(sourceName));
            }
            if (DirectoryID > 0)
            {
                query = query.Where(x => x.FileId == DirectoryID || context.FileStorage.Any(f => f.Id == x.FileId && f.DirectoryId == DirectoryID));
            }
            else
            {
                query = query.Where(x => x.FileId == null || context.FileStorage.Any(f => f.Id == x.FileId && f.DirectoryId == null));
            }
            if (UnitID.GetValueOrDefault() > 0)
            {
                query = query.Where(o => o.UnitId == UnitID);
            }
            else
            {
                var root = context.Unit.Where(x => x.ParentID == null).FirstOrDefault();
                query = query.Where(o => o.UnitId == root.UnitID);
            }
            return query.OrderBy(x => x.UnitId).ThenBy(x => x.SourceType == GlobalConstant.PLAYING_SOURCE_TYPE_FOLDER ? 0 : 1)
                .ThenBy(x => x.FileId == DirectoryID ? 0 : 1).ThenByDescending(x => x.UpdateDate)
                .ThenBy(x => x.SourceName == null || x.SourceName == "" ? x.DisplayName : x.SourceName).Select(x => new PlayingSourceModel
                {
                    ID = x.Id,
                    UnitID = x.UnitId,
                    UnitName = context.Unit.Where(u => u.UnitID == x.UnitId).Select(u => u.UnitName).FirstOrDefault(),
                    SourceType = x.SourceType,
                    FileId = x.FileId,
                    FowardChannelId = x.ForwardChannelId,
                    ChannelType = x.ForwardChannelId == null ? "" : context.ForwardChanel
                .Where(c => c.ChanelID == x.ForwardChannelId)
                .Select(c => c.MediaType).FirstOrDefault(),
                    ForwardURL = x.ForwardChannelId == null ? "" : context.ForwardChanel
                .Where(c => c.ChanelID == x.ForwardChannelId)
                .Select(c => c.LinkUrl).FirstOrDefault(),
                    Name = x.SourceName == null || x.SourceName == "" ? x.DisplayName : x.SourceName,
                    Ready = (x.Duration != null && x.Duration > 0) || x.SourceType == GlobalConstant.PLAYING_SOURCE_TYPE_CHANNEL
                    || x.SourceType == GlobalConstant.PLAYING_SOURCE_TYPE_FOLDER,
                    Duration = x.Duration,
                    UpdateDate = x.UpdateDate
                });
        }

        public PartialViewResult SearchSource(int? UnitID, long DirectoryID = 0, string SourceType = null, string SourceName = null, int page = 1)
        {
            var query = BuildPlayingSourcesQuery(_context, UnitID, DirectoryID, SourceType, SourceName);

            PagedList<PlayingSourceModel> paginate = new PagedList<PlayingSourceModel>(query, page, GlobalConstant.PAGE_SIZE);
            ViewData["listSource"] = paginate;
            ViewBag.SourceType = SourceType;
            ViewBag.SourceName = SourceName;
            ViewBag.DirectoryID = DirectoryID;
            ViewBag.UnitID = UnitID;
            return PartialView("_LstSource");
        }

        private PlayingSourceModel GetAndCheckPlayingSource(long? id)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            var model = _context.PlayingSource.Where(x => x.Id == id && x.Status != GlobalConstant.IS_NOT_ACTIVE).Select(x => new PlayingSourceModel
            {
                ID = x.Id,
                UnitID = x.UnitId,
                UnitName = _context.Unit.Where(u => u.UnitID == x.UnitId).Select(u => u.UnitName).FirstOrDefault(),
                SourceType = x.SourceType,
                FileId = x.FileId,
                FowardChannelId = x.ForwardChannelId,
                Name = x.DisplayName,
                SourceName = x.SourceName,
                UpdateDate = x.UpdateDate
            }).FirstOrDefault();
            if (model == null)
            {
                throw new BusinessException("Không tồn tài nguồn đã chọn");
            }
            if (model.UnitID > 0)
            {
                if (model.UnitID != user.UnitID)
                {
                    throw new BusinessException("Bạn không có quyền quản lý nguồn của nguồn đơn vị khác");
                }
            }
            return model;
        }

        public PartialViewResult OpenAddOrEditFolder(long? id, long directoryId = 0)
        {
            var model = new FolderModel
            {
                DirectoryID = directoryId
            };
            if (id.HasValue && id > 0)
            {
                UserInfoBO user = SessionManager.GetUserInfoBO();
                var source = GetAndCheckPlayingSource(id);
                model.ID = source.ID;
                model.Name = source.Name;
                var folder = _context.FileStorage.Find(source.FileId);
                if (folder == null)
                {
                    throw new BusinessException("Không tồn tài nguồn đã chọn");
                }
                model.DirectoryID = folder.DirectoryId.GetValueOrDefault();
            }
            return PartialView("_Folder", model);
        }

        public PartialViewResult OpenAddOrEditSource(long? id)
        {
            var model = new PlayingSourceModel();
            if (id.HasValue && id > 0)
            {
                UserInfoBO user = SessionManager.GetUserInfoBO();
                model = GetAndCheckPlayingSource(id);
            }
            return PartialView("_Source", model);
        }

        public static string GetFullFilePath(string filePath, string fileName)
        {
            var path = GlobalConstant.MEDIA_FOLDER + filePath;
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
            return path + "/" + fileName;
        }

        public JsonResult GetFolder(long id)
        {
            if (id > 0)
            {
                var directory = _context.FileStorage.Find(id);
                if (directory != null && directory.DirectoryId != null && directory.FileType == GlobalConstant.PLAYING_SOURCE_TYPE_FOLDER)
                {
                    return Json(directory.DirectoryId, JsonRequestBehavior.AllowGet);
                }
            }
            return Json("", JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult UpdateSourceName(PlayingSourceModel source)
        {
            if (ModelState.IsValid)
            {
                var entity = _context.PlayingSource.Find(source.ID);
                if (entity == null)
                {
                    throw new BusinessException("Dữ liệu không hợp lệ");
                }
                entity.SourceName = source.SourceName;
                _context.SaveChanges();
                return Json("Cập nhật dữ liệu thành công", JsonRequestBehavior.AllowGet);
            }
            else
            {
                throw new BusinessException("Dữ liệu không hợp lệ");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult SaveFolder(FolderModel source)
        {
            string msg;
            PlayingSource entity = null;
            if (ModelState.IsValid)
            {
                UserInfoBO user = SessionManager.GetUserInfoBO();
                var now = DateTime.Now;
                var filePath = "" + now.Year + "/" + now.Month + "/"
                    + now.Day + "/" + user.UnitID;
                var ts = DateTimeOffset.Now.ToUnixTimeMilliseconds();
                var fileName = ts + Guid.NewGuid().ToString();
                if (source.DirectoryID > 0)
                {
                    var directory = _context.FileStorage.Find(source.DirectoryID);
                    if (directory != null)
                    {
                        filePath = directory.FilePath + "/" + directory.SafeFileName;
                    }
                }
                if (source.ID > 0)
                {
                    entity = _context.PlayingSource.Where(x => x.Id == source.ID && x.Status == GlobalConstant.IS_ACTIVE).FirstOrDefault();
                    if (entity == null)
                    {
                        throw new BusinessException("Không tồn tại nguồn đã chọn");
                    }
                    if (user.UnitID != entity.UnitId)
                    {
                        throw new BusinessException("Bạn không có quyền quản lý nguồn của đơn vị khác");
                    }
                    var fullFilePath = GetFullFilePath(filePath, fileName);
                    if (_context.FileStorage.Any(x => x.FilePath == fullFilePath))
                    {
                        throw new BusinessException("Thư mục đã tồn tại, vui lòng chọn tên thư mục khác");
                    }
                    entity.DisplayName = source.Name;
                    var folder = _context.FileStorage.Where(x => x.Id == entity.FileId).FirstOrDefault();
                    if (folder == null)
                    {
                        string dirPath = null;
                        if (source.DirectoryID.HasValue)
                        {
                            var directory = _context.FileStorage.Find(source.DirectoryID);
                            if (directory.FileType != GlobalConstant.PLAYING_SOURCE_TYPE_FOLDER)
                            {
                                throw new BusinessException("Thư mục không tồn tại");
                            }
                            dirPath = (string.IsNullOrWhiteSpace(directory.DirectoryPath) ? "/" : directory.DirectoryPath) + source.DirectoryID + "/";
                        }
                        Directory.CreateDirectory(fullFilePath);
                        folder = new FileStorage
                        {
                            FileName = source.Name,
                            FilePath = filePath,
                            SafeFileName = fileName,
                            FileType = GlobalConstant.PLAYING_SOURCE_TYPE_FOLDER,
                            Status = GlobalConstant.IS_ACTIVE,
                            DirectoryId = source.DirectoryID,
                            DirectoryPath = dirPath
                        };
                        _context.FileStorage.Add(folder);
                        _context.SaveChanges();
                        entity.FileId = folder.Id;
                    }
                    else
                    {
                        folder.FileName = source.Name;
                    }

                    msg = "Cập nhật nguồn thành công";
                }
                else
                {
                    Directory.CreateDirectory(GetFullFilePath(filePath, fileName));
                    var folder = new FileStorage
                    {
                        FileName = source.Name,
                        FilePath = filePath,
                        SafeFileName = fileName,
                        FileType = GlobalConstant.PLAYING_SOURCE_TYPE_FOLDER,
                        Status = GlobalConstant.IS_ACTIVE,
                        DirectoryId = source.DirectoryID
                    };
                    _context.FileStorage.Add(folder);
                    _context.SaveChanges();
                    entity = new PlayingSource
                    {
                        SourceType = GlobalConstant.PLAYING_SOURCE_TYPE_FOLDER,
                        DisplayName = source.Name,
                        UnitId = user.UnitID.GetValueOrDefault(),
                        CreateDate = DateTime.Now,
                        UpdateDate = DateTime.Now,
                        CreateId = user.UserID,
                        UpdateId = user.UserID,
                        FileId = folder.Id,
                        Status = GlobalConstant.IS_ACTIVE
                    };
                    _context.PlayingSource.Add(entity);
                    msg = "Thêm mới nguồn thành công";
                }
                _context.SaveChanges();
                return Json(msg, JsonRequestBehavior.AllowGet);
            }
            else
            {
                throw new BusinessException("Dữ liệu không hợp lệ");
            }
        }

        private bool IsExeFile(Stream stream)
        {
            var twoBytes = new byte[2];
            stream.Read(twoBytes, 0, 2);

            return Encoding.UTF8.GetString(twoBytes) == "MZ";
        }

        [HttpPost]
        public JsonResult SaveFile(FileStorageModel model)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            var ts = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            var fileName = ts + Guid.NewGuid().ToString();
            var upload = model.File;
            var now = DateTime.Now;
            var filePath = "" + now.Year + "/" + now.Month + "/"
                + now.Day + "/" + user.UnitID;
            var dirPath = "";
            if (model.DirectoryId > 0)
            {
                var directory = _context.FileStorage.Find(model.DirectoryId);
                if (directory != null)
                {
                    filePath = directory.FilePath + "/" + directory.SafeFileName;
                    dirPath = (string.IsNullOrWhiteSpace(directory.DirectoryPath) ? "/" : directory.DirectoryPath) + directory.Id + "/";
                }
            }
            if (upload != null && upload.ContentLength > 0)
            {
                var uploadFileName = upload.FileName;
                var extFileName = Path.GetExtension(uploadFileName).Substring(1);
                var types = (GlobalConstant.AUDIO_FILE_TYPES + "," + GlobalConstant.MEDIA_FILE_TYPES).Split(',');
                if (!types.Contains(extFileName))
                {
                    throw new BusinessException(string.Format("Định dạng file tải lên không hợp lệ, hệ thống chỉ cho phép các loại file {0}",
                        string.Join(", ", types)));
                }
                var safeFileName = fileName + "." + extFileName;
                if (IsExeFile(upload.InputStream))
                {
                    throw new BusinessException("File tải lên không hợp lệ");
                }
                string mimeType = MimeMapping.GetMimeMapping(upload.FileName);
                string fileType = mimeType.StartsWith("video") ? GlobalConstant.PLAYING_SOURCE_TYPE_VIDEO
                    : mimeType.StartsWith("audio") ? GlobalConstant.PLAYING_SOURCE_TYPE_AUDIO : GlobalConstant.PLAYING_SOURCE_TYPE_DOC;
                var fullFilePath = GetFullFilePath(filePath, safeFileName);
                upload.SaveAs(fullFilePath);
                var file = new FileStorage
                {
                    DirectoryId = model.DirectoryId,
                    FileName = uploadFileName,
                    FilePath = filePath,
                    DirectoryPath = dirPath,
                    SafeFileName = safeFileName,
                    Status = GlobalConstant.IS_ACTIVE,
                    ContentType = mimeType,
                    FileType = fileType,
                    FileSize = upload.ContentLength,
                };
                _context.FileStorage.Add(file);
                _context.SaveChanges();
                var entity = new PlayingSource
                {
                    SourceType = fileType,
                    DisplayName = upload.FileName,
                    SourceName = model.Title,
                    UnitId = user.UnitID.GetValueOrDefault(),
                    CreateDate = DateTime.Now,
                    UpdateDate = DateTime.Now,
                    CreateId = user.UserID,
                    UpdateId = user.UserID,
                    FileId = file.Id,
                    Status = GlobalConstant.IS_ACTIVE
                };
                if (entity.SourceType == GlobalConstant.PLAYING_SOURCE_TYPE_AUDIO || entity.SourceType == GlobalConstant.PLAYING_SOURCE_TYPE_VIDEO)
                {
                    entity.Duration = ScheduleUlti.GetDuration(fullFilePath);
                }
                _context.PlayingSource.Add(entity);
                _context.SaveChanges();
                if (entity.SourceType == GlobalConstant.PLAYING_SOURCE_TYPE_DOC)
                {
                    Task.Factory.StartNew(() => CreateVideoForImage(fullFilePath, entity.Id));
                }
                return Json("Tải file thành công");
            }
            else
            {
                throw new BusinessException("File tải lên không hợp lệ");
            }
        }

        private void CreateVideoForImage(string filePath, long playingSourceId)
        {
            var videoPath = ScheduleUlti.ImageToMp4(filePath);
            using (Entities context = new Entities())
            {
                var entity = context.PlayingSource.Find(playingSourceId);
                if (entity != null)
                {
                    entity.SplitedFolder = videoPath;
                    entity.Duration = GlobalConstant.VIDEO_IMAGE_SECONDS;
                    context.SaveChanges();
                }
            }
        }

        [HttpPost]
        public JsonResult SaveVoice(VoiceModel model)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            var entity = new PlayingSource
            {
                SourceType = GlobalConstant.PLAYING_SOURCE_TYPE_VOICE,
                DisplayName = model.DirectoryId.GetValueOrDefault() > 0 ? model.DirectoryId.ToString() : "temp",
                SourceName = model.Title,
                UnitId = user.UnitID.GetValueOrDefault(),
                CreateDate = DateTime.Now,
                UpdateDate = DateTime.Now,
                CreateId = user.UserID,
                UpdateId = user.UserID,
                FileId = null,
                Status = GlobalConstant.IS_NOT_ACTIVE
            };
            _context.PlayingSource.Add(entity);
            _context.SaveChanges();
            var isSuccess = VbeeController.ConvertTextAsync(model.Text, model.Voice, model.Rate, entity.Id, "source");
            if (!isSuccess)
            {
                throw new BusinessException("Chuyển đổi Text sang Audio thất bại, vui lòng kiểm tra lại");
            }
            return Json(entity.Id, JsonRequestBehavior.AllowGet);
        }

        public JsonResult CheckConvertText(long sourceID)
        {
            var source = _context.PlayingSource.Find(sourceID);
            if (source == null)
            {
                throw new BusinessException("Dữ liệu không hợp lệ");
            }
            var res = source.Duration.HasValue && !string.IsNullOrWhiteSpace(source.SplitedFolder) ? 0 : GlobalConstant.IS_ACTIVE;
            return Json(res, JsonRequestBehavior.AllowGet);
        }

        public JsonResult Delete(long id)
        {
            UserInfoBO user = SessionManager.GetUserInfoBO();
            PlayingSource source = _context.PlayingSource.Find(id);
            if (source == null)
            {
                throw new BusinessException("Không tồn tại nguồn đã chọn");
            }
            if (user.UnitID != source.UnitId)
            {
                throw new BusinessException("Bạn không có quyền quản lý nguồn của nguồn khác");
            }
            source.Status = GlobalConstant.IS_NOT_ACTIVE;
            if (source.ForwardChannelId.HasValue)
            {
                var channel = _context.ForwardChanel.Find(source.ForwardChannelId);
                channel.Status = GlobalConstant.IS_NOT_ACTIVE;
            }
            if (source.FileId.HasValue)
            {
                var file = _context.FileStorage.Find(source.FileId);
                file.Status = GlobalConstant.IS_NOT_ACTIVE;
            }
            _context.SaveChanges();
            return Json("Xóa nguồn thành công", JsonRequestBehavior.AllowGet);
        }

        public FileResult Download(long FileID, int play = 0)
        {
            var att = this._context.FileStorage.Find(FileID);
            if (att == null)
            {
                throw new BusinessException("Dữ liệu không hợp lệ");
            }
            var filePath = GetFullFilePath(att.FilePath, att.SafeFileName);
            byte[] fileData = System.IO.File.ReadAllBytes(filePath);
            if (play == GlobalConstant.IS_ACTIVE)
            {
                string mimeType = MimeMapping.GetMimeMapping(filePath);
                return File(fileData, mimeType, att.FileName);
            }
            return File(fileData, System.Net.Mime.MediaTypeNames.Application.Octet, att.FileName);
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