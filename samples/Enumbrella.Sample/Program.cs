using System.Text.Json;
using System.Text.Json.Serialization;
using Enumbrella;
using Enumbrella.Sample;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration["AllowedHosts"] = "localhost;127.0.0.1;[::1]";
builder.Services.AddOpenApi(options => options.AddEnumDescriptions());
builder.Services.ConfigureHttpJsonOptions(json => json.SerializerOptions.Converters.Add(
    new JsonStringEnumConverter<PaymentMethod>(JsonNamingPolicy.CamelCase)));

var app = builder.Build();
app.MapOpenApi();
app.MapScalarApiReference(options => options
    .DisableTelemetry()
    .DisableAgent()
    .DisableDefaultFonts()
    .HideDeveloperTools()
    .HideClientButton()
    .WithTitle("Enumbrella.Sample"));
app.MapGet("/", () => Results.Redirect("/scalar/")).ExcludeFromDescription();
app.MapGet("/orders/{id}", (int id) => new Order(id, OrderStatus.Pending));
app.MapGet("/payments/{id}", (int id) => new Payment(id, PaymentMethod.Card));

app.Run();
