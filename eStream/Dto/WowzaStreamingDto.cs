using System.Collections.Generic;

namespace eStream.Dto
{
    public class WowzaStreamingDto
    {
        public int UnitId { get; set; }
        public string UnitName { get; set; }
        public List<ProgramStream> Programs { get; set; }
    }

    public class ProgramStream
    {
        public int Duration { get; set; }
        public string ProgramType { get; set; }
        public List<string> FilePaths { get; set; }
    }
}