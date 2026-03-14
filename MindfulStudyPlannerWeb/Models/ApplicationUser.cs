using Microsoft.AspNetCore.Identity;

namespace MindfulStudyPlannerWeb.Models
{
    // Основният клас за потребител - надгражда Identity
    public class ApplicationUser : IdentityUser
    {
        // Пълното им
        public string FullName { get; set; }

        // Ученик може да е в много класни стаи едновременно
        public ICollection<ClassroomStudent> ClassroomStudents { get; set; } = new List<ClassroomStudent>();

        // Учителят може да има много стаи
        public ICollection<Classroom> TaughtClassrooms { get; set; } = new List<Classroom>();

        // Предметите на ученика
        public ICollection<Subject> Subjects { get; set; } = new List<Subject>();

        // Сесиите за учене
        public ICollection<StudySession> StudySessions { get; set; } = new List<StudySession>();
    }
}
