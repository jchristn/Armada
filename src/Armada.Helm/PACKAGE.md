# Armada

Armada coordinates AI coding agents (Claude Code, Codex, Gemini, Cursor and others) across your repositories. It hands work to
them, checks the results, and lands the changes in git.

This package is the `armada` command line tool. It includes the Armada server and the terminal dashboard. It needs .NET 10.

```bash
dotnet tool install --global Armada
armada server start
armada tui
```

If you installed the tool under its earlier name, remove that first, because both provide the `armada` command:

```bash
dotnet tool uninstall --global ArmadaAI
```

- [Getting started](https://github.com/jchristn/Armada/blob/main/GETTING_STARTED.md)
- [Command reference](https://github.com/jchristn/Armada/blob/main/docs/CLI_REFERENCE.md)
- [Changes](https://github.com/jchristn/Armada/blob/main/CHANGELOG.md)

To call Armada from a .NET program, use the package `Armada.Client`.
