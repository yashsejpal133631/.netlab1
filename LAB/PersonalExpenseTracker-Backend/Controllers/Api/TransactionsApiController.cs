using Microsoft.AspNetCore.Mvc;
using PersonalExpenseTracker.Exceptions;
using PersonalExpenseTracker.Models.Domain;
using PersonalExpenseTracker.Models.ViewModels;
using PersonalExpenseTracker.Services;

namespace PersonalExpenseTracker.Controllers.Api
{
    /// <summary>
    /// RESTful API Controller demonstrating:
    /// - Lab 10: Build REST API using ASP.NET Core (Middleware, API Routing, HTTP Status Codes)
    /// - Lab 11: Smart Service Portal - Integrate MVC + Database + REST API
    /// </summary>
    [ApiController]
    [Route("api/transactions")]
    public class TransactionsApiController : ControllerBase
    {
        private readonly ITransactionService _transactionService;

        public TransactionsApiController(ITransactionService transactionService)
        {
            _transactionService = transactionService;
        }

        private int GetCurrentUserId()
        {
            var sessionUserId = HttpContext.Session.GetInt32("UserId");
            if (sessionUserId != null) return sessionUserId.Value;

            // Check header for direct API calls: X-User-Id
            if (Request.Headers.TryGetValue("X-User-Id", out var headerVal) && int.TryParse(headerVal, out int id))
            {
                return id;
            }

            // Default fallback to Yash Sejpal (UserId = 1) for open API testing
            return 1;
        }

        /// <summary>
        /// GET: api/transactions
        /// Returns all transactions with optional query filters.
        /// </summary>
        [HttpGet]
        public IActionResult GetAll([FromQuery] string? type, [FromQuery] int? categoryId, [FromQuery] string? search)
        {
            int userId = GetCurrentUserId();
            var filter = new TransactionFilterViewModel
            {
                TypeFilter = type,
                CategoryIdFilter = categoryId,
                SearchQuery = search
            };

            var list = _transactionService.GetUserTransactions(userId, filter);
            return Ok(new
            {
                success = true,
                count = list.Count,
                data = list
            });
        }

        /// <summary>
        /// GET: api/transactions/{id}
        /// Returns single transaction by ID.
        /// </summary>
        [HttpGet("{id:int}")]
        public IActionResult GetById(int id)
        {
            int userId = GetCurrentUserId();
            var tx = _transactionService.GetTransactionById(id, userId);
            if (tx == null)
            {
                return NotFound(new { success = false, message = $"Transaction with ID {id} not found." });
            }

            return Ok(new { success = true, data = tx });
        }

        /// <summary>
        /// POST: api/transactions
        /// Creates a new transaction with validation and atomic balance updating.
        /// </summary>
        [HttpPost]
        public IActionResult Create([FromBody] TransactionViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });
            }

            int userId = GetCurrentUserId();
            try
            {
                int newId = _transactionService.AddTransaction(userId, model);
                var createdTx = _transactionService.GetTransactionById(newId, userId);

                return CreatedAtAction(nameof(GetById), new { id = newId }, new
                {
                    success = true,
                    message = "Transaction created successfully.",
                    data = createdTx
                });
            }
            catch (InsufficientFundsException ex)
            {
                return BadRequest(new { success = false, error = "INSUFFICIENT_FUNDS", message = ex.Message });
            }
            catch (InvalidTransactionAmountException ex)
            {
                return BadRequest(new { success = false, error = "INVALID_AMOUNT", message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = "SERVER_ERROR", message = ex.Message });
            }
        }

        /// <summary>
        /// PUT: api/transactions/{id}
        /// Updates an existing transaction.
        /// </summary>
        [HttpPut("{id:int}")]
        public IActionResult Update(int id, [FromBody] TransactionViewModel model)
        {
            model.TransactionId = id;
            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });
            }

            int userId = GetCurrentUserId();
            try
            {
                bool updated = _transactionService.UpdateTransaction(userId, model);
                if (!updated)
                {
                    return NotFound(new { success = false, message = "Transaction not found." });
                }

                return Ok(new { success = true, message = "Transaction updated successfully." });
            }
            catch (ExpenseTrackerException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// DELETE: api/transactions/{id}
        /// Deletes transaction and restores account balance.
        /// </summary>
        [HttpDelete("{id:int}")]
        public IActionResult Delete(int id)
        {
            int userId = GetCurrentUserId();
            try
            {
                bool deleted = _transactionService.DeleteTransaction(id, userId);
                if (!deleted)
                {
                    return NotFound(new { success = false, message = $"Transaction {id} not found." });
                }

                return Ok(new { success = true, message = "Transaction deleted successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }
}
