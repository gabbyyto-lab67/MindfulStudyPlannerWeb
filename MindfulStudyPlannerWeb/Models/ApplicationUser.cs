using Microsoft.AspNetCore.Identity; 
using System.Collections.Generic;   
using MindfulStudyPlannerWeb.Models; 

namespace MindfulStudyPlannerWeb.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; }
        public int? ClassroomId { get; set; }
        public Classroom? Classroom { get; set; }
        public ICollection<Subject> Subjects { get; set; } = new List<Subject>();
        public ICollection<StudySession> StudySessions { get; set; } = new List<StudySession>();
        public ICollection<Classroom> TaughtClassrooms { get; set; } = new List<Classroom>();
    }
}