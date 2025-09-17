using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Web;

namespace eStream.Models
{
    public class VoiceModel
    {
        [DisplayName("Tên nguồn")]
        [Required(ErrorMessage = "{0} bắt buộc nhập")]
        public string Title { get; set; }
        public long? DirectoryId { get; set; }
        [DisplayName("Nội dung")]
        [Required(ErrorMessage = "{0} bắt buộc nhập")]
        public string Text { get; set; }
        [DisplayName("Giọng đọc")]
        [Required(ErrorMessage = "{0} bắt buộc nhập")]
        public string Voice { get; set; }
        [DisplayName("Tốc độ đọc")]
        [Required(ErrorMessage = "{0} bắt buộc nhập")]
        public double Rate { get; set; }
    }
}