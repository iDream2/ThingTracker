using System.ComponentModel.DataAnnotations;

namespace APILayer.DTOs
{
    public class UserDTO
    {
        public string Firstname { get; set; } = null!;

        public string Lastname { get; set; } = null!;

        public string Email { get; set; } = null!;

        [StringLength(25, MinimumLength = 5)]
        public string Password { get; set; } = null!;

        
    }
}
