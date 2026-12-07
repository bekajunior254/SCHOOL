
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BackendApi.Models;
using BackendApi.DTOs;
using BackendApi.Data;

namespace BackendApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _context;

        public AdminController(
            UserManager<AppUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        // Assign role, identifier and automatically create role record
        [HttpPost("assign-role-identifier")]
        public async Task<IActionResult> AssignRoleAndIdentifier(
            [FromBody] AssignRoleAndIdentifierDto dto)
        {
            if (dto == null ||
                string.IsNullOrWhiteSpace(dto.UserId) ||
                string.IsNullOrWhiteSpace(dto.Role) ||
                string.IsNullOrWhiteSpace(dto.Identifier))
            {
                return BadRequest("UserId, Role and Identifier are required.");
            }

            var allowedRoles = new[]
            {
                "Student",
                "Teacher",
                "Parent",
                "Admin"
            };

            if (!allowedRoles.Contains(dto.Role))
                return BadRequest("Invalid role.");

            var identifier = dto.Identifier.Trim();

            var user = await _userManager.FindByIdAsync(dto.UserId);

            if (user == null)
                return NotFound("User not found.");

            if (!await _roleManager.RoleExistsAsync(dto.Role))
                return BadRequest("The selected role does not exist.");

            // Check existing roles
            var existingRoles = await _userManager.GetRolesAsync(user);

            if (existingRoles.Any(r => r != dto.Role))
                return BadRequest("This user already has a different role assigned.");

            // Check username uniqueness
            var existingUser = await _userManager.FindByNameAsync(identifier);

            if (existingUser != null && existingUser.Id != user.Id)
                return BadRequest("This identifier is already assigned to another user.");

            // Check role-specific identifier uniqueness
            switch (dto.Role)
            {
                case "Student":
                    if (await _userManager.Users.AnyAsync(
                        u => u.AdmissionNumber == identifier && u.Id != user.Id))
                        return BadRequest("Admission number is already in use.");
                    break;

                case "Teacher":
                    if (await _userManager.Users.AnyAsync(
                        u => u.TeacherID == identifier && u.Id != user.Id))
                        return BadRequest("Teacher ID is already in use.");
                    break;

                case "Parent":
                    if (await _userManager.Users.AnyAsync(
                        u => u.ParentID == identifier && u.Id != user.Id))
                        return BadRequest("Parent ID is already in use.");
                    break;
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // Assign username and role-specific identifier
                user.UserName = identifier;

                switch (dto.Role)
                {
                    case "Student":
                        user.AdmissionNumber = identifier;
                        break;

                    case "Teacher":
                        user.TeacherID = identifier;
                        break;

                    case "Parent":
                        user.ParentID = identifier;
                        break;

                    case "Admin":
                        break;
                }

                var updateResult = await _userManager.UpdateAsync(user);

                if (!updateResult.Succeeded)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(updateResult.Errors);
                }

                // Assign role if not already assigned
                if (!existingRoles.Contains(dto.Role))
                {
                    var roleResult =
                        await _userManager.AddToRoleAsync(user, dto.Role);

                    if (!roleResult.Succeeded)
                    {
                        await transaction.RollbackAsync();
                        return BadRequest(roleResult.Errors);
                    }
                }

                // Automatically create the corresponding entity
                switch (dto.Role)
                {
                    case "Student":
                        if (!await _context.Students.AnyAsync(
                            s => s.UserId == user.Id))
                        {
                            _context.Students.Add(new Student
                            {
                                StudentId = Guid.NewGuid().ToString(),
                                UserId = user.Id,
                                AdmissionNumber = identifier,
                                Department = "General",
                                Program = "Undeclared",
                                Year = 1
                            });
                        }
                        break;

                    case "Teacher":
                        if (!await _context.Teachers.AnyAsync(
                            t => t.UserId == user.Id))
                        {
                            _context.Teachers.Add(new Teacher
                            {
                                TeacherId = Guid.NewGuid().ToString(),
                                UserId = user.Id,
                                Department = "Unassigned"
                            });
                        }
                        break;

                    case "Parent":
                        if (!await _context.Parents.AnyAsync(
                            p => p.UserId == user.Id))
                        {
                            _context.Parents.Add(new Parent
                            {
                                ParentId = Guid.NewGuid().ToString(),
                                UserId = user.Id
                            });
                        }
                        break;

                    case "Admin":
                        if (!await _context.Admins.AnyAsync(
                            a => a.UserId == user.Id))
                        {
                            _context.Admins.Add(new Admin
                            {
                                AdminId = Guid.NewGuid().ToString(),
                                UserId = user.Id,
                                Department = "System"
                            });
                        }
                        break;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new
                {
                    message = "Role and identifier assigned successfully.",
                    username = user.UserName,
                    role = dto.Role
                });
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }


        //Create an official student registration record
        [HttpPost("create-registration-record")]
        public async Task<IActionResult> CreateRegistrationRecord(
            [FromBody] CreateRegistrationRecordDto dto)
        {
            if (dto == null ||
               string.IsNullOrWhiteSpace(dto.FirstName) ||
               string.IsNullOrWhiteSpace(dto.LastName) ||
               string.IsNullOrWhiteSpace(dto.Email) ||
               string.IsNullOrWhiteSpace(dto.Identifier) ||
               string.IsNullOrWhiteSpace(dto.Role))
            {
                return BadRequest("First name, last name, email, identifier, and role are required.");
            }

            var email = dto.Email.Trim().ToLowerInvariant();
            var identifier = dto.Identifier.Trim();
            var role = dto.Role.Trim();


            //Validate email format
            if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            {
                return BadRequest("Please provide a valid email address.");
            }

            //Student registration is implemented first
            if (!string.Equals(role, "Student", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("Currently, only student registration records are supported.");
            }


            //Check whether this emmail already belongs to an Identity account
            var existingUserByEmail = await _userManager.FindByEmailAsync(email);

            if (existingUserByEmail != null)
            {
                return BadRequest("This email address is already associated with an account.");
            }

            //Check whether this email already exists in a pending registration records
            if (await _context.PendingRegistrations.AnyAsync(p => p.Email == email))
            {
                return BadRequest("This email address already has a registration record.");
            }

            // Check whether the admission number is alredy registered
            if (await _context.PendingRegistrations.AnyAsync(p => p.Role == "Student" && p.Identifier == identifier))
            {
                return BadRequest("This admission number already has a registration record.");
            }

            if (await _userManager.Users.AnyAsync(u => u.AdmissionNumber == identifier))
            {
                return BadRequest("This admission number is already assigned to an account.");
            }

            if (await _context.Students.AnyAsync(s => s.AdmissionNumber == identifier))
            {
                return BadRequest("This admission number is already assigned to a student.");
            }


            //Create the official registration record
            var registrationRecord = new PendingRegistration
            {
                FirstName = dto.FirstName.Trim(),
                LastName = dto.LastName.Trim(),
                Email = email,
                Identifier = identifier,
                Role = "Student",
                Department = dto.Department?.Trim(),
                Program = dto.Program?.Trim(),
                Year = dto.Year,
                CreatedAt = DateTime.UtcNow
            };



            _context.PendingRegistrations.Add(registrationRecord);


            await _context.SaveChangesAsync();


            return Ok(new
            {
                message = "Student registration record created successfully.",
                registrationRecordId = registrationRecord.Id,
                studentName = $"{registrationRecord.FirstName} {registrationRecord.LastName}",
                admissionNumber = registrationRecord.Identifier,
                email = registrationRecord.Email,
            });

        }


        // Get users who have not yet been assigned a role
        [HttpGet("unassigned-users")]
        public async Task<IActionResult> GetUnassignedUsers()
        {
            var allUsers = await _userManager.Users.ToListAsync();

            var unassignedUsers = new List<object>();

            foreach (var user in allUsers)
            {
                var roles = await _userManager.GetRolesAsync(user);

                if (!roles.Any())
                {
                    unassignedUsers.Add(new
                    {
                        user.Id,
                        user.FirstName,
                        user.LastName,
                        user.Email
                    });
                }
            }

            return Ok(unassignedUsers);
        }

        // Admin dashboard statistics
        [HttpGet("stats")]
        public async Task<IActionResult> GetDashboardStats()
        {
            var studentCount = await _context.Students.CountAsync();
            var teacherCount = await _context.Teachers.CountAsync();
            var parentCount = await _context.Parents.CountAsync();
            var adminCount = await _context.Admins.CountAsync();
            var courseCount = await _context.Courses.CountAsync();

            return Ok(new
            {
                totalStudents = studentCount,
                totalTeachers = teacherCount,
                totalParents = parentCount,
                totalAdmins = adminCount,
                totalCourses = courseCount
            });
        }
    }
}
