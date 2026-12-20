# Eduarda 3.0 • Windows + Android

### Atualização da 2.0

1. Feche a Eduarda pelo botão direito ou pela bandeja do Windows. Mantenha a pasta antiga até conferir a nova versão.
2. Baixe [Windows x64](https://nightly.link/lucasdecmedina-ui/eduardamascote/workflows/windows/main/EduardaMascote-Windows.zip), extraia o ZIP em uma pasta separada e abra `EduardaMascote.exe`. O aplicativo é portátil, inclui .NET 8 e não tem assinatura digital.
3. A pasta `Cartelas` do ZIP vem com **Reacoes.png** e **Cotidiano.png**. As duas também estão dentro do executável. As cartelas da 2.0 continuam em `Documentos\eduarda\Cartelas`. A versão nova tenta copiar os PNGs salvos para a pasta ao lado do executável sem substituir nenhum arquivo. Se faltar a base, use **Cartelas → Importar cartelas PNG** e escolha a cartela consolidada Eduarda-96 ou os dois PNGs da versão anterior. O aplicativo reconhece os dois PNGs novos e impede que eles substituam os da versão 2.0.
4. Baixe o [controle para Android](https://nightly.link/lucasdecmedina-ui/eduardamascote/workflows/windows/main/Eduarda-Android.zip), extraia o ZIP e instale o APK no celular. É uma compilação para teste pessoal, fora da Play Store. A chave de teste do ambiente de compilação pode mudar em outra versão. Se o Android avisar sobre assinatura incompatível, a reinstalação pode apagar os favoritos locais.
5. Na mesma rede privada, clique na mascote com o botão direito e escolha **Conectar celular**. Abra o app e toque em **Ler QR Code**. Também dá para colar o link completo ou usar o painel no navegador. Refaça o pareamento após fechar o PC ou desconectar a sessão.

### Painel

- **Recados** envia uma mensagem opcional e uma reação. **Me responde** mostra a animação do WhatsApp. O programa não acessa conversas.
- **Ações** dispara as cenas sem texto. O resgate da Chanel e o chorinho também aparecem de vez em quando com os movimentos automáticos ligados.
- **Armário** exibe uma prévia do sprite do PC com roupa, cor, sapatos e acessórios. **Vestir no PC** aplica as escolhas e as salva em `Documentos\eduarda\visual.json`. Os seis favoritos ficam no celular. Há poses em que mãos, cabelo ou objetos escondem parte da roupa. A pose de óculos escuros tem seus próprios óculos.
- **Preferências** permite mudar o tamanho, pausar movimentos automáticos, desativar o encontro com o zumbi, desligar a dança do Spotify ou restaurar o visual original. A dança usa o estado de reprodução informado pelo Spotify para Windows. Navegadores e reprodução em outro aparelho podem não aparecer como Spotify.

### Interações

- Arraste a mascote pelo mouse. Três mudanças rápidas de direção provocam tontura. A reação de arco-íris acontece só depois da aterrissagem. Quedas altas usam a folha de paraquedas.
- No clique normal, cinco cliques rápidos mostram os símbolos de palavrão. No sétimo, ela faz um gesto rude. No oitavo, ela vai embora. O período de irritação só termina depois de uma pausa nos cliques.
- **Beijinho** e **Carinho** usam contagens independentes do clique normal. Segure o botão para continuar o carinho ou clique mais vezes para dar beijos. Use **Voltar ao clique normal** para sair do modo.
- As cenas acontecem na área útil do monitor principal. O programa usa a posição do ponteiro ao apontar, sem capturar a tela.

### Privacidade e distribuição

As fotos originais não fazem parte deste projeto. O painel usa HTTP na rede local. Quem tiver o link privado pode ver a prévia da mascote e controlar as reações e roupas enquanto a sessão estiver aberta. Use o recurso só em uma rede de confiança, autorize apenas redes privadas no Firewall e não exponha a porta à internet. O app para Android usa o leitor do Google Play Services ou o link colado manualmente.

### Desenvolvimento

O fluxo da aba Actions produz os dois pacotes. Windows requer .NET 8 SDK. No Android, use JDK 17, SDK 35 e Gradle 8.9. Os testes do Windows incluem leitura das novas folhas, cenas, cliques, queda, renderização do provador, QR Code e validação de mensagens locais. A compilação Android confere a assinatura do APK e compara o HTML interno com o painel do PC.
