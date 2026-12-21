using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace GearHub.Models
{
    // Our user class. It inherits everything Identity already gives a user
    // (Id, UserName, Email, PasswordHash, PhoneNumber, ...) and adds our own profile fields.
    // The new fields are nullable (?) because accounts created before them have no value.
    // The Register form still makes them required for new accounts.
    public class ApplicationUser : IdentityUser
    {
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Address { get; set; }

        [StringLength(10)]
        public string? Gender { get; set; }   // "Male" or "Female"

        [Column(TypeName = "date")]
        public DateTime? DateOfBirth { get; set; }

        // e.g. "/uploads/profiles/3f2a....jpg". Null = show the initials instead.
        [StringLength(300)]
        public string? ProfileImagePath { get; set; }

        // A short "About me" text.
        [StringLength(500)]
        public string? Bio { get; set; }
    }
}
