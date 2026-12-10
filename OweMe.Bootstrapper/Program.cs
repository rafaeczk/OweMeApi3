using OweMe.Modules.Accounts.Api;
using OweMe.Modules.Currency.Api;
using OweMe.Modules.Friends.Api;
using OweMe.Modules.Groups.Api;
using OweMe.Modules.Ledger.Api;
using OweMe.Shared.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure();

builder.Services.AddAccountsModule();
builder.Services.AddCurrencyModule();
builder.Services.AddFriendsModule();
builder.Services.AddGroupsModule();
builder.Services.AddLedgerModule();

var app = builder.Build();

app.UseInfrastructure();

app.UseAccountsModule();
app.UseCurrencyModule();
app.UseFriendsModule();
app.UseGroupsModule();
app.UseLedgerModule();
app.Run();
