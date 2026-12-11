using Microsoft.AspNetCore.Mvc;
using SmartLibrary.Data;
using SmartLibrary.Filters;
using SmartLibrary.Models;

namespace SmartLibrary.Areas.Admin.Controllers
{
    [Area("Admin")]
    [ServiceFilter(typeof(AdminAuthorizeFilter))]
    public class CategoryController : Controller
    {
        private readonly LibraryDbContext _context;

        public CategoryController(LibraryDbContext context)
        {
            _context = context;
        }


        // =========================
        // CATEGORY LIST
        // =========================
        [HttpGet]
        public IActionResult Index()
        {
            var categories = _context.Categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.CategoryName)
                .ToList();

            return View(categories);
        }


        // =========================
        // CREATE - GET
        // =========================
        [HttpGet]
        public IActionResult Create()
        {
            return View(new Category
            {
                IsActive = true
            });
        }


        // =========================
        // CREATE - POST
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Category category)
        {
            try
            {
                category.CategoryName =
                    category.CategoryName?.Trim() ?? "";

                category.Description =
                    category.Description?.Trim();


                // =========================
                // CATEGORY NAME VALIDATION
                // =========================
                if (string.IsNullOrWhiteSpace(category.CategoryName))
                {
                    ModelState.AddModelError(
                        nameof(category.CategoryName),
                        "Category name is required."
                    );
                }


                if (category.CategoryName.Length > 100)
                {
                    ModelState.AddModelError(
                        nameof(category.CategoryName),
                        "Category name cannot exceed 100 characters."
                    );
                }


                // =========================
                // DESCRIPTION VALIDATION
                // =========================
                if (!string.IsNullOrEmpty(category.Description) &&
                    category.Description.Length > 500)
                {
                    ModelState.AddModelError(
                        nameof(category.Description),
                        "Description cannot exceed 500 characters."
                    );
                }


                // =========================
                // VALIDATION FAILED
                // =========================
                if (!ModelState.IsValid)
                {
                    var errors = string.Join(
                        " | ",
                        ModelState.Values
                            .SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                            .Where(e => !string.IsNullOrWhiteSpace(e))
                    );

                    TempData["Error"] =
                        "Validation Error: " + errors;

                    return View(category);
                }


                // =========================
                // CHECK EXISTING CATEGORY
                // =========================
                var existing = _context.Categories
                    .FirstOrDefault(c =>
                        c.CategoryName != null &&
                        c.CategoryName.ToLower() ==
                        category.CategoryName.ToLower()
                    );


                if (existing != null)
                {
                    // =========================
                    // INACTIVE CATEGORY
                    // REACTIVATE
                    // =========================
                    if (!existing.IsActive)
                    {
                        existing.IsActive = true;

                        if (!string.IsNullOrWhiteSpace(
                            category.Description))
                        {
                            existing.Description =
                                category.Description;
                        }

                        _context.SaveChanges();

                        TempData["Success"] =
                            existing.CategoryName +
                            " was inactive and has been reactivated successfully.";

                        return RedirectToAction(nameof(Index));
                    }


                    // =========================
                    // ACTIVE CATEGORY ALREADY EXISTS
                    // =========================
                    TempData["Error"] =
                        "Category already exists: " +
                        existing.CategoryName;

                    return View(category);
                }


                // =========================
                // NEW CATEGORY
                // =========================
                category.IsActive = true;

                _context.Categories.Add(category);

                int result = _context.SaveChanges();


                if (result > 0)
                {
                    TempData["Success"] =
                        "Category added successfully.";
                }
                else
                {
                    TempData["Error"] =
                        "Category was not saved.";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] =
                    "ERROR: " + ex.Message;

                return RedirectToAction(nameof(Index));
            }
        }


        // =========================
        // EDIT - GET
        // =========================
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var category = _context.Categories
                .FirstOrDefault(c =>
                    c.CategoryId == id);

            if (category == null)
            {
                TempData["Error"] =
                    "Category not found.";

                return RedirectToAction(nameof(Index));
            }

            return View(category);
        }


        // =========================
        // EDIT - POST
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(
            int CategoryId,
            string CategoryName,
            string? Description,
            bool IsActive)
        {
            CategoryName =
                CategoryName?.Trim() ?? string.Empty;

            Description =
                Description?.Trim();


            // =========================
            // CATEGORY NAME VALIDATION
            // =========================
            if (string.IsNullOrWhiteSpace(CategoryName))
            {
                ModelState.AddModelError(
                    "CategoryName",
                    "Please enter category name."
                );
            }


            if (CategoryName.Length > 100)
            {
                ModelState.AddModelError(
                    "CategoryName",
                    "Category name cannot exceed 100 characters."
                );
            }


            // =========================
            // DESCRIPTION VALIDATION
            // =========================
            if (!string.IsNullOrEmpty(Description) &&
                Description.Length > 500)
            {
                ModelState.AddModelError(
                    "Description",
                    "Description cannot exceed 500 characters."
                );
            }


            // =========================
            // FIND CATEGORY
            // =========================
            var existingCategory = _context.Categories
                .FirstOrDefault(c =>
                    c.CategoryId == CategoryId);

            if (existingCategory == null)
            {
                TempData["Error"] =
                    "Category not found.";

                return RedirectToAction(nameof(Index));
            }


            // =========================
            // DUPLICATE CATEGORY CHECK
            // =========================
            var duplicateCategory = _context.Categories
                .FirstOrDefault(c =>
                    c.IsActive &&
                    c.CategoryId != CategoryId &&
                    c.CategoryName != null &&
                    c.CategoryName.ToLower() ==
                    CategoryName.ToLower()
                );


            if (duplicateCategory != null)
            {
                ModelState.AddModelError(
                    "CategoryName",
                    "Another category with this name already exists."
                );
            }


            // =========================
            // VALIDATION FAILED
            // =========================
            if (!ModelState.IsValid)
            {
                var model = new Category
                {
                    CategoryId = CategoryId,
                    CategoryName = CategoryName,
                    Description = Description,
                    IsActive = IsActive
                };

                return View(model);
            }


            // =========================
            // UPDATE
            // =========================
            try
            {
                existingCategory.CategoryName =
                    CategoryName;

                existingCategory.Description =
                    Description;

                existingCategory.IsActive =
                    IsActive;

                _context.SaveChanges();

                TempData["Success"] =
                    "Category updated successfully.";


                // Open Details after saving
                return RedirectToAction(
     nameof(Index)
 );
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(
                    "",
                    "Unable to update category. " +
                    ex.Message
                );

                var model = new Category
                {
                    CategoryId = CategoryId,
                    CategoryName = CategoryName,
                    Description = Description,
                    IsActive = IsActive
                };

                return View(model);
            }
        }


        // =========================
        // DETAILS
        // =========================
        [HttpGet]
        public IActionResult Details(int id)
        {
            var category = _context.Categories
                .FirstOrDefault(c =>
                    c.CategoryId == id);

            if (category == null)
            {
                TempData["Error"] =
                    "Category not found.";

                return RedirectToAction(nameof(Index));
            }

            return View(category);
        }


        // =========================
        // DELETE - SOFT DELETE
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var category = _context.Categories
                .FirstOrDefault(c =>
                    c.CategoryId == id);

            if (category == null)
            {
                TempData["Error"] =
                    "Category not found.";

                return RedirectToAction(nameof(Index));
            }


            try
            {
                // Soft delete
                category.IsActive = false;

                _context.SaveChanges();

                TempData["Success"] =
                    "Category deleted successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] =
                    "Unable to delete category. " +
                    ex.Message;

                return RedirectToAction(nameof(Index));
            }
        }
    }
}