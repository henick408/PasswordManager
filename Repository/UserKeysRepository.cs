using PasswordManager.CustomExceptions;
using PasswordManager.Model;
using Supabase.Postgrest;

namespace PasswordManager.Repository;

public class UserKeysRepository(Supabase.Client supabase)
{
    public async Task<UserKeys?> GetAsync()
    {
        EnsureThatLoggedIn();
        var response = await supabase.From<UserKeys>().Get();
        return response.Models.SingleOrDefault();
    }

    public async Task<UserKeys> InsertAsync(UserKeys userKeys)
    {
        EnsureThatLoggedIn();
        var response = await supabase.From<UserKeys>().Insert(userKeys,
            new QueryOptions { Returning = QueryOptions.ReturnType.Representation });
        return response.Models.Single();
    }

    private void EnsureThatLoggedIn()
    {
        if (supabase.Auth.CurrentSession is null)
        {
            throw new UnauthenticatedUserException();
        }
    }
}
