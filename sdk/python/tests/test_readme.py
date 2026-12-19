"""The Python examples of the README work, in the order a reader meets them."""

import re
from pathlib import Path
from typing import Any

import pytest

from .conftest import EMAIL, PASSWORD, Admiral

README = Path(__file__).resolve().parent.parent / "README.md"


def test_examples_run(
    admiral: Admiral, monkeypatch: pytest.MonkeyPatch, capsys: pytest.CaptureFixture[str], tmp_path: Path
) -> None:
    monkeypatch.chdir(tmp_path)
    monkeypatch.setenv("ARMADA_URL", admiral.url)
    monkeypatch.setenv("ARMADA_EMAIL", EMAIL)
    monkeypatch.setenv("ARMADA_PASSWORD", PASSWORD)
    examples = re.findall(r"^```python\n(.*?)^```", README.read_text("utf-8"), re.MULTILINE | re.DOTALL)
    assert len(examples) >= 5
    names: dict[str, Any] = {}
    for example in examples:
        exec(compile(example, "README.md", "exec"), names)
    names["client"].close()

    assert names["session"].token
    assert names["voyage"].title == "Tidy the docs"
    assert names["progress"].total_missions >= 1
    assert any("Fix the links" in mission.title for mission in names["missions"])
    printed = capsys.readouterr().out
    assert "signed in until" in printed
    assert "captains" in printed
    assert "7 bytes" in printed
    assert "no such vessel" in printed


def test_comparison_program_runs(
    admiral: Admiral, monkeypatch: pytest.MonkeyPatch, capsys: pytest.CaptureFixture[str]
) -> None:
    page = README.parents[2] / "docs" / "SDKS.md"
    monkeypatch.setenv("ARMADA_URL", admiral.url)
    monkeypatch.setenv("ARMADA_TOKEN", admiral.token)
    programs = re.findall(r"^```python\n(.*?)^```", page.read_text("utf-8"), re.MULTILINE | re.DOTALL)
    assert len(programs) == 1
    exec(compile(programs[0], "SDKS.md", "exec"), {})
    printed = capsys.readouterr().out
    assert "missions are complete" in printed
    assert "A person has to do this" in printed
