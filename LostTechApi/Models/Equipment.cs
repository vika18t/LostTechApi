namespace LostTechApi.Models
{
    public class Equipment
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Category { get; set; } = "";
        public string SerialNumber { get; set; } = "";
        public decimal PricePerDay { get; set; }
        public bool IsRented { get; set; }
        public string Renter { get; set; } = "";
        public int RentalDays { get; set; }
    }
}
