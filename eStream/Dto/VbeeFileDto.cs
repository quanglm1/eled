using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace eStream.Dto
{
    public class VbeeFileDto
    {
        public string request_id { get; set; }
        public string app_id { get; set; }
        public int program_id { get; set; }
        public string status { get; set; }
        public string message { get; set; }
        public string audio_link { get; set; }
    }
}