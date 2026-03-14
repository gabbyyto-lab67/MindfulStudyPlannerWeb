namespace MindfulStudyPlannerWeb.Models
{
    // Класна стая - принадлежи на учител
    public class Classroom
    {
        public int Id { get; set; }
        public string Name { get; set; }

        // Кой учител я е създал
        public string TeacherId { get; set; }
        public ApplicationUser Teacher { get; set; }

        // Връзката ученик-стая е много-към-много
        public ICollection<ClassroomStudent> ClassroomStudents { get; set; } = new List<ClassroomStudent>();

        // Изпитите в стаята
        public ICollection<Exam> Exams { get; set; } = new List<Exam>();
    }
}
