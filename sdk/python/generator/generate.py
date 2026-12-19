#!/usr/bin/env python3
"""
Regenerate the generated part of armada-ai-client (armada_client/api, armada_client/models and armada_client/types.py) from
the OpenAPI document the Admiral serves.

Run it through scripts/common/generate-python-sdk.sh or the script of your platform. It needs Python 3.11 or later and
the .NET SDK, and it:

  1. installs requirements-dev.txt, which pins the generator, into sdk/python/.venv (git-ignored);
  2. starts a throwaway Admiral (src/Test.Automated; temporary data directory, free ports) and takes its document;
  3. runs openapi-python-client with the templates in this folder;
  4. fails when a route got no method, or one with an untyped argument or result;
  5. replaces the generated files, or with --check fails when they differ.
"""

import argparse
import ast
import filecmp
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import venv
from pathlib import Path
from typing import Any

GENERATOR = Path(__file__).resolve().parent
SDK = GENERATOR.parent
REPOSITORY = SDK.parent.parent
PACKAGE = SDK / "armada_client"
REQUIREMENTS = SDK / "requirements-dev.txt"

# What the generator owns. Everything else in the package is written by hand.
GENERATED = ("api", "models", "types.py")

# The document itself and the page that shows it are not calls of the API.
NOT_CALLS = ("/openapi.json", "/swagger")

# Names that say nothing about a type.
UNTYPED = {"Any", "object"}

Document = dict[str, Any]


class GenerationError(Exception):
    """The package cannot be generated as it should be."""


def ensure_environment(directory: Path) -> Path:
    """Create the virtual environment, install the pinned requirements when they changed, and return its programs."""
    programs = directory / ("Scripts" if os.name == "nt" else "bin")
    python = programs / ("python.exe" if os.name == "nt" else "python")
    stamp = directory / "requirements.sha256"
    wanted = hashlib.sha256(REQUIREMENTS.read_text(encoding="utf-8").encode("utf-8")).hexdigest()
    if python.exists() and stamp.exists() and stamp.read_text(encoding="utf-8") == wanted:
        return programs
    print(f"Installing {REQUIREMENTS.relative_to(REPOSITORY).as_posix()} into {directory}")
    venv.create(directory, with_pip=True, clear=True)
    install = [str(python), "-m", "pip", "install", "--quiet", "--disable-pip-version-check", "-r", str(REQUIREMENTS)]
    subprocess.run(install, check=True)
    stamp.write_text(wanted, encoding="utf-8")
    return programs


def read_document(work: Path, build: bool) -> Document:
    """Start a throwaway Admiral and read the document it serves."""
    path = work / "served.json"
    command = ["dotnet", "run", "--project", str(REPOSITORY / "src" / "Test.Automated"), "--framework", "net10.0"]
    if not build:
        command.append("--no-build")
    subprocess.run([*command, "--", "--generate-openapi", str(path)], check=True, cwd=REPOSITORY)
    return load(path)


def load(path: Path) -> Document:
    document: Document = json.loads(path.read_text(encoding="utf-8"))
    return document


def operations(document: Document) -> list[tuple[str, str, Document]]:
    """Method, path and operation of every call the package gets."""
    return [
        (method, path, operation)
        for path, methods in document["paths"].items()
        if path not in NOT_CALLS
        for method, operation in methods.items()
    ]


def member_name(value: str) -> str:
    """The Python name of an enum value: "InProgress" is IN_PROGRESS."""
    name = re.sub(r"[^A-Za-z0-9]+", "_", value)
    name = re.sub(r"([a-z0-9])([A-Z])", r"\1_\2", name)
    name = re.sub(r"([A-Z]+)([A-Z][a-z])", r"\1_\2", name).strip("_").upper()
    return name if name and not name[0].isdigit() else "VALUE_" + name


def prepare(document: Document) -> Document:
    """
    Fit the document to what the package does around the generated code: the client raises a typed error for every status
    from 400 on, so a method returns its success answers only. Files get the format the generator takes for bytes, the
    descriptions of parameters stand where the generator looks for them, and enum members get readable names.
    """
    document["paths"] = {path: methods for path, methods in document["paths"].items() if path not in NOT_CALLS}
    for _, _, operation in operations(document):
        operation["responses"] = {code: r for code, r in operation["responses"].items() if code.startswith("2")}
        for holder in (operation.get("requestBody", {}), *operation["responses"].values()):
            for media in holder.get("content", {}).values():
                if "contentMediaType" in media["schema"]:
                    media["schema"] = {"type": "string", "format": "binary"}
        for parameter in operation.get("parameters", []):
            parameter["schema"].setdefault("description", parameter.get("description", ""))
    for name, schema in document["components"]["schemas"].items():
        values = schema.get("enum")
        if not values:
            continue
        names = [member_name(value) for value in values]
        if len(set(names)) != len(names):
            raise GenerationError(f"Two values of {name} have the same Python name.")
        schema["x-enum-varnames"] = names
    return document


def generate(document: Document, work: Path, programs: Path) -> Path:
    """Run the generator. Returns the generated package."""
    source = work / "openapi.json"
    source.write_text(json.dumps(document), encoding="utf-8")
    output = work / "armada_client"
    # The generator calls ruff by name. UTF-8 mode, because it reads and writes with the platform's encoding.
    environment = {**os.environ, "PATH": str(programs) + os.pathsep + os.environ.get("PATH", ""), "PYTHONUTF8": "1"}
    command = [str(programs / "openapi-python-client"), "generate", "--meta", "none", "--fail-on-warning"]
    command += ["--path", str(source), "--output-path", str(output), "--config", str(GENERATOR / "config.yml")]
    command += ["--custom-template-path", str(GENERATOR / "templates")]
    result = subprocess.run(command, env=environment, capture_output=True, text=True, encoding="utf-8")
    if result.returncode != 0:
        raise GenerationError("openapi-python-client failed:\n" + result.stdout + result.stderr)
    for file in output.rglob("*.py"):
        text = file.read_text(encoding="utf-8")
        if not text.isascii():
            file.write_text(to_ascii(text), encoding="utf-8", newline="\n")
    return output


def to_ascii(text: str) -> str:
    """Source in this repository is ASCII. What the server's descriptions hold beyond it has a plain spelling."""
    text = text.replace("\u2192", "->").replace("\u2014", "-").replace("\u2013", "-")
    return text.encode("ascii", "backslashreplace").decode("ascii")


def untyped_methods(document: Document, package: Path) -> list[str]:
    """Calls of the document without a method, and methods with an argument or a result that has no type."""
    problems: list[str] = []
    modules = {file.stem: file for file in (package / "api").rglob("*.py") if file.stem != "__init__"}
    for method, path, operation in operations(document):
        route = f"{method.upper()} {path}"
        # The generator's name: a word starts at a capital and after a digit (getA2aSigningKeys -> get_a2_a_signing_keys).
        name = (
            re.sub(r"(?<!^)(?=[A-Z])|(?<=[0-9])(?=[a-zA-Z])", "_", operation["operationId"]).lower().replace("__", "_")
        )
        # The generator splits a digit run inside a word its own way (A2APeers is a2_a_peers), so match without underscores.
        if name not in modules:
            name = next((stem for stem in modules if stem.replace("_", "") == name.replace("_", "")), name)
        module = modules.pop(name, None)
        if module is None:
            problems.append(f"{route}: no method ({name})")
            continue
        functions = {
            node.name: node
            for node in ast.parse(module.read_text(encoding="utf-8")).body
            if isinstance(node, ast.FunctionDef | ast.AsyncFunctionDef)
        }
        for variant in ("sync", "asyncio"):
            function = functions.get(variant)
            if function is None:
                problems.append(f"{route}: {name}.{variant} is missing")
                continue
            answers = any("content" in answer for answer in operation["responses"].values())
            if answers and isinstance(function.returns, ast.Constant) and function.returns.value is None:
                problems.append(f"{route}: {name}.{variant} drops its answer")
            parts = [("its result", function.returns)]
            parts += [(a.arg, a.annotation) for a in (*function.args.args, *function.args.kwonlyargs)]
            for what, annotation in parts:
                if annotation is None or UNTYPED & names_in(annotation):
                    problems.append(f"{route}: {name}.{variant} has no type for {what}")
    problems += [f"{name}: no call of the document has this method" for name in modules]
    return problems


def names_in(annotation: ast.expr) -> set[str]:
    return {node.id for node in ast.walk(annotation) if isinstance(node, ast.Name)}


def files_of(package: Path) -> dict[str, Path]:
    """Relative name to path of every generated file."""
    found: dict[str, Path] = {}
    for part in GENERATED:
        path = package / part
        files = [path] if path.is_file() else sorted(path.rglob("*.py"))
        found.update({file.relative_to(package).as_posix(): file for file in files})
    return found


def differences(generated: Path, committed: Path) -> list[str]:
    new, old = files_of(generated), files_of(committed)
    result = [f"missing: {name}" for name in sorted(new.keys() - old.keys())]
    result += [f"no longer generated: {name}" for name in sorted(old.keys() - new.keys())]
    result += [f"differs: {n}" for n in sorted(new.keys() & old.keys()) if not same_text(new[n], old[n])]
    return result


def same_text(one: Path, other: Path) -> bool:
    # A checkout on Windows may have CRLF line endings.
    return filecmp.cmp(one, other, shallow=False) or one.read_text("utf-8") == other.read_text("utf-8")


def replace(generated: Path) -> None:
    for part in GENERATED:
        target = PACKAGE / part
        if target.is_dir():
            shutil.rmtree(target)
        if (generated / part).is_dir():
            shutil.copytree(generated / part, target, ignore=shutil.ignore_patterns("__pycache__", ".ruff_cache"))
        else:
            shutil.copyfile(generated / part, target)


def main() -> int:
    parser = argparse.ArgumentParser(
        prog="generate-python-sdk",
        description="Regenerate sdk/python from the OpenAPI document of a throwaway Admiral.",
    )
    parser.add_argument("--check", action="store_true", help="change nothing; fail when the committed code differs")
    parser.add_argument("--no-build", action="store_true", help="use src/Test.Automated as it was last built")
    parser.add_argument("--document", type=Path, help="generate from this OpenAPI document and start no Admiral")
    parser.add_argument(
        "--venv", type=Path, default=SDK / ".venv", help="virtual environment (default: sdk/python/.venv)"
    )
    arguments = parser.parse_args()

    programs = ensure_environment(arguments.venv.resolve())
    with tempfile.TemporaryDirectory(prefix="armada-python-sdk-") as directory:
        work = Path(directory)
        served = load(arguments.document) if arguments.document else read_document(work, not arguments.no_build)
        document = prepare(served)
        package = generate(document, work, programs)
        problems = untyped_methods(document, package)
        if problems:
            raise GenerationError("Routes without a typed method:\n  " + "\n  ".join(problems))
        calls = len(operations(document))
        if not arguments.check:
            replace(package)
            print(f"sdk/python generated: {calls} calls, {len(files_of(PACKAGE))} files")
            return 0
        changed = differences(package, PACKAGE)
        if changed:
            shown = "\n  ".join(changed[:40])
            more = f"\n  and {len(changed) - 40} more" if len(changed) > 40 else ""
            raise GenerationError(
                f"sdk/python is not what the Admiral's document generates:\n  {shown}{more}\n"
                "Run scripts/common/generate-python-sdk.sh and commit the result."
            )
        print(f"sdk/python is current: {calls} calls")
        return 0


if __name__ == "__main__":
    if sys.version_info < (3, 11):  # noqa: UP036  # whoever calls the script may have any Python
        sys.exit("ERROR: Python 3.11 or later is needed.")
    try:
        sys.exit(main())
    except GenerationError as error:
        sys.exit(f"ERROR: {error}")
    except subprocess.CalledProcessError as error:
        sys.exit(f"ERROR: {error.cmd[0]} ended with exit code {error.returncode}.")
