using Google.Apis.Auth;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Util;
using Google.Apis.Util.Store;

namespace GoogleAuthLib
{
    public class GoogleAuthResult
    {
        public string Email { get; set; }
        public string Name { get; set; }
        public string IdToken { get; set; }
        public bool Success => !string.IsNullOrEmpty(IdToken);
        public string ErrorMessage { get; set; }
    }

    public class GoogleAuthService
    {
        private readonly string _clientId;
        private readonly string _clientSecret;

        public GoogleAuthService(string clientId, string clientSecret)
        {
            _clientId = clientId;
            _clientSecret = clientSecret;
        }

        public async Task<GoogleAuthResult> LoginAsync()
        {
            try
            {
                var clientSecrets = new ClientSecrets
                {
                    ClientId = _clientId,
                    ClientSecret = _clientSecret
                };

                string[] scopes = { "email", "profile", "openid" };

                var flow = new GoogleAuthorizationCodeFlow(
                    new GoogleAuthorizationCodeFlow.Initializer
                    {
                        ClientSecrets = clientSecrets,
                        Scopes = scopes,
                        DataStore = new FileDataStore("GoogleAuthDLL", true)
                    });

                var authApp = new AuthorizationCodeInstalledApp(flow, new LocalServerCodeReceiver());
                var credential = await authApp.AuthorizeAsync("user", CancellationToken.None);

                if (credential.Token.IsExpired(SystemClock.Default))
                    await credential.RefreshTokenAsync(CancellationToken.None);

                var idToken = credential.Token.IdToken;
                if (idToken == null)
                {
                    return new GoogleAuthResult
                    {
                        ErrorMessage = "IdToken is null"
                    };
                }

                var payload = await GoogleJsonWebSignature.ValidateAsync(idToken);

                return new GoogleAuthResult
                {
                    Email = payload.Email,
                    Name = payload.Name ?? payload.Email,
                    IdToken = idToken
                };
            }
            catch (Exception ex)
            {
                return new GoogleAuthResult
                {
                    ErrorMessage = ex.Message
                };
            }
        }
    }
}