using Domain.Entities.Common;
using Domain.Repositories.Common;

namespace Application.Features.Common.Shared.DTOs;

/// <summary>
/// Looks up the names for a <see cref="PreviousLineupDto"/>. Players live in the sport context and names in the
/// common context, so the caller passes the person id of each career player.
/// </summary>
public static class PreviousLineupNames
{
    public static async Task<Dictionary<Guid, string>> ResolveAsync(
        IReadOnlyDictionary<Guid, Guid> personIdByPlayerId,
        IPersonRepository personRepository)
    {
        IEnumerable<Person> persons = await personRepository.GetByIdsAsync(personIdByPlayerId.Values.Distinct());
        Dictionary<Guid, string> nameByPersonId = persons.ToDictionary(person => person.Id, person => person.FullName);
        Dictionary<Guid, string> names = new();
        foreach (KeyValuePair<Guid, Guid> pair in personIdByPlayerId)
        {
            names[pair.Key] = nameByPersonId.GetValueOrDefault(pair.Value, string.Empty);
        }

        return names;
    }
}
