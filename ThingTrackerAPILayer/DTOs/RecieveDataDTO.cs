namespace ThingTrackerAPILayer.DTOs
{
    public class RecieveDataDTO
    {
        //lender ID, would be fetched from the JWT token

        //This data you get from Frontend
        public string Borrowerid { get; set; } = null!;

        public IFormFile Avatar { get; set; }
     
            
        public string Objectname { get; set; } = null!;

        //The user can set this in the form, or it would be default system date
        public DateOnly Dateoflending { get; set; }

        public DateOnly Returndate { get; set; }

    }
}
