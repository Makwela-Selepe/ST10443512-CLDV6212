using ABCRetailers.Services;
using Azure.Storage.Blobs;
using Azure.Data.Tables;
using Azure.Storage.Queues;
using Azure.Storage.Files.Shares;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Register AzureStorageService
builder.Services.AddScoped<IAzureStorageService, AzureStorageService>();

// Get connection string
var connectionString = builder.Configuration.GetConnectionString("AzureStorage");

// Register Azure clients manually
builder.Services.AddSingleton(provider => new BlobServiceClient(connectionString));
builder.Services.AddSingleton(provider => new TableServiceClient(connectionString));
builder.Services.AddSingleton(provider => new QueueServiceClient(connectionString));
builder.Services.AddSingleton(provider => new ShareServiceClient(connectionString));

// Register individual clients for specific use
builder.Services.AddSingleton(provider =>
{
    return new BlobServiceClient(connectionString);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();