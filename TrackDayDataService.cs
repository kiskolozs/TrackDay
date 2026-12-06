using SQLite;

namespace TrackDay;

public class TrackDayDataService
{
    private SQLiteAsyncConnection database;
    private Task initialization;

    public TrackDayDataService()
    {
        var path = Path.Combine(FileSystem.AppDataDirectory, "trackday.db3");
        database = new SQLiteAsyncConnection(path);
        initialization = InitializeDatabase();
    }

    private async Task InitializeDatabase()
    {
        await database.CreateTableAsync<Vehicles>();
        await database.CreateTableAsync<Result>();
    }

    public async Task<List<Vehicles>> GetVehicles()
    {
        await initialization;
        return await database.Table<Vehicles>().ToListAsync();
    }

    public async Task SaveVehicle(Vehicles vehicle)
    {
        await initialization;
        await database.InsertOrReplaceAsync(vehicle);
    }

    public async Task DeleteVehicle(Guid id)
    {
        await initialization;
        await database.DeleteAsync<Vehicles>(id);
    }

    public async Task<List<Result>> GetResults()
    {
        await initialization;
        return await database.Table<Result>().OrderByDescending(item => item.Date).ToListAsync();
    }

    public async Task SaveResult(Result result)
    {
        await initialization;
        await database.InsertAsync(result);
    }
}

