
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendApi.Models
{
    public class Parent
    {
        [Key]
        public string ParentId { get; set; } = Guid.NewGuid().ToString();

        [Required]
        public string UserId { get; set; } = null!;

        [ForeignKey("UserId")]
        public AppUser User { get; set; } = null!;

        // A parent can be linked to multiple students
        public ICollection<Student> Students { get; set; } = new List<Student>();
    }
}
