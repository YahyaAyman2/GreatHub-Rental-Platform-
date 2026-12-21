using System.ComponentModel.DataAnnotations;

namespace GearHub.Models
{
    // A group of equipment, for example "Cameras" or "Laptops".
    // Categories are fixed: they are added by seed data, not by the Admin.
    public class Category
    {
        public int Id { get; set; }   // Primary key (EF Core finds "Id" by convention)

        [Required, StringLength(50)]
        public string Name { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Description { get; set; }

        // Name of a Bootstrap Icons class, e.g. "bi-camera", used for the category chips.
        [StringLength(50)]
        public string? IconClass { get; set; }

        // Navigation property: one category has many equipment items.
        public List<Equipment> EquipmentItems { get; set; } = new();
    }
}
