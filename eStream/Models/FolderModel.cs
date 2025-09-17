using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace eStream.Models
{
    public class FolderModel
    {
        public long ID { get; set; }
        public long? DirectoryID { get; set; }
        [DisplayName("Tên thư mục")]
        [Required(ErrorMessage = "{0} bắt buộc nhập")]
        [MaxLength(255, ErrorMessage = "{0} không được vượt quá 255 ký tự")]
        public string Name { get; set; }
    }
}