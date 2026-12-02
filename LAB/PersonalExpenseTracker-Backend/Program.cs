using PersonalExpenseTracker.Data;
using PersonalExpenseTracker.Services;

var builder = WebApplication.CreateBuilder(args);

// Add MVC Services (Lab 6)
builder.Services.AddControllersWithViews();

// Add REST API Controllers (Lab 10)
builder.Services.AddControllers();

// Register ADO.NET Database Helper as Singleton (Lab 8)
builder.Services.AddSingleton<DatabaseHelper>();

// Register Domain Services with Dependency Injection (Lab 2: Interfaces)
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ITransactionService, TransactionService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IBudgetService, BudgetService>();
builder.Services.AddScoped<IReportService, ReportService>();

// Add Session Support (Lab 5: Session & Cookies)
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".PersonalExpenseTracker.Session";
});

var app = builder.Build();

// Auto-initialize Database and seed tables & team data on startup (Lab 8)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DatabaseHelper>();
    db.InitializeDatabase();
}

// Configure middleware pipeline (Lab 10: Middleware)
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Enable Session Middleware before endpoints
app.UseSession();

app.UseAuthorization();

// Map MVC Default Route to Login Page (Lab 6: Routing)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

// Map REST API Controllers (Lab 10)
app.MapControllers();

app.Run();
