using System;
using System.Windows;

namespace CleanKeyAuthLogin
{
    public partial class App : Application
    {
        private void Application_Startup(object sender, StartupEventArgs e)
        {
            // Mostrar a janela de login
            var loginWindow = new LoginWindow();
            
            // Se o login for bem-sucedido, você pode abrir a janela principal aqui
            // Caso contrário, a aplicação será fechada
            if (loginWindow.ShowDialog() == true && LoginWindow.LoginBemSucedido)
            {
                // Aqui você pode abrir a janela principal do seu aplicativo
                // MessageBox.Show("Login bem-sucedido! Pode prosseguir com o aplicativo principal.");
                
                // Para este exemplo, apenas mostramos uma mensagem e fechamos
                // Em um projeto real, você abriria a janela principal aqui
                MessageBox.Show("Autenticação realizada com sucesso!\n\nConfigure seu aplicativo principal para usar esta autenticação.", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                // Login falhou ou foi cancelado
                Shutdown();
            }
        }
    }
}