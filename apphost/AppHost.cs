var builder = DistributedApplication.CreateBuilder(args);

var mysql = builder.AddMySql("mysql")
    .WithDataVolume();

var saleInZimDb = mysql.AddDatabase("saleinzimdb");

var storage = builder.AddAzureStorage("storage")
    .RunAsEmulator(); // Azurite container locally; real Azure Storage when published

var files = storage.AddBlobs("files");

// API only. The Angular frontend is run separately (`npm start` in frontend/) and reaches the
// API through proxy.conf.js, which targets the API's stable launchSettings ports (http 5082 /
// https 7158) — the same ports Aspire binds for this resource.
builder.AddProject<Projects.SaleInZim_Api>("api")
    .WithReference(saleInZimDb).WaitFor(saleInZimDb)
    .WithReference(files).WaitFor(storage)
    .WithExternalHttpEndpoints();

builder.Build().Run();
