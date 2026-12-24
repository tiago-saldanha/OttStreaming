# OttStreaming — Development Roadmap

## Objetivo

Desenvolver incrementalmente um servidor OTT de código aberto com ASP.NET Core e FFmpeg, capaz de distribuir mídia sob demanda (VOD) e transmissões ao vivo por HTTP, utilizando HLS e estratégias de reprodução adaptadas às capacidades do cliente.

O projeto tem caráter educacional e experimental. Cada etapa deve produzir uma implementação funcional, verificável e documentada antes de avançar para a próxima.

## Princípios técnicos

- Utilizar .NET 10, C# e ASP.NET Core.
- Priorizar Direct Play, remux e transcodificação somente quando necessário.
- Utilizar FFmpeg e FFprobe para processamento e inspeção de mídia.
- Manter a arquitetura simples inicialmente, separando responsabilidades conforme a necessidade.
- Evitar dependências, abstrações e otimizações prematuras.
- Não versionar arquivos de mídia, segmentos gerados, caches, credenciais ou binários locais.
- Considerar compatibilidade, segurança, consumo de CPU, memória, armazenamento e largura de banda.

## Roadmap

### 01 — Servidor ASP.NET Core 10

- [x] Criar o projeto web e configurar o Kestrel.
- [x] Disponibilizar um endpoint básico de verificação.

**Aceite:** aplicação executável localmente e acessível por HTTP.

### 02 — HLS estático

- [x] Disponibilizar playlists M3U8 e segmentos MPEG-TS previamente gerados.
- [x] Configurar MIME types para HLS, MPEG-TS e fMP4.
- [x] Validar a reprodução em um cliente HLS.

**Aceite:** reprodução HLS funcional via HTTP.

### 03 — Monitoramento HTTP

- [x] Implementar middleware de logging das requisições HLS.
- [x] Registrar conexão, método, caminho, Range, status, tamanho declarado e duração do processamento.
- [x] Observar buffering, reutilização de conexões e seek.

**Aceite:** logs permitem identificar a sequência de requisições do cliente.

### 04 — Parser de playlists HLS

- [x] Modelar segmentos e playlists de mídia HLS.
- [x] Interpretar tags básicas de playlists VOD, EVENT e Live.
- [x] Interpretar EXTINF e URIs dos segmentos.
- [x] Calcular duração total e intervalos temporais acumulados.
- [x] Implementar busca binária de segmentos com complexidade O(log n).
- [x] Comparar busca linear e binária com BenchmarkDotNet.
- [x] Validar desempenho com até um milhão de segmentos.
- [x] Validar limites, cultura numérica e entradas inválidas.
- [x] Adicionar testes unitários com xUnit.

**Aceite:** localizar corretamente o segmento correspondente
a uma posição válida, inclusive nas fronteiras.

**Decisões técnicas:**

- Utilizar busca binária para localização temporal.
- Manter os benchmarks separados do servidor.
- Proteger a coleção de segmentos contra alterações externas.
- Manter o parser simples e evoluí-lo conforme a necessidade.

**Limitações e evoluções futuras:**

- Suporte a master playlists e variantes ABR.
- Suporte a atributos complexos de tags HLS.
- Suporte a segmentos de inicialização fMP4.
- Suporte a byte ranges e descontinuidades.
- Validação mais rigorosa da especificação HLS.
- Avaliação de desempenho e alocações do parser.

### 05 — Direct Play e HTTP Range

- [ ] Disponibilizar arquivos de mídia originais sem processamento.
- [ ] Validar respostas 200, 206 e 416 e cabeçalhos Content-Range e Accept-Ranges.
- [ ] Testar reprodução e seek em clientes compatíveis.
- [ ] Comparar Direct Play com HLS estático.

**Aceite:** reproduzir e avançar em um arquivo compatível sem iniciar FFmpeg.

### 06 — Integração com FFprobe

- [ ] Executar FFprobe a partir do C# e interpretar sua saída JSON.
- [ ] Modelar container, codecs, resolução, bitrate, duração, áudio e legendas.
- [ ] Tratar falhas, timeout e cancelamento.

**Aceite:** obter metadados estruturados de diferentes formatos de mídia.

### 07 — Integração com FFmpeg

- [ ] Criar um serviço de execução de processos com argumentos seguros.
- [ ] Capturar progresso, saída de diagnóstico e código de retorno.
- [ ] Implementar cancelamento e encerramento dos processos.
- [ ] Tornar o caminho do executável configurável.

**Aceite:** gerar HLS a partir de uma mídia local e tratar erros sem deixar processos órfãos.

### 08 — Playback Decision Engine

- [ ] Definir um modelo de capacidades do cliente.
- [ ] Avaliar compatibilidade de container, codecs, resolução, áudio e legendas.
- [ ] Selecionar Direct Play, remux, transcodificação de áudio ou transcodificação de vídeo.
- [ ] Retornar o motivo da decisão e cobrir as regras com testes.

**Aceite:** escolher a estratégia de menor custo que satisfaça as restrições do cliente.

### 09 — Remux sob demanda

- [ ] Gerar saídas compatíveis sem recodificar streams suportados.
- [ ] Avaliar MPEG-TS e fMP4 conforme os codecs e clientes.
- [ ] Validar reprodução, sincronização e seek.

**Aceite:** entregar mídia remultiplexada preservando os codecs originais quando compatíveis.

### 10 — Transcodificação sob demanda

- [ ] Transcodificar apenas os streams incompatíveis quando possível.
- [ ] Configurar resolução, bitrate, preset e codecs de saída.
- [ ] Disponibilizar segmentos completos enquanto o processamento continua.
- [ ] Definir estratégia de seek, cancelamento e limites de concorrência.
- [ ] Medir tempo de inicialização e velocidade de processamento.

**Aceite:** iniciar reprodução antes do término da conversão completa, sem disponibilizar segmentos incompletos.

### 11 — Adaptive Bitrate Streaming (ABR)

- [ ] Definir perfis de qualidade e bitrate.
- [ ] Gerar variantes HLS e master playlist.
- [ ] Alinhar fronteiras de segmentos e keyframes entre variantes.
- [ ] Validar troca de qualidade em condições controladas de rede.

**Aceite:** cliente compatível alterna entre variantes sem interrupções relevantes.

### 12 — Gerenciamento de sessões

- [ ] Identificar sessões de reprodução e seus estados.
- [ ] Associar sessões a processos e recursos de mídia.
- [ ] Implementar expiração, cancelamento e controle de concorrência.
- [ ] Avaliar compartilhamento seguro de saídas compatíveis.

**Aceite:** sessões independentes funcionam e liberam recursos ao terminar ou expirar.

### 13 — Cache e limpeza automática

- [ ] Definir chaves de cache por mídia, perfil e parâmetros de processamento.
- [ ] Reutilizar resultados válidos e evitar processamento duplicado.
- [ ] Configurar expiração e limites de armazenamento.
- [ ] Proteger arquivos em uso durante a limpeza.

**Aceite:** cache reutilizável, limitado e limpo automaticamente sem interromper sessões ativas.

### 14 — Live Streaming

- [ ] Aceitar fontes de transmissão autorizadas.
- [ ] Gerar playlists dinâmicas com janela deslizante e media sequence.
- [ ] Gerenciar retenção de segmentos e reconexão da fonte.
- [ ] Medir latência e testar reprodução contínua.

**Aceite:** cliente acompanha uma transmissão ao vivo com atualização contínua da playlist.

### 15 — Estudo comparativo do Jellyfin

- [ ] Analisar o código-fonte público e a documentação do Jellyfin.
- [ ] Comparar Direct Play, Direct Stream, transcodificação, HLS e sessões.
- [ ] Documentar diferenças, limitações e oportunidades de melhoria.
- [ ] Respeitar as licenças de terceiros; não incorporar código sem avaliar suas obrigações.

**Aceite:** relatório técnico com referências e decisões aplicáveis ao OttStreaming.

### 16 — Docker e distribuição

- [ ] Criar Dockerfile e configuração de execução com Docker Compose.
- [ ] Incluir FFmpeg e FFprobe no ambiente de execução.
- [ ] Configurar volumes, variáveis de ambiente e health checks.
- [ ] Executar com permissões mínimas e documentar configuração segura.
- [ ] Validar execução em ambiente Linux independente da máquina de desenvolvimento.

**Aceite:** aplicação reproduzível em container, com instruções de instalação e configuração.

### 17 — Integração com clientes Android TV

- [ ] Definir contrato HTTP para descoberta e reprodução de mídia.
- [ ] Integrar um cliente baseado em Android Media3.
- [ ] Informar capacidades de reprodução ao servidor.
- [ ] Validar Direct Play, HLS, seek, áudio e seleção de qualidade.

**Aceite:** cliente Android TV compatível reproduz conteúdo utilizando as estratégias implementadas pelo servidor.

## Requisitos transversais

Aplicar progressivamente em todas as etapas, antes de expor o serviço a usuários externos:

- Testes unitários e de integração para regras e endpoints relevantes.
- Logs estruturados, tratamento de erros e métricas de processamento.
- Validação de caminhos, entradas e URLs; prevenção de path traversal, injeção de argumentos e SSRF.
- Autenticação, autorização de acesso à mídia e proteção dos endpoints e segmentos antes da exposição pública.
- Limites de recursos, cancelamento e limpeza de arquivos temporários.
- Documentação de requisitos, configuração e decisões arquiteturais.
- Uso exclusivo de mídia e fontes cuja utilização seja autorizada.

## Fluxo de desenvolvimento

1. Selecionar a próxima etapa pendente.
2. Estudar os conceitos e definir o escopo mínimo.
3. Implementar e testar localmente.
4. Registrar resultados, limitações e decisões relevantes.
5. Atualizar as caixas de seleção deste documento somente após validação.
6. Criar commits pequenos e descritivos.

Exemplos de commits:

```text
feat: add HLS playlist parser
feat: support direct play with HTTP range requests
test: cover HLS segment boundaries
docs: document playback decision rules
```

## Estado inicial

As etapas 01–03 foram validadas no laboratório inicial. A etapa 04 é a próxima atividade. A marcação representa o progresso experimental conhecido, não uma auditoria do conteúdo do repositório.

Este documento é um roadmap vivo. A ordem e o escopo podem ser revisados conforme os resultados dos experimentos, sem comprometer a simplicidade e a evolução incremental do projeto.

