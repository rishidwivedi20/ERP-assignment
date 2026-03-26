namespace ItemProcessing.Models.ViewModels
{
    /// <summary>
    /// Flattened tree node for rendering item hierarchies in views.
    /// </summary>
    public class ItemTreeViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Weight { get; set; }
        public bool IsProcessed { get; set; }
        public int? ParentItemId { get; set; }
        public string? ParentName { get; set; }
        public DateTime CreatedAt { get; set; }
        public int Depth { get; set; }
        public int ChildCount { get; set; }
        public List<ItemTreeViewModel> Children { get; set; } = new();
    }
}
