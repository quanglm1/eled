using eStream.Common.CommonClass;

namespace eStream.Dto
{
    public class PlayingDto
    {
        public int PlayingType { get; set; }
        public int LiveSource { get; set; }
        public string PlayingSource { get; set; }
        public string PlayingSourceType { get; set; }
        public long NowLiveID { get; set; }
        public string ProgramType { get; set; }
        public string Link { get; set; }
        public string FileName { get; set; }

        public string GetPlayingTypeName()
        {
            if (PlayingType > 0)
            {
                return PlayingType == GlobalConstant.PLAYING_TYPE_LIVE ? "Trực tiếp" : "Theo lịch";
            }
            return null;
        }
        public string GetLiveSourceName()
        {
            if (LiveSource > 0)
            {
                if (LiveSource == GlobalConstant.LIVE_SOURCE_FILE)
                {
                    return "Từ file";
                }
                if (LiveSource == GlobalConstant.LIVE_SOURCE_STREAMING)
                {
                    return "Từ Microphone";
                }
                if (LiveSource == GlobalConstant.LIVE_SOURCE_VOV)
                {
                    return "Kênh chuyển tiếp";
                }
            }
            return null;
        }
    }
}