using System;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;

namespace CleanKeyAuthLogin
{
    public partial class LoginWindow : Window
    {
        // Flag estática para verificar se o login foi bem-sucedido
        public static bool LoginBemSucedido { get; private set; } = false;

        // Instância do KeyAuth - será configurada pelo usuário
        public static KeyAuth.api KeyAuthApp;

        private bool _keyAuthInicializado;

        public LoginWindow()
        {
            InitializeComponent();
            Loaded += Login_Load;
            LoginButton.IsEnabled = false;
            
            // Resetar a flag de login bem-sucedido ao criar uma nova instância
            LoginBemSucedido = false;
            
            // Inicializar o KeyAuth com configurações padrão (usuário deve configurar)
            InitializeKeyAuth();
            
            // Adicionar eventos para validação em tempo real
            Username.TextChanged += ValidateLoginFields;
            Password.PasswordChanged += ValidateLoginFields;
            
            // Carregar credenciais salvas se existirem
            CarregarCredenciaisSalvas();
        }

        private void InitializeKeyAuth()
        {
            try
            {
                // Usar a classe de configuração para inicializar o KeyAuth
                KeyAuthApp = KeyAuthConfig.InitializeKeyAuth();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Erro ao inicializar KeyAuth.\n\n" + ex.Message +
                    "\n\nOnde configurar:\nApp.config -> appSettings -> KeyAuth:AppName / KeyAuth:OwnerId / KeyAuth:AppVersion",
                    "Erro de Configuração",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                KeyAuthApp = null;
            }
        }

        private void ValidateLoginFields(object sender, EventArgs e)
        {
            bool isValid = !string.IsNullOrWhiteSpace(Username.Text) && 
                          !string.IsNullOrWhiteSpace(Password.Password);
            LoginButton.IsEnabled = _keyAuthInicializado && isValid;
        }

        private void CarregarCredenciaisSalvas()
        {
            try
            {
                var username = Properties.Settings.Default.SavedUsername;
                if (!string.IsNullOrWhiteSpace(username))
                {
                    Username.Text = username;
                }

                if (Properties.Settings.Default.SaveLogin)
                {
                    SaveLoginCheckBox.IsChecked = true;
                    Password.Password = Properties.Settings.Default.SavedPassword ?? "";
                }
            }
            catch
            {
            }
        }

        private void SalvarCredenciais()
        {
            try
            {
                if (SaveLoginCheckBox.IsChecked == true)
                {
                    Properties.Settings.Default.SavedUsername = Username.Text ?? "";
                    Properties.Settings.Default.SavedPassword = Password.Password ?? "";
                    Properties.Settings.Default.SaveLogin = true;
                }
                else
                {
                    Properties.Settings.Default.SavedUsername = "";
                    Properties.Settings.Default.SavedPassword = "";
                    Properties.Settings.Default.SaveLogin = false;
                }

                Properties.Settings.Default.Save();
            }
            catch
            {
            }
        }

        private async void Login_Load(object sender, RoutedEventArgs e)
        {
            try
            {
                // Verificar se o KeyAuth foi inicializado corretamente
                if (KeyAuthApp == null)
                {
                    MessageBox.Show("KeyAuth não foi inicializado corretamente. Verifique a configuração.", 
                                   "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                    Application.Current.Shutdown();
                    return;
                }

                // Mostrar indicador de carregamento
                LoginButton.Content = "Inicializando...";
                LoginButton.IsEnabled = false;
                
                await KeyAuthApp.init();
                _keyAuthInicializado = true;
                
                // Restaurar botão
                LoginButton.Content = "Login";
                ValidateLoginFields(null, null);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao inicializar KeyAuth: " + "\n\n" + ex.Message + 
                               "\n\nVerifique se os dados do KeyAuth estão configurados corretamente.", 
                               "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                Application.Current.Shutdown();
            }
        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            // Validação já é feita no evento ValidateLoginFields
        }

        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            // Validações básicas
            if (string.IsNullOrWhiteSpace(Username.Text))
            {
                MessageBox.Show("Por favor, insira seu nome de usuário.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                Username.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(Password.Password))
            {
                MessageBox.Show("Por favor, insira sua senha.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                Password.Focus();
                return;
            }

            // Desativar botão durante a verificação
            LoginButton.IsEnabled = false;
            LoginButton.Content = "Autenticando...";
            
            try
            {
                await KeyAuthApp.login(Username.Text, Password.Password);

                if (KeyAuthApp.response.success)
                {
                    // Login bem-sucedido - definir a flag como true
                    LoginBemSucedido = true;

                    SalvarCredenciais();
                    
                    // Mostrar mensagem de sucesso
                    LoginButton.Content = "Sucesso!";
                    
                    // Aguardar um pouco para mostrar o feedback
                    await Task.Delay(500);
                    
                    // Fechar a janela com resultado positivo
                    DialogResult = true;
                    Close();
                }
                else
                {
                    var title = "Erro de Autenticação";
                    var icon = MessageBoxImage.Error;
                    var friendly = GetFriendlyAuthMessage(KeyAuthApp.response.message, out title, out icon);
                    MessageBox.Show(friendly, title, MessageBoxButton.OK, icon);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao fazer login: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                LoginButton.Content = "Login";
                ValidateLoginFields(null, null);
            }
        }

        private static string GetFriendlyAuthMessage(string serverMessage, out string title, out MessageBoxImage icon)
        {
            title = "Erro de Autenticação";
            icon = MessageBoxImage.Error;

            var msg = (serverMessage ?? "").Trim();
            var m = msg.ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(m))
            {
                return "Não foi possível autenticar. Verifique usuário e senha e tente novamente.";
            }

            if (m.Contains("force hwid") || (m.Contains("hwid") && m.Contains("blank")))
            {
                title = "Configuração do KeyAuth";
                icon = MessageBoxImage.Warning;
                return "O KeyAuth está exigindo HWID e o servidor está recebendo HWID em branco.\n\n" +
                       "Correções possíveis:\n" +
                       "- No painel do KeyAuth, desative 'Force HWID' nas configurações do app, ou\n" +
                       "- Mantenha 'Force HWID' ativado e use HWID normal (este projeto já envia HWID automaticamente).\n\n" +
                       "Se ainda aparecer, faça Rebuild e tente novamente.";
            }

            if (m.Contains("expired") || m.Contains("expire") || m.Contains("subscription") || m.Contains("sub") || m.Contains("license") || m.Contains("licence") || m.Contains("licença") || m.Contains("licenca"))
            {
                title = "Licença";
                icon = MessageBoxImage.Warning;
                return "Sua licença está expirada ou você não possui uma assinatura ativa.";
            }

            if ((m.Contains("invalid") || m.Contains("incorrect")) && (m.Contains("user") || m.Contains("username")) && (m.Contains("pass") || m.Contains("password")))
            {
                return "Usuário ou senha incorretos.";
            }

            if (m.Contains("invalid user") || m.Contains("user not found") || m.Contains("username") || m.Contains("usuário") || m.Contains("usuario"))
            {
                return "Nome de usuário não encontrado.";
            }

            if (m.Contains("invalid password") || m.Contains("password") || m.Contains("senha"))
            {
                return "Senha incorreta.";
            }

            if (m.Contains("hwid") && (m.Contains("doesn't match") || m.Contains("doesnt match") || m.Contains("not match") || m.Contains("mismatch") || m.Contains("reset")))
            {
                title = "Atenção";
                icon = MessageBoxImage.Warning;
                return "O HWID deste computador não corresponde ao HWID vinculado à sua conta.\n\n" +
                       "Solicite um reset de HWID ao suporte/administrador e tente novamente.";
            }

            if (
                m.Contains("hwid") &&
                (m.Contains("already") || m.Contains("used") || m.Contains("bind") || m.Contains("linked") || m.Contains("another") || m.Contains("different") || m.Contains("register") || m.Contains("cadastrad"))
            )
            {
                title = "Atenção";
                icon = MessageBoxImage.Warning;
                return "Usuário já cadastrado em outro equipamento.";
            }

            if (
                (m.Contains("máquina") || m.Contains("maquina") || m.Contains("machine") || m.Contains("device")) &&
                (m.Contains("already") || m.Contains("used") || m.Contains("another") || m.Contains("different") || m.Contains("register") || m.Contains("cadastrad"))
            )
            {
                title = "Atenção";
                icon = MessageBoxImage.Warning;
                return "Usuário já cadastrado em outro equipamento.";
            }

            if (m.Contains("banned") || m.Contains("ban"))
            {
                title = "Conta";
                icon = MessageBoxImage.Warning;
                return "Sua conta está bloqueada. Entre em contato com o suporte.";
            }

            if (m.Contains("key") && (m.Contains("invalid") || m.Contains("not found")))
            {
                title = "Licença";
                icon = MessageBoxImage.Warning;
                return "Licença inválida. Verifique sua assinatura/chave e tente novamente.";
            }

            return msg;
        }
    }
}
