using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.Repositories;
using CinemaApp.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// ── SQL Server (catalogue + locations) ───────────────────────────────────────
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection2")));

// ── Identity (comptes et rôles, contexte dédié, cf. Q6) ──────────────────────
builder.Services.AddDbContext<AppIdentityDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("IdentityConnection")));
// AddIdentity et non AddDefaultIdentity : les pages sont dans AccountController, sans l'UI Razor par défaut.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
    {
        o.SignIn.RequireConfirmedAccount = false;
        o.Stores.MaxLengthForKeys = 128; // valeur d'AddDefaultIdentity, utilisée par la migration InitialIdentity
    })
    .AddEntityFrameworkStores<AppIdentityDbContext>()
    .AddDefaultTokenProviders();
// Politique de mot de passe
builder.Services.Configure<IdentityOptions>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
});
builder.Services.AddRazorPages();

// ── MongoDB (avis clients) ───────────────────────────────────────────────────
// MongoDB ne stocke QUE les avis ; clients et locations sont dans RentalDbContext (SQL Server).
// ReviewService est Singleton : IMongoClient est thread-safe et doit être réutilisé.
builder.Services.Configure<MongoDbSettings>(
    builder.Configuration.GetSection("MongoDB"));
builder.Services.AddSingleton<IReviewRepository, ReviewRepository>();
builder.Services.AddSingleton<ReviewService>();

// ── Repositories / Unit of Work (un jeu par DbContext, cf. Q1/Q2) ─────────────
// Scoped : ils dépendent d'un DbContext scoped (un Singleton provoquerait une captive dependency).
// Catalogue (ApplicationDbContext)
builder.Services.AddScoped(typeof(IApplicationRepository<>), typeof(ApplicationRepository<>));
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
// Location (RentalDbContext)
builder.Services.AddScoped(typeof(IRentalRepository<>), typeof(RentalRepository<>));
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IRentalUnitOfWork, RentalUnitOfWork>();

// ── Services métier (Controller → Service → Repository → DbContext) ───────────
builder.Services.AddScoped<IMovieService, MovieService>();
builder.Services.AddScoped<IGenreService, GenreService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IRentalService, RentalService>();
builder.Services.AddScoped<IUserService, UserService>();

var app = builder.Build();

// Seed des rôles et de l'administrateur. Un scope est nécessaire : UserManager et RoleManager sont scoped.
using (var scope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(scope.ServiceProvider, app.Configuration, app.Logger);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication(); // avant UseAuthorization (cf. Q7)
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();


app.Run();
