using System.Text;
using LMS.Application.Cqrs;
using LMS.Infrastructure;
using LMS.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddMediatR(c => c.RegisterServicesFromAssembly(typeof(RegisterUserCommand).Assembly));
builder.Services.AddControllers();

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = jwt.Issuer, ValidateAudience = true, ValidAudience = jwt.Audience,
        ValidateLifetime = true, ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
        NameClaimType = "email", RoleClaimType = "role", ClockSkew = TimeSpan.FromSeconds(30)
    };
});
builder.Services.AddAuthorization();
var clientUrl = builder.Configuration["Client:BaseUrl"] ?? "https://localhost:57932";
builder.Services.AddCors(o => o.AddPolicy("client", p => p.WithOrigins(clientUrl).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

var app = builder.Build();
app.UseExceptionHandler(errors => errors.Run(async context =>
{
    var feature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
    var status = feature?.Error switch
    { 
        UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
        InvalidOperationException => StatusCodes.Status400BadRequest,
        _ => StatusCodes.Status500InternalServerError 
    };
    context.Response.StatusCode = status;
    var message = status == StatusCodes.Status500InternalServerError ? "Unexpected server error." : feature?.Error.Message;
    await context.Response.WriteAsJsonAsync(new { message });
}));
app.UseHttpsRedirection(); 
app.UseCors("client");
app.UseAuthentication();
app.UseAuthorization(); 
app.MapControllers();

//if (app.Environment.IsDevelopment())
//{
//    await using var scope = app.Services.CreateAsyncScope();
//    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
//    await db.Database.EnsureCreatedAsync();
//}
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();
app.MapFallbackToFile("index.html");
app.Run();
