## Licença

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.png)](./LICENSE)

Distribuído sob a licença **GNU General Public License v3.0 (GPLv3)**. Veja o arquivo [LICENSE](./LICENSE) para mais detalhes.

<p align="center">
  <img src="./assets/uems-cc.png" alt="Ciência da Computação - UEMS Dourados" width="320">
</p>

<h1 align="center">MipsConverter</h1>

# MipsConverter

Conversor em tempo real de código **C puro** para **MIPS Assembly** (compatível com o simulador **MARS**), desenvolvido em **C# (.NET 10)** com suporte multiplataforma (Windows e Linux) via linha de comando (CLI) e interface gráfica (GUI).

O projeto foi concebido para fins acadêmicos, permitindo que estudantes de Arquitetura e Organização de Computadores visualizem a tradução direta de estruturas em C para Assembly — com alternância instantânea entre **MIPS com pseudoinstruções** e **MIPS puro** (apenas instruções nativas de hardware).

---

## Arquitetura do Projeto

A solução é desacoplada em três projetos independentes para permitir o reuso integral do motor de transpilação tanto no terminal quanto na interface gráfica:

- **`MipsConverter.Core`**: Biblioteca central do transpilador.
  - **Lexer**: Análise léxica que converte o código-fonte em C em uma sequência de tokens.
  - **Parser**: Análise sintática descendente recursiva que constrói a Árvore Sintática Abstrata (AST) respeitando precedência de operadores.
  - **MipsGenerator**: Percorre a AST, gerencia a alocação de registradores (`$s0`–`$s7` para variáveis, `$t0`–`$t7` para expressões temporárias) e emite o código MIPS estruturado para o MARS.
  - **PseudoExpander**: Camada opcional de pós-processamento que expande pseudoinstruções (`li`, `move`, `mul`, `div`, `blt`, `bgt`, `ble`, `bge`) em instruções nativas (`addiu`, `lui`/`ori`, `addu`, `mult`/`mflo`, `slt` + `beq`/`bne`).
- **`MipsConverter.Cli`**: Aplicação de console para conversão rápida de arquivos `.c` ou scripts via terminal.
- **`MipsConverter.Gui`**: Interface gráfica desktop multiplataforma construída com **Avalonia UI**, com painel dividido (C à esquerda, MIPS à direita) e atualização em tempo real.

---

## Recursos Suportados (Subconjunto de C)

- [x] Declaração e atribuição de variáveis inteiras (`int`)
- [x] Operações aritméticas (`+`, `-`, `*`, `/`) com precedência e parênteses
- [x] Operadores relacionais (`==`, `!=`, `<`, `<=`, `>`, `>=`)
- [x] Estruturas condicionais (`if` / `else`)
- [x] Estruturas de repetição (`while`)
- [x] Alternância entre **Com Pseudoinstruções** e **MIPS Puro**
- [ ] Estrutura de repetição `for` *(em planejamento)*
- [ ] Vetores/Arrays e acesso à memória (`lw` / `sw`) *(em planejamento)*
- [ ] Entrada e saída via `syscall` (`printf` / `scanf`) *(em planejamento)*

---

## Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/)
- *(Linux / WSL2)* Bibliotecas gráficas básicas para a GUI:
  ```bash
  sudo apt install -y libice6 libsm6 libfontconfig1 libx11-6

## Licença

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](./LICENSE)

Distribuído sob a licença **GNU General Public License v3.0 (GPLv3)**. Veja o arquivo [LICENSE](./LICENSE) para mais detalhes.