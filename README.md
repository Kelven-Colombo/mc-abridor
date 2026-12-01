# MC Abridor

Abre os programas da MC Serviços no Windows, sempre na última versão publicada no GitHub.

- Um único `.exe` pequeno, sem administrador (usa o .NET Framework 4.8, que já vem no Windows 10/11).
- Na primeira vez, ele se instala em `%LocalAppData%\MC-Abridor` e registra os links `mchub://`, usados pelo MC Hub.
- Ao abrir um programa: confere a última release, baixa se houver versão nova, valida o SHA-256, guarda a anterior e abre. Sem internet, abre a que já está no PC. Programa aberto só é trocado na próxima vez.
- Sites (WhatsApp, Bling, Canva…) abrem como aplicativo: usa o que já está instalado no Chrome ou no Edge; se não houver, abre em janela própria e deixa um atalho no menu Iniciar.
- O Drive abre a unidade da conta da loja no Windows; sem ela, abre o site.
- Só abre o que está na lista em `src/Catalogo.cs`.
- O próprio abridor também se atualiza.

Baixar: **[MC-Abridor.exe](https://github.com/Kelven-Colombo/mc-abridor/releases/latest/download/MC-Abridor.exe)**. Não é assinado: na primeira vez o Windows mostra "o Windows protegeu o computador" → *Mais informações* → *Executar assim mesmo*.

## Desenvolver

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
python testes\testar.py
```

Programa novo: uma linha em `src/Catalogo.cs`, uma ferramenta no MC Hub e uma release com o `.exe` no repositório dele.
