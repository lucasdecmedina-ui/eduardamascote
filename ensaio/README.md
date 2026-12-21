# Provador da Eduarda · estudo de encaixe

Esta é uma prova visual separada da mascote 3.5. O arquivo abre localmente no navegador, sem instalação, rede ou acesso ao guarda-roupa salvo.

1. Extraia o [Provador-Eduarda.zip](https://raw.githubusercontent.com/lucasdecmedina-ui/eduardamascote/prova-chibi-modular/Provador-Eduarda.zip) e abra `Provador-Eduarda.html`.
2. Selecione um conjunto em **Looks** ou misture peças em **Blusas**, **Parte de baixo** e **Calçados**.
3. Escolha uma das cinco poses. A **lupa** mostra o encaixe da roupa. **Ver original** exibe o mesmo quadro com a roupa preta. **Ver look** volta à sua combinação.
4. **Salvar PNG** exporta a pose selecionada com fundo transparente. A lupa só muda a visualização.

São cinco quadros estáticos de referência. A versão instalada da Eduarda, o aplicativo Android e as outras poses seguem inalterados. Os desenhos de perfil, as dobras e as solas têm detalhes próprios.

![Vinte provas da Eduarda](../Looks-Eduarda.jpg)

## Arquivos da prova

- `desenho.js` usa os quadros 0, 7, 37, 77 e 201 da versão 3.5, com recortes diferentes para cada pose e o desenho da folha da mascote. As áreas das roupas são separadas do corpo, com mãos em primeiro plano.
- `pecas.png` reúne as artes das doze peças. As miniaturas vêm dessa cartela. O desenho em cada pose é feito em camadas com contornos, estampas, dobras e ângulos específicos.
- `Provador.template.html` recebe as camadas prontas. O arquivo final inclui todas as imagens.
- `testar.mjs` monta a prova em ambiente temporário do GitHub Actions com Chrome, Node.js e zip. Verifica a combinação das peças nas cinco poses e os comandos do provador. O teste de geometria compara pixels da região superior, perda de cobertura e limite inferior. O encaixe artístico depende da avaliação visual.

A cartela técnica `Camadas-Eduarda.png` usa cinco colunas na ordem da prévia. Cada célula mede 240 × 190 pixels. A linha 1 contém a base, as linhas 2 a 5 contêm as blusas, as linhas 6 a 9 contêm as partes de baixo, as linhas 10 a 13 contêm os calçados, a linha 14 contém as mãos em primeiro plano e a linha 15 contém a pose original para comparação. A folha fica em uma camada independente. Não importe essa cartela no aplicativo da versão 3.5.
