using System.Text.Json;
using System.Text.Json.Serialization;
using Data.Dashboard.Application;
using Data.Dashboard.Domain;
using Microsoft.EntityFrameworkCore;

namespace Data.Dashboard.Repositories;

public sealed class SavedQueryRepository(
    DataDashboardDbContext dbContext,
    TimeProvider timeProvider) : ISavedQueryRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<IReadOnlyList<SavedQueryDto>> GetAllAsync(
        Guid? connectionId,
        CancellationToken cancellationToken)
    {
        var query = dbContext.SavedQueries.AsNoTracking();
        if (connectionId.HasValue)
        {
            query = query.Where(item => item.ConnectionId == connectionId.Value);
        }

        var records = await query
            .OrderByDescending(item => item.UpdatedAtUtc)
            .ToListAsync(cancellationToken);
        return records.Select(ToDto).ToList();
    }

    public async Task<SavedQueryDto?> GetAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var query = await dbContext.SavedQueries
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return query is null ? null : ToDto(query);
    }

    public async Task<SavedQueryDto> CreateAsync(
        string name,
        VisualQueryDefinition definition,
        Guid createdByUserId,
        CancellationToken cancellationToken)
    {
        await EnsureNameIsAvailableAsync(name, null, cancellationToken);
        var now = timeProvider.GetUtcNow();
        var query = new SavedQuery
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            ConnectionId = definition.ConnectionId,
            DefinitionJson = JsonSerializer.Serialize(definition, JsonOptions),
            CreatedByUserId = createdByUserId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        dbContext.SavedQueries.Add(query);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(query);
    }

    public async Task<SavedQueryDto?> UpdateAsync(
        Guid id,
        string name,
        VisualQueryDefinition definition,
        CancellationToken cancellationToken)
    {
        var query = await dbContext.SavedQueries
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (query is null)
        {
            return null;
        }

        await EnsureNameIsAvailableAsync(name, id, cancellationToken);
        query.Name = name.Trim();
        query.ConnectionId = definition.ConnectionId;
        query.DefinitionJson = JsonSerializer.Serialize(definition, JsonOptions);
        query.UpdatedAtUtc = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(query);
    }

    public async Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var query = await dbContext.SavedQueries
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (query is null)
        {
            return false;
        }

        var components = await dbContext.DashboardComponents
            .Where(component => component.SavedQueryId == id)
            .ToListAsync(cancellationToken);
        dbContext.DashboardComponents.RemoveRange(components);
        dbContext.SavedQueries.Remove(query);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task EnsureNameIsAvailableAsync(
        string name,
        Guid? excludedQueryId,
        CancellationToken cancellationToken)
    {
        var normalizedName = name.Trim().ToUpperInvariant();
        var matches = dbContext.SavedQueries
            .Where(query => query.Name.ToUpper() == normalizedName);
        if (excludedQueryId.HasValue)
        {
            matches = matches.Where(query => query.Id != excludedQueryId.Value);
        }

        if (await matches.AnyAsync(cancellationToken))
        {
            throw new ArgumentException(
                "A saved query with this name already exists.",
                nameof(name));
        }
    }

    private static SavedQueryDto ToDto(SavedQuery query)
    {
        var definition = JsonSerializer.Deserialize<VisualQueryDefinition>(
            query.DefinitionJson,
            JsonOptions)
            ?? throw new InvalidOperationException("A saved query has an invalid definition.");
        return new SavedQueryDto(
            query.Id,
            query.Name,
            query.ConnectionId,
            definition,
            query.CreatedAtUtc,
            query.UpdatedAtUtc);
    }
}
