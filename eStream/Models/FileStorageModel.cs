using System.Web;

namespace eStream.Models
{
    public class FileStorageModel
    {
        public string Title { get; set; }
        public long? DirectoryId { get; set; }
        public HttpPostedFileWrapper File { get; set; }
    }
}