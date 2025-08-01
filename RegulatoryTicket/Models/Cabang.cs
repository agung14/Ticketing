namespace RegulatoryTicket.Models
{
    public class Cabang
    {
        public int wilayah_cabang_id { get; set; }
        public string nama_cabang { get; set; }
    }

    public class CabangList
    {
        public List<Cabang> listcabang { get; set; }
    }
}
