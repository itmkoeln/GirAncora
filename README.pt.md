# GirAncora

[Deutsch](README.md) · [English](README.en.md) · [Italiano](README.it.md) · [Español](README.es.md) · **Português** · [Türkçe](README.tr.md) · [Français](README.fr.md)

Lançador circular de programas para Windows 10, 11 e Windows Server 2016 a 2025.

**Acesso rápido em vez de um menu Iniciar sobrecarregado:** os seus programas, pastas e ligações mais importantes estão num círculo, à distância de uma tecla. Sem publicidade, sem sugestões, sem conta.

**[Transferir a versão mais recente](https://github.com/itmkoeln/GirAncora-Releases/releases/latest)**

O nome junta as palavras italianas *giro* (círculo) e *ancora* (âncora); «gira ancora» significa «continua a girar». A ideia vem do Circle Dock, o código é totalmente novo.

## Utilização

| Ação | Efeito |
|---|---|
| Ctrl+Alt+Espaço | Abre ou fecha o dock |
| Roda do rato no centro, Ctrl+Page Down/Up | Mudar de dock, se houver vários |
| Roda do rato, setas | Rodar |
| Ctrl+roda do rato | Alterar a transparência |
| Clique | Iniciar um item, abrir um grupo ou pasta |
| Clique num programa em execução | Mudar para a janela; se houver várias, aparecem em anel |
| Clique do meio | Grupo: iniciar tudo. Programa: nova janela |
| Clique no centro de um grupo, Esc | Voltar; Esc fecha o dock no nível superior |
| Ctrl+Shift+F ou clique no centro, depois escrever | Procurar e iniciar qualquer aplicação instalada; a seta para a direita completa |
| Manter premido um programa | Ficheiros recentes em anel |
| Arrastar um ficheiro para um programa | Abrir com ele; numa pasta, o dock pergunta se quer copiar ou mover |
| Ctrl+Shift+Enter | Iniciar como administrador |
| Tab | Escolher um ícone com o teclado |
| Arrastar ficheiros, pastas ou ligações | Adicionar |
| Arrastar um ícone | Reordenar, largar num grupo, no centro = um nível acima |
| Arrastar o centro ou uma área livre | Mover o dock |
| Clique com o botão direito | Menu com todas as funções |
| Ctrl+Shift+E, Ctrl+Shift+Delete | Editar, remover |

Todas as teclas podem ser alteradas em **Definições > Controlos > Atalhos**. O dock inicia com o Windows, aparece na última posição e fica, à escolha, em primeiro plano ou no fundo, atrás das janelas e à frente do ambiente de trabalho. Altera-se com o botão direito ou em **Controlos**.

**Mini dock:** Em **Definições** > **Controlos** você ativa um pequeno círculo na borda da tela. Ele mostra até cinco ícones e fica sempre visível. Um clique no centro abre o dock grande ao lado. Arraste para mover, também para outra borda ou outro monitor. Com o botão direito você escolhe os ícones.

**Arrastar para fora e remover:** Arraste um ficheiro, uma pasta ou um programa para fora do círculo para o largar noutro sítio, por exemplo num e-mail ou numa pasta. Os programas são largados como atalho, tudo o resto como cópia; o original fica onde está. Dentro do círculo, reordena. Ao arrastar, o centro transforma-se num caixote do lixo: o que largar aí é removido do dock após uma pergunta.

**Leque:** Com **Mostrar janelas, ficheiros e tarefas ao passar por um programa** nas definições, abre-se uma lista ao lado de um programa quando o ponteiro para sobre ele: janelas abertas, ficheiros recentes e tarefas como “Nova janela privada”.

## Procurar, calcular, converter

A procura encontra aplicações e páginas das definições do Windows. Calcula (`12*7`, `200+10%`) e converte (`5 km in mi`, `20 usd in eur`).

Em **Definições > Controlos** pode ligar mais; de origem está desligado:

- **Comandos:** «temporizador 10 massa», «alarme 14:30», «tarefa leite amanhã», «não incomodar 1h» ou «nota …». Assim também aparecem as páginas das definições.
- **Pesquisa web:** «g Colónia» pesquisa no Google, «d» no DuckDuckGo, «k» no mapa OpenStreetMap. Junte os seus atalhos em **Avançado**. O texto só vai para o navegador quando abre.
- **Emojis:** «:rir» mostra os sinais, um clique copia.
- **Contactos:** de um ficheiro vCard no PC. Um clique abre o e-mail ou o telefone.

**Procurar em ficheiros:** Se o texto começar por `?`, por exemplo `?contrato`, a seguir a aplicações e comandos aparecem também ficheiros que contêm a palavra. O GirAncora consulta o índice que o Windows já mantém para a sua própria pesquisa; não lê nenhum ficheiro nem envia nada para a internet. Só se encontra o que o Windows indexa.

## Docks, sequências e ações do sistema

Clique com o botão direito no centro: em **Docks** cria mais, por exemplo para trabalho e casa. Cada um pode ter um atalho próprio ou aparecer sozinho: por hora e dia, programa ativo, rede, número de monitores, Ambiente de Trabalho Remoto, bateria ou ficheiro existente, também combinados. Em **Adicionar** encontra ainda **Sequência** (vários programas por ordem, com pausas) e **Ações do sistema** como bloquear, volume ou captura.

Um ícone não tem de estar sempre lá: **clique direito > Mostrar só quando…** liga-o a hora, rede, programa, monitores e mais. Encontra os ocultos com um clique direito no centro. Uma sequência pode iniciar sozinha ao ligar uma determinada unidade USB (clique direito na unidade).

**Gravar:** **Adicionar** > **Gravar sequência** lembra quais programas você inicia um após o outro e onde ficam as janelas. No fim você decide se as pausas fazem parte da sequência. Teclas, arquivos e sites não são gravados.

**Combinar condições:** Em docks, ícones e regras escolha “**combinar à mão (e/ou)**” e defina para cada condição se ela se liga com “e” ou “ou”. “E” vem primeiro: rede Escritório e de segunda a sexta, ou três monitores.

**Regras:** Em **Docks** > **Regras**, uma regra ativa “Não incomodar” enquanto valer, ou sugere uma sequência ou uma disposição de janelas. Nada começa antes de você clicar no aviso.

**Perfis:** Em **Docks > Gerenciar perfis** você cria mais perfis, para trabalho e vida pessoal ou para várias pessoas. Cada um tem seus próprios docks, configurações, calendários, tarefas, notas, disposições e sequências. Um novo começa vazio ou copia tudo. Com condições, o GirAncora muda sozinho, por exemplo no Wi-Fi da empresa ou depois do expediente; um clique no aviso leva você de volta. Ao mudar, o GirAncora reinicia rapidamente e os temporizadores em andamento vão junto.

**Senha:** Cada perfil adicional pode ter uma senha. Os dados são criptografados assim que você muda de perfil, fecha o GirAncora, bloqueia o Windows ou passam 15 minutos sem atividade; depois o GirAncora pede a senha ou o Windows Hello. Enquanto o perfil está aberto, os arquivos ficam sem criptografia no PC. Uma senha esquecida não pode ser redefinida e os dados se perdem. O primeiro perfil fica sem senha.

**Tempo de bloqueio e cópia de um perfil protegido:** Em **Gerenciar perfis** define após quantos minutos sem atividade o perfil é fechado. **Cópia de segurança** guarda-o cifrado num ficheiro; **Automaticamente numa pasta** fá-lo sempre que é fechado. Noutro PC abre-a com **Abrir cópia**; é sempre criado mais um perfil, nada é substituído. Uma cópia só abre com a senha em vigor quando foi feita. Os acessos a calendários e servidores estão ligados à conta do Windows e têm de ser introduzidos de novo no outro PC.

**Mini dock:** Pode largar ficheiros diretamente num ícone do mini dock. Sobre o centro, o dock grande abre-se ao fim de um momento. As mensagens não lidas também aparecem aqui como número no ícone.

## Vários monitores

Em **Definições > Disposição > Monitores** escolhe entre um dock de movimento livre, um em cada monitor ou só nos monitores escolhidos. Para cada monitor escolhe o dock: o mesmo em todos ou diferentes. Crie mais docks com um clique direito no centro, em **Docks**.

- Se desligar um monitor, o dock dele passa para o monitor principal e volta quando o ligar.
- **Combinação:** escreva-a ou escolha-a da esquerda para a direita, por exemplo `1/2` para dois, `1/2/1` para três ou `1/2/3/4` para quatro monitores. `0` significa sem dock, `a` automático conforme as condições. O GirAncora cria os docks em falta.
- **Perfis:** a distribuição vale exatamente para os monitores ligados. Configure-a uma vez no escritório e outra em casa, e o GirAncora muda sozinho. Vários perfis para os mesmos monitores alternam-se no menu do dock.
- Se quiser, os programas abrem no monitor do dock e os pontos mostram apenas as janelas desse monitor.
- **Mover janelas:** clique direito no ícone ou, em qualquer lugar, `Ctrl+Alt+Shift+M` para o monitor seguinte.

Três mini ferramentas destinam-se a vários monitores: **Trocar janelas entre monitores**, **Escurecer outros monitores** (à mão, em ecrã inteiro ou durante o Pomodoro) e **Brilho dos monitores**. O brilho dos monitores externos usa DDC/CI, que nalguns tem de ser ativado primeiro no menu do monitor.

## Unidades

Três formas, cada uma ativada em separado em **Definições > Unidades**; de origem nenhuma está ativa:

- **Ícone “Unidades”:** abre um anel com todas as unidades.
- **USB ao ligar:** a unidade aparece sozinha no dock escolhido e desaparece ao ser retirada.
- **Afixar:** uma única unidade no dock com o botão direito.

Um arco à volta do ícone mostra o espaço ocupado e fica vermelho quando resta pouco. Com o botão direito ejeta as unidades USB em segurança; se um programa o impedir, o GirAncora indica-o, na medida em que o Windows o revele. Aí também volta a ligar as unidades de rede desligadas. As partilhas sem letra, como `\\nas\dados`, são introduzidas por si. Discos internos, leitores de cartões e DVD vazios, disquetes e unidades de rede desligadas estão inicialmente ocultos; pode mudar isso em cada unidade. O GirAncora só verifica enquanto um dock mostra unidades.

## Anéis que se preenchem sozinhos

Adiciona estes ícones em **Adicionar > Mini ferramentas**.

- **Mais usados** mostra o que inicia com mais frequência através do GirAncora. Só conta enquanto o ícone estiver no dock e só neste PC. Os inícios mais antigos contam cada vez menos; com o botão direito elimina entradas ou tudo.
- **Projetos** mostra as subpastas das suas pastas de projetos, primeiro as editadas há menos tempo. Abre um projeto no Explorador, no terminal, no VS Code e editores semelhantes, como solução ou na página do seu repositório.
- **Marcadores** mostra os marcadores do Edge, Chrome, Vivaldi, Brave e Firefox. Abrem no navegador predefinido. O GirAncora apenas os lê; com o botão direito escolhe que navegadores e perfis aparecem. Os marcadores acabados de criar no Firefox por vezes aparecem um pouco mais tarde.

**Adequado agora** sugere o que faz sentido neste momento. O anel aprende com o que você próprio inicia: hora e dia da semana, o programa anterior, rede e monitores, o próximo compromisso. A disposição do dock não muda. Só aprende enquanto o ícone está no dock e só neste PC; rede, programa e compromisso ficam guardados apenas como soma de verificação. Com o botão direito apaga tudo.

## Disposições de janelas

Organize as janelas e clique direito no centro: **Disposições de janelas > Guardar a disposição atual**. Abra uma disposição no mesmo menu, como ícone no dock, com um atalho próprio ou pela procura. O GirAncora inicia os programas em falta e não mexe nas outras janelas.

Com **Aplicar automaticamente**, a disposição é usada assim que exatamente estes monitores forem ligados ou um perfil de monitores ficar ativo; nesse caso só são organizadas as janelas abertas, a menos que ative o arranque. As disposições valem para este PC e os títulos das janelas não são guardados.

**Conteúdo:** em **Gerir disposições** pode atribuir a cada janela uma pasta, páginas web, um ficheiro ou um perfil de terminal. As pastas do Explorador são captadas sozinhas ao guardar. Na pré-visualização move as janelas com o rato. Além dos monitores, também um dock ou um horário pode ativar uma disposição.


## Servidores e acesso remoto

Clique direito no centro: em **Adicionar > Servidores** introduz ligações de Ambiente de trabalho remoto e interfaces web ou importa ficheiros .rdp; também pode arrastá-los. Um visto ou uma cruz no ícone mostra se o servidor responde. Para isso, o GirAncora abre por instantes uma ligação à porta a cada 30 segundos, enquanto o dock está visível e alguém usa o PC. Pode desativar por item no menu de contexto. Uma sessão já aberta passa para a frente. O GirAncora não guarda palavras-passe.

A **vista de servidores** (clique direito no centro > Adicionar > Mini ferramentas) mostra todos os servidores numa janela: tempo de resposta, última falha com a duração e histórico das últimas 24 horas, ordenados por local ou cliente e com nota. Os períodos sem verificação ficam visíveis como lacunas; com **Verificar continuamente** não há nenhuma enquanto o PC estiver ligado. Um grupo pode ser ligado de uma vez e o histórico guardado como CSV. As notas são guardadas sem encriptação nas definições, por isso não escreva palavras-passe.

## Partilhar docks e atualizar

**Partilhar:** clique direito no centro, **Docks > Partilhar este dock**. O ficheiro `.girdock` contém entradas e ícones, mas não teclas, condições nem nomes de utilizador nos caminhos das entradas; os atalhos incluídos não são alterados. Para adicionar: **Adicionar dock de ficheiro** ou arraste o ficheiro para o dock. Antes, o GirAncora mostra o que cada entrada inicia.

**Atualização com um clique:** se houver uma nova versão, o menu do dock mostra-a no topo. Após o seu clique, o GirAncora transfere-a do GitHub, compara a soma SHA-256 com a da versão e reinicia.


## Posição das janelas

Cada programa pode abrir numa posição fixa: metade, quarto, terço ou medidas próprias no monitor que escolher. Defina-a nas propriedades do item (clique direito), ou coloque a janela e escolha **Memorizar a posição atual da janela**. Uma **sequência** repõe assim todo o seu espaço de trabalho com um clique.

**Pôr de lado:** `Ctrl+Alt+Shift+B` retira a janela ativa do ecrã e da barra de tarefas. No anel **Postas de lado** (em **Mini ferramentas**) recupera-a com um clique, tal como com um clique no programa no dock. Ao sair do GirAncora, todas as janelas voltam sozinhas.

**Imagem na imagem:** `Ctrl+Alt+Shift+P` mostra a janela ativa como uma pequena imagem ao vivo que fica à frente; também várias ao mesmo tempo. Um clique traz a janela verdadeira. Arrastar move-a, o canto inferior direito ou a roda alteram o tamanho, `Ctrl` e a roda a opacidade. Com o botão direito escolhe um recorte; o botão do meio fecha-a. Uma janela minimizada não fornece imagem nova, mas pode estar tapada.

## Mini ferramentas

Em **Adicionar > Mini ferramentas** encontra temporizador e alarme, notas autocolantes, um conta-gotas (clique copia `#RRGGBB`, com Shift `rgb()`) e uma régua de ecrã (Espaço roda-a). Os temporizadores ficam neste PC. Enquanto toca música ou um vídeo, o centro mostra o título e botões.

Para trabalhar há ainda:

- **Carga do sistema**: processador, memória, rede e gráficos em quatro arcos; um clique mostra os cinco maiores consumidores.
- **Níveis de bateria** de dispositivos Bluetooth, comandos Xbox e do PC, se o Windows os conhecer.
- **Relógio mundial** com dia e noite.
- **Não incomodar**: os avisos do GirAncora esperam e chegam juntos depois; se quiser, segundo horário, durante compromissos ou em conjunto com o Windows.
- **Pomodoro** e um lembrete de pausa.

Os tempos e regras definem-se em **Definições > Calma e pausas**.

Para ficheiros há o **Tabuleiro** (arraste ficheiros e pastas para ele e depois para outro lado; ficam onde estão), **Transferências** (o mais recente primeiro) e **Impressora** (arraste ficheiros para imprimir). Clique direito numa unidade ou pasta > **O que ocupa o espaço?** mostra as maiores pastas e ficheiros sem apagar nada.

**Som, texto e janelas:** **Volume por programa** tem um controlo para cada programa e muda o dispositivo de saída. **Ler texto do ecrã** reconhece o texto num retângulo e copia-o; é o Windows que o faz no seu PC. **Tornar janelas transparentes** ajusta qualquer janela aberta e repõe-na ao sair. **Ambientes de trabalho virtuais** mostra os ambientes como anel; com a condição **Ambiente de trabalho virtual** cada um tem o seu dock.

**Técnica:** Anéis para o que normalmente precisa de uma janela. **GitHub** mostra compilação, última versão e questões abertas dos seus projetos; para os privados guarda um token próprio só de leitura. **Serviços do Windows** inicia e para os serviços escolhidos. **Info de rede** copia endereço, router ou DNS com um clique, **Portas ocupadas** mostra que programa está à escuta. Há ainda **WSL**, **Docker** e o **Estado do Git** das suas pastas de projetos.

**Ferramentas:** **Gerador de palavras-passe** (copia e limpa a área de transferência após 30 segundos), **Código QR** para ligações e Wi-Fi de convidados, **Cronómetro** com voltas, **Chá e cozinha** com tempos prontos, **Desligar após um tempo**, **Terminal rápido** ao lado do dock, **Lupa** (`+` e `-` mudam o nível, `Esc` termina), **Paleta de cores** com contraste e CSS, **Conversor** de unidades, datas e indicativos, **Contar palavras e caracteres**, **Calculadora de rede** e **Cábula** com os seus atalhos por programa. Tudo funciona sem Internet.

**Dia a dia:** O **resumo do dia** mostra tempo, compromissos e tarefas, se quiser no primeiro início de sessão. **Anel do dia** e **resumo da semana** mostram o que foi e o que vem. **Hábitos** conta dias seguidos; **fim do trabalho** e **beber água** avisam-no. **Prazos e recibos** guarda contratos e garantias com o recibo, **encomendas** abre o seguimento. Há ainda **cartões de estudo**, **orçamento**, **tempo de estudo**, **lista de compras**, **calendário do Advento** e **cuidado da bateria**. Os dados ficam no seu PC; só a lista de compras acompanha as tarefas.

**Apresentar e controlar:** O **modo de apresentação** oculta compromissos, tarefas, notas e avisos. Combina com **Mostrar teclas** (só combinações, nunca texto escrito), **Desenhar no ecrã**, **Foco**, **Realçar o ponteiro** e **Contagem decrescente grande**. O anel **Interruptores** muda o modo escuro, manter acordado e mais, **Caracteres especiais** copia com um clique e o **Botão de emergência** arruma tudo e bloqueia o PC.

**Modo de convidado e grupos bloqueados:** Clique direito num ícone, **Mostrar no modo de convidado**; nesse modo só estes se veem. Um grupo com **Bloquear grupo** só abre após o Windows Hello ou a sua palavra-passe do Windows. Ambos afastam cliques curiosos, mas não cifram nada.

**Controlo mais cómodo:** Em **Definições > Controlos**, **Avançado**, inicia ícones arrastando com o botão direito a partir do centro ou parando o ponteiro, e bloqueia o dock contra movimentos acidentais.

**Mais anéis:** **Programas abertos**, **Navegadores e perfis**, **Fechados recentemente**, **Ficheiros Office recentes**, **Modelos de ficheiro**, **Rascunho de correio** e **Enviar atalhos**. Todos leem apenas no seu PC.

**Mais por ícone:** Clique direito, **Mais propriedades**: um segundo destino para Ctrl+clique e clique do meio, um pequeno sinal, navegador e perfil para ligações, outro utilizador para programas, uma cor para grupos. **Abrir como lista** mostra grupos e pastas como menu. **Separador** divide o dock em secções.

**Docks e formas prontos:** Em **Adicionar**, **Novo dock a partir de modelo** cria um dock para escritório, administração, desenvolvimento, escola ou apresentações. Além de círculo e oval há **Favo**, **Quadrado**, **Quarto de círculo** e **Barra**. O centro pode mostrar a sua imagem ou a próxima tarefa, e decide o que lá fazem o clique e a roda.

**Mais indicadores:** **Velocidade da Internet** mede a sua ligação, **Tempo de ecrã** conta com que trabalha depois de ativado, **Sol e lua** mostra a fase da lua e a duração do dia. **Pólen (Alemanha)** e **Radar de chuva (Alemanha)** vêm do serviço meteorológico alemão, **Taxas de câmbio** do Banco Central Europeu, **Tempo noutros locais** do MET Norway. Cada um só vai à Internet quando o abre.

**Multimédia:** **Jogos** lista os jogos instalados de Steam, Epic e GOG. **Rádio Internet** toca estações cujo endereço indicar, **Temporizador de sono** para a música após algum tempo, **Nota de voz** grava com um clique. **OBS Studio** muda de cena e inicia gravação e direto. Como fundo animado há **Ao ritmo da música** e **Capa do álbum**.

**Mais com notas:** A marca no topo transforma a nota numa **Lista de verificação**; um clique numa caixa assinala-a. No menu **⋯** insere uma imagem (também com `Ctrl+V`) ou liga a nota a um programa. A procura do dock também encontra notas.

**Segurança e visão geral:** **Câmara e microfone** mostra quem ouve ou vê neste momento e silencia o microfone. **Verificação de segurança** resume o que o Windows comunica sobre antivírus, firewall, atualizações e cifragem. **Ligações próprias** lista cada servidor web que o GirAncora contactou. **Utilização** mostra os seus inícios mais frequentes; **Copiar o dock como imagem** e **Imprimir o dock** partilham o dock.

**Ícones próprios e movimento:** Clique direito, **Desenhar ícone** transforma sinal, emoji, cores e forma num ícone. Na página de animações faz o dock balançar ao mover ou os ícones girar em repouso. Os seus sons vão como WAV para uma pasta. Se o GirAncora falhar duas vezes, propõe repor só o aspeto; à mão com o parâmetro `--safe`.

**Casa, trabalho, em viagem:** **FRITZ!Box** mostra ligação, endereço e velocidade da sua linha. **Autoajuda** copia uma ficha do PC, religa unidades de rede, atualiza políticas e diz quando expira a sua palavra-passe de domínio. **Avisos** lê um ficheiro de texto da TI e avisa das novidades. **Redes Wi-Fi conhecidas** muda de Wi-Fi, **Percursos com trânsito** abre o percurso com trânsito, **Resolução e frequência** muda o modo e volta atrás após 15 segundos sem confirmação.

No anel **Interruptores** há **Modo de viagem (poupa energia)**, **Poupar abaixo de 20 %**, **Vista de sala (grande)** e **Avisar sem ligação**. Nos servidores, o clique direito oferece uma pausa de manutenção e o **Ecrã da ligação**.

**Avisos, reuniões, janelas:** **Histórico de avisos** reúne o que o GirAncora avisou; se quiser, os avisos aparecem ao estilo do dock. **Reunião** mostra o próximo compromisso, cria uma nota, organiza as janelas cinco minutos antes e oculta o privado em reuniões online. **Organizar janelas** leva janelas para metades e terços, organiza todas e recupera a disposição anterior.

**Arraste ficheiros para o ícone:** **Copiar caminho**, **Soma de verificação** (SHA-256 com comparação), **Enviar por correio** e **Juntar e dividir PDF**. Os PDF ficam no seu PC.

**Comandos e ligações:** `GirAncora.exe --show`, `--hide`, `--timer 5 Text`, `--search Text`, `--settings`, `--open Name`, `--layout Name` controlam o dock em execução. Com **Aceitar ligações girancora://** em Definições > Controlos (Avançado) também funciona como ligação, por exemplo `girancora://timer?minutes=5&text=Tee`, `girancora://open?name=Editor`; antes de uma ligação iniciar algo, é pedida confirmação.

**As tarefas** têm passos, nota e prioridade (também por CalDAV); as listas têm uma cor.

**Extensões**: outros programas colocam pequenos ficheiros JSON na pasta `Extensions` da pasta de dados e o anel mostra-os: `{"entries":[{"name":"Solar","value":"12,4 kWh","sign":"☀","open":"https://…"}]}`. Não corre código alheio; programas e ficheiros só abrem após confirmação.

**Autodiagnóstico** (Ajuda) verifica pasta de dados, cópias, destinos e atalhos e, se quiser, escreve um registo durante 24 horas. **Importar programas** (Adicionar) copia atalhos da barra de tarefas, do menu Iniciar, do ambiente de trabalho ou de uma pasta.

**Tabuleiro em todos os PCs:** Se ativar **Tabuleiro em todos os PCs** nas definições em **Funcionalidades**, os ficheiros colocados no tabuleiro são copiados para uma pasta sincronizada pelo Nextcloud, OneDrive ou uma unidade de rede. Escolha a mesma pasta em cada PC; com pasta de dados própria, o GirAncora usa a subpasta `Ablage`. As cópias desaparecem após os dias definidos, sete de origem. De cada vez podem ter até 500 MB. Eliminar afeta a cópia em todos os PCs, nunca o original.

**Gravação do ecrã** (elemento **Multimédia**): grava uma área marcada, um monitor ou uma janela, como vídeo (MP4) ou como GIF até 60 segundos. **Gravar o som do PC** acrescenta o que sai dos altifalantes; o microfone nunca é gravado. Se mover a janela, a gravação segue-a. Um clique em **Concluir** ou de novo no ícone termina-a. A partir do Windows 10 versão 2004, a barra e a moldura não se veem no vídeo. Tudo é processado neste PC com as ferramentas do Windows; no Windows Server e nas edições N é preciso o **Media Foundation**, o GIF funciona sem ele.

**O que faz o GirAncora?** está no menu, em **Ajuda**, e na pesquisa: todas as funções por tema, cada uma com imagem, **Experimentar** e **Para o dock**.

**Menus de contexto próprios**: em **Definições** > **Controlos**, ou com o botão direito numa entrada do menu, decide o que fica em cima e o que passa para **Mais**.

**Captura de ecrã** (Ctrl+Alt+Shift+S) capta uma área, uma janela, um monitor ou, com **Janela longa com deslocamento**, também conteúdos longos, com atraso se quiser. A imagem fica logo na área de transferência. A pequena pré-visualização leva à edição: **Seta**, **Moldura**, **Marcador**, **Texto**, **Número**, **Pixelizar**, **Ocultar** e **Recortar**. **Afixar** mantém a imagem à frente numa janela pequena. Tudo fica no seu PC.

**Código QR do ecrã**: arraste uma área e o conteúdo aparece. As ligações só abrem depois do seu clique.

**Registo de horas**: um clique no ícone mostra os seus projetos no anel, um clique num projeto inicia o tempo e outro para-o. O tempo a decorrer aparece no centro, sem o nome do cliente. Depois de uma pausa, o GirAncora pergunta se conta. Em **Resumo** acrescenta horas, vê dia, semana e mês e faz uma folha de horas em PDF, se quiser com logótipo, valores e campos para assinaturas. Nada é registado sozinho. Tudo fica neste PC; para vários PCs escolhe uma pasta comum.

**Digitalizar** obtém páginas do digitalizador, também várias do alimentador, endireita-as, corta margens escuras e guarda na sua pasta um PDF com texto pesquisável. **Preencher PDF** coloca texto, vistos, cruzes e a sua assinatura num PDF e guarda-o como novo ficheiro; não é uma assinatura digital. **Trabalhos de impressão** mostra as filas de todas as impressoras e cancela trabalhos presos. **Imprimir o dock** faz das suas docks um cartaz com ícones e atalhos. Tudo fica no seu PC.

**Estado dos discos** mostra com um semáforo como estão os seus discos: temperatura, horas de uso, desgaste, pontos defeituosos e histórico, além de autotestes. Os discos só respondem a administradores, por isso o Windows pergunta. Se quiser, uma tarefa do Windows verifica todos os dias e o GirAncora avisa se um disco piorar. Os valores são lidos pelo smartctl incluído (smartmontools, GPLv2). **DNS e ping** consulta entradas DNS num servidor à sua escolha e mostra a rapidez com que um computador responde.

**Notícias** conta no ícone as novidades dos seus feeds RSS; um clique mostra a lista. **Nível da água** mostra no ícone a estação que escolher nas vias navegáveis alemãs, por exemplo Colónia no Reno. **Avisos oficiais (Alemanha)** avisa de perigos no seu local na Alemanha, os mesmos avisos da app NINA; o seu PC calcula quais o afetam e o local nunca sai dele. As páginas web podem abrir em janela própria: clique direito na ligação, mais propriedades.

**Relógio para apresentações** mostra em pequeno o tempo restante ao apresentar e fica amarelo e vermelho; ao partilhar o ecrã só você o vê. **Relógio grande** preenche um monitor com hora, data e próximo compromisso. **Testar colunas e câmara** toca à esquerda e à direita e mostra a imagem da câmara. **Poupar os olhos** traz uma luz noturna regulável e, se quiser, lembra uma pausa para os olhos a cada 20 minutos. **Limpar teclado e rato** deixa o ecrã preto e bloqueia a entrada de 30 segundos a dois minutos.

Para a pausa: **Cobra no círculo**, **Campo minado**, **Encontrar pares** com os ícones da sua dock e **Solitário**. **Dados** lança até seis dados de 4 a 100 faces, **Roda da sorte** decide entre as suas sugestões, todas com a mesma probabilidade. Os recordes ficam no seu PC. As empresas podem desligar a área por política.

## Tempo e calendário

Adicione ambos em **Adicionar > Mini ferramentas** e configure-os em **Definições > Tempo, calendário**. O tempo vem do [MET Norway](https://api.met.no) para todo o mundo. O GirAncora lê eventos de ligações iCal (Google, Outlook.com, Nextcloud e outros) e do Outlook clássico enquanto está aberto. Se quiser, avisa antes e propõe participar no Teams, Zoom, Meet e Webex. Os títulos só aparecem sob o rato.

Em **Definições > Tempo, calendário > Lembretes** pode acrescentar: **avisos oficiais de mau tempo** do serviço meteorológico alemão (só Alemanha, nível ajustável), **feriados** dos 16 estados alemães, **férias escolares** e **aniversários**, também de um ficheiro .vcf. Uma **contagem decrescente** das mini ferramentas conta os dias até uma data. O GirAncora também avisa quando o Windows quer reiniciar para atualizações ou a unidade de cópia não é ligada há muito (clique direito na unidade).

**Calendário mensal** mostra o mês inteiro com números de semana, feriados, compromissos e férias; a seta recolhe-o a uma semana. **Férias** conta os dias restantes com transitados e meios dias, sugere pontes, imprime uma visão anual e escreve o texto de ausência em catorze línguas, para copiar. **Hora em comum** mostra em vários fusos horários quando serve a todos. Com o botão direito numa sequência, **Sugerir a uma hora** sugere-a a uma hora fixa; só começa quando clicar.

## Notas autocolantes

O botão no canto superior direito da nota define onde ela fica:

- **Só neste PC**
- **Em todos os PCs:** na pasta de dados. A nota aparece em cada PC que use a mesma pasta de dados.
- **No Nextcloud:** na app Notas, categoria «GirAncora». As notas desta categoria aparecem no PC e no telemóvel; as outras não são alteradas. Use uma palavra-passe de aplicação: é guardada cifrada no PC.

Pode continuar a escrever sem rede. Se uma nota foi alterada ao mesmo tempo noutro local, a sua versão fica como nota separada.


## Tarefas

Adicione o ícone **Tarefas** em **Adicionar > Mini ferramentas**. Mostra quantas vencem hoje e abre as pendentes como anel: um clique marca-as como feitas.

- **Adicionar:** na procura do dock com `+ Dentista amanhã 14:00`, na janela de tarefas ou em qualquer lugar com `Ctrl+Alt+Shift+T`.
- **Prazos:** com ou sem hora, também repetidos. O GirAncora avisa a essa hora ou, sem hora, às 9.
- **Listas:** cada uma fica só neste PC, na pasta de dados para todos os seus PCs ou num servidor CalDAV como o Nextcloud ou o Synology.

**Ligar CalDAV:** os calendários em **Definições > Tempo, calendário**; as listas, na janela de tarefas, em **Listas**. Use uma palavra-passe de aplicação: é guardada cifrada no PC. Os eventos são apenas lidos. Com o iCloud funcionam os calendários; a Apple não disponibiliza os Lembretes desta forma.


## Toque e caneta

- **Pega na margem:** Em **Definições > Controlos** pode mostrar uma pega estreita na margem do ecrã. Tocar ou puxar para dentro abre o dock nesse ponto; ao longo da margem desloca-a. Aplica-se só a este PC e desaparece com programas em ecrã inteiro.
- **Maior para os dedos:** Se quiser, o dock aumenta assim que o usa com o dedo e volta ao normal com o rato. Os menus ficam então com linhas mais altas.
- **Desenhar:** O lápis no topo de uma nota abre uma área de desenho. A caneta de um tablet desenha com pressão e a sua borracha apaga traços. Os desenhos ficam neste PC, mesmo que o texto seja sincronizado.
- **Botão da caneta:** O Windows pode abrir um programa com o botão na ponta da caneta (**Definições do Windows > Bluetooth e dispositivos > Caneta e Windows Ink**). Escolha aí o GirAncora e ele abre o dock.
- **Deslizar a partir da margem e gestos com três dedos** são reservados pelo Windows. Num touchpad pode atribuir o atalho do dock a um gesto de três dedos nas definições do Windows.

## Extras

Os pontos mostram que programas estão em execução. Em **Definições > Funcionalidades > Extras** pode ativar hora, data, bateria, rede, volume, pré-visualização de janelas e comando de jogo, e em **Controlos** o gesto com o botão do meio premido. Os números no ícone mostram as janelas abertas e as mensagens não lidas, se o programa as indicar no título da janela. Toque, caneta e leitores de ecrã funcionam sem configuração.

**Desativar funcionalidades:** em **Definições > Funcionalidades** desliga áreas inteiras, por exemplo a meteorologia ou as disposições de janelas. Desaparecem do dock, dos menus e das definições; nada é eliminado.

**Formas:** Em **Definições > Disposição** escolhe círculo, oval, espiral, semicírculo ou Cover Flow. O lado reto do semicírculo encaixa na margem do ecrã. No Cover Flow navega com a roda do rato, as setas ou arrastando, e um clique inicia de imediato; com Shift premido move um ícone.

**Pacotes de ícones e fundo animado:** Em **Definições > Aspeto** todos os programas podem ter ícones uniformes: linhas, coloridos e planos, vidro ou píxeis. Os ícones que escolheu ficam como estão. O fundo pode mover-se como gradiente, estrelas, ondas ou grelha néon. Para com a bateria, com programas em ecrã inteiro, quando o dock está tapado e após um minuto sem atividade.

**Ícones ao estilo do sistema:** A reciclagem, as notas e todos os outros ícones desenhados seguem o design, do Windows 1.0 e Mac OS ao BeOS e néon. Se quiser o mesmo para os programas, escolha **A combinar com o design** nos ícones. Navegadores, correio, folhas de cálculo, pastas e ficheiros mostram então um sinal do seu tipo; o resto, a inicial. Em **Avançado** pode fixar um estilo e guardar os ícones como PNG e ICO. São desenhados de raiz e não contêm imagens dos fabricantes.

**Manual:** Clique direito no centro, **Ajuda > Manual…**, ou `F1` com o dock aberto. Funciona sem internet e permite procurar. Nas definições, `F1` abre o capítulo certo.

## Cores e legibilidade

Em **Definições > Aspeto** escolhe um dos 135 designs, entre eles vidro Windows 11, Windows 7 Aero, Windows XP Luna e Royale, Longhorn, clássicos do Windows 3.1 ao Amiga e um como o macOS. O modo claro/escuro, a cor de destaque e os temas de contraste vêm do Windows. Ao abrir, o dock verifica as cores por trás (só na memória, nada é guardado) e coloca uma base atrás de textos e ícones difíceis de ver. A transparência é regulável de 0 a 100 %.

Há também estilos de Linux e Unix (GNOME, KDE, COSMIC, CDE, IRIX), mais clássicos e materiais como madeira, couro, papel, latão, disco de vinil ou monitor de tubo. **As janelas e os menus acompanham:** barra de título, botões, caixas e campos ficam como na época do design. Para os manter como habitual, ative **Manter janelas e menus modernos**. Tudo é desenhado de raiz, sem imagens nem logótipos dos fabricantes.

Outros designs mostram lugares (Colónia, Hamburgo, Berlim, Munique, Frankfurt, Londres, Paris, Nova Iorque, Tóquio e Sydney à noite, o Mar do Norte, os Alpes, a aurora boreal), objetos (disco de telefone, objetiva, velocímetro, alvo de dardos, piza), arte (mosaico, banda desenhada, art déco, planta técnica) e festas, do Orgulho à passagem de ano.

**Viagem no tempo**, na galeria, leva-o de 1981 até hoje com um controlo deslizante; o dock mostra logo cada design. Em **Definições > Animações** pode juntar uma imagem de arranque, uma transição suave ao mudar de design e ícones que abanam, saltam ou rodam sob o ponteiro. A melodia de arranque está em **Definições > Aspeto > Ambiente**. De origem está tudo desligado.

Nas **Definições**, a página **Vista geral** está no topo: os favoritos, as definições alteradas por último e tudo o que difere do valor de origem. Com o clique direito marca uma definição como favorita ou repõe só essa. Com **Ver no dock** compara antes e depois, antes de clicar em OK.

Na galeria, com **Novo design** cria o seu: use um existente como modelo e altere cores, contorno, brilho e a forma dos ícones (círculo, arredondado, quadrado). A dock mostra logo cada alteração. Os designs próprios partilham-se como ficheiro `.girdesign`, que só contém nome, números e cores. Com **Enviar** propõe o seu design para [girancora.itm.ovh](https://girancora.itm.ovh/en/designs); aparece lá depois de aprovado e outros podem descarregá-lo.

Em **Definições > Aspeto > Ambiente**, a dock muda de design à noite (após o pôr do sol, a horas fixas ou com o Windows) e, se quiser, também a imagem de fundo de cada monitor. Aí ativa ainda sons discretos e enfeites para estações e ocasiões como Carnaval, Páscoa, Halloween ou Natal. De origem está tudo desativado.

Na página **Animações** escolhe como a dock abre (**Espiral**, **Leque de cartas**, **Diafragma** ou **De acordo com o design**), como fecha, o que acontece ao clicar e como se passa de uma dock para a seguinte. Se as animações estiverem desligadas no Windows, tudo fica parado.

Na passagem de ano o centro faz a contagem decrescente na última hora e à meia-noite há um breve fogo de artifício, nunca sobre um filme ou jogo em ecrã inteiro. Para desligar: **Ambiente** > **Estações e ocasiões**.

## Idiomas

Alemão, inglês, italiano, espanhol, português, turco, francês, neerlandês, polaco, ucraniano, dinamarquês, sueco, norueguês e kölsch. Os últimos sete são novos e ainda não foram revistos por falantes nativos; aí o manual aparece em inglês, e em alemão para o kölsch. O GirAncora segue o idioma do Windows; pode alterá-lo em **Definições > Aspeto**. Nos restantes idiomas aparece em inglês.

## Dados

Os itens e as definições ficam em `%APPDATA%\GirAncora`. Se houver uma pasta `Data` junto do EXE, fica tudo aí (portátil). Em **Dados e cópia de segurança** pode mover a pasta de dados, por exemplo para o OneDrive para partilhar o dock entre vários PCs, exportar tudo para um ficheiro e restaurar uma das 5 últimas cópias automáticas.

**Histórico** no menu de contexto do centro mostra as últimas 20 alterações com imagem e descrição. Um clique repõe um estado anterior com os seus ícones. Várias alterações seguidas contam como uma. O histórico fica neste PC.

## Internet

Só com o seu consentimento, o GirAncora pergunta ao GitHub uma vez por dia se há uma nova versão. Não instala nada sozinho nem envia dados de utilização. Também só com o seu consentimento, descarrega uma vez por dia as taxas de câmbio do Banco Central Europeu. Para o tempo, só se o ativar, a sua localização arredondada a cerca de 1 km é enviada ao MET Norway. Os calendários são pedidos apenas aos endereços que introduzir.

Os servidores CalDAV e o Nextcloud só recebem tarefas, compromissos e notas se os configurar. O GirAncora contacta brevemente os servidores da dock e as partilhas de rede para mostrar se estão acessíveis; pode desativar por item e em **Definições > Funcionalidades**.

Se os ativar, os avisos de mau tempo enviam a sua localização arredondada a cerca de 1 km ao serviço meteorológico alemão e as férias escolares enviam o estado a openholidaysapi.org.

O anel **GitHub** só consulta os projetos que indicar, e só quando o abre.

Ao abrir, **Velocidade da Internet** contacta o GitHub, **Pólen (Alemanha)** e **Radar de chuva (Alemanha)** o serviço meteorológico alemão, **Taxas de câmbio** o Banco Central Europeu e **Tempo noutros locais** o MET Norway.

A **rádio pela Internet** carrega a estação escolhida diretamente do servidor dela; **FRITZ!Box**, **OBS Studio** e os **comunicados** só são contactados no endereço indicado. Encomendas, percursos e pesquisas web apenas abrem uma página no navegador. As ligações próprias mostram cada endereço que o GirAncora contactou desde o início.

**Enviar** um design próprio manda, após o seu clique, para girancora.itm.ovh: nome, cores e formas do design, uma pequena imagem e, se o indicar, o seu nome. De resto, o GirAncora nunca contacta este site.

## Para empresas

Os administradores podem definir docks, definições e bloqueios através da Política de Grupo ou de um ficheiro: [guia para administradores, em inglês](https://github.com/itmkoeln/GirAncora/blob/master/ADMIN.en.md).

## Comunicar um problema

Clique com o botão direito no centro do dock, **Ajuda > Comunicar um problema…**. Vê primeiro o relatório e cola-o no [formulário](https://github.com/itmkoeln/GirAncora/issues/new?template=fehler.yml).

## Compilar

Abra `GirAncora.slnx` no Visual Studio 2026 (carga de trabalho **Desenvolvimento para desktop com .NET**) e prima F5. É compilado para .NET 10 e, a partir do Visual Studio 18.12, também para .NET 11.

## Publicar uma nova versão

Registe as alterações em `CHANGELOG.md` e envie uma etiqueta. O GitHub compila os ficheiros EXE, testa-os no Windows em todos os idiomas e publica-os em [GirAncora-Releases](https://github.com/itmkoeln/GirAncora-Releases/releases). É necessário um segredo `RELEASES_TOKEN` válido.

```
git tag v1.24.0
git push origin v1.24.0
```

## Traduzir

Os textos estão em `GirAncora/Texte/Strings*.resx`. A compilação no GitHub falha se faltar um texto em algum idioma.

## Licença

MIT, ver [LICENSE.txt](LICENSE.txt). Os avisos sobre os componentes incluídos são gerados a partir dos pacotes .NET realmente usados; encontram-se no programa, em **Acerca de e licenças**, e em cada versão como `THIRD-PARTY-NOTICES.txt`.

© 2026 Thomas Müller (itm)
