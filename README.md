# Eduarda 3.1 • Windows e Android

### Como atualizar

1. Feche a mascote anterior. Baixe [EduardaMascote-Windows.zip](https://github.com/lucasdecmedina-ui/eduardamascote/releases/download/v3.1.0/EduardaMascote-Windows.zip), extraia-o numa pasta nova e abra `EduardaMascote.exe`. A versão portátil para Windows x64 inclui .NET 8 e as quatro cartelas. O executável não tem assinatura digital.
2. A versão 3.1 usa os 192 quadros novos com cabelo liso e marcações próprias para vestir cada pose. Os PNGs ficam em `Cartelas` no ZIP. Ao abrir, o aplicativo também tenta copiá-los para `Documentos\eduarda\Cartelas\3.1`. Ele preserva os arquivos das versões anteriores. Importar cartelas antigas afeta apenas a sessão atual e pode desalinhar acessórios. Use **Cartelas → Usar cartelas 3.1** para voltar.
3. No mesmo Wi-Fi privado, clique com o botão direito na mascote e escolha **Conectar celular**. Escaneie o QR Code com a câmera do celular para abrir o painel atualizado pelo navegador. Fechar a mascote ou desconectar a sessão invalida o link.
4. Se preferir o app, baixe e instale [Eduarda.apk](https://github.com/lucasdecmedina-ui/eduardamascote/releases/download/v3.1.0/Eduarda.apk). Se precisar do [ZIP para Android](https://github.com/lucasdecmedina-ui/eduardamascote/releases/download/v3.1.0/Eduarda-Android.zip), extraia o APK antes de instalar. Leia o QR Code dentro do app ou cole o link. O aplicativo 3.0 tem seu próprio menu antigo. O APK é para uso pessoal e usa chave de teste que pode mudar entre compilações. Se o Android recusar a atualização por assinatura, use o navegador para manter o app anterior e seus favoritos. Desinstalar o APK apaga os dados locais.

### Armário

![Cinco looks em doze poses da mascote com cabelo liso](Provador.jpg)

- **Blusas** reúne camisas, tomara que caia e modelos Bad girl 2000 com estrela, borboleta, zebra e baby tee.
- **Vestidos** inclui cinco modelos. Ao selecionar calça ou saia, a mascote volta à blusa básica. O vestido usa uma única cor e guarda a escolha anterior da parte de baixo.
- **Calças e saias**, **Meias** e **Calçados** permitem combinar cada peça e cor. **Acessórios** inclui chapéus, óculos, presilha, brinco e flor.
- Toque em **De pé**, **Andando**, **Sentada**, **Dançando**, **Chanel** ou **Acenando** para testar o look em seis poses. **Vestir no PC** aplica e salva a roupa no computador. **Salvar look** mantém os seis favoritos mais recentes no dispositivo e navegador usados.
- O desenho preserva partes do corpo e objetos em primeiro plano. Algumas peças ficam parcialmente escondidas em poses sentadas e os óculos do gesto Like a boss têm prioridade.

### Painel

- **Recados** envia uma mensagem opcional e uma reação. **Me responde** mostra a animação do WhatsApp. O programa não acessa conversas.
- **Ações** dispara as cenas sem texto. O resgate da Chanel e o chorinho também aparecem de vez em quando com os movimentos automáticos ligados.
- **Preferências** permite mudar o tamanho, pausar movimentos automáticos, desativar o encontro com o zumbi, desligar a dança do Spotify ou restaurar o visual original. A dança usa o estado de reprodução informado pelo Spotify para Windows. Navegadores e reprodução em outro aparelho podem não aparecer como Spotify.

### Interações

- Arraste a mascote pelo mouse. Três mudanças rápidas de direção provocam tontura. A reação de arco-íris acontece só depois da aterrissagem. Quedas altas usam a folha de paraquedas.
- No clique normal, cinco cliques rápidos mostram os símbolos de palavrão. No sétimo, ela faz um gesto rude. No oitavo, ela vai embora. O período de irritação só termina depois de uma pausa nos cliques.
- **Beijinho** e **Carinho** usam contagens independentes do clique normal. Segure o botão para continuar o carinho ou clique mais vezes para dar beijos. Use **Voltar ao clique normal** para sair do modo.
- As cenas acontecem na área útil do monitor principal. O programa usa a posição do ponteiro ao apontar, sem capturar a tela.

### Privacidade e distribuição

As fotos originais não fazem parte deste projeto. O painel usa HTTP na rede local. Quem tiver o link privado pode ver a prévia da mascote e controlar as reações e roupas enquanto a sessão estiver aberta. Use o recurso só em uma rede de confiança, autorize apenas redes privadas no Firewall e não exponha a porta à internet. O app para Android usa o leitor do Google Play Services ou o link colado manualmente.

### Desenvolvimento

O fluxo da aba Actions produz os dois pacotes. Windows requer .NET 8 SDK. No Android, use JDK 17, SDK 35 e Gradle 8.9. Os testes do Windows incluem leitura das quatro folhas, comparação de pixels do provador e da mascote, cenas, cliques, queda, renderização do provador, QR Code e validação de mensagens locais. A compilação Android confere a assinatura do APK e compara o HTML interno com o painel do PC.
