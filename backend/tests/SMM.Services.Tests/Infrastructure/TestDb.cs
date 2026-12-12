using Microsoft.EntityFrameworkCore;
using SMM.Data;

namespace SMM.Services.Tests.Infrastructure;

public static class TestDb
{
    public static SmmDbContext Create()
    {
        var options = new DbContextOptionsBuilder<SmmDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new SmmDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }
}
