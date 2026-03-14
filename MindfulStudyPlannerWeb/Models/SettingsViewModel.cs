using System.ComponentModel.DataAnnotations;

namespace MindfulStudyPlannerWeb.Models
{
    // Модел само за формата за смяна на парола в Settings
    public class SettingsViewModel
    {
        [Required]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; }

        [Required]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; }

        // Трябва да съвпада с NewPassword - проверява се автоматично
        [Required]
        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; }
    }
}
