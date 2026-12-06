using Microsoft.AspNetCore.Authentication.Cookies;
using NekoDash.Services;

var builder = WebApplication.CreateBuilder(args);

// --- Сервисы ---------------------------------------------------------------
// Store — наше "хранилище": JSON-файл в App_Data, без БД и без NuGet-пакетов.
builder.Services.AddSingleton<Store>();
builder.Services.AddControllersWithViews();

// Аутентификация через cookie (стандартный механизм ASP.NET Core).
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
        options.Cookie.Name = "neko.auth";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;

        // Для AJAX-запросов к /api/* не редиректим на страницу логина, а отдаём 401 JSON.
        options.Events.OnRedirectToLogin = ctx =>
        {
            if (ctx.Request.Path.StartsWithSegments("/api"))
            {
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return ctx.Response.WriteAsJsonAsync(new { error = "Требуется авторизация" });
            }

            ctx.Response.Redirect(ctx.RedirectUri);
            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// CSRF-защита без antiforgery-токенов: все изменяющие AJAX-запросы обязаны
// присылать заголовок X-Api-Request. Кросс-доменный fetch его не поставит.
app.Use(async (ctx, next) =>
{
    var m = ctx.Request.Method;
    if (ctx.Request.Path.StartsWithSegments("/api")
        && (HttpMethods.IsPost(m) || HttpMethods.IsPut(m) || HttpMethods.IsDelete(m))
        && ctx.Request.Headers["X-Api-Request"] != "1")
    {
        ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
        await ctx.Response.WriteAsJsonAsync(new { error = "Нет заголовка X-Api-Request" });
        return;
    }

    await next();
});

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
