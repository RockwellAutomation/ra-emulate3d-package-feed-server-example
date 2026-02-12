namespace PackageFeedServer.Authentication {
    public class AuthenticationSettings {
        public string Mode { get; set; } = "OAuth"; // "OAuth" or "Basic"
        
        public BasicAuthSettings? Basic { get; set; }
        
        public OAuthSettings? OAuth { get; set; }
    }
    
    public class BasicAuthSettings {
        public string ConnectionString { get; set; } = string.Empty;
        public DefaultUserSettings? DefaultUser { get; set; }
    }
    
    public class DefaultUserSettings {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
    
    public class OAuthSettings {
        public GoogleSettings? Google { get; set; }
        public MicrosoftSettings? Microsoft { get; set; }
    }
    
    public class GoogleSettings {
        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
    }
    
    public class MicrosoftSettings {
        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
    }
}
