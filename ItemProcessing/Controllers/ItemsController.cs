using Microsoft.AspNetCore.Mvc;
using ItemProcessing.Models;
using ItemProcessing.Models.ViewModels;
using ItemProcessing.Services;

namespace ItemProcessing.Controllers
{
    /// <summary>
    /// MVC Controller for managing Items — CRUD operations and recursive processing.
    /// Business logic is delegated to IItemProcessingService (thin controller pattern).
    /// </summary>
    public class ItemsController : Controller
    {
        private readonly IItemProcessingService _service;

        public ItemsController(IItemProcessingService service)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
        }

        // -----------------------------------------------------------------
        //  INDEX — List all root items with tree hierarchy
        // -----------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var rootItems = await _service.GetAllRootItemsAsync();
            var tree = _service.BuildTreeViewModel(rootItems);
            return View(tree);
        }

        // -----------------------------------------------------------------
        //  DETAILS — Single item with full subtree
        // -----------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var item = await _service.GetItemWithHierarchyAsync(id.Value);
            if (item == null) return NotFound();

            var tree = _service.BuildTreeViewModel(new[] { item });
            ViewBag.Item = item;
            return View(tree.FirstOrDefault());
        }

        // -----------------------------------------------------------------
        //  CREATE — New root-level item
        // -----------------------------------------------------------------
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Weight")] Item item)
        {
            if (!ModelState.IsValid)
                return View(item);

            try
            {
                await _service.CreateItemAsync(item);
                TempData["SuccessMessage"] = $"Item \"{item.Name}\" created successfully with weight {item.Weight:F4} kg.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error creating item: {ex.Message}";
                return View(item);
            }
        }

        // -----------------------------------------------------------------
        //  EDIT — Modify unprocessed items only
        // -----------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var item = await _service.GetItemByIdAsync(id.Value);
            if (item == null) return NotFound();

            if (item.IsProcessed)
            {
                TempData["ErrorMessage"] = "Cannot edit an item that has already been processed.";
                return RedirectToAction(nameof(Details), new { id });
            }

            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Weight")] Item item)
        {
            if (id != item.Id) return NotFound();

            if (!ModelState.IsValid)
                return View(item);

            try
            {
                var success = await _service.UpdateItemAsync(item);
                if (!success) return NotFound();

                TempData["SuccessMessage"] = $"Item \"{item.Name}\" updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return View(item);
            }
        }

        // -----------------------------------------------------------------
        //  DELETE — Remove items with no children
        // -----------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var item = await _service.GetItemByIdAsync(id.Value);
            if (item == null) return NotFound();

            return View(item);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var success = await _service.DeleteItemAsync(id);
                if (!success) return NotFound();

                TempData["SuccessMessage"] = "Item deleted successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // -----------------------------------------------------------------
        //  PROCESS — Split an item into child items (the core feature)
        // -----------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> Process(int? id)
        {
            if (id == null) return NotFound();

            var item = await _service.GetItemByIdAsync(id.Value);
            if (item == null) return NotFound();

            if (item.IsProcessed)
            {
                TempData["ErrorMessage"] = "This item has already been processed.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var viewModel = new ProcessItemViewModel
            {
                ParentItemId = item.Id,
                ParentName = item.Name,
                ParentWeight = item.Weight
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Process(ProcessItemViewModel viewModel)
        {
            // Remove empty rows (user may have added and cleared rows)
            viewModel.OutputItems?.RemoveAll(o =>
                string.IsNullOrWhiteSpace(o.Name) && o.Weight == 0);

            if (viewModel.OutputItems == null || !viewModel.OutputItems.Any())
            {
                ModelState.AddModelError("", "At least one output item is required.");
            }

            if (!ModelState.IsValid)
            {
                // Re-populate parent info for the view
                var parentItem = await _service.GetItemByIdAsync(viewModel.ParentItemId);
                if (parentItem != null)
                {
                    viewModel.ParentName = parentItem.Name;
                    viewModel.ParentWeight = parentItem.Weight;
                }
                return View(viewModel);
            }

            try
            {
                await _service.ProcessItemAsync(viewModel.ParentItemId, viewModel.OutputItems!);

                int count = viewModel.OutputItems!.Count;
                TempData["SuccessMessage"] =
                    $"Item \"{viewModel.ParentName}\" successfully processed into {count} part{(count > 1 ? "s" : "")}.";

                return RedirectToAction(nameof(Details), new { id = viewModel.ParentItemId });
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                TempData["ErrorMessage"] = ex.Message;

                var parentItem = await _service.GetItemByIdAsync(viewModel.ParentItemId);
                if (parentItem != null)
                {
                    viewModel.ParentName = parentItem.Name;
                    viewModel.ParentWeight = parentItem.Weight;
                }
                return View(viewModel);
            }
        }
    }
}
