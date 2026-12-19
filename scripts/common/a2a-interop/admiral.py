"""Starts a throwaway Admiral with one employee exposed over A2A (src/Test.Automated --serve-a2a-admiral).

It listens on free loopback ports, keeps its data in a temporary directory and answers with a scripted captain, so nothing
here reads ~/.armada or calls a model. What a message makes the captain do is described on A2AInteropAdmiral.cs.
"""

import json
import os
import pathlib
import subprocess
import tempfile
import time

REPOSITORY = pathlib.Path(__file__).resolve().parents[3]
PROJECT = REPOSITORY / "src" / "Test.Automated"


class Admiral:
    """The running Admiral. Use it as a context manager; `info` holds the addresses and the credentials."""

    def __init__(self, log_path=None):
        self._directory = tempfile.TemporaryDirectory(prefix="armada_a2a_interop_")
        self._log_path = pathlib.Path(log_path or os.path.join(self._directory.name, "admiral.log"))
        self._process = None
        self._log = None
        self.info = {}

    def __enter__(self):
        path = pathlib.Path(self._directory.name) / "admiral.json"
        self._log = open(self._log_path, "wb")
        command = ["dotnet", "run", "--no-build", "--framework", "net10.0", "--project", str(PROJECT), "--", "--serve-a2a-admiral", str(path)]
        self._process = subprocess.Popen(command, stdin=subprocess.PIPE, stdout=self._log, stderr=self._log, cwd=self._directory.name)
        deadline = time.monotonic() + 180
        while not path.exists():
            if self._process.poll() is not None or time.monotonic() > deadline:
                message = "The Admiral did not start:\n" + self._log_path.read_text(errors="replace")[-4000:]
                self.__exit__(None, None, None)
                raise RuntimeError(message)
            time.sleep(0.2)
        self.info = json.loads(path.read_text())
        return self

    def __exit__(self, *_):
        try:
            self._process.stdin.close()
            self._process.wait(timeout=30)
        except (OSError, subprocess.TimeoutExpired):
            self._process.kill()
            self._process.wait()
        finally:
            self._log.close()
            self._directory.cleanup()
