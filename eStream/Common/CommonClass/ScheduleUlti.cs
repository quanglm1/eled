using eStream.Common.CommonObject;
using NLog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;

namespace eStream.Common.CommonClass
{
    public class SplitFile
    {
        public double Duration { get; set; }
        public long NumFile { get; set; }
    }
    public class ScheduleUlti
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        public static BroadcastInfo SplitFiles(List<string> listPath, int playType)
        {
            foreach (var filePath in listPath)
            {
                if (!File.Exists(filePath))
                {
                    throw new BusinessException(string.Format("File {0} không tồn tại", filePath));
                }
            }
            string tempFile = Guid.NewGuid().ToString() + ".txt";
            string tempFolderName = DateTimeOffset.Now.ToUnixTimeMilliseconds() + Guid.NewGuid().ToString();
            string tempFolder = GlobalConstant.MEDIA_FOLDER + tempFolderName;
            Directory.CreateDirectory(tempFolder);
            string tempPath = tempFolder + "/" + tempFile;
            var newFilePaths = new List<string>
            {
            };
            newFilePaths.AddRange(listPath);
            File.WriteAllLines(tempPath, newFilePaths.Select(x => string.Format("file 'file:{0}'", x.Replace("\\", "/"))).ToArray());
            var ext = playType == GlobalConstant.PLAY_TYPE_AUDIO ? GlobalConstant.CHUNK_SUFFIX : GlobalConstant.CHUNK_VIDEO_SUFFIX;
            var duration = playType == GlobalConstant.PLAY_TYPE_AUDIO ? GlobalConstant.CHUNK_DURATION : GlobalConstant.CHUNK_DURATION_VIDEO;
            var prefix = playType == GlobalConstant.PLAY_TYPE_AUDIO ? GlobalConstant.CHUNK_PREFIX : GlobalConstant.CHUNK_PREFIX_VIDEO;
            string rtp = string.Format("-f concat -safe 0 -i \"{0}\" -codec: copy -start_number 0 -hls_time {1}" +
                " -hls_segment_filename \"{2}/{3}%d{4}\"" +
                " -hls_list_size 0 -f hls \"{2}/playlist.m3u8\"", tempPath, duration, tempFolder, prefix, ext);
            if (playType == GlobalConstant.PLAY_TYPE_AUDIO)
            {
                var format = ext.Substring(1);
                rtp = string.Format("-f concat -safe 0 -i \"{0}\" -f segment -segment_list \"{1}/playlist.m3u8\" -segment_time {2} " +
                    "-segment_format {3} \"{1}/{4}%d{5}\"", tempPath, tempFolder, duration, format, prefix, ext);
            }
            var psi = new ProcessStartInfo(@"ffmpeg.exe")
            {
                Arguments = rtp,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            Process p = Process.Start(psi);
            p.WaitForExit();

            var splitFile = GetSplitFile(tempFolder);
            var bi = new BroadcastInfo
            {
                Duration = splitFile.Duration,
                NumberOfSplitFile = splitFile.NumFile,
                TempFolder = tempFolderName
            };

            return bi;
        }

        public static void WavToAac(string path, string name)
        {
            var psi = new ProcessStartInfo(@"ffmpeg.exe")
            {
                Arguments = "-i " + path + "/wav/" + name + ".wav -acodec aac " + path + "/aac/" + name + ".aac",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            Process p = Process.Start(psi);
            p.WaitForExit();
        }

        public static double GetDuration(string path)
        {
            var psi = new ProcessStartInfo(@"ffprobe.exe")
            {
                Arguments = "-i \"" + path + "\" -show_entries format=duration -v quiet -of csv=\"p = 0\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            };
            Process p = Process.Start(psi);
            string line = p.StandardOutput.ReadToEnd().Replace(',', '.');
            double.TryParse(line, NumberStyles.Any, CultureInfo.InvariantCulture, out double duration);
            p.WaitForExit();
            return duration;
        }

        public static List<string> ReadPlayListFile(string folderPath)
        {
            string path = GlobalConstant.MEDIA_FOLDER + folderPath + "/" + "playlist.m3u8";
            string[] lines = File.ReadAllLines(path);
            return lines.Where(x => x.StartsWith("#EXTINF")).ToList();
        }
        public static List<string> ReadPlayListChanel(string ForwardChanelUrl)
        {
            string[] lines = File.ReadAllLines(ForwardChanelUrl);
            return lines.Where(x => x.StartsWith("#EXTINF")).ToList();
        }

        public static SplitFile GetSplitFile(string tempPath)
        {
            string playlist = string.Format("{0}\\playlist.m3u8", tempPath);
            double duration = 0;
            long fileCount = 0;
            string[] lines = File.ReadAllLines(playlist);
            foreach (var line in lines)
            {
                if (line.StartsWith("#EXTINF"))
                {
                    string dur = line.Split(':')[1].TrimEnd(',').Replace(',', '.');
                    duration += double.Parse(dur, NumberStyles.Any, CultureInfo.InvariantCulture);
                    fileCount++;
                }
            }
            return new SplitFile
            {
                Duration = duration,
                NumFile = fileCount
            };
        }
        public static string CombineVideos(List<string> filePaths)
        {
            if (filePaths == null || !filePaths.Any())
            {
                return string.Empty;
            }
            foreach (var filePath in filePaths)
            {
                if (!File.Exists(filePath))
                {
                    throw new BusinessException(string.Format("File {0} không tồn tại", filePath));
                }
            }
            string tempFile = Guid.NewGuid().ToString() + ".txt";
            string tempFolder = GlobalConstant.MEDIA_FOLDER + Guid.NewGuid().ToString();
            Directory.CreateDirectory(tempFolder);
            string tempPath = tempFolder + "/" + tempFile;
            var newVideoFile = tempFolder + "/" + Guid.NewGuid().ToString() + ".mp4";
            File.WriteAllLines(tempPath, filePaths.Select(x => string.Format("file 'file:{0}'", x.Replace("\\", "/"))).ToArray());
            string rtp = string.Format("-f concat -safe 0 -i {0} -c copy {1}", tempPath, newVideoFile);
            var psi = new ProcessStartInfo(@"ffmpeg.exe")
            {
                Arguments = rtp,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            Process p = Process.Start(psi);
            p.WaitForExit();

            return newVideoFile;
        }

        public static string ImageToMp4(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new BusinessException(string.Format("File {0} không tồn tại", filePath));
            }
            string tempFolder = GlobalConstant.MEDIA_FOLDER + Guid.NewGuid().ToString();
            Directory.CreateDirectory(tempFolder);
            var newVideoFile = tempFolder + "/" + Guid.NewGuid().ToString() + ".mp4";
            string rtp = string.Format("-loop 1 -i {0} -preset:v ultrafast -c:v libx264 -t {1} -pix_fmt yuv420p -vf scale=1920:1080 {2}", filePath, GlobalConstant.VIDEO_IMAGE_SECONDS, newVideoFile);
            var psi = new ProcessStartInfo(@"ffmpeg.exe")
            {
                Arguments = rtp,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            Process p = Process.Start(psi);
            p.WaitForExit();

            return newVideoFile;
        }
    }
}