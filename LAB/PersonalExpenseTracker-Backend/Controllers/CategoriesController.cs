using Microsoft.AspNetCore.Mvc;
using PersonalExpenseTracker.Exceptions;
using PersonalExpenseTracker.Models.ViewModels;
using PersonalExpenseTracker.Services;

namespace PersonalExpenseTracker.Controllers
{
    /// <summary>
    /// Categories Controller demonstrating:
    /// - Lab 6: ASP.NET MVC Architecture
    /// - Lab 7: MVC Layout & Validation
    /// - Lab 8: ADO.NET CRUD Operations
    /// </summary>
    public class CategoriesController : Controller
    {
        private readonly ICategoryService _categoryService;

        public CategoriesController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        public IActionResult Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var categories = _categoryService.GetCategoriesForUser(userId.Value);
            return View(categories);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(CategoryViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please fill in all category fields properly.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _categoryService.AddCategory(userId.Value, model);
                TempData["SuccessMessage"] = $"Category '{model.Name}' created successfully!";
            }
            catch (DuplicateCategoryException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (ExpenseTrackerException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error creating category: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(CategoryViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            try
            {
                _categoryService.UpdateCategory(userId.Value, model);
                TempData["SuccessMessage"] = $"Category '{model.Name}' updated successfully!";
            }
            catch (DuplicateCategoryException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error updating category: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            try
            {
                bool deleted = _categoryService.DeleteCategory(id, userId.Value);
                if (deleted)
                {
                    TempData["SuccessMessage"] = "Category deleted successfully!";
                }
                else
                {
                    TempData["ErrorMessage"] = "Could not delete category.";
                }
            }
            catch (ExpenseTrackerException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error deleting category: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
