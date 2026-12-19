"""Runs the A2A project's own compatibility kit (a2a-tck, 1.0) against an employee.

The kit sends no credential and tells the agent what to do with the prefix of a message id. Armada needs a credential, and
its captain reads only the text. So the kit talks to a relay in this process, which adds the credential and a text part
that says what the kit's scenario asks for. The kit also sends one message id in many tests, and Armada answers a repeated
id with the task it made the first time, so the relay makes each id its own. And the kit writes some JSON-RPC parameters
in snake_case (task_id, history_length), where A2A 1.0 section 5.5 requires camelCase: the relay writes them as the
specification does. Set ARMADA_TCK_RAW=1 to leave the names as the kit sends them.

usage: tck.py <folder of a2a-tck> <python of an environment the kit is installed in> [arguments for pytest]
"""

import json
import os
import pathlib
import re
import shutil
import subprocess
import sys
import uuid

from admiral import Admiral
from relay import Relay

SCENARIOS = {
    "tck-input-required": "[[propose %s]]",
    "test-resubscribe-message-id": "[[wait 20]]",
    "tck-artifact-text": "[[say Generated text content]]",
    "tck-stream-artifact-text": "[[say Streamed text content]]",
    "tck-stream-ordering-001": "[[say Ordered output]]",
    "tck-stream-001": "[[say Stream hello from TCK]]",
    "tck-stream-003": "[[say Stream task lifecycle]]",
}


def camel(value):
    """The names of request parameters as A2A 1.0 writes them. Metadata and data are the caller's own and stay."""
    if isinstance(value, list):
        return [camel(item) for item in value]
    if not isinstance(value, dict):
        return value
    return {re.sub("_([a-z])", lambda found: found.group(1).upper(), key): item if key in ("metadata", "data") else camel(item) for key, item in value.items()}


def direct(body):
    """Give a message an id of its own and add a text part with the directive of the kit's scenario."""
    try:
        request = json.loads(body)
        if not os.environ.get("ARMADA_TCK_RAW"):
            request = {key: camel(value) if key == "params" else value for key, value in request.items()} if "jsonrpc" in request else camel(request)
            body = json.dumps(request).encode()
        message = (request.get("params") or request)["message"]
        scenario = next((value for key, value in SCENARIOS.items() if message["messageId"].startswith(key)), None)
        message["messageId"] += "-" + uuid.uuid4().hex
        if scenario:
            message["parts"].append({"text": scenario % uuid.uuid4().hex if "%s" in scenario else scenario})
        return json.dumps(request).encode()
    except (ValueError, KeyError, TypeError, AttributeError):
        return body


def main():
    if len(sys.argv) < 3:
        print(__doc__)
        return 2
    kit, python, extra = pathlib.Path(sys.argv[1]).resolve(), sys.argv[2], sys.argv[3:]
    with Admiral() as admiral:
        with Relay(admiral.info["AgentUrl"], token=admiral.info["AdminToken"], message=direct) as relay:
            return run(kit, python, relay.address(admiral.info["AgentUrl"]), extra)


def run(kit, python, host, extra):
    shutil.rmtree(kit / "reports", ignore_errors=True)
    # The kit's webhook listens here; "localhost", its default, is not on the isolated Admiral's push policy.
    command = [python, "run_tck.py", "--sut-host", host, "--transport", "jsonrpc,http_json", "--", "--webhook-host", "127.0.0.1", *extra]
    return subprocess.run(command, cwd=kit, stdin=subprocess.DEVNULL).returncode


if __name__ == "__main__":
    sys.exit(main())
