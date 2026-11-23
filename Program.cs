using System.Text;
using Microsoft.AspNetCore.Mvc;
using Azure.Identity;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Services/Logging added to the Builder, then actually need to be added to the pipeline
builder.Services.AddProblemDetails();
builder.Services.AddHttpLogging(opts => opts.LoggingFields = Microsoft.AspNetCore.HttpLogging.HttpLoggingFields.RequestProperties);
builder.Services.AddApplicationInsightsTelemetry();
builder.Logging.AddFilter("Microsoft.AspNetCore.HttpLogging", LogLevel.Information);

//builder.Services.AddHealthChecks();
//builder.Services.AddRazorPages();

builder.Services.Configure<RouteOptions>(options =>
{
    options.LowercaseUrls = true;
    options.AppendTrailingSlash = true;
});

WebApplication app = builder.Build();

//app.UseStaticFiles();
app.UseStatusCodePages();
app.UseRouting();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
}
else
{
    app.UseHttpLogging();
    app.UseDeveloperExceptionPage();
}

List<string> names = new List<string>() { "steve", "mark", "jim" };

// Endpoint registration (endpoint handler = () => { ... })
app.MapGet("/", () => "Hello World!");

app.MapGet("test/{id:int}/name",
    ([FromRoute] int id,
     [FromQuery] string name) 
     => $"Test page with ID: {id} and name: {name}");

app.MapGet("/ABOUT/{name}", (string name) => $"About page for {name}").WithName("About");
app.MapGet("/links", (LinkGenerator linkGenerator) =>
{
    string aboutLink = linkGenerator.GetPathByName("About", new { name = "JEREMY"})!;
    return $"New link => {aboutLink}";
});

app.MapGet("/redirection", () => Results.RedirectToRoute("About", new { name = "John"}));


app.MapGet("/error", () => "An error occurred.");
app.MapGet("/name/{person}", (string person) =>
    names.Contains(person)
    ? TypedResults.Ok(person)
    : Results.Problem(statusCode: 404));
//.AddEndpointFilter<ValidationHelper>();
app.MapGet("/constraint/{id:max(10)?}", (int? id) =>
    id > 0
    ? $"Testing constraint with ID: {id}"
    : $"Cant be {(id == null ? "empty" : id)}");

app.MapGet("/constraint/{**others}", (string others) =>
{
    string[] parts = others.Split('/');
    StringBuilder sb = new StringBuilder();

    sb.AppendLine("Here are all the parts");
    int i = 1;
    foreach (var part in parts)
    {
        sb.AppendLine($"\tPart {i++}: {part}");
    }
    return sb.ToString();


});

app.MapGet("/array", 
    ([FromQuery(Name = "id")] Person[] ids) => $"Received {ids.Length} values");

app.MapGet("/personObject/{id}", (Person id) => $"Person object with ID: {id}");

//app.MapHealthChecks("/health");
//app.MapRazorPages();

app.Run();

public record struct Person(int Id) 
{
    public static bool TryParse(string? s, out Person result)
    {
        if ((!string.IsNullOrEmpty(s))
            && int.TryParse(s, out int id))
        {
            result = new Person(id);
            return true;
        }
        result = default;
        return false;
    }
    public override string ToString() => Id.ToString();
}

class ValidationHelper : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var name = context.GetArgument<string>(0);
        if (string.IsNullOrEmpty(name) || !name.StartsWith('s'))
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    { "name", new[] { "Invalid name. Must start with s" } }
                });
        }
        return await next(context);
    }
}