namespace SmartParking.Domain.DomainModels
{
    public class ParkingArea
    {
        public int ID { get; set; }

        public string AreaName { get; set; } = "";

        public string Description { get; set; } = "";

        public bool IsActive { get; set; } = true;
    }
}