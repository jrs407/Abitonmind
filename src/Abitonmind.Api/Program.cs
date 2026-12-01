using Abitonmind.Data;
using Abitonmind.Data.Entidades;
using Abitonmind.Api.Endpoints;
using Abitonmind.Api.Servicios;
using Abitonmind.Api.Seguridad;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

string cadena = builder.Configuration.GetConnectionString("Abitonmind")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'Abitonmind'. Ponla con dotnet user-secrets.");

builder.Services.AddDbContext<AbitonmindContext>(opciones => opciones.UseNpgsql(cadena));

builder.Services.AddIdentityApiEndpoints<Usuario>().AddRoles<IdentityRole>().AddEntityFrameworkStores<AbitonmindContext>();

builder.Services.AddAuthorizationBuilder().AddPolicy(Politicas.SoloAdmin, p => p.RequireRole(Roles.Admin));

builder.Services.AddProblemDetails();

builder.Services.AddValidation();

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddScoped<HoyDelUsuario>(); 

builder.Services.AddScoped<Versiones>(); 

var app = builder.Build();

app.UseExceptionHandler();

app.UseStatusCodePages();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AbitonmindContext>();
    db.Database.Migrate();

    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    if (!await roles.RoleExistsAsync(Roles.Admin))
    {
        await roles.CreateAsync(new IdentityRole(Roles.Admin));
    }

    var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();

    string? email = app.Configuration["Admin:Email"];
    Usuario? elegido = null;

    if (!string.IsNullOrWhiteSpace(email))
    {
        elegido = await usuarios.FindByEmailAsync(email);
    }

    var conRol = await usuarios.GetUsersInRoleAsync(Roles.Admin);

    foreach (var usuario in conRol)
    {
        if (elegido is null || usuario.Id != elegido.Id)
        {
            await usuarios.RemoveFromRoleAsync(usuario, Roles.Admin);
        }
    }

    if (elegido is not null && !await usuarios.IsInRoleAsync(elegido, Roles.Admin))
    {
        await usuarios.AddToRoleAsync(elegido, Roles.Admin);
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.MapGroup("/api/cuenta").MapIdentityApi<Usuario>();

app.MapHabitos();

app.MapPasosMinimos();

app.MapUsuarios();

app.MapFrases();

app.Run();
