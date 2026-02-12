namespace PackageFeedServer.Authentication {
    public interface IAuthService {
        Task<bool> ValidateCredentialsAsync(string username, string password);
        Task<bool> CreateUserAsync(string username, string password);
        Task<User?> GetUserByUsernameAsync(string username);
    }
}
