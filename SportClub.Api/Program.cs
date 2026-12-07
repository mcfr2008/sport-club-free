using SportClub.Api;

var builder = WebApplication.CreateBuilder(args);
builder.AddSportClubApi();

var app = builder.Build();
app.UseSportClubApi();
app.Run();
