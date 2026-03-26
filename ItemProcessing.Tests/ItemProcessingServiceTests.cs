using Microsoft.EntityFrameworkCore;
using ItemProcessing.Data;
using ItemProcessing.Models;
using ItemProcessing.Models.ViewModels;
using ItemProcessing.Services;

namespace ItemProcessing.Tests
{
    /// <summary>
    /// Unit tests for ItemProcessingService, proving the core business logic:
    /// - Weight validation (sum of children ≤ parent)
    /// - Processing transactions
    /// - Edge cases and error handling
    /// </summary>
    public class ItemProcessingServiceTests : IDisposable
    {
        private readonly AppDbContext _context;
        private readonly ItemProcessingService _service;

        public ItemProcessingServiceTests()
        {
            // Use in-memory database for isolated, fast tests
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            _context = new AppDbContext(options);
            _service = new ItemProcessingService(_context);
        }

        public void Dispose()
        {
            _context.Dispose();
        }

        // ----------------------------------------------------------------
        //  Helper: seed a parent item for reuse across tests
        // ----------------------------------------------------------------
        private async Task<Item> SeedParentItemAsync(decimal weight = 10.0000m, string name = "Test Item")
        {
            var item = new Item { Name = name, Weight = weight, IsProcessed = false };
            _context.Items.Add(item);
            await _context.SaveChangesAsync();
            return item;
        }

        // ================================================================
        //  TEST 1: Successful processing with valid weights
        // ================================================================
        [Fact]
        public async Task ProcessItemAsync_WithValidWeights_ShouldCreateChildrenAndMarkProcessed()
        {
            // Arrange
            var parent = await SeedParentItemAsync(10.0000m);
            var outputs = new List<OutputItemInput>
            {
                new() { Name = "Part A", Weight = 3.0000m },
                new() { Name = "Part B", Weight = 7.0000m }
            };

            // Act
            await _service.ProcessItemAsync(parent.Id, outputs);

            // Assert
            var processed = await _context.Items
                .Include(i => i.ChildItems)
                .FirstAsync(i => i.Id == parent.Id);

            Assert.True(processed.IsProcessed);
            Assert.Equal(2, processed.ChildItems.Count);
            Assert.Equal(10.0000m, processed.ChildItems.Sum(c => c.Weight));
        }

        // ================================================================
        //  TEST 2: Processing fails when output weight exceeds parent
        // ================================================================
        [Fact]
        public async Task ProcessItemAsync_WhenOutputExceedsParentWeight_ShouldThrowArgumentException()
        {
            // Arrange
            var parent = await SeedParentItemAsync(10.0000m);
            var outputs = new List<OutputItemInput>
            {
                new() { Name = "Too Heavy A", Weight = 6.0000m },
                new() { Name = "Too Heavy B", Weight = 6.0000m } // total = 12 > 10
            };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ArgumentException>(
                () => _service.ProcessItemAsync(parent.Id, outputs));

            Assert.Contains("exceeds parent weight", ex.Message);

            // Verify parent was NOT marked processed (transaction rolled back)
            var unchanged = await _context.Items.FindAsync(parent.Id);
            Assert.False(unchanged!.IsProcessed);
        }

        // ================================================================
        //  TEST 3: Processing fails with an empty output list
        // ================================================================
        [Fact]
        public async Task ProcessItemAsync_WithEmptyOutputList_ShouldThrowArgumentException()
        {
            // Arrange
            var parent = await SeedParentItemAsync(5.0000m);
            var outputs = new List<OutputItemInput>(); // empty

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ArgumentException>(
                () => _service.ProcessItemAsync(parent.Id, outputs));

            Assert.Contains("At least one output item is required", ex.Message);
        }

        // ================================================================
        //  TEST 4: Processing fails if parent is already processed
        // ================================================================
        [Fact]
        public async Task ProcessItemAsync_WhenAlreadyProcessed_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var parent = await SeedParentItemAsync(8.0000m);
            parent.IsProcessed = true;
            await _context.SaveChangesAsync();

            var outputs = new List<OutputItemInput>
            {
                new() { Name = "Child", Weight = 4.0000m }
            };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _service.ProcessItemAsync(parent.Id, outputs));

            Assert.Contains("already been processed", ex.Message);
        }

        // ================================================================
        //  TEST 5: Processing succeeds when output weight equals parent exactly
        // ================================================================
        [Fact]
        public async Task ProcessItemAsync_WithExactWeight_ShouldSucceed()
        {
            // Arrange
            var parent = await SeedParentItemAsync(5.0000m);
            var outputs = new List<OutputItemInput>
            {
                new() { Name = "Exact A", Weight = 2.5000m },
                new() { Name = "Exact B", Weight = 2.5000m }
            };

            // Act — should not throw
            await _service.ProcessItemAsync(parent.Id, outputs);

            // Assert
            var processed = await _context.Items
                .Include(i => i.ChildItems)
                .FirstAsync(i => i.Id == parent.Id);

            Assert.True(processed.IsProcessed);
            Assert.Equal(2, processed.ChildItems.Count);
        }

        // ================================================================
        //  TEST 6: Processing fails when an output item has zero weight
        // ================================================================
        [Fact]
        public async Task ProcessItemAsync_WithZeroWeightOutput_ShouldThrowArgumentException()
        {
            // Arrange
            var parent = await SeedParentItemAsync(10.0000m);
            var outputs = new List<OutputItemInput>
            {
                new() { Name = "Valid", Weight = 5.0000m },
                new() { Name = "Zero Weight", Weight = 0m }
            };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ArgumentException>(
                () => _service.ProcessItemAsync(parent.Id, outputs));

            Assert.Contains("Weight must be greater than zero", ex.Message);
        }

        // ================================================================
        //  TEST 7: Delete fails when item has children
        // ================================================================
        [Fact]
        public async Task DeleteItemAsync_WithChildren_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var parent = await SeedParentItemAsync(10.0000m);
            _context.Items.Add(new Item { Name = "Child", Weight = 5m, ParentItemId = parent.Id });
            await _context.SaveChangesAsync();

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _service.DeleteItemAsync(parent.Id));

            Assert.Contains("child items", ex.Message);
        }

        // ================================================================
        //  TEST 8: BuildTreeViewModel produces correct hierarchy
        // ================================================================
        [Fact]
        public void BuildTreeViewModel_ShouldBuildCorrectHierarchy()
        {
            // Arrange
            var parent = new Item
            {
                Id = 1,
                Name = "Root",
                Weight = 10m,
                IsProcessed = true,
                ChildItems = new List<Item>
                {
                    new Item { Id = 2, Name = "Child A", Weight = 4m, ParentItemId = 1,
                        ChildItems = new List<Item>() },
                    new Item { Id = 3, Name = "Child B", Weight = 6m, ParentItemId = 1,
                        ChildItems = new List<Item>() }
                }
            };

            // Act
            var tree = _service.BuildTreeViewModel(new[] { parent });

            // Assert
            Assert.Single(tree);
            Assert.Equal("Root", tree[0].Name);
            Assert.Equal(2, tree[0].Children.Count);
            Assert.Equal(0, tree[0].Depth);
            Assert.Equal(1, tree[0].Children[0].Depth);
        }
    }
}
