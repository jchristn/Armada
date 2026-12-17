"""What the generator refuses, and how it prepares the document."""

import importlib.util
from pathlib import Path
from typing import Any

import pytest

SDK = Path(__file__).resolve().parent.parent


def load_generator() -> Any:
    spec = importlib.util.spec_from_file_location("generate", SDK / "generator" / "generate.py")
    assert spec and spec.loader
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


generate = load_generator()


def document(**operation: Any) -> dict[str, Any]:
    answer = {"content": {"application/json": {"schema": {"$ref": "#/components/schemas/Fleet"}}}}
    defaults = {"operationId": "getFleetsById", "responses": {"200": answer, "404": answer, "default": answer}}
    return {"paths": {"/api/v1/fleets/{id}": {"get": {**defaults, **operation}}}, "components": {"schemas": {}}}


def package(directory: Path, source: str, name: str = "get_fleets_by_id") -> Path:
    group = directory / "api" / "fleets"
    group.mkdir(parents=True)
    (group / f"{name}.py").write_text(source)
    return directory


TYPED = "def sync(id: str) -> Fleet: ...\nasync def asyncio(id: str) -> Fleet: ...\n"


@pytest.mark.parametrize(
    ("source", "problem"),
    [
        (TYPED, None),
        (TYPED.replace("-> Fleet", "-> Any | Fleet"), "no type for its result"),
        (TYPED.replace("id: str", "id: Any"), "no type for id"),
        (TYPED.replace("id: str", "id"), "no type for id"),
        (TYPED.replace("-> Fleet", "-> None"), "drops its answer"),
        (TYPED.splitlines()[0], "asyncio is missing"),
    ],
)
def test_an_untyped_method_is_found(tmp_path: Path, source: str, problem: str | None) -> None:
    found = generate.untyped_methods(generate.prepare(document()), package(tmp_path, source))
    assert (problem is None and not found) or any(str(problem) in one for one in found)


def test_a_route_without_a_method_is_found(tmp_path: Path) -> None:
    found = generate.untyped_methods(document(), package(tmp_path, TYPED, "get_others"))
    assert len(found) == 2


def test_prepare() -> None:
    served = document(parameters=[{"name": "q", "in": "query", "description": "what", "schema": {"type": "string"}}])
    served["paths"]["/swagger"] = {"get": {}}
    served["components"]["schemas"]["State"] = {"enum": ["InProgress", "GPUBusy", "Http2", "1st"]}
    prepared = generate.prepare(served)
    operation = prepared["paths"]["/api/v1/fleets/{id}"]["get"]
    assert list(operation["responses"]) == ["200"]
    assert operation["parameters"][0]["schema"]["description"] == "what"
    assert "/swagger" not in prepared["paths"]
    names = prepared["components"]["schemas"]["State"]["x-enum-varnames"]
    assert names == ["IN_PROGRESS", "GPU_BUSY", "HTTP2", "VALUE_1ST"]


def test_the_committed_package_is_ascii() -> None:
    files = list((SDK / "armada_client").rglob("*.py"))
    assert len(files) > 1000
    assert [file.name for file in files if not file.read_text("utf-8").isascii()] == []
