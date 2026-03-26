using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ItemProcessing.Models
{
    /// <summary>
    /// Represents a processable item with a weight.
    /// Items form a self-referencing parent-child hierarchy via ParentItemId.
    /// </summary>
    public class Item
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Item name is required.")]
        [StringLength(200, MinimumLength = 1, ErrorMessage = "Name must be between 1 and 200 characters.")]
        [Display(Name = "Item Name")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Weight is required.")]
        [Range(0.0001, (double)decimal.MaxValue, ErrorMessage = "Weight must be greater than zero.")]
        [Column(TypeName = "decimal(18,4)")]
        [Display(Name = "Weight (kg)")]
        public decimal Weight { get; set; }

        [Display(Name = "Processed")]
        public bool IsProcessed { get; set; } = false;

        [Display(Name = "Parent Item")]
        public int? ParentItemId { get; set; }

        [Display(Name = "Created At")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey(nameof(ParentItemId))]
        public virtual Item? ParentItem { get; set; }

        public virtual ICollection<Item> ChildItems { get; set; } = new List<Item>();

        // Computed properties (not mapped to DB)
        [NotMapped]
        public int Depth => ParentItem?.Depth + 1 ?? 0;

        [NotMapped]
        public decimal RemainingWeight => Weight - ChildItems.Sum(c => c.Weight);
    }
}
