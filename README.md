
## O que vem pronto

- Tela de login (usuário/senha) com validação simples
- Inicialização do KeyAuth no `Loaded`
- Mensagens de erro em português para os casos mais comuns (usuário/senha, HWID, licença expirada)
- Lembrete de credenciais via `Properties.Settings`

## Requisitos

- Visual Studio 2019+ (ou Build Tools)
- .NET Framework 4.8
- Um aplicativo criado no KeyAuth

## Configuração (1 minuto)

1) Abra o arquivo `CleanKeyAuthLogin/App.config`  
2) Preencha as chaves dentro de `<appSettings>`:

```xml
<appSettings>
  <add key="KeyAuth:AppName" value="PREENCHA_AQUI" />
  <add key="KeyAuth:OwnerId" value="PREENCHA_AQUI" />
  <add key="KeyAuth:AppVersion" value="1.0" />
</appSettings>
```

3) Faça **Rebuild** e execute.

### Onde pegar no painel do KeyAuth

- **AppName**: Painel do KeyAuth → seu aplicativo → Settings/Configurações → Nome do app
- **OwnerId**: Painel do KeyAuth → Account/Conta → Settings/Configurações → OwnerID (10 caracteres)
- **AppVersion**: deve bater com a versão configurada no seu app no KeyAuth

## Importante (segurança)

- Não faça commit do `App.config` com seus dados reais.
- Mantenha `PREENCHA_AQUI` no repositório e só altere localmente para testar.
- Antes de dar push, confira se o `App.config` voltou para placeholders.

## Como usar no seu projeto

### Opção A — copiar arquivos

- Copie a pasta `KeyAuth/`
- Copie `LoginWindow.xaml`, `LoginWindow.xaml.cs` e `KeyAuthConfig.cs`
- Garanta que seu projeto tenha as chaves no `App.config` (seção `<appSettings>`)

### Opção B — referenciar o projeto

```csharp
var loginWindow = new CleanKeyAuthLogin.LoginWindow();
if (loginWindow.ShowDialog() == true && CleanKeyAuthLogin.LoginWindow.LoginBemSucedido)
{
    // Login OK: prossiga com seu app
}
```

## Mensagens comuns

- **Usuário não encontrado / senha incorreta**: mensagens amigáveis em PT-BR
- **Force HWID**: se estiver habilitado no KeyAuth, o projeto envia HWID automaticamente
- **HWID não confere**: orienta a solicitar reset de HWID
- **Licença expirada**: mensagem clara de assinatura/licença

## Estrutura

```
CleanKeyAuthLogin/
├── CleanKeyAuthLogin.sln
└── CleanKeyAuthLogin/
   ├── App.config
   ├── App.xaml / App.xaml.cs
   ├── LoginWindow.xaml / LoginWindow.xaml.cs
   ├── KeyAuthConfig.cs
   └── KeyAuth/KeyAuth.cs
```

## Links

- KeyAuth: https://keyauth.cc/
- Documentação: https://docs.keyauth.cc/
