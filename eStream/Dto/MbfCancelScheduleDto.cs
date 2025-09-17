using eStream.Common.CommonClass;
using Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace eStream.Dto
{
    public class MbfCancelScheduleDto
    {
        public long rec_id { get; set; }
        public int play_type { get; set; }
        public string rec_receipt_code { get; set; }
        public int rec_play_mode { get; set; }
        public string rec_play_start { get; set; }
        public string rec_play_expire { get; set; }
        public int rec_receipt_id { get; set; }
        public void SetUnitID(Entities context)
        {
            if (string.IsNullOrWhiteSpace(rec_receipt_code))
            {
                rec_receipt_id = 0;
                return;
            }
            var code = rec_receipt_code.Trim().ToLower();
            var unit = context.Unit.Where(x => x.Status == GlobalConstant.IS_ACTIVE && x.UnitCode.ToLower().Equals(code)).FirstOrDefault();
            if (unit == null)
            {
                rec_receipt_id = -1;
                return;
            }
            rec_receipt_id = unit.UnitID;
            return;
        }
    }
}