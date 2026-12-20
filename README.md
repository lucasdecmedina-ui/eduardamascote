# Eduarda Mascote ♡

Um mascote de área de trabalho para Windows 10/11 (64 bits): janela transparente, pequena e sempre no topo. A cartela de poses fica no seu PC. A conexão para recados só é ligada quando você escolhe a opção no menu.

## Instalar
1. Abra **Actions** neste repositório, selecione o build mais recente que tenha concluído com sucesso e baixe o artefato **EduardaMascote-Windows**.
2. Extraia o ZIP e abra `EduardaMascote.exe`. A versão é autocontida; não requer instalar .NET.
3. Na primeira abertura, selecione a cartela de sprites PNG de **4 colunas × 3 linhas**. O mascote guarda uma cópia em `%LOCALAPPDATA%\EduardaMascote\Sprites.png`. A imagem pessoal não está no repositório público.
4. Se o Windows pedir permissão para executar um programa novo não assinado, verifique primeiro que ele veio deste workflow/repositório.

## Interações
- Arraste pelo personagem com o mouse.
- Clique uma vez para reagir; clique repetidamente para irritar, soltar palavrões censurados e sair andando.
- Clique com o botão direito para escolher animações, ajustar tamanho, pausar os movimentos automáticos ou conectar/desconectar o celular.
- As interações automáticas incluem caminhada, sono, risada, beijo, colo e tempo com a salsichinha.
- O ícone na bandeja oferece acesso ao menu e a opção de fechar.

## Recados do celular (mesma rede)
1. No menu da mascote, escolha **Conectar celular (mesmo Wi-Fi)**.
2. Escaneie o QR Code com o celular na mesma rede do computador ou abra o link privado completo.
3. Escolha a reação e mande a mensagem. O recado aparece na mascote.
4. Se precisar autorizar o Firewall do Windows, permita **somente redes privadas**. Não abra portas no roteador. O link contém uma chave aleatória e é trocado ao desconectar/reconectar. As mensagens não são enviadas para um serviço externo e não são armazenadas.

O painel local usa HTTP na rede local, não internet. Não envie senhas ou dados sensíveis por ele. Mensagens via rede móvel/outra rede precisam de um backend separado, não configurado nesta versão.

## Testes

O fluxo do Windows valida as 12 poses com uma cartela sintética, os cliques repetidos, o balão de recado longo e a geração do QR Code. Um cliente HTTP local verifica o recebimento de um recado com emoji e a rejeição de chave, tamanho e expressão inválidos. O pareamento entre dispositivos físicos depende do Wi-Fi e do firewall da casa.

## Desenvolvimento
```powershell
dotnet run --project EduardaMascote.csproj
dotnet publish EduardaMascote.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
```

## Limitações
Os movimentos usam a cartela de doze poses com troca de quadros e movimento procedural. Não há automação de tarefas do computador. A versão inicial usa a área útil do monitor principal.
