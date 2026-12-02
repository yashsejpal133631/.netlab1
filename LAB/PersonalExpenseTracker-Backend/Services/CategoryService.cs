using Microsoft.Data.SqlClient;
using PersonalExpenseTracker.Data;
using PersonalExpenseTracker.Exceptions;
using PersonalExpenseTracker.Models.Domain;
using PersonalExpenseTracker.Models.ViewModels;
using System;
using System.Collections.Generic;

namespace PersonalExpenseTracker.Services
{
    public interface ICategoryService
    {
        List<Category> GetCategoriesForUser(int userId, string? type = null);
        Category? GetCategoryById(int categoryId, int userId);
        int AddCategory(int userId, CategoryViewModel model);
        bool UpdateCategory(int userId, CategoryViewModel model);
        bool DeleteCategory(int categoryId, int userId);
    }

    /// <summary>
    /// Category Service implementing ADO.NET CRUD operations (Lab 8) and Exception Handling (Lab 3).
    /// </summary>
    public class CategoryService : ICategoryService
    {
        private readonly DatabaseHelper _db;

        public CategoryService(DatabaseHelper db)
        {
            _db = db;
        }

        public List<Category> GetCategoriesForUser(int userId, string? type = null)
        {
            var list = new List<Category>();
            using var conn = _db.GetConnection();

            var sql = @"
                SELECT [CategoryId], [UserId], [Name], [Type], [Icon], [Color], [BudgetLimit]
                FROM [Categories]
                WHERE ([UserId] IS NULL OR [UserId] = @UserId)";

            if (!string.IsNullOrWhiteSpace(type))
            {
                sql += " AND [Type] = @Type";
            }

            sql += " ORDER BY [Name] ASC";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@UserId", userId);
            if (!string.IsNullOrWhiteSpace(type))
            {
                cmd.Parameters.AddWithValue("@Type", type);
            }

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new Category
                {
                    CategoryId = reader.GetInt32(0),
                    UserId = reader.IsDBNull(1) ? null : reader.GetInt32(1),
                    Name = reader.GetString(2),
                    Type = reader.GetString(3),
                    Icon = reader.GetString(4),
                    Color = reader.GetString(5),
                    BudgetLimit = reader.GetDecimal(6)
                });
            }

            return list;
        }

        public Category? GetCategoryById(int categoryId, int userId)
        {
            using var conn = _db.GetConnection();
            var sql = @"
                SELECT [CategoryId], [UserId], [Name], [Type], [Icon], [Color], [BudgetLimit]
                FROM [Categories]
                WHERE [CategoryId] = @CategoryId AND ([UserId] IS NULL OR [UserId] = @UserId)";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@CategoryId", categoryId);
            cmd.Parameters.AddWithValue("@UserId", userId);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return new Category
                {
                    CategoryId = reader.GetInt32(0),
                    UserId = reader.IsDBNull(1) ? null : reader.GetInt32(1),
                    Name = reader.GetString(2),
                    Type = reader.GetString(3),
                    Icon = reader.GetString(4),
                    Color = reader.GetString(5),
                    BudgetLimit = reader.GetDecimal(6)
                };
            }

            return null;
        }

        public int AddCategory(int userId, CategoryViewModel model)
        {
            using var conn = _db.GetConnection();

            // Lab 3: Duplicate Category Check & Exception Handling
            var checkSql = @"SELECT COUNT(*) FROM [Categories] WHERE [Name] = @Name AND ([UserId] IS NULL OR [UserId] = @UserId)";
            using (var checkCmd = new SqlCommand(checkSql, conn))
            {
                checkCmd.Parameters.AddWithValue("@Name", model.Name.Trim());
                checkCmd.Parameters.AddWithValue("@UserId", userId);
                int count = (int)checkCmd.ExecuteScalar()!;
                if (count > 0)
                {
                    throw new DuplicateCategoryException(model.Name.Trim());
                }
            }

            var insertSql = @"
                INSERT INTO [Categories] ([UserId], [Name], [Type], [Icon], [Color], [BudgetLimit])
                VALUES (@UserId, @Name, @Type, @Icon, @Color, @BudgetLimit);
                SELECT SCOPE_IDENTITY();";

            using var cmd = new SqlCommand(insertSql, conn);
            cmd.Parameters.AddWithValue("@UserId", userId);
            cmd.Parameters.AddWithValue("@Name", model.Name.Trim());
            cmd.Parameters.AddWithValue("@Type", model.Type);
            cmd.Parameters.AddWithValue("@Icon", model.Icon ?? "bi-tag");
            cmd.Parameters.AddWithValue("@Color", model.Color ?? "#4f46e5");
            cmd.Parameters.AddWithValue("@BudgetLimit", model.BudgetLimit);

            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public bool UpdateCategory(int userId, CategoryViewModel model)
        {
            using var conn = _db.GetConnection();

            // Check if name is taken by another category
            var checkSql = @"SELECT COUNT(*) FROM [Categories] WHERE [Name] = @Name AND [CategoryId] != @CategoryId AND ([UserId] IS NULL OR [UserId] = @UserId)";
            using (var checkCmd = new SqlCommand(checkSql, conn))
            {
                checkCmd.Parameters.AddWithValue("@Name", model.Name.Trim());
                checkCmd.Parameters.AddWithValue("@CategoryId", model.CategoryId);
                checkCmd.Parameters.AddWithValue("@UserId", userId);
                int count = (int)checkCmd.ExecuteScalar()!;
                if (count > 0)
                {
                    throw new DuplicateCategoryException(model.Name.Trim());
                }
            }

            var updateSql = @"
                UPDATE [Categories]
                SET [Name] = @Name,
                    [Type] = @Type,
                    [Icon] = @Icon,
                    [Color] = @Color,
                    [BudgetLimit] = @BudgetLimit
                WHERE [CategoryId] = @CategoryId AND [UserId] = @UserId";

            using var cmd = new SqlCommand(updateSql, conn);
            cmd.Parameters.AddWithValue("@Name", model.Name.Trim());
            cmd.Parameters.AddWithValue("@Type", model.Type);
            cmd.Parameters.AddWithValue("@Icon", model.Icon);
            cmd.Parameters.AddWithValue("@Color", model.Color);
            cmd.Parameters.AddWithValue("@BudgetLimit", model.BudgetLimit);
            cmd.Parameters.AddWithValue("@CategoryId", model.CategoryId);
            cmd.Parameters.AddWithValue("@UserId", userId);

            return cmd.ExecuteNonQuery() > 0;
        }

        public bool DeleteCategory(int categoryId, int userId)
        {
            using var conn = _db.GetConnection();

            // Prevent deleting category if transactions exist
            var checkTxSql = "SELECT COUNT(*) FROM [Transactions] WHERE [CategoryId] = @CategoryId AND [UserId] = @UserId";
            using (var checkCmd = new SqlCommand(checkTxSql, conn))
            {
                checkCmd.Parameters.AddWithValue("@CategoryId", categoryId);
                checkCmd.Parameters.AddWithValue("@UserId", userId);
                int txCount = (int)checkCmd.ExecuteScalar()!;
                if (txCount > 0)
                {
                    throw new ExpenseTrackerException($"Cannot delete category because {txCount} transaction(s) are linked to it. Reassign or delete those transactions first.", "EXP_ERR_CATEGORY_IN_USE");
                }
            }

            var deleteSql = "DELETE FROM [Categories] WHERE [CategoryId] = @CategoryId AND [UserId] = @UserId";
            using var cmd = new SqlCommand(deleteSql, conn);
            cmd.Parameters.AddWithValue("@CategoryId", categoryId);
            cmd.Parameters.AddWithValue("@UserId", userId);

            return cmd.ExecuteNonQuery() > 0;
        }
    }
}
