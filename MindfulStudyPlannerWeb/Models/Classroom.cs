using System.Collections.Generic; 
using MindfulStudyPlannerWeb.Models; 

namespace MindfulStudyPlannerWeb.Models
{
    public class Classroom
    {
        public int Id { get; set; }
        public string Name { get; set; }       
        public string TeacherId { get; set; }
        public ApplicationUser Teacher { get; set; }

        public ICollection<ApplicationUser> Students { get; set; } = new List<ApplicationUser>();
        public ICollection<Exam> Exams { get; set; } = new List<Exam>();
    }
}