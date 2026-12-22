# gingaphongueee🏓

## 1. Sobre o projecto

O **gingaphongueee** é um jogo de ténis de mesa desenvolvido em Unity e C#, com foco na aplicação de Inteligência Artificial em jogos.

O projecto pretende desenvolver uma experiência interactiva na qual o jogador enfrenta uma IA com diferentes níveis de dificuldade.

Uma das funcionalidades diferenciadoras será a possibilidade de utilizar um smartphone como comando físico, através dos sensores de movimento do dispositivo.

## 2. Objectivos

- Desenvolver um jogo de ténis de mesa em 3D.
- Implementar física e colisões realistas para a bola.
- Desenvolver uma IA capaz de acompanhar e prever a trajectória da bola.
- Implementar diferentes níveis de dificuldade.
- Permitir o controlo da raquete através do teclado e, futuramente, de um smartphone.
- Desenvolver um sistema de pontuação e regras de jogo.

## 3. Tecnologias utilizadas

| Tecnologia | Finalidade |
|---|---|
| Unity 6 | Motor de desenvolvimento do jogo |
| C# | Linguagem de programação |
| Git | Controlo de versões |
| GitHub | Colaboração e gestão do código |
| Android | Plataforma prevista para o comando móvel |

## 4. Estrutura do projecto

```text
Assets/
├── Animations/
├── Audio/
├── Materials/
├── Models/
├── Prefabs/
├── Scenes/
│   └── Game.unity
├── Scripts/
│   ├── AI/
│   │   ├── AIController.cs
│   │   └── AIDifficulty.cs
│   ├── Core/
│   ├── Mobile/
│   ├── Network/
│   ├── Physics/
│   │   └── BallController.cs
│   ├── Player/
│   │   └── PaddleController.cs
│   └── UI/
└── Textures/
```

## 5. Principais scripts

### AIController.cs

Responsável pelo comportamento da inteligência artificial.

Actualmente implementa:
- Movimento horizontal e vertical da raquete.
- Acompanhamento da bola.
- Previsão da trajectória.
- Previsão aproximada dos ressaltos na mesa.
- Tempo de reacção.
- Margem de erro.
- Regresso à posição central de preparação.

### AIDifficulty.cs

Define os três níveis de dificuldade disponíveis:

- Easy
- Medium
- Hard

Cada nível possui parâmetros próprios de velocidade, precisão, previsão e tempo de reacção.

### BallController.cs

Controla o comportamento da bola:

- Inicialização e lançamento.
- Activação da gravidade.
- Colisões com as raquetes.
- Cálculo da direcção da devolução.
- Reinicialização da bola quando cai.

### PaddleController.cs

Controla a movimentação da raquete do jogador através do teclado, nos eixos horizontal e vertical.

## 6. Controlos actuais

| Tecla | Acção |
|---|---|
| W / ↑ | Mover para cima |
| S / ↓ | Mover para baixo |
| A / ← | Mover para a esquerda |
| D / → | Mover para a direita |
| Espaço | Lançar a bola |

## 7. Como executar o projecto

### Requisitos

- Unity 6.
- Git.
- GitHub.
- Visual Studio com suporte para desenvolvimento Unity.

### Instalação

1. Clonar o repositório:

```bash
git clone URL_DO_REPOSITORIO
```

2. Abrir o Unity Hub.
3. Seleccionar **Add project from disk**.
4. Escolher a pasta do projecto.
5. Abrir o projecto com a versão de Unity utilizada pela equipa.
6. Abrir a cena `Assets/Scenes/Game.unity`.
7. Carregar em Play.

## 8. Como contribuir

O projecto utiliza Git e GitHub para permitir o desenvolvimento colaborativo.

### Fluxo de trabalho

1. Actualizar a branch de referência da equipa.
2. Criar uma branch própria para a funcionalidade:

```bash
git checkout feat-game-physics
git pull origin feat-game-physics
git checkout -b feature/nome-da-funcionalidade
```

3. Desenvolver e testar a funcionalidade.
4. Preparar as alterações:

```bash
git add .
```

5. Criar um commit descritivo:

```bash
git commit -m "feat: descricao da funcionalidade"
```

6. Enviar a branch:

```bash
git push -u origin feature/nome-da-funcionalidade
```

7. Abrir um Pull Request no GitHub para a branch de referência da equipa.

**Importante:** não trabalhar directamente na mesma branch que outro colega. Cada membro deve utilizar a sua própria branch e integrar as alterações através de Pull Requests.

## 9. Estado actual do desenvolvimento

- [x] Configuração inicial do projecto Unity.
- [x] Criação da mesa e dos elementos principais.
- [x] Implementação inicial da física da bola.
- [x] Controlo da raquete do jogador.
- [x] Implementação da IA.
- [x] Três níveis de dificuldade.
- [x] Previsão aproximada da trajectória e dos ressaltos.
- [x] Tempo de reacção da IA.
- [x] Reposicionamento da IA.
- [ ] Sistema de pontuação.
- [ ] Implementação das regras oficiais.
- [ ] Controlo através de smartphone.
- [ ] Integração e testes finais.

---

**gingaphongueee**  
Projecto académico de desenvolvimento de jogos e Inteligência Artificial.