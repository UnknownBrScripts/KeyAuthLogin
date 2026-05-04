using System.Configuration;
using KeyAuth;

namespace CleanKeyAuthLogin
{
    public static class KeyAuthConfig
    {
        private const string AppNameKey = "KeyAuth:AppName";
        private const string OwnerIdKey = "KeyAuth:OwnerId";
        private const string AppVersionKey = "KeyAuth:AppVersion";

        private static string GetSetting(params string[] keys)
        {
            foreach (var key in keys)
            {
                var value = ConfigurationManager.AppSettings[key];
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value.Trim();
                }
            }

            return null;
        }

        private static bool IsPlaceholder(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return true;
            }

            return string.Equals(value.Trim(), "PREENCHA_AQUI", System.StringComparison.OrdinalIgnoreCase);
        }

        private static string Mask(string value)
        {
            if (value == null)
            {
                return "<null>";
            }

            var trimmed = value.Trim();
            if (trimmed.Length == 0)
            {
                return "<vazio>";
            }

            if (trimmed.Length <= 4)
            {
                return new string('*', trimmed.Length);
            }

            return trimmed.Substring(0, 2) + new string('*', trimmed.Length - 4) + trimmed.Substring(trimmed.Length - 2);
        }

        public static api InitializeKeyAuth()
        {
            var appName = GetSetting(AppNameKey, "KeyAuthAppName", "KeyAuth.AppName");
            var ownerId = GetSetting(OwnerIdKey, "KeyAuthOwnerId", "KeyAuth.OwnerId", "KeyAuth:OwnerID");
            var appVersion = GetSetting(AppVersionKey, "KeyAuthAppVersion", "KeyAuth.AppVersion");

            if (IsPlaceholder(appName) || IsPlaceholder(ownerId) || IsPlaceholder(appVersion))
            {
                var configPath = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None).FilePath;
                throw new System.Exception(
                    "Configuração do KeyAuth não encontrada.\n\n" +
                    "Preencha no App.config:\n" +
                    "- " + AppNameKey + "\n" +
                    "- " + OwnerIdKey + "\n" +
                    "- " + AppVersionKey + "\n\n" +
                    "Arquivo de configuração carregado:\n" + configPath + "\n\n" +
                    "Valores atuais (mascarados):\n" +
                    "- AppName: " + Mask(appName) + "\n" +
                    "- OwnerId: " + Mask(ownerId) + (ownerId == null ? "" : " (" + ownerId.Length + ")") + "\n" +
                    "- AppVersion: " + Mask(appVersion) + "\n\n" +
                    "Se você alterou o App.config e mesmo assim aparece PREENCHA_AQUI, faça Rebuild e execute novamente."
                );
            }

            if (ownerId.Length != 10)
            {
                var configPath = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None).FilePath;
                throw new System.Exception(
                    "OwnerId inválido.\n\n" +
                    "O valor de " + OwnerIdKey + " deve ter exatamente 10 caracteres.\n" +
                    "Valor atual (mascarado): " + Mask(ownerId) + " (" + ownerId.Length + " caracteres)\n\n" +
                    "Arquivo de configuração carregado:\n" + configPath
                );
            }

            return new api(appName, ownerId, appVersion);
        }
    }
}
