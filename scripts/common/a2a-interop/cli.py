"""`armada a2a send` and `armada a2a agent-card` against an agent that is not Armada (agent.py), over both bindings."""

import os
import pathlib
import re
import subprocess
import sys
import tempfile

from admiral import REPOSITORY, Admiral
from agent import Agent

CLI = REPOSITORY / "src" / "Armada.Helm" / "bin" / "Debug" / "net10.0" / ("Armada.Helm.exe" if os.name == "nt" else "Armada.Helm")


def main():
    if not CLI.exists():
        sys.exit("Build src/Armada.Helm first.")
    failed = 0
    with Admiral() as admiral, tempfile.TemporaryDirectory() as home, Agent() as both, Agent(token="agent-token") as closed, Agent(bindings=("HTTP+JSON",)) as rest:
        environment = {**os.environ, "HOME": home, "USERPROFILE": home, "ARMADA_DATA_DIR": str(pathlib.Path(home) / ".armada"), "NO_COLOR": "1",
                       "ARMADA_SERVER_URL": admiral.info["BaseUrl"], "ARMADA_TOKEN": admiral.info["AdminToken"]}

        def armada(*words):
            run = subprocess.run([str(CLI), "a2a", *words], env=environment, stdin=subprocess.DEVNULL, capture_output=True, text=True, timeout=120)
            return run.returncode, run.stdout + run.stderr

        def step(name, words, code, *expected):
            nonlocal failed
            found, text = armada(*words)
            missing = [e for e in expected if e not in " ".join(text.split())]
            good = found == code and not missing
            failed += not good
            print(("pass  " if good else "FAIL  ") + name + ("" if good else ": exit %d, without %s\n%s" % (found, missing, text)))
            return text

        step("the card by its root address", ["agent-card", both.url], 0, "Python reviewer", both.url + "/rpc", "Says whether a change is safe.")
        step("JSON-RPC, at the address the card names", ["send", both.url, "Is it safe?"], 0, "Completed", "Reviewed: Is it safe?")
        step("the JSON-RPC address itself", ["send", both.url + "/rpc", "Is it safe?"], 0, "Reviewed: Is it safe?")
        step("streamed", ["send", both.url, "wait 1", "--stream"], 0, "Working", "Reviewed: wait 1", "Completed")
        step("HTTP+JSON, when the card names nothing else", ["send", rest.url, "Is it safe?"], 0, "Reviewed: Is it safe?")
        step("HTTP+JSON, streamed", ["send", rest.url, "wait 1", "--stream"], 0, "Working", "Reviewed: wait 1", "Completed")
        step("its own token", ["send", closed.url, "Is it safe?", "--agent-token", "agent-token"], 0, "Reviewed: Is it safe?")
        step("no token", ["send", closed.url, "Is it safe?"], 1, "401", "--agent-token")
        step("a failed task", ["send", both.url, "fail"], 1, "Failed", "The review broke off.")
        step("a rejected task", ["send", both.url, "reject"], 1, "Rejected", "This agent reviews code only.")
        asked = step("a question back", ["send", both.url, "ask"], 0, "InputRequired: Which branch?", "It waits for your answer")
        answer = re.search(r"--task (\S+) --context (\S+)", asked)
        if answer:
            step("and its answer", ["send", both.url, "main", "--task", answer[1], "--context", answer[2]], 0, answer[1] + " Completed", "Reviewed: main")
        step("an employee of the target Admiral", ["send", admiral.info["AgentUrl"], "Hello"], 0, "Completed")
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
