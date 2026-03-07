using System;      
using System.Collections.Generic;  
using MindfulStudyPlannerWeb.Models; 

namespace MindfulStudyPlannerWeb.Models
{
    public class Exam
    {
        public int Id { get; set; }
        public string Title { get; set; }

        public DateTime OriginalDate { get; set; }   
        public DateTime ScheduledDate { get; set; }  

        public int SubjectId { get; set; }
        public Subject Subject { get; set; }

        public int? ClassroomId { get; set; }       
        public Classroom? Classroom { get; set; }

        public bool IsDeleted { get; set; } = false;
    }
}