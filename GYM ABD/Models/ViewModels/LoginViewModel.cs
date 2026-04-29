// Models/ViewModels/LoginViewModel.cs
using GYM_ABD.Models;
using System.ComponentModel.DataAnnotations;

namespace GYM_ABD.Models.ViewModels{
    public class LoginViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        public bool RememberMe { get; set; }
    }
}



