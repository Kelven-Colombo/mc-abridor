# MC Launcher

(Antes chamado MC Abridor.)

Abre os programas da MC Serviços no Windows, sempre na última versão publicada no GitHub.

- Um único `.exe` pequeno, sem administrador (usa o .NET Framework 4.8, que já vem no Windows 10/11).
- Na primeira vez, ele se instala em `%LocalAppData%\MC-Launcher` e registra os links `mchub://`, usados pelo MC Hub. Quem tinha o MC Abridor é levado para a pasta nova sozinho, com os programas e atalhos.
- A janela mostra o ícone de cada programa e, assim que abre, procura versão nova de todos. Quando há, aparece o botão **Atualizar** ao lado do **Abrir**: por ali, *Abrir* só abre a versão que já está no PC.
- Ao abrir um programa pelo MC Hub ou por um atalho: confere a última release, baixa se houver versão nova, valida o SHA-256, guarda a anterior e abre. Sem internet, abre a que já está no PC. Programa aberto só é trocado na próxima vez.
- Sites (WhatsApp, Bling, Canva…) abrem como aplicativo: usa o que já está instalado no Chrome ou no Edge; se não houver, abre em janela própria e deixa um atalho no menu Iniciar.
- O Drive abre a unidade da conta da loja no Windows; sem ela, abre o site.
- Só abre o que está na lista em `src/Catalogo.cs`.
- O próprio launcher também se atualiza (confere ao abrir a janela; vale na próxima vez que abrir).

Baixar: **[MC-Launcher.exe](https://github.com/Kelven-Colombo/mc-abridor/releases/latest/download/MC-Launcher.exe)**. Não é assinado: na primeira vez o Windows mostra "o Windows protegeu o computador" → *Mais informações* → *Executar assim mesmo*.

## Desenvolver

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
python testes\testar.py
```

Na release, publique **os dois** arquivos de `dist\`: `MC-Launcher.exe` e `MC-Abridor.exe` (o mesmo programa com o nome antigo). O MC Abridor 1.1 só se atualiza baixando o nome antigo; depois de atualizado, ele se muda sozinho para MC Launcher.

O repositório continua `mc-abridor`. A partir da 1.2, o launcher segue o desvio do GitHub quando um repositório é renomeado; a 1.1 e anteriores não seguem. Então só renomeie depois que os PCs estiverem na 1.2 ou mais nova.

Ícone: `recursos\gerar-icone.ps1` desenha e grava `recursos\icone.ico`.

Programa novo: uma linha em `src/Catalogo.cs`, uma ferramenta no MC Hub e uma release com o `.exe` no repositório dele.
