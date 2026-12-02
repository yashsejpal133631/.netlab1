using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PersonalExpenseTracker.Exceptions;
using PersonalExpenseTracker.Models.ViewModels;
using PersonalExpenseTracker.Services;

namespace PersonalExpenseTracker.Controllers
{
    /// <summary>
    /// Transactions Controller demonstrating:
    /// - Lab 3: Expense Tracking Module with Exception Handling
    /// - Lab 4: Form Controls & Validation
    /// - Lab 6: ASP.NET MVC Architecture (Routing, Controllers, Views)
    /// - Lab 8: ADO.NET CRUD Operations
    /// </summary>
    public class TransactionsController : Controller
    {
        private readonly ITransactionService _transactionService;
        private readonly ICategoryService _categoryService;

        public TransactionsController(ITransactionService transactionService, ICategoryService categoryService)
        {
            _transactionService = transactionService;
            _categoryService = categoryService;
        }

        public IActionResult Index(TransactionFilterViewModel filter)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var transactions = _transactionService.GetUserTransactions(userId.Value, filter);
            filter.Transactions = transactions;

            // Compute running totals for filtered set
            filter.TotalFilteredIncome = 0;
            filter.TotalFilteredExpense = 0;
            foreach (var tx in transactions)
            {
                if (tx.IsIncome) filter.TotalFilteredIncome += tx.Amount;
                else if (tx.IsExpense) filter.TotalFilteredExpense += tx.Amount;
            }

            // Populate filter dropdowns
            var categories = _categoryService.GetCategoriesForUser(userId.Value);
            var accounts = _transactionService.GetUserAccounts(userId.Value);

            filter.CategoriesList = categories.Select(c => new SelectListItem
            {
                Value = c.CategoryId.ToString(),
                Text = $"{c.Name} ({c.Type})"
            });

            filter.AccountsList = accounts.Select(a => new SelectListItem
            {
                Value = a.AccountId.ToString(),
                Text = $"{a.AccountName} (₹{a.Balance:N2})"
            });

            return View(filter);
        }

        [HttpGet]
        public IActionResult Create(string? type = "Expense")
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var model = new TransactionViewModel
            {
                Type = type ?? "Expense",
                TransactionDate = DateTime.Today
            };

            PopulateDropdowns(model, userId.Value);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(TransactionViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                PopulateDropdowns(model, userId.Value);
                return View(model);
            }

            try
            {
                // Lab 3: Exception Handling in Business Operation
                _transactionService.AddTransaction(userId.Value, model);
                TempData["SuccessMessage"] = $"Transaction of ₹{model.Amount:N2} added successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (InsufficientFundsException ex)
            {
                // Custom Exception Caught
                ModelState.AddModelError(string.Empty, $"[Overdraft Warning] {ex.Message}");
            }
            catch (BudgetLimitExceededException ex)
            {
                // Custom Exception Caught
                ModelState.AddModelError(string.Empty, $"[Budget Warning] {ex.Message}");
            }
            catch (InvalidTransactionAmountException ex)
            {
                ModelState.AddModelError("Amount", ex.Message);
            }
            catch (ExpenseTrackerException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, "An error occurred: " + ex.Message);
            }

            PopulateDropdowns(model, userId.Value);
            return View(model);
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var tx = _transactionService.GetTransactionById(id, userId.Value);
            if (tx == null)
            {
                TempData["ErrorMessage"] = "Transaction record not found.";
                return RedirectToAction(nameof(Index));
            }

            var model = new TransactionViewModel
            {
                TransactionId = tx.TransactionId,
                AccountId = tx.AccountId,
                CategoryId = tx.CategoryId,
                Type = tx.Type,
                Amount = tx.Amount,
                TransactionDate = tx.TransactionDate,
                Description = tx.Description ?? "",
                PaymentMode = tx.PaymentMode,
                Notes = tx.Notes
            };

            PopulateDropdowns(model, userId.Value);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(TransactionViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                PopulateDropdowns(model, userId.Value);
                return View(model);
            }

            try
            {
                _transactionService.UpdateTransaction(userId.Value, model);
                TempData["SuccessMessage"] = "Transaction updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (InsufficientFundsException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
            catch (ExpenseTrackerException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, "Error updating transaction: " + ex.Message);
            }

            PopulateDropdowns(model, userId.Value);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            try
            {
                bool deleted = _transactionService.DeleteTransaction(id, userId.Value);
                if (deleted)
                {
                    TempData["SuccessMessage"] = "Transaction deleted and balance adjusted successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Could not delete transaction.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error deleting transaction: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        private void PopulateDropdowns(TransactionViewModel model, int userId)
        {
            var accounts = _transactionService.GetUserAccounts(userId);
            var categories = _categoryService.GetCategoriesForUser(userId);

            model.AccountsList = accounts.Select(a => new SelectListItem
            {
                Value = a.AccountId.ToString(),
                Text = $"{a.AccountName} ({a.AccountType} - ₹{a.Balance:N2})"
            });

            model.CategoriesList = categories.Select(c => new SelectListItem
            {
                Value = c.CategoryId.ToString(),
                Text = $"{c.Name} [{c.Type}]"
            });
        }
    }
}
