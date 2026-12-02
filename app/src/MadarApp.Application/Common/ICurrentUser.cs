namespace MadarApp.Application.Common;

public interface ICurrentUser
{
    /// <summary>Stable identifier of the signed-in user. Never taken from request input.</summary>
    string Id { get; }
}
