using System;

namespace WatthaqArchiveSystem.Models
{
    public class Document
    {
        // رقم تسلسلي للعرض داخل الواجهة (غير مخزن في قاعدة البيانات)
        public int SequenceNumber { get; set; }

        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public string FilePath { get; set; }
        public string FileType { get; set; }
        public long FileSize { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public int CreatedBy { get; set; }
        public string CreatedByName { get; set; }
        public string Tags { get; set; }
    }
}
