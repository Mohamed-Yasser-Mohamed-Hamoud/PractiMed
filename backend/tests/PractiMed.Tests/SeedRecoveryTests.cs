using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;

namespace PractiMed.Tests;

/// <summary>
/// The seed must be safe to run against a database that already has some of the sets. Each set has its
/// own guard, so a run that stopped half way is completed by the next one, a complete database is left
/// untouched, and no row is ever created twice. These run on the in-memory provider: they prove the
/// seeding logic, not transactional behaviour on SQL Server.
/// </summary>
public class SeedRecoveryTests
{
    private static PractiMedDbContext CreateContext(string database) =>
        new(new DbContextOptionsBuilder<PractiMedDbContext>()
            .UseInMemoryDatabase(database)
            .Options);

    private sealed record Counts(
        int Facilities,
        int Equipment,
        int Training,
        int EquipmentImages,
        int TrainingImages);

    private static async Task<Counts> ReadAsync(PractiMedDbContext db) =>
        new(
            await db.Facilities.CountAsync(),
            await db.Equipment.CountAsync(),
            await db.TrainingOpportunities.CountAsync(),
            await db.EquipmentImages.CountAsync(),
            await db.TrainingImages.CountAsync());

    [Fact]
    public async Task FullSeed_CreatesEverySet()
    {
        using var db = CreateContext(nameof(FullSeed_CreatesEverySet));

        await DbInitializer.SeedAsync(db);

        var counts = await ReadAsync(db);
        Assert.Equal(5, counts.Facilities);
        Assert.Equal(6, counts.Equipment);
        Assert.Equal(5, counts.Training);
        Assert.True(counts.EquipmentImages > 0);
        Assert.True(counts.TrainingImages > 0);
        Assert.Equal(27, await db.Governorates.CountAsync());
        Assert.Equal(4, await db.Roles.CountAsync());
    }

    [Fact]
    public async Task SecondRun_ChangesNothing()
    {
        using var db = CreateContext(nameof(SecondRun_ChangesNothing));

        await DbInitializer.SeedAsync(db);
        var first = await ReadAsync(db);

        await DbInitializer.SeedAsync(db);
        var second = await ReadAsync(db);

        Assert.Equal(first, second);

        // No duplicates hiding behind an unchanged row count.
        Assert.Equal(second.Facilities, await db.Facilities.Select(f => f.NameAr).Distinct().CountAsync());
        Assert.Equal(second.Equipment, await db.Equipment.Select(e => e.NameAr).Distinct().CountAsync());
        Assert.Equal(
            second.Training,
            await db.TrainingOpportunities.Select(t => t.TitleAr).Distinct().CountAsync());
    }

    /// <summary>
    /// The failure the audit found: the equipment and training blocks used to sit inside the facilities
    /// guard, so a run that committed the facilities and then failed left the rest missing for good.
    /// </summary>
    [Fact]
    public async Task PartialSeed_WithFacilitiesOnly_IsCompletedByTheNextRun()
    {
        using var db = CreateContext(nameof(PartialSeed_WithFacilitiesOnly_IsCompletedByTheNextRun));

        await DbInitializer.SeedAsync(db);
        var complete = await ReadAsync(db);

        // Rewind to the state a failed run leaves behind: facilities committed, equipment and training missing.
        db.EquipmentImages.RemoveRange(db.EquipmentImages);
        db.Equipment.RemoveRange(db.Equipment);
        db.TrainingImages.RemoveRange(db.TrainingImages);
        db.TrainingOpportunities.RemoveRange(db.TrainingOpportunities);
        await db.SaveChangesAsync();

        var partial = await ReadAsync(db);
        Assert.Equal(complete.Facilities, partial.Facilities);
        Assert.Equal(0, partial.Equipment);
        Assert.Equal(0, partial.Training);

        await DbInitializer.SeedAsync(db);

        var recovered = await ReadAsync(db);
        Assert.Equal(complete, recovered);
    }

    /// <summary>
    /// The reference sets are guarded separately from the demo rows, so a database with the demo rows
    /// but a missing lookup set still ends up complete.
    /// </summary>
    [Fact]
    public async Task PartialSeed_WithAMissingLookupSet_IsCompletedWithoutDuplicatingDemoRows()
    {
        using var db = CreateContext(nameof(PartialSeed_WithAMissingLookupSet_IsCompletedWithoutDuplicatingDemoRows));

        await DbInitializer.SeedAsync(db);
        var complete = await ReadAsync(db);

        db.Roles.RemoveRange(db.Roles);
        await db.SaveChangesAsync();
        Assert.Equal(0, await db.Roles.CountAsync());

        await DbInitializer.SeedAsync(db);

        Assert.Equal(4, await db.Roles.CountAsync());
        Assert.Equal(complete, await ReadAsync(db));
    }
}
