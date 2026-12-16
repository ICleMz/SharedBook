using Microsoft.EntityFrameworkCore;
using SharedBook.Application.Accounts;
using SharedBook.Domain.Accounts;

namespace SharedBook.Infrastructure.Persistence.Repositories;

internal sealed class ExternalLoginRepository(SharedBookDbContext dbContext) : IExternalLoginRepository
{
    public Task<ExternalLogin?> FindAsync(LoginProvider provider, string subject, CancellationToken cancellationToken) =>
        dbContext.ExternalLogins.SingleOrDefaultAsync(
            login => login.Provider == provider && login.Subject == subject,
            cancellationToken);

    public void Add(ExternalLogin login) => dbContext.ExternalLogins.Add(login);
}

internal sealed class SessionRepository(SharedBookDbContext dbContext) : ISessionRepository
{
    public Task<Session?> FindByRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken) =>
        dbContext.Sessions.SingleOrDefaultAsync(
            session => session.RefreshTokenHash == refreshTokenHash
                || session.PreviousRefreshTokenHash == refreshTokenHash,
            cancellationToken);

    public void Add(Session session) => dbContext.Sessions.Add(session);
}
