# Eduarda Mascote • 2.0

[Baixar o ZIP de Windows x64](https://nightly.link/lucasdecmedina-ui/eduardamascote/workflows/windows/main/EduardaMascote-Windows.zip) ou acesse a aba **Actions** para baixar o artefato de uma execução bem-sucedida.

## Atualizar
1. Feche a versão anterior pelo menu de contexto ou pelo ícone da bandeja.
2. Extraia o ZIP em uma pasta nova e abra `EduardaMascote.exe`. A distribuição inclui o runtime do .NET e não tem assinatura digital.
3. Arraste os **dois PNGs** na mascote ou use **Cartelas → Importar cartelas PNG** e selecione os dois de uma vez. Pode também colar cada imagem individualmente. Use o PNG transparente original com 1086 × 1448 pixels.
4. O aplicativo identifica a ordem das duas cartelas. A primeira traz expressões, movimento e Chanel. A segunda traz as brincadeiras, as bebidas e o doce. Depois da importação, ele grava uma cartela de 96 quadros em **Documentos → eduarda → Cartelas**. Se já existir uma cartela com o mesmo nome, o programa cria uma cópia com sufixo. Use **Cartelas → Abrir pasta das cartelas** para encontrá-la.

O aplicativo também aceita a cartela única de 2880 × 1520 gerada pela versão 2.0. A primeira versão com 12 poses permanece compatível com animações reduzidas até a importação dos novos arquivos. As imagens pessoais ficam no computador. A seleção mais recente é lembrada em `%LOCALAPPDATA%\EduardaMascote`.

## Brincar
- Arraste pelo cabelo e solte. Uma queda de pelo menos 86 unidades de tela no tamanho normal abre a folha. Você pode pegar a mascote novamente durante o voo.
- O botão direito mostra **Beijinho**, **Carinho** e **Dar docinho**. Selecionar Beijinho já dá o primeiro beijo. Clique de novo para dar mais. No terceiro, ela fica tímida. No quinto, ri. Em Carinho, mantenha o botão esquerdo pressionado para continuar. Esc, o menu ou 7 segundos de inatividade restauram o clique normal.
- No modo normal, cinco cliques em 3,2 segundos mostram símbolos de palavrão. Oito fazem a Eduarda sair correndo. Não há frases automáticas. Os balões mostram apenas os símbolos e os recados recebidos.
- Nos menus **Chanel** e **Brincadeiras** estão a bolinha, a boneca, a dança, o muque, a corda e as bebidas. Ao apontar, a mascote considera somente a direção do cursor. Não há leitura nem captura da tela.
- Em **Preferências**, mude o tamanho ou pause as ações espontâneas. A área de movimento é a do monitor principal.

## Celular
Em **Conectar celular (mesmo Wi-Fi)**, leia o QR Code ou abra o link no celular. Uma mensagem vazia executa só a reação. Quem tiver o link poderá enviar recados até você desconectar. A conexão usa HTTP na rede local, sem servidor externo. Use uma rede de confiança. Permita apenas redes privadas no Firewall. Não abra portas no roteador.

## Compilar e validar
```powershell
dotnet publish EduardaMascote.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
```

O fluxo de compilação executa o programa com `--self-test`. As verificações usam imagens sintéticas para testar recortes e exportação, simulam cliques e queda, conferem as sequências de quadros e validam o canal de recados em loopback. Um teste no PC real continua útil para avaliar o ritmo e o tamanho dos movimentos.
