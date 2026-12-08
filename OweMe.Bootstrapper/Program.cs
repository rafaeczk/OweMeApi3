using OweMe.Modules.Accounts.Api;
using OweMe.Modules.Friends.Api;
using OweMe.Modules.Groups.Api;
using OweMe.Modules.Ledger.Api;
using OweMe.Shared.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure();

builder.Services.AddAccountsModule();
builder.Services.AddFriendsModule();
builder.Services.AddGroupsModule();
builder.Services.AddLedgerModule();
//builder.Services.AddOperatorsModule();
//builder.Services.AddTechniciansModule();
//builder.Services.AddFilesModule();
//builder.Services.AddJobsModule();
//builder.Services.AddReportsModule();
//builder.Services.AddAssetsModule();


var app = builder.Build();

app.UseInfrastructure();

app.UseAccountsModule();
app.UseFriendsModule();
app.UseGroupsModule();
app.UseLedgerModule();
//app.UseOperatorsModule();
//app.UseTechniciansModule();
//app.UseFilesModule();
//app.UseJobsModule();
//app.UseReportsModule();
//app.UseAssetsModule();
app.Run();
