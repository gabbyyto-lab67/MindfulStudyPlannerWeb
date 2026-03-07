using Microsoft.AspNetCore.Identity;                 
using Microsoft.Extensions.DependencyInjection;      
using MindfulStudyPlannerWeb.Models;            
using System;                                     
using System.Linq;                                 
using System.Threading.Tasks;                        

namespace MindfulStudyPlannerWeb.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var context = services.GetRequiredService<ApplicationDbContext>();

            string[] roles = { "Admin", "Teacher", "Student" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }


            if (await userManager.FindByEmailAsync("teacher@school.com") == null)
            {
                var teacher = new ApplicationUser
                {
                    UserName = "teacher@school.com",
                    Email = "teacher@school.com",
                    FullName = "Mr. Smith"
                };
                await userManager.CreateAsync(teacher, "Teacher@123");
                await userManager.AddToRoleAsync(teacher, "Teacher");

            
                var classroom = new Classroom
                {
                    Name = "Computer Science A",
                    TeacherId = teacher.Id
                };
                context.Classrooms.Add(classroom);
                await context.SaveChangesAsync();
            }

          
            if (await userManager.FindByEmailAsync("student@school.com") == null)
            {
                var student = new ApplicationUser
                {
                    UserName = "student@school.com",
                    Email = "student@school.com",
                    FullName = "Jane Doe"
              
                };
                await userManager.CreateAsync(student, "Student@123");
                await userManager.AddToRoleAsync(student, "Student");
            }
        }
    }
}