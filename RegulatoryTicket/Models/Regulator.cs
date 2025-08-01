namespace RegulatoryTicket.Models
{
    public class Regulator
    {
        public int regulator_id { get; set; }
        public string nama_regulator { get; set; }
    }

    public class RegulatorList
    {
        public List<Regulator> regulatorlist { get; set; }
    }
}
