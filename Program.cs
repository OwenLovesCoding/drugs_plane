using RequestAllServices;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Registers all Services
// builder.Services.Scan(scan =>
//     scan.FromAssemblyOf<Program>()
//         .AddClasses(classes => classes.AssignableToAny(typeof(RequestService))) // or just .Where(t => t.Name.EndsWith("Service"))
//         .AsSelf()
//         .WithScopedLifetime()
// );

// Add services to the container.
builder.Services.AddHttpClient<RequestService>();

builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddPolicy(
        "AllowAll",
        policy =>
        {
            policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
        }
    );
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
app.UseCors("AllowAll");

app.MapControllers();

app.UseHttpsRedirection();

app.Run();
