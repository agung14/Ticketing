namespace RegulatoryTicket.Models
{
    public class RegulatoryReport
    {
        public string request_id { get; set; }
        public string permintaan_data { get; set; }
        public string nama_regulator { get; set; }
        public string tanggal_permintaan { get; set; }
        public string status { get; set; }
    }

    public class RegulatoryReportList
    {
        public List<RegulatoryReport> regulatoryreportlist { get; set; }
    }

    public class RegulatoryReportDetail
    {
        public string request_id { get; set; }
        public string judul_report { get; set; }
        public string detail_permintaan { get; set; }
        public string nama_regulator { get; set; }
        public string tanggal_permintaan { get; set; }
        public string document_name { get; set; }
        public string status { get; set; }
        public string user_login { get; set; }
        public string onprogress_date { get; set; }
        public string close_date { get; set; }
        public string comment_date { get; set; }
        public string lastcomment_user { get; set; }
        public List<RegulatoryReportComment> commentlist { get; set; }
    }

    public class RegulatoryReportComment
    {
        public string comment_id { get; set; }
        public string request_id { get; set; }
        public string cabang { get; set; }
        public string message { get; set; }
        public string create_date { get; set; }
        public string user_login { get; set; }
        public string document_name { get; set; }
    }


    public class RegulatoryReportRequest
    {
        public string request_id { get; set; }
        public string judul_report { get; set; }
        public string permintaandata_gabungan { get; set; }
        public string detail_permintaan { get; set; }
        public string regulator { get; set; }
        public string selectedcabang_all { get; set; }
        public string selectedcabang_gabungan { get; set; }
        public string document_name { get; set; }
        public IFormFile file { get; set; }
    }

    public class CommentRequest
    {
        public string request_id { get; set; }
        public string message { get; set; }
        public string document_name { get; set; }
        public IFormFile file { get; set; }
    }

    public class CloseTicketRequest
    {
        public string request_id { get; set; }
    }

    public class RegulatoryReportCount
    {
        public string new_data { get; set; }
        public string onprogress_data { get; set; }
        public string close_data { get; set; }
    }

    public class RegulatoryReportFilter
    {
        public string? requestId { get; set; }
        public string? namaRegulator { get; set; }
        public string? selectedPermintaanData { get; set; }
        public string? tanggalPermintaan { get; set; }
        public string? status { get; set; }
    }
}
