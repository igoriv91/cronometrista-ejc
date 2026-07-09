# Cronometrista EJC

Aplicativo desktop **Windows** para controle de tempo em eventos (criado para o EJC — Encontro de Jovens com Cristo). Um evento é dividido em **momentos** (ex.: "Primeiro Momento — Sábado à tarde") e cada momento contém **atividades** cronometradas com horário previsto e duração. Durante o evento, um operador comanda o cronômetro por uma janela de controle enquanto uma segunda janela em tela cheia (no 2º monitor) exibe a contagem regressiva gigante para o público/palco.

Ao final, um relatório compara o previsto × o realizado e mostra os atrasos acumulados.

## Stack

| Item | Escolha |
|------|---------|
| Plataforma | .NET 8 · WPF (`net8.0-windows`) — **somente Windows** |
| Padrão | MVVM |
| Persistência | SQLite via EF Core 8 (com migrações) |
| Banco | `%LOCALAPPDATA%\CronometristaEjc\cronometrista.db` (criado no 1º run) |
| Empacotamento | `.exe` único self-contained (não exige .NET instalado no alvo) |

## Como rodar

Requer **.NET 8 SDK**.

```powershell
# desenvolvimento
dotnet run --project CronometristaEjc/CronometristaEjc.csproj

# gerar .exe único self-contained em dist/
pwsh scripts/publish.ps1
```

No primeiro run o banco é criado (via `db.Database.Migrate()`) e um evento de exemplo com 4 momentos é semeado ([App.xaml.cs](CronometristaEjc/App.xaml.cs)).

## Fluxo de uso

A janela de controle é guiada em 3 etapas (`AppStep` em [MainViewModel.cs](CronometristaEjc/ViewModels/MainViewModel.cs)):

1. **Evento** — escolher ou criar um evento.
2. **Configuração** — cadastrar momentos e atividades (checklist exige ≥1 momento e ≥1 atividade).
3. **Painel** — operar o cronômetro durante o evento.

Operação: selecionar atividade na grid → **Começar** (grava início real, abre/usa a TimerWindow) → **Pausar/Retomar** → **Parar** (grava fim real, calcula atraso). Botões extras: **Aviso** (texto overlay na tela do cronômetro) e **Alerta** (faz a tela piscar).

Ao finalizar, o sistema calcula o atraso e **sugere** (não aplica automático) deslocar o horário de início das próximas atividades do mesmo momento — *propagação de atraso*.

## Arquitetura

```
CronometristaEjc/
├─ Models/      Evento · Momento · Atividade · TipoAtividade (Normal|Avulso)
├─ Data/        AppDbContext (EF Core + SQLite)
├─ Migrations/  migração inicial "Inicial"
├─ Services/    TimerService · MonitorService · ImportService
├─ ViewModels/  MainViewModel · ObservableObject · RelayCommand
├─ Views/       AtividadeForm · MomentosWindow · TimerWindow · RelatorioWindow (+ converters)
├─ App.xaml     bootstrap: migra banco, seed, modo --import headless
└─ MainWindow   janela de controle (comanda)
```

**Regra central:** a janela de **controle comanda**, a janela de **timer observa**. A comunicação entre elas passa **apenas** pelo [TimerService](CronometristaEjc/Services/TimerService.cs) — um singleton `INotifyPropertyChanged`. Sem acoplamento direto entre janelas.

### Peças principais

- **[TimerService](CronometristaEjc/Services/TimerService.cs)** — coração do cronômetro. Singleton com `DispatcherTimer` (tick 1s), estados `Parado/Rodando/Pausado`, contagem regressiva, flag `Alerta`, `Mensagem` (overlay) e evento `AtividadeFinalizada` que a MainWindow escuta para persistir. Calcula `AtrasoSegundos = FimReal(hora do dia) − HrTermino previsto`.
- **[MonitorService](CronometristaEjc/Services/MonitorService.cs)** — posiciona a TimerWindow no 2º monitor (primeiro não-primário), com fallback para o principal; fullscreen sem bordas.
- **[ImportService](CronometristaEjc/Services/ImportService.cs)** — importa cronograma de CSV criando Evento + Momentos + Atividades.
- **[MainViewModel](CronometristaEjc/ViewModels/MainViewModel.cs)** — estado da UI, CRUD (cada operação abre seu próprio `AppDbContext`), grid agrupada por momento, checklist de configuração e propagação de atraso.

## Modelo de dados

```
Evento (1) ──< Momento (1) ──< Atividade
```

- **Evento** — `Nome`, `Data`.
- **Momento** — `Nome`, `Subtitulo`, `Ordem`; pertence a um Evento (cascade delete).
- **Atividade** — `Ordem`, `Tipo` (`Normal`|`Avulso`), `Descricao`/`Responsavel` (nulos se Avulso), `HrInicio`, `Duracao` (previstos); `InicioReal`, `FimReal`, `AtrasoSegundos`, `Observacoes` (runtime). `HrTermino = HrInicio + Duracao` (calculado, não persiste).

**Tempo avulso** (`Tipo=Avulso`): atividade só com duração + momento, sem descrição/responsável — exibida como `⏱ Tempo avulso`.

## Importação de cronograma

Dois caminhos, ambos via [ImportService](CronometristaEjc/Services/ImportService.cs):

- **UI:** menu Importar → escolher CSV + nome do evento.
- **Headless:** `CronometristaEjc.exe --import <caminho.csv> "<nome do evento>"` (usado para carga inicial; grava resumo em `%TEMP%\ejc_import.txt` e encerra).

Formato CSV (separador `;`, com cabeçalho):

```
Momento;Subtitulo;Ordem;HrInicio;Duracao;Descricao;Responsavel
```

Regras: momentos são agrupados por `Ordem`; `HrInicio`/`Duracao` no formato `hh:mm:ss`; linha **sem descrição** vira atividade Avulsa.

## Relatório

[RelatorioWindow](CronometristaEjc/Views/RelatorioWindow.xaml.cs): previsto × real, atraso acumulado, tempos avulsos e export CSV.

## Estado / pendências

Projeto funcional e empacotado. Detalhes de status e itens abertos em [docs/PLANEJAMENTO.md](docs/PLANEJAMENTO.md). Pendências conhecidas:

- Persistir posição/monitor escolhido para a TimerWindow.
- Auto-finalizar atividade ao zerar o tempo (hoje aguarda clique em **Parar**).
- Validar detecção de 2º monitor em hardware com duas telas reais.
