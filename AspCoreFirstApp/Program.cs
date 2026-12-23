using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    // Binding errors (text in a number field, empty value...) in French.
    // Validation attributes ([Required]...) carry their own ErrorMessage.
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "Ce champ est obligatoire.");
    messages.SetValueIsInvalidAccessor(value => $"La valeur « {value} » n'est pas valide.");
    messages.SetAttemptedValueIsInvalidAccessor((value, _) => $"La valeur « {value} » n'est pas valide.");
    messages.SetValueMustBeANumberAccessor(_ => "Ce champ doit être un nombre.");
});

// EF Core: registers ApplicationDbContext (Scoped = one instance per HTTP request).
// The connection string comes from the configuration (user-secrets in development).
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Second context, second database: rentals and customers.
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection2")));

// Third context, third database: accounts and roles.
builder.Services.AddDbContext<AppIdentityDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("IdentityConnection")));

// Identity: UserManager, SignInManager, RoleManager, authentication cookie and Razor pages of the account.
builder.Services.AddDefaultIdentity<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddErrorDescriber<FrenchIdentityErrorDescriber>()
    .AddEntityFrameworkStores<AppIdentityDbContext>();
builder.Services.AddRazorPages();

builder.Services.Configure<IdentityOptions>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
});

// Repositories: each entity is bound to the context of its database. The open generic registration
// AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>)) cannot work here (TP4 question Q1).
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddScoped<IGenericRepository<Genre>, GenreRepository>();
builder.Services.AddScoped<IGenericRepository<Customer>, CustomerRepository>();
builder.Services.AddScoped<IGenericRepository<MembershipType>, MembershipTypeRepository>();
builder.Services.AddScoped<IGenericRepository<Rental>, RentalRepository>();
builder.Services.AddScoped<ICatalogUnitOfWork, CatalogUnitOfWork>();
builder.Services.AddScoped<IRentalUnitOfWork, RentalUnitOfWork>();

// Services. Scoped, not Singleton: they use the DbContexts, which only live for one request (Q5).
builder.Services.AddScoped<IMovieService, MovieService>();
builder.Services.AddScoped<IGenreService, GenreService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IRentalService, RentalService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<ICustomerAccountService, CustomerAccountService>();

// MongoDB (reviews). Singleton: MongoClient is thread-safe and holds the connection pool,
// so one instance is shared by the whole app (a DbContext, on the contrary, is Scoped).
builder.Services.AddSingleton<IMongoClient>(
    new MongoClient(builder.Configuration.GetConnectionString("MongoDb")));
builder.Services.AddSingleton(provider =>
    provider.GetRequiredService<IMongoClient>().GetDatabase("CinemaReviews"));
builder.Services.AddSingleton<IReviewRepository, ReviewRepository>();

var app = builder.Build();

// Index on reviews.movieId. The application must start even if MongoDB is down.
try
{
    await app.Services.GetRequiredService<IReviewRepository>().EnsureIndexesAsync();
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "MongoDB is not available: the review index was not created");
}

await IdentitySeeder.SeedAsync(app.Services, app.Configuration, app.Logger);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// Order matters: authentication reads the cookie and fills User, authorization then checks its roles (Q7).
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Questions 1-3, conventional version (kept for reference).
// Disabled since question 4: MovieController now uses attribute routing ([Route], [HttpGet]),
// and an attribute-routed action can no longer be reached through a conventional route.
// app.MapControllerRoute(
//     name: "moviesByRelease",
//     pattern: "Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}",
//     defaults: new { controller = "Movie", action = "ByRelease" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


// Pages of Identity: /Identity/Account/Login, Register, Logout...
app.MapRazorPages()
    .WithStaticAssets();

app.Run();
