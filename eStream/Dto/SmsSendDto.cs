using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace eStream.Dto
{
    public class SmsSendDto : CommandDto
    {
        public string sendsms { get; set; }
    }
}