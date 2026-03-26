using ItemProcessing.Models;
using ItemProcessing.Models.ViewModels;

namespace ItemProcessing.Services
{
    /// <summary>
    /// Service interface for item processing business logic.
    /// </summary>
    public interface IItemProcessingService
    {
        /// <summary>Gets all root items with their full child hierarchies eagerly loaded.</summary>
        Task<List<Item>> GetAllRootItemsAsync();

        /// <summary>Gets a single item by ID with its children loaded.</summary>
        Task<Item?> GetItemByIdAsync(int id);

        /// <summary>Gets a single item with its full recursive hierarchy loaded.</summary>
        Task<Item?> GetItemWithHierarchyAsync(int id);

        /// <summary>Creates a new root-level item.</summary>
        Task<Item> CreateItemAsync(Item item);

        /// <summary>Updates an existing unprocessed item.</summary>
        Task<bool> UpdateItemAsync(Item item);

        /// <summary>Deletes an item (only if it has no children).</summary>
        Task<bool> DeleteItemAsync(int id);

        /// <summary>
        /// Processes an item: validates weights, marks parent as processed,
        /// and creates child items — all within a single transaction.
        /// </summary>
        Task ProcessItemAsync(int parentId, List<OutputItemInput> outputItems);

        /// <summary>Builds a tree ViewModel from a flat list of items.</summary>
        List<ItemTreeViewModel> BuildTreeViewModel(IEnumerable<Item> items);
    }
}
