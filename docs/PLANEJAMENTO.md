# Cronometrista EJC — Planejamento

Sistema desktop de controle de tempo para eventos. Eventos divididos em **momentos**; cada momento tem **atividades** cronometradas. Duas janelas: controle (cadastro/lista/seleção) e cronômetro (tela cheia).

## Stack

| Item | Escolha |
|------|---------|
| Linguagem/UI | C# **.NET 5** WPF (`net5.0-windows`) — SDK disponível é 5.0.401 |
| Padrão | MVVM |
| Persistência | **SQLite** via EF Core 5 |
| Arquivo do banco | `cronometrista.db` (pasta do app / `%LOCALAPPDATA%`) |

> Nota: alvo inicial era .NET 8, mas máquina só tem SDK .NET 5. Migrar para .NET 8 depois é trivial (trocar `TargetFramework` + versões dos pacotes EF Core).

## Arquitetura

```
CronometristaEjc/
├─ Models/         Evento, Momento, Atividade, TipoAtividade
├─ Data/           AppDbContext (EF Core + SQLite)
├─ Services/       TimerService (singleton — coração do cronômetro)
│                  MonitorService (detecção 2º monitor)
├─ ViewModels/     MainViewModel, AtividadeFormViewModel, TimerViewModel
├─ Views/          MainWindow.xaml, TimerWindow.xaml, AtividadeForm.xaml
└─ App.xaml
```

Regra: janela **controle comanda**, janela **timer observa**. Comunicação só via `TimerService` (singleton, `INotifyPropertyChanged`). Sem acoplamento direto entre janelas.

## Modelo de dados

### Evento
| Campo | Tipo |
|-------|------|
| Id | int PK |
| Nome | string |
| Data | DateTime |

### Momento (configurável por evento — item 4)
| Campo | Tipo |
|-------|------|
| Id | int PK |
| EventoId | FK |
| Nome | string ("Primeiro Momento") |
| Subtitulo | string ("Sábado à tarde") |
| Ordem | int |

### Atividade
| Campo | Tipo | Nota |
|-------|------|------|
| Id | int PK | |
| MomentoId | FK | |
| Ordem | int | |
| Tipo | enum Normal \| Avulso | item 5 |
| Descricao | string? | null se Avulso |
| Responsavel | string? | null se Avulso |
| HrInicio | TimeSpan | horário previsto |
| Duracao | TimeSpan | |
| InicioReal | DateTime? | runtime |
| FimReal | DateTime? | runtime |
| AtrasoSegundos | int? | calculado ao finalizar |
| Observacoes | string? | |

`HrTermino` = calculado (`HrInicio + Duracao`), não persiste.

## Comportamento do cronômetro (TimerService)

Estado compartilhado, `DispatcherTimer` tick 1s:
- `AtividadeAtual`, `TempoRestante`, `Estado` (Parado / Rodando / Pausado)
- `Mensagem` (overlay na TimerWindow), `Alerta` (flag piscar)
- Dispara `PropertyChanged` → ambas janelas reagem

### Mapa de ações
| Botão (controle) | Ação |
|------------------|------|
| Começar | carrega duração da atividade selecionada, grava `InicioReal`, `Estado=Rodando` |
| Pausar | congela tick, mantém `TempoRestante` |
| Parar / Finalizar | grava `FimReal`, calcula `AtrasoSegundos`, `Estado=Parado` |
| Aviso | seta `Mensagem` → overlay de texto na TimerWindow |
| Alerta | `Alerta=true` → TimerWindow pisca vermelho/amarelo (sem som — item 2) |

## Critérios início/fim/atraso (item 3)

- **InicioReal** = timestamp do clique em **Começar**
- **FimReal** = timestamp do clique em **Parar/Finalizar** (opção futura: auto-finalizar ao zerar)
- **Atraso** = `FimReal − HrTerminoPrevisto` (positivo = atrasou / negativo = adiantou)
- Exibição em **destaque colorido**: vermelho = atraso, verde = adiantado
- **Propagação**: atraso acumulado sugere novo `HrInicio` das próximas atividades do momento — mostra sugestão, **não** sobrescreve automático (usuário confirma)

## Janelas

### MainWindow (controle)
- Grid de atividades agrupada por momento (abas dos momentos)
- Colunas: Hr. Início · Duração · Hr. Término · Descrição · Responsável
- Botões: Novo · + Tempo avulso · Remover · Começar · Pausar · Parar · Aviso · Alerta
- Painel lateral: Atraso (destaque) · Início Real · Fim Real · Observações · Salvar

### AtividadeForm (cadastro)
- Dropdown momento · Descrição · Responsável · Hr. Início · Duração
- Modo avulso: só Duração + momento

### TimerWindow (cronômetro)
- Fullscreen preto, contador gigante regressivo `0:09:56`
- Abre no **2º monitor com fallback pro principal** (item 1)
- Pisca vermelho/amarelo quando `Alerta` ou tempo esgota
- Overlay de `Mensagem` quando Aviso enviado

## Tempo avulso (item 5)

Atividade `Tipo=Avulso`: só `Duracao` + `MomentoId`, sem descrição/responsável. Gravado normal (`InicioReal`/`FimReal`) para análise futura. Na grid: label `⏱ Tempo avulso`.

---

## Checklist de implementação

### Fase 0 — Scaffold ✅
- [x] Projeto WPF `net8.0-windows` criado e compilando (instalado .NET 8 SDK)
- [x] Pacotes: `Microsoft.EntityFrameworkCore.Sqlite` (8.x), `Microsoft.EntityFrameworkCore.Design`
- [x] Estrutura de pastas (Models/Data/Services/ViewModels/Views)
- [x] App roda: MainWindow abre + botão abre TimerWindow preta no 2º monitor

### Fase 1 — Dados (parcial)
- [x] Models: Evento, Momento, Atividade, enum TipoAtividade
- [x] AppDbContext + configuração SQLite
- [x] Criação do banco no startup (agora via `db.Database.Migrate()`)
- [x] Migração inicial `Inicial` criada (`dotnet ef migrations add`), substituiu EnsureCreated
- [x] Seed evento exemplo + 4 momentos

### Fase 2 — CRUD ✅
- [x] CRUD Evento (combo + Novo evento)
- [x] CRUD Momento configurável por evento (MomentosWindow)
- [x] CRUD Atividade (AtividadeForm: Momento, Descrição, Responsável, Hr. Início, Duração)
- [x] Cadastro de Tempo avulso (toggle Normal/Avulso oculta descrição/responsável)
- [x] Grid agrupada por momento com Hr. Término calculado + coluna Atraso
- [x] Seleção da grid ligada ao TimerService.Comecar (fim da atividade demo)
- [x] Seed evento exemplo + 4 momentos

### Fase 3 — TimerService ✅
- [x] Singleton + INotifyPropertyChanged
- [x] DispatcherTimer tick 1s, contagem regressiva
- [x] Estados Parado/Rodando/Pausado
- [x] Começar / Pausar / Retomar / Parar
- [x] Gravação InicioReal / FimReal
- [x] Cálculo de AtrasoSegundos

### Fase 4 — TimerWindow ✅ (falta validar 2º monitor em hardware)
- [x] Layout fullscreen preto + contador gigante (Viewbox escala a fonte)
- [x] Binding TempoRestante formatado `H:MM:SS` (TempoRestanteFmt)
- [x] Detecção e abertura no 2º monitor (MonitorService, fallback principal) — código pronto, validar em 2 telas reais
- [x] Piscar vermelho/amarelo em Alerta / tempo zerado (DispatcherTimer 500ms)
- [x] Overlay de Mensagem (Aviso)

### Fase 5 — Controle e ajustes ✅
- [x] Botões Aviso / Alerta ligados ao TimerService
- [x] Painel lateral de Atraso com destaque colorido (AtrasoToBrushConverter: vermelho/verde/cinza)
- [x] Sugestão de propagação de atraso (desloca Hr. Início das próximas do momento, confirma)
- [x] Salvar observações da atividade (painel lateral)
- [x] Exibe Início real / Fim real no painel

### Importação de cronograma ✅
- [x] `ImportService` lê CSV (`;`) → cria Evento + Momentos + Atividades
- [x] Menu Arquivo → Importar cronograma (CSV) — escolhe arquivo + nome do evento
- [x] Modo headless `--import <csv> <nome>` (usado para carga inicial)
- [x] Cronograma real `docs/Cronograma.docx` convertido → `docs/cronograma_ejc2022.csv` (51 atividades, 4 momentos)
- [x] Base carregada com evento **EJC 2022** (4 momentos, 51 atividades)
- Colunas CSV: `Momento;Subtitulo;Ordem;HrInicio;Duracao;Descricao;Responsavel` (atividade sem descrição vira Avulso)

### Fase 6 — Polimento
- [x] Relatório pós-evento (RelatorioWindow: previsto×real, atraso acumulado, avulsos, export CSV) + menu Relatório
- [x] Validações de formulário (momento, hr início, duração > 0, descrição obrigatória p/ normal, nome do momento)
- [x] Empacotamento: `scripts/publish.ps1` → exe único self-contained (validado, `dist/CronometristaEjc.exe`)
- [x] Migração EF substituindo EnsureCreated (`Migrate()` no startup)
- [x] Ícone do app (`Assets/app.ico` → exe + janelas Main/Timer)
- [ ] Persistência de posição/monitor da TimerWindow (escolha manual de tela)
- [ ] Auto-finalizar atividade ao zerar (hoje aguarda clique em Parar)
