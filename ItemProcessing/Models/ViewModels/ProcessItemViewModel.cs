using System.ComponentModel.DataAnnotations;

namespace ItemProcessing.Models.ViewModels
{
    /// <summary>
    /// ViewModel for the item processing form.
    /// Contains the parent item context and a dynamic list of output items.
    /// </summary>
    public class ProcessItemViewModel
    {
        public int ParentItemId { get; set; }

        [Display(Name = "Parent Item")]
        public string ParentName { get; set; } = string.Empty;

        [Display(Name = "Parent Weight (kg)")]
        public decimal ParentWeight { get; set; }

        public List<OutputItemInput> OutputItems { get; set; } = new()
        {
            new OutputItemInput() // Start with one empty row
        };
    }

    /// <summary>
    /// Represents a single output item row in the processing form.
    /// </summary>
    public class OutputItemInput
    {
        [Required(ErrorMessage = "Output item name is required.")]
        [StringLength(200, MinimumLength = 1, ErrorMessage = "Name must be between 1 and 200 characters.")]
        [Display(Name = "Output Item Name")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Weight is required.")]
        [Range(0.0001, (double)decimal.MaxValue, ErrorMessage = "Weight must be greater than zero.")]
        [Display(Name = "Weight (kg)")]
        public decimal Weight { get; set; }
    }
}
