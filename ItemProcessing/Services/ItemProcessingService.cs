using Microsoft.EntityFrameworkCore;
using ItemProcessing.Data;
using ItemProcessing.Models;
using ItemProcessing.Models.ViewModels;

namespace ItemProcessing.Services
{
    /// <summary>
    /// Implements item processing business logic including recursive hierarchy
    /// management and transactional processing with weight validation.
    /// </summary>
    public class ItemProcessingService : IItemProcessingService
    {
        private readonly AppDbContext _context;
        private const int MaxRecursionDepth = 50;

        public ItemProcessingService(AppDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <inheritdoc />
        public async Task<List<Item>> GetAllRootItemsAsync()
        {
            // Load all items and let EF Core fix up navigation properties
            var allItems = await _context.Items
                .Include(i => i.ChildItems)
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync();

            // Return only root items (those with no parent)
            return allItems.Where(i => i.ParentItemId == null).ToList();
        }

        /// <inheritdoc />
        public async Task<Item?> GetItemByIdAsync(int id)
        {
            return await _context.Items
                .Include(i => i.ChildItems)
                .Include(i => i.ParentItem)
                .FirstOrDefaultAsync(i => i.Id == id);
        }

        /// <inheritdoc />
        public async Task<Item?> GetItemWithHierarchyAsync(int id)
        {
            // Load all items and let EF Core relationship fix-up build the tree
            var allItems = await _context.Items
                .Include(i => i.ChildItems)
                .Include(i => i.ParentItem)
                .ToListAsync();

            return allItems.FirstOrDefault(i => i.Id == id);
        }

        /// <inheritdoc />
        public async Task<Item> CreateItemAsync(Item item)
        {
            item.CreatedAt = DateTime.UtcNow;
            item.IsProcessed = false;

            _context.Items.Add(item);
            await _context.SaveChangesAsync();

            return item;
        }

        /// <inheritdoc />
        public async Task<bool> UpdateItemAsync(Item item)
        {
            var existing = await _context.Items.FindAsync(item.Id);
            if (existing == null) return false;

            if (existing.IsProcessed)
                throw new InvalidOperationException("Cannot edit an item that has already been processed.");

            existing.Name = item.Name;
            existing.Weight = item.Weight;

            await _context.SaveChangesAsync();
            return true;
        }

        /// <inheritdoc />
        public async Task<bool> DeleteItemAsync(int id)
        {
            var item = await _context.Items
                .Include(i => i.ChildItems)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (item == null) return false;

            if (item.ChildItems.Any())
                throw new InvalidOperationException(
                    "Cannot delete an item that has child items. Delete the children first.");

            _context.Items.Remove(item);
            await _context.SaveChangesAsync();
            return true;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentException">If validation fails (empty list, bad weights, etc.)</exception>
        /// <exception cref="InvalidOperationException">If parent is already processed or not found.</exception>
        public async Task ProcessItemAsync(int parentId, List<OutputItemInput> outputItems)
        {
            // --- Validation ---
            if (outputItems == null || !outputItems.Any())
                throw new ArgumentException("At least one output item is required.");

            var parent = await _context.Items.FindAsync(parentId);
            if (parent == null)
                throw new InvalidOperationException($"Item with ID {parentId} not found.");

            if (parent.IsProcessed)
                throw new InvalidOperationException("This item has already been processed.");

            // Validate individual output items
            for (int i = 0; i < outputItems.Count; i++)
            {
                var output = outputItems[i];

                if (string.IsNullOrWhiteSpace(output.Name))
                    throw new ArgumentException($"Output item #{i + 1}: Name is required.");

                if (output.Weight <= 0)
                    throw new ArgumentException($"Output item #{i + 1}: Weight must be greater than zero.");
            }

            // Critical validation: Sum of output weights must not exceed parent weight
            decimal totalOutputWeight = outputItems.Sum(o => o.Weight);
            if (totalOutputWeight > parent.Weight)
            {
                throw new ArgumentException(
                    $"Total output weight ({totalOutputWeight:F4} kg) exceeds parent weight ({parent.Weight:F4} kg). " +
                    $"Maximum allowed: {parent.Weight:F4} kg.");
            }

            // --- Transaction: mark parent processed + insert children ---
            var strategy = _context.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    parent.IsProcessed = true;

                    var childItems = outputItems.Select(o => new Item
                    {
                        Name = o.Name.Trim(),
                        Weight = o.Weight,
                        ParentItemId = parentId,
                        IsProcessed = false,
                        CreatedAt = DateTime.UtcNow
                    }).ToList();

                    _context.Items.AddRange(childItems);
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            });
        }

        /// <inheritdoc />
        public List<ItemTreeViewModel> BuildTreeViewModel(IEnumerable<Item> items)
        {
            return BuildTreeRecursive(items, depth: 0);
        }

        /// <summary>
        /// Recursively builds the tree, with a depth guard to prevent infinite loops.
        /// </summary>
        private List<ItemTreeViewModel> BuildTreeRecursive(IEnumerable<Item> items, int depth)
        {
            if (depth > MaxRecursionDepth)
                return new List<ItemTreeViewModel>();

            return items.Select(item => new ItemTreeViewModel
            {
                Id = item.Id,
                Name = item.Name,
                Weight = item.Weight,
                IsProcessed = item.IsProcessed,
                ParentItemId = item.ParentItemId,
                ParentName = item.ParentItem?.Name,
                CreatedAt = item.CreatedAt,
                Depth = depth,
                ChildCount = item.ChildItems.Count,
                Children = BuildTreeRecursive(item.ChildItems, depth + 1)
            })
            .ToList();
        }
    }
}
